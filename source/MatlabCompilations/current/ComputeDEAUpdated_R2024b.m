function ComputeDEAUpdated_R2024b( ...
    directoryModels, ...
    FileNameF, ...
    FileNameFSB, ...
    FileNameFC, ...
    FileNameP, ...
    FileNamePSB, ...
    FileNamePC, ...
    bodyWeight, ...
    gaitProfile, ...
    APspring, ...
    MLspring, ...
    maxStep, ...
    maxIterations, ...
    tol, ...
    epsilon)
%Automatic DEA computation for the hip
%Iteratively runs DEA computation for all static time-points of dysplastic
%gait
%Written by Holly Aitken 2/7/25
%
% INPUTS (required):
%   directoryModels  - path to folder containing aligned STL models
%   directoryResults - path to folder where DEA results will be saved
%   FileNameF        - filename of femur STL model (e.g. 'LFemur.stl')
%   FileNameFSB      - filename of femur subchondral bone STL
%   FileNameFC       - filename of femur cartilage STL
%   FileNameP        - filename of pelvis STL model
%   FileNamePSB      - filename of pelvis subchondral bone STL
%   FileNamePC       - filename of pelvis cartilage STL
%   bodyWeight       - patient bodyweight in kg
%
% INPUTS (optional, use [] or omit to use defaults):
%   gaitProfile      - mat file profile for gait cycle   (default: HarrisISBDysplasticHipGaitParams.mat)
%   APspring         - initial AP spring constant        (default: 0)
%   MLspring         - initial ML spring constant        (default: 0)
%   maxStep          - max translation change/iteration  (default: 0.1)
%   maxIterations    - max Newton solver iterations      (default: 100)
%   tol              - convergence tolerance             (default: 10e-3)
%   epsilon          - epsilon for near-zero check       (default: 10e-10)

% --- Set defaults for optional arguments ---
if nargin < 9  || isempty(gaitProfile),   gaitProfile      = 'HarrisISBDysplasticHipGaitParams.mat';      end
if nargin < 10  || isempty(APspring),      APspring      = 0;      end
if nargin < 11  || isempty(MLspring),      MLspring      = 0;      end
if nargin < 12  || isempty(maxStep),       maxStep       = 0.1;    end
if nargin < 13  || isempty(maxIterations), maxIterations = 100;    end
if nargin < 14  || isempty(tol),           tol           = 10e-3;  end
if nargin < 15  || isempty(epsilon),       epsilon       = 10e-10; end

close all


% Build full paths to STL files
PathName = [directoryModels, filesep];

%Open patient-specific STL models
[femurVertices, femurFaces,~]                               = stlread([PathName, FileNameF]);
[femurSubBoneVertices, femurSubBoneFaces,~]                 = stlread([PathName, FileNameFSB]);
[femurCartilageVertices, femurCartilageFaces, femurCartilageNorms] = stlread([PathName, FileNameFC]);

[pelvisVertices, pelvisFaces,~]                             = stlread([PathName, FileNameP]);
[pelvisSubBoneVertices, pelvisSubBoneFaces,~]               = stlread([PathName, FileNamePSB]);
[pelvisCartilageVertices, pelvisCartilageFaces, pelvisCartilageNorms] = stlread([PathName, FileNamePC]);

% Verify the file exists before trying to load it
if ~isfile(gaitProfile)
    error(['Gait profile file not found. Check the path: ', gaitProfile]);
end

%Load desired hip gait loading parameters
params = load(gaitProfile);
femurForces    = params.femurForces;
femurRotations = params.femurRotations;
clear params

tStart = tic;




%Load patient-specific femoral neck axis for updating capsular spring
params = load(fullfile(directoryModels, 'FemNeckAxis.mat'));
FemNeckAxis = params.FemNeckAxis;
clear params

%Input patient bodyweight (in kg)
% prompt = {'Enter patient bodyweight (in kg)'};
% dlgtitle = 'Patient Bodyweight';
% fieldsize = [1 45];
% bodyWeight = str2double(inputdlg(prompt,dlgtitle,fieldsize));

