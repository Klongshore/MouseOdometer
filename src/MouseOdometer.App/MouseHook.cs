using System.ComponentModel;
using System.Runtime.InteropServices;
using MouseOdometer.Core;
using static MouseOdometer.App.NativeMethods;

namespace MouseOdometer.App;

/// <summary>
/// A system-wide low-level mouse hook. Windows calls it on the thread that installed it
/// (our UI thread) through that thread's message loop, so the callback must stay quick.
/// </summary>
internal sealed class MouseHook : IDisposable
{
    private readonly LowLevelMouseProc _proc; // kept in a field so the GC can't collect it while Windows holds it
    private nint _handle;

    public MouseHook()
    {
        _proc = HookCallback;
        _handle = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(null), 0);
        if (_handle == 0)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not install the mouse hook.");
        }
    }

    /// <summary>The cursor moved because of a real mouse or touchpad.</summary>
    public event Action<PixelPoint>? Moved;

    /// <summary>The cursor moved because of a pen, touch screen or software, which we don't count.</summary>
    public event Action? MovedByOtherInput;

    /// <summary>A real mouse or touchpad scrolled up or down: where the cursor is, and the signed wheel movement.</summary>
    public event Action<PixelPoint, int>? Scrolled;

    public void Dispose()
    {
        if (_handle != 0)
        {
            UnhookWindowsHookEx(_handle);
            _handle = 0;
        }
    }

    private nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0 && wParam is WM_MOUSEMOVE or WM_MOUSEWHEEL)
        {
            try
            {
                var info = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                var injected = (info.flags & LLMHF_INJECTED) != 0;
                var penOrTouch = ((ulong)info.dwExtraInfo & PenOrTouchSignatureMask) == PenOrTouchSignature;
                if (wParam == WM_MOUSEWHEEL)
                {
                    if (!injected && !penOrTouch)
                    {
                        // The wheel movement is the signed upper half of mouseData.
                        Scrolled?.Invoke(new PixelPoint(info.pt.X, info.pt.Y), (short)(info.mouseData >> 16));
                    }
                }
                else if (injected || penOrTouch)
                {
                    MovedByOtherInput?.Invoke();
                }
                else
                {
                    Moved?.Invoke(new PixelPoint(info.pt.X, info.pt.Y));
                }
            }
            catch
            {
                // Never let an exception escape into Windows' hook chain.
            }
        }

        return CallNextHookEx(_handle, nCode, wParam, lParam);
    }
}
