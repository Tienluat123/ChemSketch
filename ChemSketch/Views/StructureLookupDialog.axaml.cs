using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using ChemSketch.Application.Documents;
using ChemSketch.Domain.Documents;
using ChemSketch.Export;
using ChemSketch.Infrastructure.Lookup;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Views;

public partial class StructureLookupDialog : Window
{
    private readonly IStructureResolver resolver;
    private readonly IStructureSuggestionProvider suggestionProvider;
    private readonly StructureLookupHistory history;
    private CancellationTokenSource? pending;
    private ResolvedStructure? result;
    private string resultQuery = "";
    private string observedQuery = "";
    private bool changingQuery;
    private bool closed;
    private readonly DrawingStyle appearance;

    public StructureLookupDialog() : this(new PubChemStructureResolver()) { }

    public StructureLookupDialog(IStructureResolver resolver, IStructureSuggestionProvider? suggestionProvider = null,
        StructureLookupHistory? history = null, DrawingStyle? appearance = null)
    {
        this.appearance = appearance ?? DrawingStyle.Default;
        this.resolver = resolver;
        this.suggestionProvider = suggestionProvider ?? new PubChemSuggestionProvider();
        this.history = history ?? new StructureLookupHistory();
        InitializeComponent();
        NameInput.TextChanged += (_, _) => QueryChanged();
        Closed += (_, _) =>
        {
            closed = true;
            pending?.Cancel();
            pendingSuggestions?.Cancel();
        };
        Opened += async (_, _) =>
        {
            NameInput.Focus();
            recent = await this.history.ReadAsync();
            if (!closed && string.IsNullOrWhiteSpace(NameInput.Text))
                ShowRecent();
        };
    }

    private void QueryChanged()
    {
        if (changingQuery || closed)
            return;
        var query = (NameInput.Text ?? "").Trim();
        // Avalonia may deliver TextChanged after a programmatic selection has started its lookup.
        if (query == observedQuery)
            return;
        observedQuery = query;
        pending?.Cancel();
        ClearResult();
        LookupStatus.Text = "Chọn gợi ý hoặc bấm Tra cứu để xem cấu trúc.";
        ScheduleSuggestions();
    }

    private void ClearResult()
    {
        result = null;
        resultQuery = "";
        ImportButton.IsEnabled = false;
        SourceButton.IsEnabled = false;
        StructurePreview.Content = null;
        LookupDetails.Text = "";
        PreviewHint.IsVisible = true;
        SearchButton.Classes.Set("primary", true);
        SearchButton.Classes.Set("outlined", false);
    }

    private async void SearchClick(object? sender, RoutedEventArgs args) => await SearchAsync();

    private async void NameKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Key == Key.Enter)
        {
            args.Handled = true;
            await SearchAsync();
        }
        else if (args.Key == Key.Down && Suggestions.ItemCount > 0)
        {
            args.Handled = true;
            Suggestions.SelectedIndex = 0;
            Suggestions.Focus();
        }
    }

    private async Task SearchAsync(string? selectedQuery = null)
    {
        if (closed)
            return;
        if (selectedQuery is not null)
        {
            changingQuery = true;
            observedQuery = selectedQuery.Trim();
            NameInput.Text = selectedQuery;
            changingQuery = false;
        }
        pendingSuggestions?.Cancel();
        SuggestionStatus.Text = "Chọn tên khác để tra lại; kiểm tra hình trước khi thêm.";
        pending?.Cancel();
        using var cancellation = new CancellationTokenSource();
        pending = cancellation;
        var query = (NameInput.Text ?? "").Trim();
        if (query != observedQuery)
        {
            // Enter can start a lookup before the queued TextChanged event updates the list.
            SetSuggestions(LocalSuggestions(query));
            SuggestionHeading.Text = "Gợi ý tên chất";
        }
        observedQuery = query;
        ClearResult();
        SearchButton.IsEnabled = false;
        CancelSearchButton.IsEnabled = true;
        LookupStatus.Text = "Đang tra cứu PubChem… Bạn có thể sửa tên hoặc bấm Dừng.";
        try
        {
            var structure = await resolver.ResolveAsync(query, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (closed || pending != cancellation || query != (NameInput.Text ?? "").Trim())
                return;
            var document = new ChemicalDocument(Guid.NewGuid(), structure.Name);
            document.AddMolecule(structure.Molecule.DeepClone());
            StructurePreview.Content = DocumentImageExporter.CreateVisual(document, false, appearance);
            PreviewHint.IsVisible = false;
            result = structure;
            resultQuery = query;
            LookupStatus.Text = $"{structure.Formula} · PubChem CID {structure.Cid}";
            LookupDetails.Text = structure.Name + "\nĐã đối chiếu công thức phân tử. Kiểm tra đúng chất trước khi thêm.";
            ToolTip.SetTip(LookupDetails, LookupDetails.Text);
            ImportButton.IsEnabled = true;
            SourceButton.IsEnabled = true;
            SearchButton.Classes.Set("primary", false);
            SearchButton.Classes.Set("outlined", true);
        }
        catch (OperationCanceledException)
        {
            if (!closed && pending == cancellation && query == (NameInput.Text ?? "").Trim())
                LookupStatus.Text = cancellation.IsCancellationRequested ? "Đã dừng tra cứu." : "PubChem phản hồi quá lâu. Hãy thử lại.";
        }
        catch (Exception error)
        {
            if (!closed && pending == cancellation && query == (NameInput.Text ?? "").Trim())
                LookupStatus.Text = "Không nhập được cấu trúc: " + error.Message;
        }
        finally
        {
            if (pending == cancellation)
            {
                pending = null;
                if (!closed)
                {
                    SearchButton.IsEnabled = true;
                    CancelSearchButton.IsEnabled = false;
                }
            }
        }
    }

    private void CancelSearchClick(object? sender, RoutedEventArgs args) => pending?.Cancel();
    private void CancelClick(object? sender, RoutedEventArgs args) => Close();

    private void ImportClick(object? sender, RoutedEventArgs args)
    {
        if (result is not null && (NameInput.Text ?? "").Trim() == resultQuery)
            Close(result);
    }

    private async void SourceClick(object? sender, RoutedEventArgs args)
    {
        var current = result;
        if (current is not null)
        {
            try
            {
                await Launcher.LaunchUriAsync(new Uri(current.SourceUrl));
            }
            catch (Exception) { LookupDetails.Text = "Không mở được trình duyệt. PubChem CID: " + current.Cid; }
        }
    }
}
