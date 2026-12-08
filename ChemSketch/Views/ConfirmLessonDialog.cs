using Avalonia;
using Avalonia.Controls;

namespace ChemSketch.Views;

internal sealed class ConfirmLessonDialog : Window
{
    public ConfirmLessonDialog(string title, string message, string action)
    {
        Title = title;
        Width = 420;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Classes.Add("editorWindow");
        Classes.Add("dialog");
        var cancel = new Button { Content = "Hủy", IsCancel = true };
        cancel.Classes.Add("command");
        cancel.Click += (_, _) => Close(false);
        var accept = new Button { Content = action };
        accept.Classes.Add("command");
        accept.Classes.Add(action == "Xóa" ? "danger" : "primary");
        accept.Click += (_, _) => Close(true);
        Content = new StackPanel
        {
            Margin = new Thickness(16), Spacing = 16,
            Children =
            {
                new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 8,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Children = { cancel, accept } }
            }
        };
    }
}
