using DEAPlanningStudio.MAUI.Services;
using Xunit;

namespace DEAPlanningStudio.Tests;

public class PipelineCommandStackTddTests
{
    [Fact]
    public void CompleteCurrentStep_AdvancesToNextStep()
    {
        var sut = BuildThreeStepStack();

        sut.CompleteCurrentStep();

        Assert.Equal(1, sut.CurrentIndex);
        Assert.Equal("Session Metadata", sut.CurrentStep.StepName);
        Assert.False(sut.IsCompleted);
    }

    [Fact]
    public void CompleteCurrentStep_OnLastStep_MarksPipelineCompleted()
    {
        var sut = BuildThreeStepStack();

        sut.CompleteCurrentStep();
        sut.CompleteCurrentStep();
        sut.CompleteCurrentStep();

        Assert.True(sut.IsCompleted);
        Assert.Equal(3, sut.CurrentIndex);
    }

    [Fact]
    public void Undo_RewindsToLastCompletedStep()
    {
        var sut = BuildThreeStepStack();
        sut.CompleteCurrentStep();
        sut.CompleteCurrentStep();

        var index = sut.Undo();

        Assert.Equal(1, index);
        Assert.Equal(1, sut.CurrentIndex);
        Assert.Equal("Session Metadata", sut.CurrentStep.StepName);
    }

    [Fact]
    public void Undo_WithoutHistory_ThrowsInvalidOperationException()
    {
        var sut = BuildThreeStepStack();

        Assert.Throws<InvalidOperationException>(() => sut.Undo());
    }

    private static PipelineCommandStack BuildThreeStepStack()
    {
        return new PipelineCommandStack(
        [
            new PipelineCommandDefinition("Load Surfaces"),
            new PipelineCommandDefinition("Session Metadata"),
            new PipelineCommandDefinition("Cartilage Projection"),
        ]);
    }
}

