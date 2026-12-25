namespace Caffeine.Tests;

internal static class ActivityControllerTests
{
    public static void IdleInactiveStateMakesNoCalls()
    {
        var state = new FakeExecutionState();
        var controller = new ActivityController(state);

        controller.Update(false);
        controller.Update(false);

        Assert.False(controller.IsActive);
        Assert.Equal(0, state.AcquireCalls);
        Assert.Equal(0, state.ReleaseCalls);
        Assert.Equal(null, controller.Error);
    }

    public static void TargetStartAcquiresOnceAndStopReleasesOnce()
    {
        var state = new FakeExecutionState();
        var controller = new ActivityController(state);

        controller.Update(true);
        Assert.True(controller.IsActive);
        Assert.Equal(1, state.AcquireCalls);
        Assert.Equal(0, state.ReleaseCalls);
        Assert.Equal(null, controller.Error);

        controller.Update(true);
        controller.Update(true);
        Assert.Equal(1, state.AcquireCalls);
        Assert.Equal(0, state.ReleaseCalls);

        controller.Update(false);
        Assert.False(controller.IsActive);
        Assert.Equal(1, state.AcquireCalls);
        Assert.Equal(1, state.ReleaseCalls);
        Assert.Equal(null, controller.Error);

        controller.Update(false);
        Assert.Equal(1, state.ReleaseCalls);
    }

    public static void TargetRestartReacquiresAfterRelease()
    {
        var state = new FakeExecutionState();
        var controller = new ActivityController(state);

        controller.Update(true);
        controller.Update(false);
        controller.Update(true);

        Assert.True(controller.IsActive);
        Assert.Equal(2, state.AcquireCalls);
        Assert.Equal(1, state.ReleaseCalls);
    }

    public static void FailedAcquireRetriesAndReportsError()
    {
        var state = new FakeExecutionState();
        state.AcquireResults.Enqueue(false);
        var controller = new ActivityController(state);

        controller.Update(true);
        Assert.False(controller.IsActive);
        Assert.Equal(ActivityController.AcquireError, controller.Error);
        Assert.Equal(1, state.AcquireCalls);
        Assert.Equal(0, state.ReleaseCalls);

        controller.Update(true);
        Assert.True(controller.IsActive);
        Assert.Equal(null, controller.Error);
        Assert.Equal(2, state.AcquireCalls);
        Assert.Equal(0, state.ReleaseCalls);

        controller.Update(false);
        Assert.Equal(1, state.ReleaseCalls);
        Assert.Equal(null, controller.Error);
    }

    public static void FailedAcquireErrorClearsWhenTargetStops()
    {
        var state = new FakeExecutionState();
        state.AcquireResults.Enqueue(false);
        var controller = new ActivityController(state);

        controller.Update(true);
        Assert.Equal(ActivityController.AcquireError, controller.Error);

        controller.Update(false);
        Assert.False(controller.IsActive);
        Assert.Equal(null, controller.Error);
        Assert.Equal(0, state.ReleaseCalls);
    }

    public static void FailedReleaseRetriesAndKeepsActiveState()
    {
        var state = new FakeExecutionState();
        var controller = new ActivityController(state);
        controller.Update(true);

        state.ReleaseResults.Enqueue(false);
        controller.Update(false);
        Assert.True(controller.IsActive);
        Assert.Equal(ActivityController.ReleaseError, controller.Error);
        Assert.Equal(1, state.ReleaseCalls);

        controller.Update(false);
        Assert.False(controller.IsActive);
        Assert.Equal(null, controller.Error);
        Assert.Equal(2, state.ReleaseCalls);
    }

    public static void FailedReleaseErrorClearsWhenTargetRunsAgain()
    {
        var state = new FakeExecutionState();
        var controller = new ActivityController(state);
        controller.Update(true);

        state.ReleaseResults.Enqueue(false);
        controller.Update(false);
        Assert.Equal(ActivityController.ReleaseError, controller.Error);
        Assert.True(controller.IsActive);

        controller.Update(true);
        Assert.True(controller.IsActive);
        Assert.Equal(null, controller.Error);
        Assert.Equal(1, state.AcquireCalls);
    }

    public static void ResetReleasesActiveStateAndClearsErrors()
    {
        var state = new FakeExecutionState();
        var controller = new ActivityController(state);

        controller.Update(true);
        controller.Reset();
        Assert.False(controller.IsActive);
        Assert.Equal(1, state.ReleaseCalls);
        Assert.Equal(null, controller.Error);

        controller.Update(false);
        Assert.Equal(1, state.ReleaseCalls);

        state.AcquireResults.Enqueue(false);
        controller.Update(true);
        Assert.Equal(ActivityController.AcquireError, controller.Error);
        controller.Reset();
        Assert.Equal(null, controller.Error);
        Assert.Equal(1, state.ReleaseCalls);
    }

    public static void ResetFailureStaysActiveForRetry()
    {
        var state = new FakeExecutionState();
        var controller = new ActivityController(state);
        controller.Update(true);

        state.ReleaseResults.Enqueue(false);
        controller.Reset();
        Assert.True(controller.IsActive);
        Assert.Equal(ActivityController.ReleaseError, controller.Error);

        controller.Update(false);
        Assert.False(controller.IsActive);
        Assert.Equal(null, controller.Error);
        Assert.Equal(2, state.ReleaseCalls);
    }

    public static void ShutdownReleasesOnceAndIsFinal()
    {
        var state = new FakeExecutionState();
        var controller = new ActivityController(state);
        controller.Update(true);

        controller.Shutdown();
        Assert.False(controller.IsActive);
        Assert.Equal(1, state.ReleaseCalls);
        Assert.Equal(null, controller.Error);

        controller.Shutdown();
        controller.Update(true);
        controller.Reset();
        Assert.Equal(1, state.ReleaseCalls);
        Assert.Equal(1, state.AcquireCalls);
        Assert.False(controller.IsActive);
    }

    public static void ShutdownWhenInactiveMakesNoCalls()
    {
        var state = new FakeExecutionState();
        state.AcquireResults.Enqueue(false);
        var controller = new ActivityController(state);
        controller.Update(true);
        Assert.Equal(ActivityController.AcquireError, controller.Error);

        controller.Shutdown();
        Assert.False(controller.IsActive);
        Assert.Equal(0, state.ReleaseCalls);
        Assert.Equal(null, controller.Error);
    }

    public static void ShutdownIgnoresReleaseFailure()
    {
        var state = new FakeExecutionState();
        state.ReleaseResults.Enqueue(false);
        var controller = new ActivityController(state);
        controller.Update(true);

        controller.Shutdown();
        Assert.False(controller.IsActive);
        Assert.Equal(1, state.ReleaseCalls);
        Assert.Equal(null, controller.Error);
    }
}
