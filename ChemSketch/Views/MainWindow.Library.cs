using System;
using Avalonia.Interactivity;
using ChemSketch.Application.Lessons;
using ChemSketch.Application.Persistence;
using ChemSketch.Domain.Documents;
using ChemSketch.ViewModels;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private readonly ILessonLibrary lessonLibrary;
    private readonly IDocumentSerializer documentSerializer;

    private async void OpenLibraryClick(object? sender, RoutedEventArgs args)
    {
        if (!viewModel.CanUseFiles) return;
        Canvas.CancelInteraction();
        viewModel.IsFileOperationInProgress = true;
        try
        {
            var libraryViewModel = new LessonLibraryViewModel(lessonLibrary, documentSerializer, viewModel.Session.Document.DeepClone());
            var document = await new LessonLibraryDialog(libraryViewModel, viewModel.DrawingAppearance).ShowDialog<ChemicalDocument?>(this);
            if (document is null || !await ConfirmUnsavedAsync()) return;
            // Tải từ thư viện là bản vẽ chưa lưu vào tệp trên máy; không nhận đường dẫn của bài gốc.
            viewModel.OpenDocument(document, recovered: true);
            suppressRecovery = false;
            lastRecoveryRevision = -1;
            Canvas.FitToDrawing();
            viewModel.ReportStatus("Đã mở bài giảng. Lưu thành tệp riêng để giữ các chỉnh sửa.");
        }
        catch (Exception error) { viewModel.ReportStatus("Chưa mở được thư viện: " + error.Message); }
        finally { viewModel.IsFileOperationInProgress = false; }
    }
}
