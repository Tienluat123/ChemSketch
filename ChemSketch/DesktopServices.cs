using ChemSketch.Application.Persistence;
using ChemSketch.Infrastructure.Persistence;
using ChemSketch.ViewModels;
using System;
using System.Net.Http;
using ChemSketch.Application.Lessons;
using ChemSketch.Infrastructure.Lessons;

namespace ChemSketch;

// Điểm lắp ghép adapter của desktop; View không tự tạo dịch vụ lưu/mở nữa.
internal sealed class DesktopServices : IDisposable
{
    private readonly HttpClient libraryHttp = new()
    {
        BaseAddress = new Uri((Environment.GetEnvironmentVariable("CHEMSKETCH_LIBRARY_URL")
            ?? "http://127.0.0.1:5088").TrimEnd('/') + "/"),
        Timeout = TimeSpan.FromSeconds(20),
        MaxResponseContentBufferSize = 8_000_000
    };
    public JsonDocumentSerializer Serializer { get; } = new();
    public ILessonLibrary CreateLibrary() => new HttpLessonLibrary(libraryHttp);
    public void Dispose() => libraryHttp.Dispose();

    public MainWindowViewModel CreateEditor()
    {
        var files = new LocalDocumentFileStore();
        return new MainWindowViewModel(new SaveDocumentService(Serializer, files),
            new OpenDocumentService(Serializer, files));
    }
}
