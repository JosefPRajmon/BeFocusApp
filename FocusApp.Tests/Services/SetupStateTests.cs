using FocusApp.Services;
using FocusApp.Tests.TestSupport;

namespace FocusApp.Tests.Services;

public class SetupStateTests : StorageTestBase
{
    [Fact]
    public void IsComplete_IsFalse_OnFirstRun()
    {
        Assert.False(SetupState.IsComplete);
    }

    [Fact]
    public void Complete_MarksSetupAsComplete()
    {
        SetupState.Complete();

        Assert.True(SetupState.IsComplete);
    }

    [Fact]
    public void Complete_IsIdempotent()
    {
        SetupState.Complete();
        SetupState.Complete();

        Assert.True(SetupState.IsComplete);
    }
}
