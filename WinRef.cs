using System.Runtime.InteropServices;

namespace wingrid;

public class WinRef
{
    public readonly IntPtr hWnd;

    public WinRef(IntPtr hWnd)
    {
        this.hWnd = hWnd;
    }

    public bool IsMaximized()
    {
        return IsZoomed(hWnd);
    }

    public bool IsMinimized()
    {
        return IsIconic(hWnd);
    }

    public Rect Bounds
    {
        get
        {
            GetWindowRect(hWnd, out Rect rectOuter);
            return rectOuter;
        }
        set => SetWindowPos(hWnd, IntPtr.Zero, value.Left, value.Top, value.Width, value.Height, SwpNoZOrder | SwpNoActivate);
    }

    public Rect InnerBounds
    {
        get
        {
            if (DwmGetWindowAttribute(hWnd, DwmwaExtendedFrameBounds, out Rect innerBounds, Marshal.SizeOf(typeof(Rect))) == 0)
                return innerBounds;
            
            return Bounds;
        }
        set
        {
            Rect outerBounds = Bounds;
            Rect innerBounds = InnerBounds;
            int marginLeft = innerBounds.Left - outerBounds.Left;
            int marginTop = innerBounds.Top - outerBounds.Top;
            int marginRight = outerBounds.Right - innerBounds.Right;
            int marginBottom = outerBounds.Bottom - innerBounds.Bottom;
            Bounds = new Rect
            {
                Left = value.Left - marginLeft,
                Right = value.Right + marginRight,
                Top = value.Top - marginTop,
                Bottom = value.Bottom + marginBottom
            };
        }
    }
    
    const uint SwpNoZOrder = 0x0004;
    const uint SwpNoActivate = 0x0010;
    const uint MonitorDefaultToNearest = 2;
    const uint MoveSizeEnd = 0x000B;
    const uint OutOfContext = 0;
    const uint WmGetMinMaxInfo = 0x24;
    
    internal delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hWnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

    [DllImport("user32.dll")]
    static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc, WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr hWnd, out Rect lpRect);
    
    [DllImport("user32.dll")]
    static extern bool AdjustWindowRectEx(ref Rect lpRect, uint dwStyle, bool bMenu, uint dwExStyle);

    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out Rect pvAttribute, int cbAttribute);
    const int DwmwaExtendedFrameBounds = 9;

    [DllImport("user32.dll")]
    static extern sbyte GetMessage(out Msg lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [DllImport("user32.dll")]
    static extern bool TranslateMessage([In] ref Msg lpMsg);

    [DllImport("user32.dll")]
    static extern IntPtr DispatchMessage([In] ref Msg lpMsg);
    
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);
    
    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr hWnd);   // minimized

    [DllImport("user32.dll")]
    static extern bool IsZoomed(IntPtr hWnd);   // maximized
    
    [DllImport("user32.dll")]
    static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo lpmi);

    
    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);



    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public int Width
        {
            get => Right - Left;
            set => Right = Left + value;
        }

        public int Height
        {
            get => Bottom - Top;
            set => Bottom = Top + value;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MonitorInfo
    {
        public int cbSize;
        public Rect rcMonitor;   // full monitor area
        public Rect rcWork;      // working area (excludes taskbar)
        public uint dwFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Msg
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public Point pt;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Point
    {
        public int x;
        public int y;

        public override string ToString() => $$"""
            Point{x:{{x}}, y:{{y}}}
            """;
    }
    
    [StructLayout(LayoutKind.Sequential)]
    public struct MinMaxInfo
    {
        public Point Reserved;
        public Point MaxSize;
        public Point MaxPosition;
        public Point MinTrackSize;
        public Point MaxTrackSize;

        public override String ToString() => $$"""
            MinMaxInfo{
                Reserved:{{Indent(Reserved)}}
                MaxSize:{{Indent(MaxSize)}}
                MaxPosition:{{Indent(MaxPosition)}}
                MinTrackSize:{{Indent(MinTrackSize)}}
                MaxTrackSize:{{Indent(MaxTrackSize)}}
            }
            """;
    }

    private static String Indent(object v)
    {
        return $"{v}".Replace("\n", "\n    ");
    }

    public MinMaxInfo GetMinMaxInfo()
    {
        MinMaxInfo mmi = new MinMaxInfo();
        IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(MinMaxInfo)));
        Marshal.StructureToPtr(mmi, ptr, false);

        SendMessage(hWnd, WmGetMinMaxInfo, IntPtr.Zero, ptr);

        mmi = Marshal.PtrToStructure<MinMaxInfo>(ptr);
        Marshal.FreeHGlobal(ptr);
        return mmi;
    }

    public Rect GetWorkingArea()
    {
        IntPtr hMonitor = MonitorFromWindow(hWnd, MonitorDefaultToNearest);
        MonitorInfo mi = new MonitorInfo();
        mi.cbSize = Marshal.SizeOf(typeof(MonitorInfo));
        if (GetMonitorInfo(hMonitor, ref mi))
        {
            return mi.rcWork; // this is the usable area
        }
        return new Rect { Left = 0, Top = 0, Right = 1920, Bottom = 1080 };
    }

    public class WinEvent
    {
        public IntPtr hWinEventHook;
        public uint eventType;
        public IntPtr hWnd;
        public int idObject;
        public int idChild;
        public uint dwEventThread;
        public uint dwmsEventTime;
    }

    public class EventListenerReference
    {
        public readonly IntPtr hHook;
        private readonly WinEventDelegate WinEventDelegate;

        internal EventListenerReference(IntPtr hHook, WinEventDelegate WinEventDelegate)
        {
            this.hHook = hHook;
            this.WinEventDelegate = WinEventDelegate;
        }
    }

    public delegate void WinRefEventDelegate(WinRef win, WinEvent evt);

    public static EventListenerReference OnMoveResizeEnd(WinRefEventDelegate eventHandler)
    {
        WinEventDelegate handleWinEvt = (IntPtr hWinEventHook, uint eventType, IntPtr hWnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime) =>
        {
            eventHandler(new WinRef(hWnd), new WinEvent
            {
                hWinEventHook = hWinEventHook,
                eventType = eventType,
                hWnd = hWnd,
                idObject = idObject,
                idChild = idChild,
                dwEventThread = dwEventThread,
                dwmsEventTime = dwmsEventTime
            });
        };
        IntPtr hHook = SetWinEventHook(MoveSizeEnd, MoveSizeEnd, IntPtr.Zero, handleWinEvt, 0, 0, OutOfContext);
        return new EventListenerReference(hHook, handleWinEvt);
    }

    public static void RunMessageLoop()
    {
        Msg msg;
        while (GetMessage(out msg, IntPtr.Zero, 0, 0) != 0)
        {
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }
    }
}