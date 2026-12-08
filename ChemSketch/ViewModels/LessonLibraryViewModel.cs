using System;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ChemSketch.Application.Lessons;
using ChemSketch.Application.Persistence;
using ChemSketch.Domain.Documents;

namespace ChemSketch.ViewModels;

public sealed class LessonLibraryViewModel : ObservableObject, IDisposable
{
    private readonly ILessonLibrary library;
    private readonly IDocumentSerializer serializer;
    private readonly string currentDrawing;
    private readonly string currentTitle;
    private CancellationTokenSource? pending;
    private bool disposed;
    private LessonContent? loaded;
    private ChemicalDocument? previewDocument;
    private string query = "";
    private string title;
    private string description = "";
    private string topic = "Chưa phân loại";
    private string status = "Đang kết nối thư viện…";
    private bool isBusy;
    private int page = 1;
    private int totalPages = 1;
    private int total;
    public ObservableCollection<LessonSummary> Lessons { get; } = new();
    public string Query { get => query; set => SetProperty(ref query, value ?? ""); }
    public string Title { get => title; set => SetProperty(ref title, value ?? ""); }
    public string Description { get => description; set => SetProperty(ref description, value ?? ""); }
    public string Topic { get => topic; set => SetProperty(ref topic, value ?? ""); }
    public string Status { get => status; private set => SetProperty(ref status, value); }
    public bool IsBusy { get => isBusy; private set => SetProperty(ref isBusy, value); }
    public bool CanSearch => !IsBusy;
    public bool CanPrevious => !IsBusy && page > 1;
    public bool CanNext => !IsBusy && page < totalPages;
    public bool CanOpen => !IsBusy && loaded is not null && PreviewDocument is not null;
    public bool CanUpdate => CanOpen;
    public bool CanSave => !IsBusy && !string.IsNullOrWhiteSpace(Title) && !string.IsNullOrWhiteSpace(Topic);
    public string PageSummary => $"Trang {page}/{totalPages} · {total} bài";
    public ChemicalDocument? PreviewDocument { get => previewDocument; private set => SetProperty(ref previewDocument, value); }
    public LessonSummary? LoadedSummary => loaded?.Summary;
    public Guid? LoadedId => loaded?.Summary.Id;

    public LessonLibraryViewModel(ILessonLibrary library, IDocumentSerializer serializer, ChemicalDocument drawing)
    {
        this.library = library;
        this.serializer = serializer;
        currentDrawing = serializer.Serialize(drawing);
        currentTitle = drawing.Title;
        title = currentTitle;
    }

    protected override void RaisePropertyChanged(string? propertyName = null) => base.RaisePropertyChanged();

    public Task SearchAsync() => LoadPageAsync(1);
    public Task PreviousAsync() => LoadPageAsync(Math.Max(1, page - 1));
    public Task NextAsync() => LoadPageAsync(Math.Min(totalPages, page + 1));

    private async Task LoadPageAsync(int targetPage)
    {
        await RunAsync(async token =>
        {
            var result = await library.SearchAsync(Query.Trim(), targetPage, 12, token);
            token.ThrowIfCancellationRequested();
            loaded = null;
            PreviewDocument = null;
            Lessons.Clear();
            foreach (var item in result.Items) Lessons.Add(item);
            page = result.Page;
            total = result.Total;
            totalPages = result.TotalPages;
            Status = total == 0 ? "Chưa có bài phù hợp. Bạn có thể lưu bản vẽ hiện tại thành bài mới." : "Chọn bài để xem trước.";
        });
    }

    public async Task SelectAsync(LessonSummary? selection)
    {
        loaded = null;
        PreviewDocument = null;
        RaisePropertyChanged();
        if (selection is null) return;
        await RunAsync(async token =>
        {
            var result = await library.GetAsync(selection.Id, token);
            token.ThrowIfCancellationRequested();
            if (result is null) throw new InvalidOperationException("Bài giảng đã bị xóa. Hãy tải lại danh sách.");
            var preview = serializer.Deserialize(result.DocumentJson);
            loaded = result;
            Title = result.Summary.Title;
            Description = result.Summary.Description;
            Topic = result.Summary.Topic;
            PreviewDocument = preview;
            Status = "Mở bài để chỉnh sửa; hoặc cập nhật bài này từ bản vẽ đang mở trong editor.";
        });
    }

