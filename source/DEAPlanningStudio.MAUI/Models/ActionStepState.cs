namespace DEAPlanningStudio.MAUI.Models
{
    public sealed record ActionStepState(int StepIndex, bool IsTerminalAction, MeshRole? Role = null);
}
