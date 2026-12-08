using ChemSketch.Controls;
using ChemSketch.ViewModels;

namespace ChemSketch.Presentation;

// Chuyển trạng thái editor sang canvas tùy biến; binding của thanh công cụ không đi qua đây.
internal sealed class EditorCanvasPresenter
{
    private readonly MoleculeCanvas canvas;
    private readonly MainWindowViewModel viewModel;
    public EditorCanvasPresenter(MoleculeCanvas canvas, MainWindowViewModel viewModel)
    {
        this.canvas = canvas;
        this.viewModel = viewModel;
    }

    public void Refresh()
    {
        canvas.Document = viewModel.Session.Document;
        canvas.Appearance = viewModel.DrawingAppearance;
        canvas.PlacementElement = viewModel.SelectedElement;
        canvas.Tool = viewModel.SelectedTool;
        canvas.RingSize = viewModel.SelectedRingSize;
        canvas.SelectedAtomId = viewModel.SelectedAtomId;
        canvas.SelectedBondId = viewModel.SelectedBondId;
        canvas.PendingBondStartAtomId = viewModel.PendingBondStartAtomId;
        canvas.SelectedAtomIds = viewModel.SelectedAtomIds;
        canvas.SelectedDiagramItemId = viewModel.SelectedDiagramItemId;
        canvas.RingTemplate = viewModel.SelectedRingTemplate;
        canvas.RingRotation = viewModel.RingRotation;
        canvas.BondStyle = viewModel.SelectedBondStyle;
        canvas.BondOrder = viewModel.SelectedBondOrder;
        canvas.BondKind = viewModel.SelectedBondKind;
        canvas.ReactionKind = viewModel.SelectedDiagramKind;
        canvas.FunctionalGroup = viewModel.SelectedFunctionalGroup;
        canvas.ProjectionKind = viewModel.SelectedProjection;
        canvas.RefreshInteractionFeedback();
    }
}
