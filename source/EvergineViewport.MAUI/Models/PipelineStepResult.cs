namespace EvergineViewport.MAUI.Models
{
    public class PipelineStepResult
    {
        public string StepName { get; init; } = string.Empty;
        public bool Success { get; init; }
        public int NativeCode { get; init; }
        public string Message { get; init; } = string.Empty;

        public static PipelineStepResult Create(string stepName, bool success, int nativeCode, string message)
        {
            return new PipelineStepResult
            {
                StepName = stepName,
                Success = success,
                NativeCode = nativeCode,
                Message = message
            };
        }
    }
}
