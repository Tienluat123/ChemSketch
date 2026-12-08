using System;
using System.Reflection;
using Avalonia;

namespace ChemSketch;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (Array.Exists(args, arg => arg is "--version" or "--check-installation"))
        {
            if (Array.Exists(args, arg => arg == "--check-installation"))
            {
                // Exercise native dependencies without opening a desktop session on CI.
                using var bitmap = new SkiaSharp.SKBitmap(1, 1);
                using var text = new HarfBuzzSharp.Buffer();
            }
            Console.WriteLine(typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);
            return;
        }
        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
    }
}
