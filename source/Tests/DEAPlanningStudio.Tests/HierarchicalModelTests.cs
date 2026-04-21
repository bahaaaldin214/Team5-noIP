using DEAPlanningStudio.MAUI.Models;
using Xunit;

namespace DEAPlanningStudio.Tests;

public class HierarchicalModelTests
{
    [Fact]
    public void MeshModel_SceneKey_PrefersRoleToString()
    {
        var mesh = new MeshModel { Name = "GenericName", Role = MeshRole.Pelvis };
        Assert.Equal("Pelvis", mesh.SceneKey);
    }

    [Fact]
    public void MeshModel_SceneKey_FallsBackToNameIfRoleNull()
    {
        var mesh = new MeshModel { Name = "GenericName", Role = null };
        Assert.Equal("GenericName", mesh.SceneKey);
    }

    [Fact]
    public void SessionModel_IsLeftSide_ReflectsLaterality()
    {
        var session = new SessionModel { Laterality = 1 };
        Assert.True(session.IsLeftSide);

        session.Laterality = 2;
        Assert.False(session.IsLeftSide);
    }

    [Fact]
    public void SessionModel_IsPostOp_ReflectsPreOpOrPostOp()
    {
        var session = new SessionModel { PreOpOrPostOp = 1 };
        Assert.False(session.IsPostOp);

        session.PreOpOrPostOp = 2;
        Assert.True(session.IsPostOp);
    }

    [Fact]
    public void PipelineCommandModel_HandleResult_TriggersSuccessAction()
    {
        bool successCalled = false;
        var cmd = new PipelineCommandModel("TestStep")
        {
            OnSuccess = (r) => successCalled = true
        };

        var result = PipelineStepResult.Create("TestStep", true, 0, "Done");
        cmd.HandleResult(result);

        Assert.True(successCalled);
        Assert.Equal(result, cmd.LastResult);
    }

    [Fact]
    public void PipelineCommandModel_HandleResult_TriggersFailureAction()
    {
        bool failureCalled = false;
        var cmd = new PipelineCommandModel("TestStep")
        {
            OnFailure = (r) => failureCalled = true
        };

        var result = PipelineStepResult.Create("TestStep", false, -1, "Error");
        cmd.HandleResult(result);

        Assert.True(failureCalled);
        Assert.Equal(result, cmd.LastResult);
    }
}
