using System.Runtime.InteropServices;

namespace Caffeine;

/// <summary>Keeps the system and the display awake for the calling thread.</summary>
internal interface IExecutionState
{
    bool Acquire();

    bool Release();
}

/// <summary>
/// Native implementation of <see cref="IExecutionState"/> using SetThreadExecutionState.
/// The WinForms timer calls this on the UI thread, so every call uses the same thread.
/// </summary>
internal sealed class WindowsExecutionState : IExecutionState
{
    private const uint ES_CONTINUOUS = 0x80000000;
    private const uint ES_SYSTEM_REQUIRED = 0x00000001;
    private const uint ES_DISPLAY_REQUIRED = 0x00000002;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint SetThreadExecutionState(uint esFlags);

    public bool Acquire()
    {
        return SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED) != 0;
    }

    public bool Release()
    {
        return SetThreadExecutionState(ES_CONTINUOUS) != 0;
    }
}
