using System;
using System.Linq;
using Avalonia.Interactivity;
using ChemSketch.Application.Commands.Selection;
using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Infrastructure.Lookup;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private StructureOrigin? selectedOrigin;
    private IStructureResolver structureResolver = new PubChemStructureResolver();
    private readonly StructureLookupHistory lookupHistory = new();
    private async void LookupStructureClick(object? sender, RoutedEventArgs args)
    {
        Canvas.CancelInteraction();
        var result = await new StructureLookupDialog(structureResolver, history: lookupHistory, appearance: viewModel.DrawingAppearance).ShowDialog<ResolvedStructure?>(this);
        if (result is null)
            return;
        try
        {
            var command = new PasteFragmentCommand(result.Molecule, Canvas.ViewCenter);
            viewModel.Session.Execute(command);
            viewModel.SelectAtoms(command.CreatedAtomIds);

            Canvas.FitToDrawing();
            viewModel.ReportStatus($"Đã thêm {result.Formula} từ PubChem CID {result.Cid}. Ctrl/Cmd+Z để hoàn tác.");
        }
        catch (Exception error) { viewModel.ReportStatus("Không thêm được cấu trúc: " + error.Message); return; }
        try { await lookupHistory.RememberAsync(result); }
        catch (Exception) { viewModel.ReportStatus($"Đã thêm {result.Formula}; chưa ghi được lịch sử tra cứu trên máy."); }
    }
    private void UpdateOriginView()
    {
        var anchor = viewModel.SelectedAtomId ?? viewModel.SelectedBond?.StartAtomId;
        selectedOrigin = anchor is Guid id ? viewModel.Session.Document.Molecules.SelectMany(molecule => molecule.Origins)
            .FirstOrDefault(origin => origin.AtomIds.Contains(id)) : null;
        OriginInfoPanel.IsVisible = selectedOrigin is not null;
        OriginInfoText.Text = selectedOrigin is null ? "" : $"Nguồn khởi tạo: PubChem CID {selectedOrigin.PubChemCid}\n{selectedOrigin.Name}\nBản vẽ sau chỉnh sửa có thể khác bản ghi gốc.";
        Avalonia.Controls.ToolTip.SetTip(OriginInfoText, OriginInfoText.Text);
    }
    private async void OpenOriginClick(object? sender, RoutedEventArgs args)
    {
        if (selectedOrigin is not null)
            await Launcher.LaunchUriAsync(new Uri(selectedOrigin.Url));
    }
}
