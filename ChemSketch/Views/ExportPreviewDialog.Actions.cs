using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using ChemSketch.Export;

namespace ChemSketch.Views;

public partial class ExportPreviewDialog
{
    private async void SaveImageClick(object? sender, RoutedEventArgs args)
    {
        if (!validPreview || busy)
            return;
        busy = true;
        CompletedMessage = null;
        UpdateActions();
        var options = Options;
        var format = options.Format == ImageExportFormat.Png ? "png" : "svg";
        try
        {
            if (!StorageProvider.CanSave)
                throw new InvalidOperationException("Không mở được hộp lưu hình.");
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Xuất bản vẽ " + format.ToUpperInvariant(),
                SuggestedFileName = "ChemSketch." + format,
                DefaultExtension = format,
                ShowOverwritePrompt = true,
                FileTypeChoices = [new FilePickerFileType(format.ToUpperInvariant()) { Patterns = ["*." + format] }]
            });
            if (file is null)
            {
                SetStatus("Đã hủy lưu. Bạn có thể tiếp tục chỉnh thiết lập.");
                return;
            }
            SetStatus("Đang tạo hình…");
            byte[] contents;
            if (options.Format == ImageExportFormat.Svg)
                contents = await DocumentImageExporter.RenderSvgAsync(CurrentDocument, options.Transparent, appearance);
            else
            {
                using var bitmap = DocumentImageExporter.RenderPng(CurrentDocument, options.Transparent, options.PngScale, appearance);
                using var buffer = new MemoryStream();
                bitmap.Save(buffer, PngBitmapEncoderOptions.Default);
                contents = buffer.ToArray();
            }
            await using (var output = await file.OpenWriteAsync())
            {
                if (output.CanSeek)
                    output.SetLength(0);
                await output.WriteAsync(contents);
                await output.FlushAsync();
            }
            CompletedMessage = "Đã lưu " + format.ToUpperInvariant() + ".";
            SetStatus(CompletedMessage);
        }
        catch (Exception error) { SetStatus("Không lưu được hình: " + error.Message, true); }
        finally { busy = false; UpdateActions(); }
    }

    private async void CopyImageClick(object? sender, RoutedEventArgs args)
    {
        if (!validPreview || busy || Options.Format != ImageExportFormat.Png)
            return;
        busy = true;
        CompletedMessage = null;
        UpdateActions();
        try
        {
            if (Clipboard is null)
                throw new InvalidOperationException("Clipboard chưa khả dụng.");
            var options = Options;
            var bitmap = DocumentImageExporter.RenderPng(CurrentDocument, options.Transparent, options.PngScale, appearance);
            try
            {
                await Clipboard.SetBitmapAsync(bitmap);
            }
            catch { bitmap.Dispose(); throw; }
            retainClipboardBitmap(bitmap);
            CompletedMessage = "Đã sao chép hình. Dán bằng Ctrl/Cmd+V.";
            SetStatus(CompletedMessage);
        }
        catch (Exception error) { SetStatus("Không sao chép được hình: " + error.Message, true); }
        finally { busy = false; UpdateActions(); }
    }
}
