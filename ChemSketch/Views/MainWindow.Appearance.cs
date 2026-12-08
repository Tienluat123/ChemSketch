using System;
using Avalonia.Interactivity;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private async void ShowDrawingStyleClick(object? sender, RoutedEventArgs args)
    {
        FileMenuButton.Flyout?.Hide();
        Canvas.CancelInteraction();
        try
        {
            var appearance = await new DrawingStyleDialog(viewModel.Session.Document, viewModel.DrawingAppearance)
                .ShowDialog<DrawingStyle?>(this);
            if (appearance is not null)
                viewModel.ApplyDrawingAppearance(appearance);
        }
        catch (Exception error) { viewModel.ReportStatus("Chưa mở được kiểu bản vẽ: " + error.Message); }
    }
}