% %Input initial AP spring constant
% prompt = {'Enter initial AP spring constant'};
% dlgtitle = 'AP Spring Constant';
% fieldsize = [1 45];
% APspring = str2double(inputdlg(prompt,dlgtitle,fieldsize));
% 
% %Input initial ML spring constant
% prompt = {'Enter initial ML spring constant'};
% dlgtitle = 'ML Spring Constant';
% fieldsize = [1 45];
% MLspring = str2double(inputdlg(prompt,dlgtitle,fieldsize));
% 
% tStart = tic;

%Find centroids for cartilage surfaces
femurCartilageCentroids = squeeze(mean(reshape(femurCartilageVertices(femurCartilageFaces, :), [size(femurCartilageFaces, 1) 3 3]), 2));
% femurCartilageCentroids = zeros(length(femurCartilageFaces),3);
% for i = 1:length(femurCartilageFaces)
%     v = [femurCartilageVertices(femurCartilageFaces(i,1),:); femurCartilageVertices(femurCartilageFaces(i,2),:); femurCartilageVertices(femurCartilageFaces(i,3),:)];
%     femurCartilageCentroids(i,1:3) = (v(1,:)+v(2,:)+v(3,:))/3;
% end

pelvisCartilageCentroids = squeeze(mean(reshape(pelvisCartilageVertices(pelvisCartilageFaces, :), [size(pelvisCartilageFaces, 1) 3 3]), 2));
% pelvisCartilageCentroids = zeros(length(pelvisCartilageFaces),3);    
% for i = 1:length(pelvisCartilageFaces)
%     v = [pelvisCartilageVertices(pelvisCartilageFaces(i,1),:); pelvisCartilageVertices(pelvisCartilageFaces(i,2),:); pelvisCartilageVertices(pelvisCartilageFaces(i,3),:)];
%     pelvisCartilageCentroids(i,1:3) = (v(1,:)+v(2,:)+v(3,:))/3;
% end    

%Find femur & pelvis cartilage thicknesses
femurCartThickness = ComputeCartilageThickness(femurCartilageCentroids, femurSubBoneVertices, femurSubBoneFaces);
pelvisCartThickness = ComputeCartilageThickness(pelvisCartilageCentroids, pelvisSubBoneVertices, pelvisSubBoneFaces);

%Find cartilage triangular facet areas
femurCartilageAreas = zeros(length(femurCartilageFaces),1);
for i = 1:length(femurCartilageFaces)
    femurCartilageAreas(i,1) = TriangleAreaM(femurCartilageVertices(femurCartilageFaces(i,1),:),femurCartilageVertices(femurCartilageFaces(i,2),:),femurCartilageVertices(femurCartilageFaces(i,3),:));
end

pelvisCartilageAreas = zeros(length(pelvisCartilageFaces),1);
for i = 1:length(pelvisCartilageFaces)
    pelvisCartilageAreas(i,1) = TriangleAreaM(pelvisCartilageVertices(pelvisCartilageFaces(i,1),:),pelvisCartilageVertices(pelvisCartilageFaces(i,2),:),pelvisCartilageVertices(pelvisCartilageFaces(i,3),:));
end
        
%Set cartilage material properties
femurMaterialPropE = 8;
femurMaterialPropPoisson = 0.42;
pelvisMaterialPropE = 8;
pelvisMaterialPropPoisson = 0.42;

%Set initial capsular spring lengths and directions
CapsularSpring1Dir = [0 0 1];
CapsularSpring2Dir = [1 0 0];
CapsularSpring1InitialLength = [0 0 0]; %initially located at [0 0 0] and attached to both femur and pelvis cartilage surfaces
CapsularSpring2InitialLength = [0 0 0]; %initially located at [0 0 0] and attached to both femur and pelvis cartilage surfaces
CapsularSpring1CurLength = CapsularSpring1InitialLength;
CapsularSpring2CurLength = CapsularSpring2InitialLength;

% %Set maximum number of iterations to solve DEA
% maxIterations = 100;
% 
% %Set maximum change in translation per iteration
% maxStep = 0.1;
% 
% %Set tolerance
% tol = 10e-3;
% 
% %Set epsilon
% epsilon = 10e-10;

%Define the RayCast Trees
femurRayCastTree = opcodemesh(femurCartilageVertices', femurCartilageFaces');
pelvisRayCastTree = opcodemesh(pelvisCartilageVertices', pelvisCartilageFaces');

