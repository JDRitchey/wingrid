using System;
using System.Runtime.InteropServices;

class Program
{
    delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType,
        IntPtr hWnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

    [DllImport("user32.dll")]
    static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc,
        WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    
    [DllImport("user32.dll")]
    static extern bool AdjustWindowRectEx(ref RECT lpRect, uint dwStyle,
        bool bMenu, uint dwExStyle);

    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);
    const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;

    [DllImport("user32.dll")]
    static extern sbyte GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [DllImport("user32.dll")]
    static extern bool TranslateMessage([In] ref MSG lpMsg);

    [DllImport("user32.dll")]
    static extern IntPtr DispatchMessage([In] ref MSG lpMsg);
    
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
        int X, int Y, int cx, int cy, uint uFlags);

    const uint SWP_NOZORDER = 0x0004;
    const uint SWP_NOACTIVATE = 0x0010;

    
    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr hWnd);   // minimized

    [DllImport("user32.dll")]
    static extern bool IsZoomed(IntPtr hWnd);   // maximized
    
    [DllImport("user32.dll")]
    static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    const uint MONITOR_DEFAULTTONEAREST = 2;


    [StructLayout(LayoutKind.Sequential)]
    struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;   // full monitor area
        public RECT rcWork;      // working area (excludes taskbar)
        public uint dwFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public POINT pt;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct POINT
    {
        public int x;
        public int y;
    }

    const uint EVENT_SYSTEM_MOVESIZEEND = 0x000B;
    const uint WINEVENT_OUTOFCONTEXT = 0;

    static void Main()
    {
        WinEventDelegate procDelegate = new WinEventDelegate(WinEventProc);

        IntPtr hhook = SetWinEventHook(EVENT_SYSTEM_MOVESIZEEND, EVENT_SYSTEM_MOVESIZEEND,
            IntPtr.Zero, procDelegate, 0, 0, WINEVENT_OUTOFCONTEXT);

        Console.WriteLine("Listening for window move/resize events...");

        // Message loop
        MSG msg;
        while (GetMessage(out msg, IntPtr.Zero, 0, 0) != 0)
        {
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }
    }

    static RECT GetWorkingArea(IntPtr hwnd)
    {
        IntPtr hMonitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
        MONITORINFO mi = new MONITORINFO();
        mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
        if (GetMonitorInfo(hMonitor, ref mi))
        {
            return mi.rcWork; // this is the usable area
        }
        return new RECT { Left = 0, Top = 0, Right = 1920, Bottom = 1080 }; // fallback
    }
    
    static void WinEventProc(IntPtr hWinEventHook, uint eventType, IntPtr hWnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        // Skip minimized or maximized windows
        if (IsIconic(hWnd) || IsZoomed(hWnd))
        {
            Console.WriteLine($"Skipping window {hWnd} (minimized or maximized).");
            return;
        }

        GetWindowRect(hWnd, out RECT rectOuter);
        
        if (DwmGetWindowAttribute(hWnd, DWMWA_EXTENDED_FRAME_BOUNDS, out RECT rectInner, Marshal.SizeOf(typeof(RECT))) == 0)
        {
            int width = rectOuter.Right - rectOuter.Left;
            int height = rectOuter.Bottom - rectOuter.Top;

            // Example grid size: 100x100
            int N = 120;
            int M = 108;

            RECT rcWork = GetWorkingArea(hWnd);

            int marginLeft = rectInner.Left - rectOuter.Left;
            int marginRight = rectOuter.Right - rectOuter.Right;
            int marginTop = rectInner.Top - rectOuter.Top;
            int marginBottom = rectOuter.Bottom - rectInner.Bottom;

            int snappedLeft = Math.Max((rectOuter.Left+N/2)/N*N, rcWork.Left);
            int snappedTop = Math.Max((rectOuter.Top+N/2)/M*M, rcWork.Top);
            int snappedWidth = Math.Min((width + N/2)/N*N, rcWork.Right - snappedLeft);
            int snappedHeight = Math.Min((height + M/2)/M*M, rcWork.Bottom - snappedTop);

            Console.WriteLine($"Snapping window {hWnd}\n"
            + $" outer rect: [X={rectOuter.Left}, Y={rectOuter.Top}, W={rectOuter.Right - rectOuter.Left}, H={rectOuter.Bottom - rectOuter.Top}]\n"
            + $" inner rect: [X={rectInner.Left}, Y={rectInner.Top}, W={width}, H={height}]\n"
            + $" margin: [left={marginLeft}, top={marginTop}, right={marginRight}, bottom={marginBottom}]\n"
            + $" final rect [X={snappedLeft}, Y={snappedTop}, W={snappedWidth}, H={snappedHeight}]"
            );

            SetWindowPos(hWnd, IntPtr.Zero,
                snappedLeft + marginLeft, snappedTop + marginTop, snappedWidth + marginLeft + marginRight, snappedHeight + marginTop + marginBottom,
                SWP_NOZORDER | SWP_NOACTIVATE);
        }
    }


}
