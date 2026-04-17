namespace DEAPlanningStudio.MAUI.Models
{
    public class PipelineStepResult
    {
        public string StepName { get; init; } = string.Empty;
        public bool Success { get; init; }
        public int NativeCode { get; init; }
        public string Message { get; init; } = string.Empty;
        public string? OutputPath { get; init; }
        public bool IsCancelled { get; init; }

        public static PipelineStepResult Create(
            string stepName,
            bool success,
            int nativeCode,
            string message,
            string? outputPath = null,
            bool isCancelled = false)
        {
            return new PipelineStepResult
            {
                StepName = stepName,
                Success = success,
                NativeCode = nativeCode,
                Message = message,
                OutputPath = outputPath,
                IsCancelled = isCancelled
            };
        }
    }
}

