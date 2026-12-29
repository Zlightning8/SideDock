using System;
using System.Text.Json.Serialization;

namespace SideDock.Controls;

/// <summary>Logical pixels, hover scale and background transparency in percent.</summary>
public sealed record DockAppearance(int IconSize = 50, int Spacing = 20, double HoverScale = 1.6, int Transparency = 46)
{
    public static DockAppearance Default { get; } = new();

    public DockAppearance Normalize() => new(
        Math.Clamp(IconSize, 24, 96), Math.Clamp(Spacing, 0, 48),
        double.IsFinite(HoverScale) ? Math.Round(Math.Clamp(HoverScale, 1, 2), 2) : Default.HoverScale,
        Math.Clamp(Transparency, 0, 100));

    [JsonIgnore] public double Step => IconSize + Spacing;
    [JsonIgnore] public double Zoom => IconSize * (HoverScale - 1);
    [JsonIgnore] public double Padding => Math.Max(12, Math.Ceiling((Zoom - Spacing) / 2 + 7 - 1e-8));
    public const int HoverMilliseconds = 200;
    public static double HoverWeight(int distance) =>
        Math.Abs(distance) switch { 0 => 1, 1 => .2, 2 => .05, _ => 0 };
}
