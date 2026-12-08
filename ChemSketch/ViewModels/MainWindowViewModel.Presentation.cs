using System;
using System.IO;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Input;

namespace ChemSketch.ViewModels;

public sealed partial class MainWindowViewModel
{
    private bool isFileOperationInProgress;
    public bool IsFileOperationInProgress
    {
        get => isFileOperationInProgress;
        set => SetProperty(ref isFileOperationInProgress, value);
    }

    public bool CanUseFiles => !IsFileOperationInProgress && !IsSaving && !IsOpening;
    public bool IsDirty => Session.IsDirty;
    public bool IsSelectionTool => SelectedTool == CanvasTool.Select;
    public bool IsAtomTool => SelectedTool == CanvasTool.Atom;
    public bool IsBondTool => SelectedTool == CanvasTool.Bond;
    public bool IsRingTool => SelectedTool == CanvasTool.Ring;
    public string DocumentTitle => (CurrentFilePath is null ? Session.Document.Title : Path.GetFileName(CurrentFilePath))
        + (IsDirty ? " *" : "");
    public string WindowTitle => DocumentTitle + " - ChemSketch";
    public string DocumentLocation => CurrentFilePath ?? Session.Document.Title;
    public string UndoDescription => $"Hoàn tác (Ctrl/Cmd+Z): {Session.UndoCount}/{Session.HistoryCapacity} bước";
    public string RedoDescription => $"Làm lại (Ctrl/Cmd+Shift+Z): {Session.RedoCount} bước";
    public string StatusText => $"{ToolDescription} | {AtomCount} Atom | {BondCount} Bond";
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public void DismissStatusMessage() => StatusMessage = null;

    private string ToolDescription => SelectedTool switch
    {
        CanvasTool.Select => SelectedBondId is not null ? $"Chỉnh sửa | Bond ({SelectedBondOrder})" : "Chỉnh sửa",
        CanvasTool.Bond => $"Bond ({SelectedBondOrder})",
        CanvasTool.Ring => RingTemplateCatalog.Get(SelectedRingTemplate).Name,
        CanvasTool.Reaction => "Sơ đồ",
        CanvasTool.Group => "Group",
        CanvasTool.Projection => "Hình chiếu",
        _ => SelectedElement.Symbol
    };

    public void ReportStatus(string message) => StatusMessage = message;

    private void SessionChanged(object? sender, EventArgs args) => RaisePropertyChanged();

}
