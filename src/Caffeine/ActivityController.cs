namespace Caffeine;

/// <summary>
/// Turns "is the target running" observations into thread execution state changes.
/// The native functions are only called on state transitions, never on idle ticks.
/// All members are expected to be called from the UI thread.
/// </summary>
internal sealed class ActivityController
{
    internal const string AcquireError = "Could not prevent sleep. Retrying.";
    internal const string ReleaseError = "Could not restore sleep. Retrying.";

    private readonly IExecutionState _executionState;
    private bool _shutdown;

    public ActivityController(IExecutionState executionState)
    {
        _executionState = executionState;
    }

    /// <summary>True while this app holds the system and display execution requirements.</summary>
    public bool IsActive { get; private set; }

    /// <summary>The last native call failure, or null when there is nothing to report.</summary>
    public string? Error { get; private set; }

    /// <summary>Call after every process check.</summary>
    public void Update(bool targetRunning)
    {
        if (_shutdown)
        {
            return;
        }

        if (targetRunning)
        {
            if (IsActive)
            {
                // Already holding the request. Clear any stale error from an earlier failed release.
                Error = null;
                return;
            }

            if (_executionState.Acquire())
            {
                IsActive = true;
                Error = null;
            }
            else
            {
                IsActive = false;
                Error = AcquireError;
            }

            return;
        }

        if (IsActive)
        {
            if (_executionState.Release())
            {
                IsActive = false;
                Error = null;
            }
            else
            {
                Error = ReleaseError;
            }
        }
        else
        {
            Error = null;
        }
    }

    /// <summary>Forget the previous target: release any held request without arming a new one.</summary>
    public void Reset()
    {
        if (_shutdown)
        {
            return;
        }

        if (IsActive)
        {
            if (_executionState.Release())
            {
                IsActive = false;
                Error = null;
            }
            else
            {
                Error = ReleaseError;
            }
        }
        else
        {
            Error = null;
        }
    }

    /// <summary>Release on application shutdown. Safe to call more than once and final.</summary>
    public void Shutdown()
    {
        _shutdown = true;
        if (IsActive)
        {
            _executionState.Release();
            IsActive = false;
        }

        Error = null;
    }
}
