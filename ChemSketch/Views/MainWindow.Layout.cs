using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ChemSketch.Application.Commands.Layout;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Rendering;
using ChemSketch.Rendering.Documents;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private void FitDrawingClick(object? sender, RoutedEventArgs args) => Canvas.FitToDrawing();
    private List<LayoutObject> GetLayoutObjects(bool reactionRow)
    {
        var document = viewModel.Session.Document;
        var included = new HashSet<Guid>();
        var objects = new List<LayoutObject>();
        var seeds = viewModel.SelectedAtomIds.Count > 0 && !reactionRow ? viewModel.SelectedAtomIds
            : document.Molecules.SelectMany(molecule => molecule.Atoms).Select(atom => atom.Id).ToHashSet();
        foreach (var seed in seeds)
        {
            if (included.Contains(seed))
                continue;
            var ids = MolecularGraph.ConnectedAtoms(document, seed);
            included.UnionWith(ids);
            var fragment = new ChemicalDocument(Guid.NewGuid(), "Layout");
            fragment.AddMolecule(MolecularGraph.Copy(document, ids));
            foreach (var mechanism in document.AttachedMechanisms(ids))
                fragment.AddDiagramItem(mechanism.DeepClone());
            if (DocumentDrawingBounds.Measure(fragment, viewModel.DrawingAppearance) is { } bounds)
                objects.Add(new(ids.ToArray(), null, new(bounds.X, bounds.Y, bounds.Width, bounds.Height)));
        }
        if (reactionRow)
            foreach (var item in document.DiagramItems.Where(item => item.Kind != DiagramItemKind.Text && !item.IsElectronFlow))
            {
                var bounds = DiagramRenderer.Bounds(item, document, viewModel.DrawingAppearance).Inflate(12);
                objects.Add(new(Array.Empty<Guid>(), item.Id, new(bounds.X, bounds.Y, bounds.Width, bounds.Height)));
            }
        return objects;
    }
    private void ArrangeDrawingClick(object? sender, RoutedEventArgs args)
    {
        if (sender is not Button { Tag: string mode } || !Enum.TryParse<LayoutMode>(mode, out var layout))
            return;
        try
        {
            Canvas.CancelInteraction();
            var objects = GetLayoutObjects(layout == LayoutMode.ReactionRow);
            var moves = LayoutPlanner.Create(objects, layout);
            if (moves.Count == 0)
            {
                viewModel.ReportStatus(objects.Count < 2 ? "Chọn ít nhất hai cấu trúc, hoặc bỏ chọn để sắp xếp toàn bản vẽ." : "Các cấu trúc đã ở đúng vị trí.");
                return;
            }
            viewModel.Session.Execute(new ArrangeDrawingCommand(moves));

            Canvas.FitToDrawing();
            viewModel.ReportStatus("Đã sắp xếp. Ctrl/Cmd+Z để hoàn tác.");
            LayoutMenuButton.Flyout?.Hide();
        }
        catch (Exception error) { viewModel.ReportStatus("Không sắp xếp được: " + error.Message); }
    }
}
