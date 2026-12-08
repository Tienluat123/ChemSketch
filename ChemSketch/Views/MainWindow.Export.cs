using System;
using System.Linq;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Export;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private bool exporting;
    private RenderTargetBitmap? clipboardBitmap;
    private ImageExportOptions exportOptions = new();

    private ChemicalDocument ExportSnapshot(bool selectionOnly)
    {
        var document = viewModel.Session.Document;
        if (!selectionOnly)
            return document.DeepClone();
        var selected = new ChemicalDocument(Guid.NewGuid(), document.Title);
        if (viewModel.SelectedAtomIds.Count > 0 || viewModel.SelectedBond is { IsStructural: true })
        {
            var seeds = viewModel.SelectedAtomIds.ToHashSet();
            if (viewModel.SelectedBond is { } bond)
                seeds.Add(bond.StartAtomId);
            var ids = new System.Collections.Generic.HashSet<Guid>();
            foreach (var seed in seeds)
                if (!ids.Contains(seed))
                    ids.UnionWith(MolecularGraph.ConnectedAtoms(document, seed));
            selected.AddMolecule(MolecularGraph.Copy(document, ids));
            foreach (var mechanism in document.AttachedMechanisms(ids))
                selected.AddDiagramItem(MechanismGeometry.Resolve(document, mechanism));
        }
        else if (viewModel.SelectedDiagramItem is { } item)
        {
            var copy = MechanismGeometry.Resolve(document, item);
            copy.StartAnchor = copy.EndAnchor = null;
            selected.AddDiagramItem(copy);
        }
        else
            throw new InvalidOperationException("Hãy chọn cấu trúc hoặc mũi tên cần xuất.");
        return selected;
    }

    private async void ShowExportPreviewClick(object? sender, RoutedEventArgs args)
    {
        if (exporting)
            return;
        exporting = true;
        try
        {
            Canvas.CancelInteraction();
            var all = ExportSnapshot(false);
            var canExportSelection = viewModel.SelectedAtomIds.Count > 0
                || viewModel.SelectedBond is { IsStructural: true } || viewModel.SelectedDiagramItem is not null;
            var selection = canExportSelection ? ExportSnapshot(true) : null;
            var dialog = new ExportPreviewDialog(all, selection, bitmap =>
            {
                clipboardBitmap?.Dispose();
                clipboardBitmap = bitmap;
            }, exportOptions, viewModel.DrawingAppearance);
            await dialog.ShowDialog(this);
            exportOptions = dialog.Options;
            if (dialog.CompletedMessage is not null)
                viewModel.ReportStatus(dialog.CompletedMessage);
        }
        catch (Exception error) { viewModel.ReportStatus("Không mở được bản xuất: " + error.Message); }
        finally { exporting = false; }
    }
}
