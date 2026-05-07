classdef DataModelHandle < handle
    properties
        % 1) Base Properties (untyped, behaves like normal struct fields)
        workingFolder = ''
        CaseName      = ''
        PreOpOrPostOp = 1
        Laterality    = struct('Value', 1)
        LateralityValue = 1
        ClickedPoints = []
        bodyWeight = 75.5
        apSpring = 0
        mlSpring = 0
        tol = 10e-3
        maxIterations = 100
        gaitParams = 'Harris'
        maxStep = 0.1
        epsilon = 10e-10

        % 2) Outputs / Transforms
        Pelvis_CT_2_Aligned = eye(4)
        Femur_CT_2_Aligned  = eye(4)
        NeckAxis = []

        % 3) Surfaces
        CTSpace_Surfaces = struct()

        % 4) Other
        IsolatedPAOFragment = struct('vertices', [], 'faces', [])
        % Generic bridge output payload. Use this as a single "handoff"
        % object from MATLAB pipeline steps to external callers.
        DEAOutput = struct()
    end

    methods
        function obj = DataModelHandle(workingFolder, caseName, lateralityValue, preOpPostOpValue)
            if nargin >= 1 && ~isempty(workingFolder), obj.workingFolder = workingFolder; end
            if nargin >= 2 && ~isempty(caseName),      obj.CaseName      = caseName; end
            if nargin >= 3 && ~isempty(lateralityValue)
                obj.Laterality = struct('Value', lateralityValue);
                obj.LateralityValue = lateralityValue;
            end
            if nargin >= 4 && ~isempty(preOpPostOpValue), obj.PreOpOrPostOp = preOpPostOpValue; end

            surfaceNames = { ...
                'OF_CT','OP_CT','OF_SB_CT','OP_SB_CT', ...
                'CP_CT','CF_CT','OF_SB_FN_CT','OP_SB_Regional_CT', ...
                'OP_Cart_CT','OF_Cart_CT','OF_Cart_HeadOnly_CT' ...
            };

            s = struct();
            for i = 1:numel(surfaceNames)
                name = surfaceNames{i};
                s.(name) = struct('vertices', [], 'faces', [], 'normals', [], 'MeshLocation', '');
            end
            obj.CTSpace_Surfaces = s;
        end

        function values = get(obj, propertyName)
            if nargin < 2
                names = properties(obj);
                values = struct();
                for i = 1:numel(names)
                    values.(names{i}) = obj.(names{i});
                end
                return;
            end

            if ischar(propertyName) || (isstring(propertyName) && isscalar(propertyName))
                name = char(propertyName);
                if ~isprop(obj, name)
                    error('DataModelHandle:get:UnknownProperty', ...
                        'Unknown property "%s".', name);
                end
                values = obj.(name);
                return;
            end

            if iscellstr(propertyName) || (isstring(propertyName) && ~isscalar(propertyName))
                names = cellstr(propertyName);
                values = struct();
                for i = 1:numel(names)
                    name = names{i};
                    if ~isprop(obj, name)
                        error('DataModelHandle:get:UnknownProperty', ...
                            'Unknown property "%s".', name);
                    end
                    values.(name) = obj.(name);
                end
                return;
            end

            error('DataModelHandle:get:InvalidInput', ...
                'propertyName must be a char, string, or list of names.');
        end
    end
end
