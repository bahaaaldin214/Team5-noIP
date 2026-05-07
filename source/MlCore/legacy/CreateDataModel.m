function DataModel = CreateDataModel(workingFolder, caseName, lateralityValue, preOpPostOpValue)
% CreateDataModel Factory for a reference-semantics (handle) data model.
% Works with 0–4 inputs.

    if nargin < 1; workingFolder   = ""; end
    if nargin < 2; caseName        = ""; end
    if nargin < 3; lateralityValue = 1;  end
    if nargin < 4; preOpPostOpValue = 1; end

    DataModel = DataModelHandle(workingFolder, caseName, lateralityValue, preOpPostOpValue);
end