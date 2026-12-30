using System;
using System.Threading.Tasks;
using System.Windows;

namespace SideDock;

// The desktop host owns timing and screen coordinates. QuickDock only exposes its item geometry.
internal sealed class FolderBrowser(EdgeWindow host)
{
    const double OpenDelay = 270, LeaveDelay = 360;
    int candidate = -1, expanded = -1;
    double since, lastInside;
    Task<string?>? lookup;
    bool checkedCandidate;
    internal FolderWindow? Panel { get; private set; }
    internal bool Visible => Panel?.IsVisible == true;

    Point Anchor(Point center)
    {
        var dock = host.Dock;
        var p = dock.PanelBounds;
        return dock.PointToScreen(dock.Appearance.Edge switch {
            DockEdge.Left => new(p.Right, center.Y),
            DockEdge.Top => new(center.X, p.Bottom),
            DockEdge.Bottom => new(center.X, p.Top),
            _ => new(p.Left, center.Y)
        });
    }

    internal void Preview()
    {
        var dock = host.Dock;
        if (dock.PanelBounds.Width <= 0) return;
        var p = dock.PanelBounds;
        var anchor = Anchor(new(p.Right - dock.Appearance.Padding, p.Top + p.Height / 2));
        Panel ??= new FolderWindow(Launch, host) { Owner = host };
        Panel.ShowPreview(host.Screen, anchor, dock);
        dock.SuppressHint = true;
    }

    internal void Dismiss()
    {
        if (Visible) Panel!.Dismiss();
        host.Dock.SuppressHint = false;
        candidate = expanded = -1;
        checkedCandidate = false;
        lookup = null;
    }

    internal bool Track(Point cursor, double now, bool escape)
    {
        var dock = host.Dock;
        var index = dock.ItemAt(dock.PointFromScreen(cursor));
        if (escape) {
            Dismiss();
            candidate = index;
            checkedCandidate = true;
            return false;
        }
        if (Visible) {
            Panel!.Poll();
            if (Panel.ScreenBounds.Contains(cursor) || Panel.IsMouseCaptureWithin) {
                lastInside = now;
                candidate = -1;
                lookup = null;
                return true;
            }
        }
        if (index != candidate) {
            candidate = index;
            since = now;
            checkedCandidate = false;
            lookup = null;
        }

        if (index >= 0 && expanded == index && Visible) {
            lastInside = now;
            return true;
        }
        if (Visible && now - lastInside >= LeaveDelay) {
            Panel!.Dismiss();
            expanded = -1;
            dock.SuppressHint = false;
        }
        if (index < 0 || index >= dock.Items.Count || now - since < OpenDelay) return Visible;
        if (!checkedCandidate) {
            checkedCandidate = true;
            string path = dock.Items[index].Path;
            lookup = Task.Run(() => FolderCatalog.Resolve(path));
        }
        if (lookup is { IsCompleted: true } result) {
            lookup = null;
            if (result.IsCompletedSuccessfully && result.Result is string folder &&
                dock.ItemCenter(index) is Point center) {
                var anchor = Anchor(center);
                Panel ??= new FolderWindow(Launch, host) { Owner = host };
                Panel.Present(folder, host.Screen, anchor, dock);
                dock.SuppressHint = true;
                expanded = index;
                lastInside = now;
            }
        }
        return Visible;
    }

    void Launch(Entry entry)
    {
        Dismiss();
        host.OpenItem(entry);
    }
}
