namespace DEAPlanningStudio.MAUI.Services
{
    public sealed class PipelineCommandDefinition
    {
        public PipelineCommandDefinition(string stepName, bool hasButton = true)
        {
            if (string.IsNullOrWhiteSpace(stepName))
            {
                throw new ArgumentException("Step name is required.", nameof(stepName));
            }

            StepName = stepName;
            HasButton = hasButton;
        }

        public string StepName { get; }
        public bool HasButton { get; }
    }

    public sealed class PipelineCommandStack
    {
        private readonly IReadOnlyList<PipelineCommandDefinition> _steps;
        private readonly Stack<int> _undoHistory = new();

        public PipelineCommandStack(IReadOnlyList<PipelineCommandDefinition> steps)
        {
            if (steps == null || steps.Count == 0)
            {
                throw new ArgumentException("At least one pipeline step is required.", nameof(steps));
            }

            _steps = steps;
            CurrentIndex = 0;
        }

        public int CurrentIndex { get; private set; }
        public bool IsCompleted => CurrentIndex >= _steps.Count;
        public bool CanUndo => _undoHistory.Count > 0;
        public PipelineCommandDefinition CurrentStep =>
            !IsCompleted ? _steps[CurrentIndex] : throw new InvalidOperationException("Pipeline is complete.");

        public IReadOnlyList<PipelineCommandDefinition> Steps => _steps;

        public void CompleteCurrentStep()
        {
            if (IsCompleted)
            {
                throw new InvalidOperationException("Pipeline is already complete.");
            }

            _undoHistory.Push(CurrentIndex);
            CurrentIndex++;
        }

        public int Undo()
        {
            if (!CanUndo)
            {
                throw new InvalidOperationException("No completed step is available to undo.");
            }

            CurrentIndex = _undoHistory.Pop();
            return CurrentIndex;
        }

        public void Reset()
        {
            _undoHistory.Clear();
            CurrentIndex = 0;
        }
    }
}

