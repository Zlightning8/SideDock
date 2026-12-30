using System;
using System.Text.Json.Serialization;

namespace SideDock.Controls;

[JsonConverter(typeof(JsonStringEnumConverter<DockEdge>))]
public enum DockEdge { Right, Left, Top, Bottom }

/// <summary>Logical pixels, hover scale and background transparency in percent.</summary>
public sealed record DockAppearance(int IconSize = 50, int Spacing = 20, double HoverScale = 1.6, int Transparency = 46)
{
    public static DockAppearance Default { get; } = new();
    public DockEdge Edge { get; init; } = DockEdge.Right;
    [JsonIgnore] public bool Horizontal => Edge is DockEdge.Top or DockEdge.Bottom;
    public bool ManualSize { get; init; }
    // Keep dimensions relative to the edge so rotating the dock never rewrites the requested size.
    public int PanelLength { get; init; }
    public int PanelDepth { get; init; }

    public DockAppearance Normalize() => new(
        Math.Clamp(IconSize, 24, 96), Math.Clamp(Spacing, 0, 48),
        double.IsFinite(HoverScale) ? Math.Round(Math.Clamp(HoverScale, 1, 2), 2) : Default.HoverScale,
        Math.Clamp(Transparency, 0, 100)) {
            Edge = Enum.IsDefined(Edge) ? Edge : DockEdge.Right,
            ManualSize = ManualSize && PanelLength > 0 && PanelDepth > 0,
            PanelLength = Math.Max(0, PanelLength), PanelDepth = Math.Max(0, PanelDepth)
        };

    [JsonIgnore] public double Step => IconSize + Spacing;
    internal double HorizontalCaptionWidth => Math.Min(Step - 2, Math.Max(48, IconSize));
    [JsonIgnore] public double Zoom => IconSize * (HoverScale - 1);
    [JsonIgnore] public double Padding => Math.Max(12, Math.Ceiling((Zoom - Spacing) / 2 + 7 - 1e-8));
    public const int HoverMilliseconds = 200;
    internal static double LensWeight => HoverWeight(0) + 2 * (HoverWeight(1) + HoverWeight(2));
    public static double HoverWeight(int distance) =>
        Math.Abs(distance) switch { 0 => 1, 1 => .2, 2 => .05, _ => 0 };
}