%Define desired output matrices
cStress.pelCart = zeros(length(pelvisCartilageFaces),length(femurForces));
areas.pelCart = zeros(length(pelvisCartilageFaces),length(femurForces));
cStress.femCart = zeros(length(femurCartilageFaces),length(femurForces));
areas.femCart = zeros(length(femurCartilageFaces),length(femurForces));
femurTransform = zeros(length(femurForces),3);
pelvisTransform = zeros(length(femurForces),3);
solved = zeros(1,length(femurForces));

counter = length(femurForces); %initialize gait time point for DEA computation

while counter > 0 %while loop continues until DEA solves at all gait time points
    for ijk = length(femurForces):-1:1 %ijk indicates current gait time point
        result = [0 0 0];

        %Update femur rotation to prescribed gait step ijk
        femurTranslation = [0 0 0];
        pelvisTranslation = [0 0 0];
        pelvisTForm = eye(4);
        if FileNameP(1,1) == 'L'
            femurRot = [1 1 1].*(femurRotations(ijk,1:3));
        else
            femurRot = [-1 -1 1].*(femurRotations(ijk,1:3));
        end
        femurTForm = MakeTformMatrix([[0 0 0] femurRot]);
        
        %Update femur and pelvis forces at prescribed gait step ijk
        femForces = 0.01*bodyWeight*9.807*[NaN femurForces(ijk,2) NaN];
        if FileNameP(1,1) == 'L'
            pelForces = 0.01*bodyWeight*9.807*[-femurForces(ijk,1) NaN -femurForces(ijk,3)];
        else
            pelForces = 0.01*bodyWeight*9.807*[-femurForces(ijk,1) NaN femurForces(ijk,3)];
        end
        
        %Establish linear capsular spring constant(s)
        if APspring == 0 %No anterior/posterior constraint needed
            if MLspring == 0
                CapsularSpring1Const = 55; %55 N/mm MLspring to represent medial/lateral constraint of labrum/capsule
            else
                CapsularSpring1Const = 55+MLspring; %Increase stiffness of capsular spring
            end
        else %anterior/posterior constraint needed
            MLspring = APspring*round(abs(FemNeckAxis(1,3)/FemNeckAxis(1,1))); %Define relationship between MLspring and APspring based on femoral neck axis
            CapsularSpring1Const = 55+MLspring; %Increase stiffness of capsular spring based on relationship between MLspring and APspring
        end
        CapsularSpring2Const = APspring;
        
        %Run DEA Computations
        [femurCartilageCurStress, femurTFormNew, pelvisCartilageCurStress, pelvisTFormNew, ForceDiff] = NewtonsMethodSolver;
        
        %Identify whether computed force matches prescribed force in each
        %direction
        result = double(abs(ForceDiff)<tol)';
        
        if APspring == 0 %no anterior/posterior constraint needed
            if result(1,1)~=1 || result(1,2)~=1 || result(1,3)~=1 %forces did not match in all 3 directions
                MLspring = MLspring + 100; %Increase stiffness of MLspring
                if MLspring > 1000 %MLspring stiffness is too high, indicates need for anterior/posterior constraint
                    APspring = APspring + 25; %Add anterior/posterior constraint
                    MLspring = 0; %Reinitialize MLspring
                end
                counter = length(femurForces); %start over at initial gait time point
                clearvars result femurTranslation pelvisTranslation femurRot femForces pelForces
                break
            end            
        else %anterior/posterior constraint needed
            if result(1,1)~=1 || result(1,2)~=1 || result(1,3)~=1 %forces did not match in all 3 directions
                APspring = APspring + 25; %Increase stiffness of APspring
                counter = length(femurForces); %start over at initial gait time point
                clearvars result femurTranslation pelvisTranslation femurRot femForces pelForces
                break
            end
        end
        
        if result(1,1)==1 && result(1,2)==1 && result(1,3)==1 %forces match in all 3 directions
            solved(1,ijk) = 1; %DEA solved at current gait time point
        else
            solved(1,ijk) = 0; %DEA did not solve at current gait time point
        end
        
        %Record translation of femur and pelvis surfaces needed for DEA to
        %solve at current gait time point
        femurTransform(ijk,:) = femurTFormNew(1:3,4);
        pelvisTransform(ijk,:) = pelvisTFormNew(1:3,4);
        
        %Record contact stresses and areas at current gait time point
        cStress.femCart(:,ijk) = femurCartilageCurStress;
        cStress.pelCart(:,ijk) = pelvisCartilageCurStress;
        areas.femCart(:,ijk) = femurCartilageAreas;
        areas.pelCart(:,ijk) = pelvisCartilageAreas;
        
        %Create plots of DEA computed contact stresses at current gait time
        %point
        figure;
        title(['Gait Step ',num2str(ijk)]);
        patch('vertices',pelvisVertices,'faces',pelvisFaces,'facecolor',[.95 .95 .75],'edgecolor','none');
        patch('vertices',pelvisCartilageVertices,'faces',pelvisCartilageFaces,'facecolor','flat','edgecolor','none','cdata',cStress.pelCart(:,ijk));
        axis off
