using DEAPlanningStudio.MAUI.Services;
using Xunit;

namespace DEAPlanningStudio.Tests;

public class PipelineCommandStackBddTests
{
    [Fact]
    public void Given_new_pipeline_When_first_step_completes_Then_second_step_is_current()
    {
        var pipeline = BuildPipeline();

        pipeline.CompleteCurrentStep();

        Assert.Equal("Session Metadata", pipeline.CurrentStep.StepName);
    }

    [Fact]
    public void Given_three_completed_steps_When_undo_twice_Then_user_can_retry_second_completed_step()
    {
        var pipeline = BuildPipeline();
        pipeline.CompleteCurrentStep(); // Load Surfaces
        pipeline.CompleteCurrentStep(); // Session Metadata
        pipeline.CompleteCurrentStep(); // Cartilage Projection

        pipeline.Undo();
        pipeline.Undo();

        Assert.Equal(1, pipeline.CurrentIndex);
        Assert.Equal("Session Metadata", pipeline.CurrentStep.StepName);
        Assert.True(pipeline.CanUndo);
    }

    [Fact]
    public void Given_completed_pipeline_When_undo_Then_last_step_becomes_current_again()
    {
        var pipeline = BuildPipeline();
        pipeline.CompleteCurrentStep();
        pipeline.CompleteCurrentStep();
        pipeline.CompleteCurrentStep();
        pipeline.CompleteCurrentStep();

        pipeline.Undo();

        Assert.False(pipeline.IsCompleted);
        Assert.Equal("Cut PAO Fragment", pipeline.CurrentStep.StepName);
    }

    private static PipelineCommandStack BuildPipeline()
    {
        return new PipelineCommandStack(
        [
            new PipelineCommandDefinition("Load Surfaces"),
            new PipelineCommandDefinition("Session Metadata"),
            new PipelineCommandDefinition("Cartilage Projection"),
            new PipelineCommandDefinition("Cut PAO Fragment"),
        ]);
    }
}

