using System;
using System.Collections.Generic;
using Avalonia.Media;

namespace ChemSketch.Rendering.Styles;

/// <summary>Presentation settings shared by drawing, measurement and image export; never chemistry data.</summary>
public sealed record DrawingStyle(string Name, bool ColorElements, string AtomFont, string TextFont,
    double AtomFontSize, double BondThickness, double BondSpacing, double WedgeHalfWidth, bool ShowGrid)
{
    public static DrawingStyle ElementColors { get; } = new("Màu nguyên tố", true, "Inter", "Inter", 18, 3, 6, 7, true);
    public static DrawingStyle ExamPrint { get; } = new("Bản in đề thi", false, "Arial", "Times New Roman", 18, 1.5, 4.5, 5, false);
    public static DrawingStyle Presentation { get; } = new("Trình chiếu", true, "Arial", "Arial", 22, 3.5, 7, 8, false);
    public static DrawingStyle Default => ExamPrint;
    public static IReadOnlyList<DrawingStyle> Presets { get; } = [ExamPrint, ElementColors, Presentation];
    public static IReadOnlyList<string> Fonts { get; } = ["Arial", "Inter", "Times New Roman"];

    public Typeface AtomTypeface => TypefaceFor(AtomFont);
    public Typeface TextTypeface => TypefaceFor(TextFont);
    public double FontScale => AtomFontSize / 18;
    public double SmallFontSize => 12 * FontScale;
    public double ConditionFontSize => 13 * FontScale;
    public double TextFontSize => 16 * FontScale;
    public double ArrowThickness => Math.Max(1, BondThickness * 2 / 3);
    public IBrush Ink => ColorElements ? ColoredInk : Brushes.Black;
    private static readonly IBrush ColoredInk = new SolidColorBrush(Color.Parse("#27343E"));

    public IBrush ElementBrush(string symbol) => !ColorElements ? Brushes.Black : new SolidColorBrush(Color.Parse(symbol switch
    {
        "O" => "#C95F57",
        "N" => "#4676AA",
        "S" => "#AB7B22",
        "F" or "Cl" => "#398267",
        _ => "#344653"
    }));

    public void Validate()
    {
        if (!double.IsFinite(AtomFontSize) || AtomFontSize is < 14 or > 24
            || !double.IsFinite(BondThickness) || BondThickness is < 1 or > 4
            || !double.IsFinite(BondSpacing) || BondSpacing is < 3 or > 8
            || !double.IsFinite(WedgeHalfWidth) || WedgeHalfWidth is < 4 or > 8
            || !ContainsFont(AtomFont) || !ContainsFont(TextFont))
            throw new ArgumentException("Kiểu bản vẽ có font hoặc kích thước không được hỗ trợ.");
        if (BondSpacing <= BondThickness)
            throw new ArgumentException("Khoảng cách nét Bond đôi phải lớn hơn độ dày nét để hai nét không dính nhau.");
    }

    private static bool ContainsFont(string font) => font is "Arial" or "Inter" or "Times New Roman";

    // Inter is bundled by Program.WithInterFont; the other families have platform fallbacks.
    private static Typeface TypefaceFor(string font) => font switch
    {
        "Arial" => new Typeface(new FontFamily("Arial, Helvetica, Liberation Sans, DejaVu Sans")),
        "Times New Roman" => new Typeface(new FontFamily("Times New Roman, Times, Liberation Serif, DejaVu Serif")),
        _ => Typeface.Default
    };

    public override string ToString() => Name;
}