%         set(gca,'clim',[-0.11 5.09]);
%         set(gca,'clim',[-0.225 10.19]);
%         set(gca,'clim',[-0.25 12.225]);
        set(gca,'clim',[-0.325 15.29]);
        set(gcf,'Color','white');
        colormap(jet(260))
        cbar = colormap;
        cbar(257:260,:) = [0 0 0;0 0 0;0 0 0;0 0 0];
        cbar = cbar(60:end,:);
        cbar(1:4,:) = [0.375 0.375 0.375;0.375 0.375 0.375;0.375 0.375 0.375;0.375 0.375 0.375];
        cbar = [[0.8 0.8 0.8;0.8 0.8 0.8;0.8 0.8 0.8;0.8 0.8 0.8]; cbar];
        colormap(cbar)
        colorbar
        material dull
        daspect([1 1 1])
        if FileNameF(1,1) == 'L'
            view(35,-50)
        else
            view(35,50)
        end  
        camlight('headlight')
        saveas(gcf,['DEA_Step_',num2str(ijk),'_Pelvis.fig']);
        close
        
        figure;
        title(['Gait Step ',num2str(ijk)]);
        patch('vertices',femurVertices,'faces',femurFaces,'facecolor',[.95 .95 .75],'edgecolor','none');
        patch('vertices',femurCartilageVertices,'faces',femurCartilageFaces,'facecolor','flat','edgecolor','none','cdata',cStress.femCart(:,ijk));
        axis off
%         set(gca,'clim',[-0.11 5.09]);
%         set(gca,'clim',[-0.225 10.19]);
%         set(gca,'clim',[-0.25 12.225]);
        set(gca,'clim',[-0.325 15.29]);
        set(gcf,'Color','white');
        colormap(jet)
        cbar = colormap;
        cbar(257:260,:) = [0 0 0;0 0 0;0 0 0;0 0 0];
        cbar = cbar(60:end,:);
        cbar(1:4,:) = [0.375 0.375 0.375;0.375 0.375 0.375;0.375 0.375 0.375;0.375 0.375 0.375];
        cbar = [[0.8 0.8 0.8;0.8 0.8 0.8;0.8 0.8 0.8;0.8 0.8 0.8]; cbar];
        colormap(cbar)
        colorbar
        material dull
        daspect([1 1 1])
        if FileNameF(1,1) == 'L'
            view(-100, 50)
        else
            view(-100, -50)
        end  
        camlight('headlight')
        saveas(gcf,['DEA_Step_',num2str(ijk),'_Femur.fig']);
        close
        
        %Update to next gait time point for DEA computation
        counter = counter - 1;
        clearvars result femurTranslation pelvisTranslation femurRot femForces pelForces
    end
end
        
        
% Create plot of pelvic cartilage thickness
figure;
patch('vertices',pelvisVertices,'faces',pelvisFaces,'facecolor',[.95 .95 .75],'edgecolor','none');
patch('vertices',pelvisCartilageVertices,'faces',pelvisCartilageFaces,'facecolor','flat','edgecolor','none','cdata',pelvisCartThickness);
axis off
set(gca,'clim',[0 2.5]);
set(gcf,'Color','white');
colormap(jet)
colorbar
daspect([1 1 1])
material dull
if FileNameF(1,1) == 'L'
    view(35,-50)
