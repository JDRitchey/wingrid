using static System.Math;

namespace wingrid;

class Program
{

    static void Main()
    {
        var listenerReference = WinRef.OnMoveResizeEnd((WinRef win, WinRef.WinEvent evt) =>
        {
            ApplyWindowBoundsConstraints(win);
        });
        
        WinRef.RunMessageLoop();
    }
    
    static void ApplyWindowBoundsConstraints(WinRef win)
    {
        if (win.IsMinimized() || win.IsMaximized())
            return;

        WinRef.Rect screenBounds = win.GetWorkingArea();
        WinRef.Rect bounds0 = win.InnerBounds;
        WinRef.MinMaxInfo mmi = win.GetMinMaxInfo();
        
        int N = 120;
        int M = 108;
        
        int snappedLeft = Max(FloorToNearest(bounds0.Left + N/2, N), screenBounds.Left);
        int snappedTop = Max(FloorToNearest(bounds0.Top + M/2, M), screenBounds.Top);
        
        
        int snappedWidth = Max(Min(FloorToNearest(bounds0.Width + N/2, N), screenBounds.Right - snappedLeft), mmi.MinTrackSize.x);
        int snappedHeight = Max(Min(FloorToNearest(bounds0.Height + M/2, M), screenBounds.Bottom - snappedTop), mmi.MinTrackSize.y);
        
        if (mmi.MaxTrackSize.x > 0 && snappedWidth > mmi.MaxTrackSize.x)
            snappedWidth = mmi.MaxTrackSize.x;
        
        if (mmi.MaxTrackSize.y > 0 && snappedHeight > mmi.MaxTrackSize.y)
            snappedHeight = mmi.MaxTrackSize.y;
        
        if(snappedLeft + snappedWidth > screenBounds.Width)
            snappedLeft = screenBounds.Width - snappedWidth;
        
        if(snappedTop + snappedHeight > screenBounds.Height)
            snappedTop = screenBounds.Height - snappedHeight;
        
        win.InnerBounds = new WinRef.Rect
        {
            Left = snappedLeft,
            Top = snappedTop,
            Width = snappedWidth,
            Height = snappedHeight
        };
    }

    static int FloorToNearest(int x, int n)
    {
        return x == 0 ? x : x > 0 ? x / n * n : (x / n - 1) * n;
    }
}