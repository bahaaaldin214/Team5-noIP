function out = HipProcessBridge(action, dataModel, varargin)
    % HipProcessBridge Headless interface for the hip process pipeline.
    % ACTION: String specifying which step to perform.
    % DATAMODEL: The DataModelHandle object (can be empty for InitializeDataModel).
    
    out = []; % Default empty output

    % Never mutate MATLAB path when running through MCR/deployed code.
    % MCR disallows addpath/matlabpath and throws runtime errors.
    runningInMcr = ~isempty(getenv('MCR_CACHE_ROOT')) || ~isempty(getenv('MW_MCR_CACHE_ROOT'));
    if ~isdeployed && ~runningInMcr
        % Add the full Consolidated_Hip_Process tree so developers can run
        % this function directly and resolve all helper functions.
        consolidatedHipProcessRoot = fileparts(mfilename('fullpath'));
        addpath(genpath(consolidatedHipProcessRoot));
    end

    % The switch statement remains unchanged as its logic is correct.
    switch action
        case 'InitializeDataModel'
            workingFolder = varargin{1};
            caseName = varargin{2};
            laterality = varargin{3};
            preOpPostOp = varargin{4};
            out = DataModelHandle(workingFolder, caseName, laterality, preOpPostOp);
            
        case 'SetProperty'
            propName = varargin{1};
            propValue = varargin{2};
            dataModel.(propName) = propValue;

        case 'GetPropertyJSON'
            propName = varargin{1};
            propValue = dataModel.get(propName);
            out = jsonencode(propValue);

        case 'GetDEAOutputJSON'
            out = jsonencode(dataModel.get('DEAOutput'));
        
        case 'GenerateIsosurfaces'
            ConvertGrayVals2Isosurfaces(dataModel);

        case 'LoadSurfaces'
            loadSurfaces_Willey(dataModel, dataModel.Laterality.Value);

        case 'GenerateRegionalSubchondralBone'
            workingFolder = dataModel.workingFolder;
            lat = dataModel.Laterality.Value;
            
            if lat == 1 || lat == 2
                temp_dir = dir(fullfile(workingFolder, 'PreOp', 'Isosurfaces', 'Hip', '*.stl'));
            elseif lat == 3
                temp_dir = dir(fullfile(workingFolder, 'PreOp_Left', 'Isosurfaces', 'Hip', '*.stl'));
            elseif lat == 4
                temp_dir = dir(fullfile(workingFolder, 'PreOp_Right', 'Isosurfaces', 'Hip', '*.stl'));
            end

            if isempty(temp_dir)
                temp_dir = dir(fullfile(workingFolder, 'PreOp', 'Isosurfaces', '*.stl'));
            end

            regenerate = true; 
            if ~isempty(varargin) && islogical(varargin{1})
                regenerate = varargin{1};
            end

            if regenerate
                RegionalSubchondralBoneGeneration([], dataModel); 
            end

        case 'InitialCartilageProjection'
            UniformCartilageProjection_No_Min_JSW([], dataModel);

        case 'CartilageSmoothing'
            SmoothCartilage_No_Min_JSW_Un_Overlap(dataModel);

        case 'PelvisAlignment'
            Pelvis_Alignment(dataModel);

        case 'FemurAlignment'
            Prox_Dist_Femur_Alignment(dataModel);

        case 'PAO_Cut'
            Cut_PAO_Python([], dataModel);

        case 'DEARun'
            Run_DEA_HollyCode(dataModel);

         

        case 'OverExposure'
            Calc_Over_Exposure(dataModel);

        otherwise
            error('Unknown action: %s', action);
    end
end