else
    view(35, 50)
end
camlight('headlight')
saveas(gcf,['PelvisCartilageThickness.fig']);
close
        
% Create plot of femoral cartilage thickness
figure;
patch('vertices',femurVertices,'faces',femurFaces,'facecolor',[.95 .95 .75],'edgecolor','none');
patch('vertices',femurCartilageVertices,'faces',femurCartilageFaces,'facecolor','flat','edgecolor','none','cdata',femurCartThickness);
axis off
set(gca,'clim',[0 2.5]);
set(gcf,'Color','white');
colormap(jet)
colorbar
daspect([1 1 1])
material dull
if FileNameF(1,1) == 'L'
    view(-100, 50)
else
    view(-100, -50)
end
camlight('headlight')
saveas(gcf,['FemurCartilageThickness.fig']);
close
        
%Save desired outputs
APspringconst = APspring;
MLspringconst = MLspring;
save DEAResults cStress areas APspringconst MLspringconst solved femurTransform pelvisTransform

    function [femurCartilageCurStress, femurTFormNew, pelvisCartilageCurStress, pelvisTFormNew, ForceDiff] = NewtonsMethodSolver
        femurTFormNew = femurTForm;
        pelvisTFormNew = pelvisTForm;
        
        for itr = 1:maxIterations
            disp(['Iteration: ',num2str(itr)]);
            femurCartilageVertsUpdate = RigidTransform(femurCartilageVertices, femurTFormNew, 1);
            femurCartilageCentroidsUpdate = RigidTransform(femurCartilageCentroids, femurTFormNew, 1);
            femurCartilageNormsUpdate = RigidTransform(femurCartilageNorms, femurTFormNew, 0);
            
            pelvisCartilageVertsUpdate = RigidTransform(pelvisCartilageVertices, pelvisTFormNew, 1);
            pelvisCartilageCentroidsUpdate = RigidTransform(pelvisCartilageCentroids, pelvisTFormNew, 1);
            pelvisCartilageNormsUpdate = RigidTransform(pelvisCartilageNorms, pelvisTFormNew, 0);
        
            %Raycast from the cartilage centroids and normals to the opposing 
            %cartilage surface
            [FemDist, PelIndex] = RaycastFromCentroids(femurCartilageCentroidsUpdate, femurCartilageNormsUpdate, pelvisCartilageVertsUpdate, pelvisRayCastTree);
            [PelDist, FemIndex] = RaycastFromCentroids(pelvisCartilageCentroidsUpdate, pelvisCartilageNormsUpdate, femurCartilageVertsUpdate, femurRayCastTree);

            %Compute contact stress
            femurCartilageCurStress = (FemDist'.*(femurMaterialPropE*(1-femurMaterialPropPoisson)./((1+femurMaterialPropPoisson)*(1-2*femurMaterialPropPoisson).*(femurCartThickness + pelvisCartThickness(PelIndex))')))';
            pelvisCartilageCurStress = (PelDist'.*(pelvisMaterialPropE*(1-pelvisMaterialPropPoisson)./((1+pelvisMaterialPropPoisson)*(1-2*pelvisMaterialPropPoisson).*(pelvisCartThickness + femurCartThickness(FemIndex))')))';
        
            %Compute current contact forces
            femurCartilageCurForces = [(femurCartilageCurStress.*femurCartilageAreas).*femurCartilageNormsUpdate(:,1), (femurCartilageCurStress.*femurCartilageAreas).*femurCartilageNormsUpdate(:,2), (femurCartilageCurStress.*femurCartilageAreas).*femurCartilageNormsUpdate(:,3)];
            pelvisCartilageCurForces = [(pelvisCartilageCurStress.*pelvisCartilageAreas).*pelvisCartilageNormsUpdate(:,1), (pelvisCartilageCurStress.*pelvisCartilageAreas).*pelvisCartilageNormsUpdate(:,2), (pelvisCartilageCurStress.*pelvisCartilageAreas).*pelvisCartilageNormsUpdate(:,3)];
        
            %Compute current forces of capsular springs
            CapsularSpring1CurForce = norm_rows(-(femurTranslation - pelvisTranslation)).*(sqrt(sum((femurTranslation - pelvisTranslation).^2)).*CapsularSpring1Const).*CapsularSpring1Dir;
            CapsularSpring2CurForce = norm_rows(-(femurTranslation - pelvisTranslation)).*(sqrt(sum((femurTranslation - pelvisTranslation).^2)).*CapsularSpring2Const).*CapsularSpring2Dir;
    
            %Compute current force difference
            femurForceDiff = (sum(femurCartilageCurForces) - CapsularSpring1CurForce - CapsularSpring2CurForce) - femForces;
            pelvisForceDiff = (sum(pelvisCartilageCurForces) + CapsularSpring1CurForce + CapsularSpring2CurForce) - pelForces;
        
            %Compute central difference gradient
            FemGradient = ComputeCentralDifferenceFemGradient;
            PelGradient = ComputeCentralDifferencePelGradient;
        
            %Compute new position using Newton's Method      
            CurTrans = [pelvisTFormNew(1,4); femurTFormNew(2,4); pelvisTFormNew(3,4)];
            ForceDiff = [pelvisForceDiff(1); femurForceDiff(2); pelvisForceDiff(3)];
            Gradient = [PelGradient(1,1); FemGradient(2,2); PelGradient(3,3)];
        
            NewTrans = CurTrans - max(min((ForceDiff./Gradient),maxStep),-maxStep);
            idx = abs(ForceDiff) < epsilon;
            NewTrans(idx) = CurTrans(idx);
            
            femurTFormNew(2,4) = NewTrans(2);
            pelvisTFormNew(1,4) = NewTrans(1);
            pelvisTFormNew(3,4) = NewTrans(3);
            femurTranslation = femurTFormNew(1:3,4)';
            pelvisTranslation = pelvisTFormNew(1:3,4)';
            clearvars femurCartilageVertsUpdate femurCartilageCentroidsUpdate femurCartilageNormsUpdate
            clearvars pelvisCartilageVertsUpdate pelvisCartilageCentroidsUpdate pelvisCartilageNormsUpdate
            clearvars FemDist PelIndex PelDist FemIndex femurCartilageCurForces pelvisCartilageCurForces
            clearvars CapsularSpring1CurForce CapsularSpring2CurForce femurForceDiff pelvisForceDiff
            clearvars FemGradient PelGradient CurTrans Gradient NewTrans idx
        
            if (abs(ForceDiff) < tol) == 1
                disp(['Solution found on iteration: ',num2str(itr)]);
                break; 
            end
        end
        
        function FemGradient = ComputeCentralDifferenceFemGradient
            stepSize = 10e-4;
            FemGradient = zeros(length(femurTranslation),3);

            for trans = 1:length(femurTranslation)
                %Forward and backward stepwise translations
                TransTempF = femurTranslation;
                TransTempB = femurTranslation;
    
                TransTempF(trans) = femurTranslation(trans) + stepSize;
                TransTempB(trans) = femurTranslation(trans) - stepSize;
    
                TFormF = femurTForm;
                TFormF(1:3,4) = TransTempF';
                TFormB = femurTForm;
                TFormB(1:3,4) = TransTempB';
    
                femurCartilageFCentroidsUpdate = RigidTransform(femurCartilageCentroids, TFormF, 1);
                femurCartilageBCentroidsUpdate = RigidTransform(femurCartilageCentroids, TFormB, 1);
                femurCartilageFNormsUpdate = RigidTransform(femurCartilageNorms, TFormF, 0);
                femurCartilageBNormsUpdate = RigidTransform(femurCartilageNorms, TFormB, 0);
    
                %Raycast from the cartilage centroids and normals to the opposing 
                %cartilage surface
                [FemDistF, PelCartIndexF] = RaycastFromCentroids(femurCartilageFCentroidsUpdate, femurCartilageFNormsUpdate, pelvisCartilageVertsUpdate, pelvisRayCastTree);
                [FemDistB, PelCartIndexB] = RaycastFromCentroids(femurCartilageBCentroidsUpdate, femurCartilageBNormsUpdate, pelvisCartilageVertsUpdate, pelvisRayCastTree);
    
                %Compute current contact stresses
                femurCartStressF = (FemDistF'.*(femurMaterialPropE*(1-femurMaterialPropPoisson)./((1+femurMaterialPropPoisson)*(1-2*femurMaterialPropPoisson).*(femurCartThickness + pelvisCartThickness(PelCartIndexF))')))';
                femurCartStressB = (FemDistB'.*(femurMaterialPropE*(1-femurMaterialPropPoisson)./((1+femurMaterialPropPoisson)*(1-2*femurMaterialPropPoisson).*(femurCartThickness + pelvisCartThickness(PelCartIndexB))')))';
    
                %Compute current contact forces
                femurCartForcesF = [(femurCartStressF.*femurCartilageAreas).*femurCartilageFNormsUpdate(:,1), (femurCartStressF.*femurCartilageAreas).*femurCartilageFNormsUpdate(:,2), (femurCartStressF.*femurCartilageAreas).*femurCartilageFNormsUpdate(:,3)];
                femurCartForcesB = [(femurCartStressB.*femurCartilageAreas).*femurCartilageBNormsUpdate(:,1), (femurCartStressB.*femurCartilageAreas).*femurCartilageBNormsUpdate(:,2), (femurCartStressB.*femurCartilageAreas).*femurCartilageBNormsUpdate(:,3)];
    
                %Compute forces of capsular springs
                CapsularSpring1CurForceF1 = norm_rows(TransTempF).*(sqrt(sum(TransTempF.^2)).*CapsularSpring1Const).*CapsularSpring1Dir;
                CapsularSpring1CurForceB1 = norm_rows(TransTempB).*(sqrt(sum(TransTempB.^2)).*CapsularSpring1Const).*CapsularSpring1Dir;
                CapsularSpring2CurForceF2 = norm_rows(TransTempF).*(sqrt(sum(TransTempF.^2)).*CapsularSpring2Const).*CapsularSpring2Dir;
                CapsularSpring2CurForceB2 = norm_rows(TransTempB).*(sqrt(sum(TransTempB.^2)).*CapsularSpring2Const).*CapsularSpring2Dir;
    
                %Compute force difference from desired loading
                femurForceDiffF = (sum(femurCartForcesF) - CapsularSpring1CurForceF1 - CapsularSpring2CurForceF2) - femForces;
                femurForceDiffB = (sum(femurCartForcesB) - CapsularSpring1CurForceB1 - CapsularSpring2CurForceB2) - femForces;
    
                %Compute central difference gradient
                FemGradient(trans,:) = (femurForceDiffF - femurForceDiffB)./(2*stepSize);
                clearvars femurCartilageFCentroidsUpdate femurCartilageBCentroidsUpdate femurCartilageFNormsUpdate femurCartilageBNormsUpdate
                clearvars FemDistF PelCartIndexF FemDistB PelCartIndexB
                clearvars femurCartStressF femurCartStressB femurCartForcesF femurCartForcesB
                clearvars CapsularSpring1CurForceF1 CapsularSpring1CurForceB1 CapsularSpring2CurForceF2 CapsularSpring2CurForceB2
                clearvars femurForceDiffF femurForceDiffB
            end
        end
        
        function PelGradient = ComputeCentralDifferencePelGradient
            stepSize = 10e-4;
            PelGradient = zeros(length(pelvisTranslation),3);

            for trans = 1:length(pelvisTranslation)
                %Forward and backward stepwise translations
                TransTempF = pelvisTranslation;
                TransTempB = pelvisTranslation;
    
                TransTempF(trans) = pelvisTranslation(trans) + stepSize;
                TransTempB(trans) = pelvisTranslation(trans) - stepSize;
    
                TFormF = pelvisTForm;
                TFormF(1:3,4) = TransTempF';
                TFormB = pelvisTForm;
                TFormB(1:3,4) = TransTempB';
    
                pelvisCartilageFCentroidsUpdate = RigidTransform(pelvisCartilageCentroids, TFormF, 1);
                pelvisCartilageBCentroidsUpdate = RigidTransform(pelvisCartilageCentroids, TFormB, 1);
                pelvisCartilageFNormsUpdate = RigidTransform(pelvisCartilageNorms, TFormF, 0);
                pelvisCartilageBNormsUpdate = RigidTransform(pelvisCartilageNorms, TFormB, 0);
    
                %Raycast from the cartilage centroids and normals to the opposing 
                %cartilage surface
                [PelDistF, FemCartIndexF] = RaycastFromCentroids(pelvisCartilageFCentroidsUpdate, pelvisCartilageFNormsUpdate, femurCartilageVertsUpdate, femurRayCastTree);
                [PelDistB, FemCartIndexB] = RaycastFromCentroids(pelvisCartilageBCentroidsUpdate, pelvisCartilageBNormsUpdate, femurCartilageVertsUpdate, femurRayCastTree);
    
                %Compute current contact stresses
                pelvisCartStressF = (PelDistF'.*(pelvisMaterialPropE*(1-pelvisMaterialPropPoisson)./((1+pelvisMaterialPropPoisson)*(1-2*pelvisMaterialPropPoisson).*(pelvisCartThickness + femurCartThickness(FemCartIndexF))')))';
                pelvisCartStressB = (PelDistB'.*(pelvisMaterialPropE*(1-pelvisMaterialPropPoisson)./((1+pelvisMaterialPropPoisson)*(1-2*pelvisMaterialPropPoisson).*(pelvisCartThickness + femurCartThickness(FemCartIndexB))')))';
    
                %Compute current contact forces
                pelvisCartForcesF = [(pelvisCartStressF.*pelvisCartilageAreas).*pelvisCartilageFNormsUpdate(:,1), (pelvisCartStressF.*pelvisCartilageAreas).*pelvisCartilageFNormsUpdate(:,2), (pelvisCartStressF.*pelvisCartilageAreas).*pelvisCartilageFNormsUpdate(:,3)];
                pelvisCartForcesB = [(pelvisCartStressB.*pelvisCartilageAreas).*pelvisCartilageBNormsUpdate(:,1), (pelvisCartStressB.*pelvisCartilageAreas).*pelvisCartilageBNormsUpdate(:,2), (pelvisCartStressB.*pelvisCartilageAreas).*pelvisCartilageBNormsUpdate(:,3)];
    
                %Compute forces of capsular springs
                CapsularSpring1CurForceF1 = norm_rows(TransTempF).*(sqrt(sum(TransTempF.^2)).*CapsularSpring1Const).*CapsularSpring1Dir;
                CapsularSpring1CurForceB1 = norm_rows(TransTempB).*(sqrt(sum(TransTempB.^2)).*CapsularSpring1Const).*CapsularSpring1Dir;
                CapsularSpring2CurForceF2 = norm_rows(TransTempF).*(sqrt(sum(TransTempF.^2)).*CapsularSpring2Const).*CapsularSpring2Dir;
                CapsularSpring2CurForceB2 = norm_rows(TransTempB).*(sqrt(sum(TransTempB.^2)).*CapsularSpring2Const).*CapsularSpring2Dir;
    
                %Compute force difference from desired loading
                pelvisForceDiffF = (sum(pelvisCartForcesF) + CapsularSpring1CurForceF1 + CapsularSpring2CurForceF2) - pelForces;
                pelvisForceDiffB = (sum(pelvisCartForcesB) + CapsularSpring1CurForceB1 + CapsularSpring2CurForceB2) - pelForces;
    
                %Compute central difference gradient
                PelGradient(trans,:) = (pelvisForceDiffF - pelvisForceDiffB)./(2*stepSize);
                clearvars pelvisCartilageFCentroidsUpdate pelvisCartilageBCentroidsUpdate pelvisCartilageFNormsUpdate pelvisCartilageBNormsUpdate
                clearvars PelDistF FemCartIndexF PelDistB FemCartIndexB
                clearvars pelvisCartStressF pelvisCartStressB pelvisCartForcesF pelvisCartForcesB
                clearvars CapsularSpring1CurForceF1 CapsularSpring1CurForceB1 CapsularSpring2CurForceF2 CapsularSpring2CurForceB2
                clearvars pelvisForceDiffF pelvisForceDiffB
            end
        end
    end
    %Clear the RayCast Trees From Memory
    femurRayCastTree.delete();
    pelvisRayCastTree.delete();
    tElapsed=toc(tStart);
    save runtime tElapsed;
end