    public void UseCurrentDrawing()
    {
        pending?.Cancel();
        loaded = null;
        Title = currentTitle;
        Description = "";
        Topic = "Chưa phân loại";
        PreviewDocument = serializer.Deserialize(currentDrawing);
        Status = "Nhập thông tin rồi lưu bản vẽ hiện tại thành bài mới.";
    }

    public async Task SaveAsync(bool update)
    {
        var selected = loaded?.Summary;
        if (update && selected is null) return;
        var draft = new LessonDraft(Title, Description, Topic, currentDrawing, update ? selected?.Version : null);
        await RunAsync(async token =>
        {
            var result = update ? await library.UpdateAsync(selected!.Id, draft, token) : await library.CreateAsync(draft, token);
            token.ThrowIfCancellationRequested();
            if (result is null) throw new InvalidOperationException("Bài giảng đã bị xóa. Hãy tải lại danh sách.");
            loaded = result;
            PreviewDocument = serializer.Deserialize(result.DocumentJson);
            var savedMessage = update ? "Đã cập nhật bài bằng bản vẽ hiện tại." : "Đã lưu bài mới. Tệp trên máy vẫn có trạng thái lưu riêng.";
            await RefreshAfterWriteAsync(savedMessage, token);
        });
    }

    public async Task DeleteAsync()
    {
        var selected = loaded?.Summary;
        if (selected is null) return;
        await RunAsync(async token =>
        {
            if (!await library.DeleteAsync(selected.Id, selected.Version, token))
                throw new InvalidOperationException("Bài giảng đã bị xóa. Hãy tải lại danh sách.");
            token.ThrowIfCancellationRequested();
            loaded = null;
            PreviewDocument = null;
            await RefreshAfterWriteAsync("Đã xóa bài khỏi thư viện.", token);
        });
    }

    private async Task RefreshAfterWriteAsync(string completedMessage, CancellationToken token)
    {
        try
        {
            var result = await library.SearchAsync("", 1, 12, token);
            token.ThrowIfCancellationRequested();
            Query = "";
            Lessons.Clear();
            foreach (var item in result.Items) Lessons.Add(item);
            page = result.Page;
            total = result.Total;
            totalPages = result.TotalPages;
            Status = completedMessage;
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            // Ghi đã thành công; lỗi tải danh sách không được báo thành lỗi ghi để tránh lưu trùng.
            Status = completedMessage + " Chưa tải lại được danh sách; bấm Tải lại để kiểm tra.";
        }
    }

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        if (disposed) return;
        pending?.Cancel();
        using var cancellation = new CancellationTokenSource();
        pending = cancellation;
        IsBusy = true;
        Status = "Đang xử lý…";
        try { await action(cancellation.Token); }
        catch (OperationCanceledException)
        {
            if (!disposed && pending == cancellation)
                Status = cancellation.IsCancellationRequested
                    ? "Đã dừng yêu cầu. Có thể tải lại để kiểm tra kết quả."
                    : "Thư viện phản hồi quá lâu. Hãy thử tải lại để kiểm tra kết quả.";
        }
        catch (HttpRequestException) { if (!disposed && pending == cancellation) Status = "Chưa kết nối được thư viện bài giảng. Hãy kiểm tra dịch vụ thư viện rồi thử lại."; }
        catch (Exception error) { if (!disposed && pending == cancellation) Status = error.Message; }
        finally
        {
            if (pending == cancellation)
            {
                pending = null;
                if (!disposed) { IsBusy = false; RaisePropertyChanged(); }
            }
        }
    }

    public void Dispose()
    {
        disposed = true;
        pending?.Cancel();
    }
}
