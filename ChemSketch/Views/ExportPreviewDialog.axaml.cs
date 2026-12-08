using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using ChemSketch.Domain.Documents;
using ChemSketch.Export;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Views;

public partial class ExportPreviewDialog : Window
{
    private readonly ChemicalDocument fullDocument;
    private readonly ChemicalDocument? selectedDocument;
    private readonly Action<RenderTargetBitmap> retainClipboardBitmap;
    private bool validPreview;
    private bool busy;
    private readonly DrawingStyle appearance;

    // The runtime XAML loader/designer starts empty, so image actions remain disabled.
    public ExportPreviewDialog() : this(new ChemicalDocument(Guid.NewGuid(), "Bản vẽ"), null, bitmap => bitmap.Dispose()) { }

    public ExportPreviewDialog(ChemicalDocument fullDocument, ChemicalDocument? selectedDocument,
        Action<RenderTargetBitmap> retainClipboardBitmap, ImageExportOptions? options = null, DrawingStyle? appearance = null)
    {
        this.appearance = appearance ?? DrawingStyle.Default;
        this.fullDocument = fullDocument.DeepClone();
        this.selectedDocument = selectedDocument?.DeepClone();
        this.retainClipboardBitmap = retainClipboardBitmap;
        InitializeComponent();
        options ??= new();
        FormatInput.SelectedIndex = options.Format == ImageExportFormat.Svg ? 1 : 0;
        TransparentInput.IsChecked = options.Transparent;
        SelectionScopeItem.IsEnabled = selectedDocument is not null;
        ScopeInput.SelectedIndex = options.SelectionOnly && selectedDocument is not null ? 1 : 0;
        ScaleInput.SelectedIndex = Math.Clamp(options.PngScale, 1, 4) - 1;
        ScopeHint.Text = selectedDocument is null
            ? "Muốn xuất riêng một chất, hãy chọn chất trên canvas trước khi mở Xuất."
            : "Phần đã chọn lấy cả chất liên thông hoặc đối tượng sơ đồ đang chọn.";
        FormatInput.SelectionChanged += (_, _) => UpdatePreview();
        ScopeInput.SelectionChanged += (_, _) => UpdatePreview();
        ScaleInput.SelectionChanged += (_, _) => UpdatePreview();
        TransparentInput.IsCheckedChanged += (_, _) => UpdatePreview();
        Closing += (_, args) => args.Cancel = busy;
        UpdatePreview();
    }

    public ImageExportOptions Options => new(FormatInput.SelectedIndex == 1 ? ImageExportFormat.Svg : ImageExportFormat.Png,
        TransparentInput.IsChecked == true, ScopeInput.SelectedIndex == 1, ScaleInput.SelectedIndex + 1);

    public string? CompletedMessage
    {
        get; private set;
    }

    private ChemicalDocument CurrentDocument => Options.SelectionOnly ? selectedDocument! : fullDocument;

    private void UpdatePreview()
    {
        if (busy)
            return;
        validPreview = false;
        ExportPreview.Content = null;
        PreviewViewport.IsVisible = false;
        EmptyPreviewLabel.IsVisible = true;
        SizeSummaryLabel.Text = "";
        var options = Options;
        var png = options.Format == ImageExportFormat.Png;
        ScaleInput.IsEnabled = png;
        ScaleHint.IsVisible = !png;
        ScaleHint.Text = "SVG không cần hệ số PNG.";
        ToolTip.SetTip(ScaleInput, "Hệ số lớn hơn cho ảnh PNG nhiều pixel hơn; bố cục được giữ nguyên.");
        SaveImageButton.Content = png ? "Lưu PNG…" : "Lưu SVG…";
        ToolTip.SetTip(CopyImageButton, png ? "Sao chép ảnh PNG giống nội dung đang xem." : "Chọn PNG để sao chép hình vào ứng dụng khác.");
        try
        {
            var visual = DocumentImageExporter.CreateVisual(CurrentDocument, options.Transparent, appearance);
            var width = Math.Ceiling(visual.Width * options.PngScale);
            var height = Math.Ceiling(visual.Height * options.PngScale);
            ExportPreview.Content = visual;
            PreviewViewport.IsVisible = true;
            EmptyPreviewLabel.IsVisible = false;
            var background = options.Transparent ? "nền trong suốt" : "nền trắng";
            SizeSummaryLabel.Text = png ? $"{width:N0} × {height:N0} px · {background}"
                : $"SVG vector · {background}";
            // Keep the preview as vector to avoid allocating the full PNG while adjusting settings.
            if (png && width * height > 64_000_000)
                throw new InvalidOperationException("Ảnh quá lớn. Hãy giảm hệ số hoặc xuất phần đã chọn.");
            validPreview = true;
            SetStatus("Kiểu: " + appearance.Name + ". Hình được tự cắt theo nội dung.");
        }
        catch (Exception error)
        {
            EmptyPreviewLabel.Text = error.Message;
            SetStatus(error.Message, true);
        }
        UpdateActions();
    }

    private void UpdateActions()
    {
        SaveImageButton.IsEnabled = validPreview && !busy;
        CopyImageButton.IsEnabled = validPreview && !busy && Options.Format == ImageExportFormat.Png;
        CloseButton.IsEnabled = !busy;
        FormatInput.IsEnabled = !busy;
        ScopeInput.IsEnabled = !busy;
        TransparentInput.IsEnabled = !busy;
        ScaleInput.IsEnabled = !busy && Options.Format == ImageExportFormat.Png;
    }

    private void SetStatus(string message, bool error = false)
    {
        ExportStatus.Text = message;
        ExportStatus.Classes.Set("error", error);
        ToolTip.SetTip(ExportStatus, message);
    }

    private void CloseClick(object? sender, RoutedEventArgs args) => Close();
}
