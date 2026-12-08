using System;
using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using ChemSketch.Application.Lessons;
using ChemSketch.Domain.Documents;
using ChemSketch.Export;
using ChemSketch.ViewModels;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Views;

public partial class LessonLibraryDialog : Window
{
    private readonly LessonLibraryViewModel viewModel;
    private ChemicalDocument? shownDocument;
    private readonly DrawingStyle appearance;

    public LessonLibraryDialog() : this(new DesktopServices()) { }

    private LessonLibraryDialog(DesktopServices services) : this(new LessonLibraryViewModel(
        services.CreateLibrary(), services.Serializer, new ChemicalDocument(Guid.NewGuid(), "Bài giảng mới")))
    {
        Closed += (_, _) => services.Dispose();
    }

    public LessonLibraryDialog(LessonLibraryViewModel viewModel, DrawingStyle? appearance = null)
    {
        this.appearance = appearance ?? DrawingStyle.Default;
        this.viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;
        viewModel.PropertyChanged += UpdatePreview;
        Opened += async (_, _) => await viewModel.SearchAsync();
        Closed += (_, _) => { viewModel.PropertyChanged -= UpdatePreview; viewModel.Dispose(); };
    }

    private void UpdatePreview(object? sender, PropertyChangedEventArgs args)
    {
        if (ReferenceEquals(shownDocument, viewModel.PreviewDocument)) return;
        shownDocument = viewModel.PreviewDocument;
        Preview.Content = shownDocument is null ? null : DocumentImageExporter.CreateVisual(shownDocument, false, appearance);
        PreviewHint.IsVisible = shownDocument is null;
    }

    private async void SearchClick(object? sender, RoutedEventArgs args) => await viewModel.SearchAsync();
    private async void PreviousClick(object? sender, RoutedEventArgs args) => await viewModel.PreviousAsync();
    private async void NextClick(object? sender, RoutedEventArgs args) => await viewModel.NextAsync();
    private async void SelectionChanged(object? sender, SelectionChangedEventArgs args)
    {
        // Clear() lúc nạp trang cũng phát SelectionChanged; không hủy yêu cầu đang nạp trang.
        var selection = LessonList.SelectedItem as LessonSummary;
        if (!viewModel.IsBusy && selection?.Id != viewModel.LoadedId)
            await viewModel.SelectAsync(selection);
    }
    private async void SearchKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Key == Key.Enter && !viewModel.IsBusy) { args.Handled = true; await viewModel.SearchAsync(); }
    }
    private void CurrentClick(object? sender, RoutedEventArgs args)
    {
        LessonList.SelectedItem = null;
        viewModel.UseCurrentDrawing();
    }
    private async void CreateClick(object? sender, RoutedEventArgs args)
    {
        await viewModel.SaveAsync(false);
        SelectLoadedRow();
    }
    private async void UpdateClick(object? sender, RoutedEventArgs args)
    {
        if (await new ConfirmLessonDialog("Cập nhật bài giảng", "Thay nội dung bài đã chọn bằng bản vẽ đang mở trong editor?", "Cập nhật").ShowDialog<bool>(this))
        {
            await viewModel.SaveAsync(true);
            SelectLoadedRow();
        }
    }
    private async void DeleteClick(object? sender, RoutedEventArgs args)
    {
        if (await new ConfirmLessonDialog("Xóa bài giảng", "Xóa bài đã chọn khỏi thư viện? Bản vẽ đang mở trong editor vẫn được giữ.", "Xóa").ShowDialog<bool>(this))
            await viewModel.DeleteAsync();
    }
    private void OpenClick(object? sender, RoutedEventArgs args)
    {
        if (viewModel.CanOpen) Close(viewModel.PreviewDocument?.DeepClone());
    }
    private void CloseClick(object? sender, RoutedEventArgs args) => Close();

    private void SelectLoadedRow()
    {
        LessonList.SelectedItem = viewModel.Lessons.FirstOrDefault(item => item.Id == viewModel.LoadedId);
    }
}
