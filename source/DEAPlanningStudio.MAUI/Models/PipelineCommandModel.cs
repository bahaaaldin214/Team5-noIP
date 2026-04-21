using Microsoft.Maui.Controls;
using System;
using System.Threading.Tasks;

namespace DEAPlanningStudio.MAUI.Models
{
    public class PipelineCommandModel
    {
        public PipelineCommandModel(string stepName, View? stepView = null, Func<Task>? undoAsync = null, MeshRole? role = null)
        {
            StepName = stepName;
            StepView = stepView;
            UndoAsync = undoAsync ?? (() => Task.CompletedTask);
            Role = role;
        }

        public string StepName { get; }
        public View? StepView { get; }
        public Func<Task> UndoAsync { get; }
        
        // --- Added for hierarchical state management ---
        public MeshRole? Role { get; set; }
        public PipelineStepResult? LastResult { get; set; }
        public ActionStepState? ActionState { get; set; }
        
        /// <summary>
        /// Tracks the currently running background task for this specific step.
        /// Replaces the global _activeStepTask.
        /// </summary>
        public Task<PipelineStepResult>? ActiveTask { get; set; }

        // --- Combined success/failure handlers ---
        public Action<PipelineStepResult>? OnSuccess { get; set; }
        public Action<PipelineStepResult>? OnFailure { get; set; }

        /// <summary>
        /// Combined handler for processing results.
        /// </summary>
        public void HandleResult(PipelineStepResult result)
        {
            LastResult = result;
            if (result.Success)
            {
                OnSuccess?.Invoke(result);
            }
            else
            {
                OnFailure?.Invoke(result);
            }
        }
    }
}
