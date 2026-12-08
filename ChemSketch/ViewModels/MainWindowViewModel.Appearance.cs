using ChemSketch.Rendering.Styles;

namespace ChemSketch.ViewModels;

public partial class MainWindowViewModel
{
    private DrawingStyle drawingAppearance = DrawingStyle.Default;
    public DrawingStyle DrawingAppearance => drawingAppearance;

    public void ApplyDrawingAppearance(DrawingStyle appearance)
    {
        appearance.Validate();
        if (SetProperty(ref drawingAppearance, appearance, nameof(DrawingAppearance)))
            ReportStatus("Kiểu bản vẽ: " + appearance.Name + ". Áp dụng cho canvas và hình xuất.");
    }
}
