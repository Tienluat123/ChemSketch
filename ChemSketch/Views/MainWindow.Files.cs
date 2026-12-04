using System;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private async void SaveClick(object? sender, RoutedEventArgs args)
    {
        await SaveDocumentAsync();
    }

    private async Task<bool> SaveDocumentAsync(bool saveAs = false, bool fromTransition = false)
    {
        if ((isFileOperationInProgress && !fromTransition) || viewModel.IsSaving || viewModel.IsOpening)
            return false;
        var previousBusy = isFileOperationInProgress;
        isFileOperationInProgress = true;
        UpdateView();
        try
        {
            var path = saveAs ? null : viewModel.CurrentFilePath;
            if (path is null)
            {
                if (!StorageProvider.CanSave)
                    throw new InvalidOperationException("Không mở được hộp chọn tệp.");
                var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = "Lưu bản vẽ ChemSketch",
                    SuggestedFileName = viewModel.CurrentFilePath is null ? "Ban-ve-chua-dat-ten.json" : System.IO.Path.GetFileName(viewModel.CurrentFilePath),
                    DefaultExtension = "json",
                    FileTypeChoices = [new FilePickerFileType("ChemSketch JSON") { Patterns = ["*.json"] }],
                    ShowOverwritePrompt = true
                });
                if (file is null)
                    return false;
                path = file.TryGetLocalPath();
                if (string.IsNullOrWhiteSpace(path))
                    throw new InvalidOperationException("Chọn tệp trên máy để lưu bản vẽ.");
            }
            var saved = await viewModel.SaveAsync(path);
            if (saved && !viewModel.Session.IsDirty)
            {
                try { await RemoveRecoveryAsync(viewModel.Session.Document.Id); }
                catch (Exception error) { RecoveryStateText.Text = "Đã lưu tệp; chưa dọn được bản nháp: " + error.Message; }
            }
            return saved;
        }
        catch (Exception error) { viewModel.ReportSaveFailure(error.Message); return false; }
        finally { isFileOperationInProgress = previousBusy; UpdateView(); }
    }

    private async void SaveAsClick(object? sender, RoutedEventArgs args) => await SaveDocumentAsync(saveAs: true);

    private async void OpenClick(object? sender, RoutedEventArgs args)
    {
        await OpenDocumentAsync();
    }

    private async Task OpenDocumentAsync()
    {
        if (isFileOperationInProgress || viewModel.IsSaving || viewModel.IsOpening)
        {
            return;
        }

        isFileOperationInProgress = true;
        UpdateView();
        try
        {
            if (!StorageProvider.CanOpen)
            {
                viewModel.ReportOpenFailure("Không mở được hộp chọn tệp.");
                return;
            }

            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Mở bản vẽ ChemSketch",
                AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("ChemSketch JSON") { Patterns = ["*.json"] }]
            });
            if (files.Count == 0)
            {
                return;
            }

            var filePath = files[0].TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(filePath))
            {
                viewModel.ReportOpenFailure("Chọn tệp trên máy để mở.");
                return;
            }

            var document = await viewModel.ReadDocumentAsync(filePath);
            if (document is null)
            {
                return;
            }

            if (!await ConfirmUnsavedAsync())
                return;
            viewModel.OpenDocument(document, filePath);
            suppressRecovery = false;
            lastRecoveryRevision = -1;

        }
        catch (Exception exception)
        {
            viewModel.ReportOpenFailure(exception.Message);
        }
        finally
        {
            isFileOperationInProgress = false;
            UpdateView();
        }
    }

    private async Task<bool> HandleFileShortcutAsync(KeyEventArgs args)
    {
        var modifier = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
        if (args.Key == Key.S && args.KeyModifiers == (modifier | KeyModifiers.Shift))
        {
            args.Handled = true;
            await SaveDocumentAsync(saveAs: true);
            return true;
        }

        if (args.Key == Key.S && args.KeyModifiers == modifier)
        {
            args.Handled = true;
            await SaveDocumentAsync();
            return true;
        }

        if (args.Key == Key.O && args.KeyModifiers == modifier)
        {
            args.Handled = true;
            await OpenDocumentAsync();
            return true;
        }
        return false;
    }
}
