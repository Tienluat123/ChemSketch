using System;
using Avalonia.Controls;
using ChemSketch.Controls.Help;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private void InitializeChemistryHelp()
    {
        ChemistryHelp.AttachPicker(BondStylePicker, index => ChemistryHelp.Style((BondStyle)index));
        BondOrder[] orders = [BondOrder.Single, BondOrder.Double, BondOrder.Triple, BondOrder.Aromatic];
        ChemistryHelp.AttachPicker(BondOrderPicker, index => ChemistryHelp.Order(orders[index]));
        ChemistryHelp.AttachPicker(BondKindPicker, index => ChemistryHelp.Kind((BondKind)index));
        ChemistryHelp.AttachPicker(ProjectionPicker, index => ChemistryHelp.Projection((ProjectionKind)index));
        ChemistryHelp.Attach(BondToolButton, ChemistryHelp.Order(BondOrder.Single));
        ChemistryHelp.Attach(RingToolButton, ChemistryHelp.Ring(RingTemplate.Polygon));
        ChemistryHelp.Attach(GroupToolButton, ChemistryHelp.Group(FunctionalGroupKind.Me));
        ChemistryHelp.Attach(ProjectionToolButton, ChemistryHelp.Projection(ProjectionKind.Fischer));
        ChemistryHelp.Attach(ReverseStereoButton, new("Đảo đầu wedge", "Đổi Atom ở đầu nhọn của nêm. Không đổi hai Atom hay bậc Bond; hãy kiểm tra hướng lập thể bạn muốn biểu diễn.",
            () => ChemistryHelpExamples.Bond(BondStyle.SolidWedge)));

        ChemistryHelp.Attach(ShowCarbonLabelCheckBox, new("Hiện C · công thức khung", "Trong công thức khung, mỗi đỉnh hoặc đầu nét không ghi nguyên tố thường là carbon. Bật Hiện C cho riêng carbon đã chọn; carbon mang điện tích luôn có nhãn.",
            () => ChemistryHelpExamples.Bond()));
    }
}
