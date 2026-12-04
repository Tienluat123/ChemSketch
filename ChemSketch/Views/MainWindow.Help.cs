using System;
using Avalonia.Controls;
using ChemSketch.Controls.Help;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private void InitializeChemistryHelp()
    {
        AttachPickerHelp(BondStylePicker, index => ChemistryHelp.Style((BondStyle)index));
        BondOrder[] orders = [BondOrder.Single, BondOrder.Double, BondOrder.Triple, BondOrder.Aromatic];
        AttachPickerHelp(BondOrderPicker, index => ChemistryHelp.Order(orders[index]));
        AttachPickerHelp(BondKindPicker, index => ChemistryHelp.Kind((BondKind)index));
        AttachPickerHelp(ProjectionPicker, index => ChemistryHelp.Projection((ProjectionKind)index));
        ChemistryHelp.Attach(BondToolButton, ChemistryHelp.Order(BondOrder.Single));
        ChemistryHelp.Attach(RingToolButton, ChemistryHelp.Ring(RingTemplate.Polygon));
        ChemistryHelp.Attach(GroupToolButton, ChemistryHelp.Group(FunctionalGroupKind.Me));
        ChemistryHelp.Attach(ProjectionToolButton, ChemistryHelp.Projection(ProjectionKind.Fischer));
        ChemistryHelp.Attach(ReverseStereoButton, new("Đảo đầu wedge", "Đổi Atom ở đầu nhọn của nêm. Không đổi hai Atom hay bậc Bond; hãy kiểm tra hướng lập thể bạn muốn biểu diễn.",
            () => ChemistryHelpExamples.Bond(BondStyle.SolidWedge)));

        var formalCharge = new ChemistryHelpContent("Formal charge · điện tích hình thức", "Số nguyên ghi ở góc Atom, ví dụ N⁺ trong NH₄⁺. Đây là điện tích hình thức, khác ký hiệu phân cực δ+/δ−.",
            () => ChemistryHelpExamples.Atom(Element.Nitrogen, new AtomNotation { HydrogenCount = 4 }, 1));
        ChemistryHelp.Attach(AtomChargeInput, formalCharge);
        ChemistryHelp.Attach(AtomIsotopeInput, new("Isotope mass · số khối", "Ghi số khối ở phía trên bên trái, ví dụ ¹³C. Nhập 0 để bỏ nhãn đồng vị; số khối khác số hiệu nguyên tử.",
            () => ChemistryHelpExamples.Atom(Element.Carbon, new AtomNotation { IsotopeMass = 13 })));
        var hydrogen = new ChemistryHelpContent("Hydrogen · H đi kèm Atom", "App tính số H bằng quy tắc hóa trị cục bộ. Tắt Tự tính số H để nhập riêng khi cần; Hiện H chỉ đổi phần nhãn được vẽ.",
            () => ChemistryHelpExamples.Atom(Element.Oxygen, new AtomNotation { HydrogenCount = 2 }));
        foreach (var control in new Control[] { AutoHydrogenInput, AtomHydrogenInput, ShowHydrogenInput })
            ChemistryHelp.Attach(control, hydrogen);
        ChemistryHelp.Attach(IsotopeSymbolInput, new("D / T", "D là hydrogen có số khối 2, T có số khối 3. Tùy chọn này dùng ký hiệu ngắn thay cho ²H/³H trên nhãn.",
            () => ChemistryHelpExamples.Atom(Element.Hydrogen, new AtomNotation { IsotopeMass = 2 })));
        ChemistryHelp.Attach(AtomLonePairInput, new("Lone pairs · cặp electron tự do", "Mỗi cặp được vẽ bằng hai chấm quanh Atom. Ví dụ oxygen trong H₂O có hai cặp electron tự do.",
            () => ChemistryHelpExamples.Atom(Element.Oxygen, new AtomNotation { HydrogenCount = 2, LonePairCount = 2 })));
        ChemistryHelp.Attach(AtomRadicalInput, new("Unpaired electrons · electron độc thân", "Electron chưa ghép đôi được biểu diễn bằng chấm đơn. Ví dụ gốc methyl •CH₃ có một electron độc thân.",
            () => ChemistryHelpExamples.Atom(Element.Carbon, new AtomNotation { HydrogenCount = 3, RadicalElectrons = 1 })));
        ChemistryHelp.Attach(AtomPartialChargeInput, new("Partial charge · điện tích riêng phần", "δ+ và δ− biểu diễn sự phân cực, không thay cho Formal charge. App chỉ ghi ký hiệu bạn chọn, chưa tính phân bố điện tích.",
            () => ChemistryHelpExamples.Atom(Element.Oxygen, new AtomNotation { HydrogenCount = 2, PartialCharge = PartialCharge.Negative })));
        ChemistryHelp.Attach(AtomStereoInput, new("R / S · nhãn cấu hình", "Nhãn cấu hình dựa trên quy tắc ưu tiên CIP. Bạn tự gán nhãn ở đây; app chưa tự tính R/S. Hình chỉ minh họa các hướng nhóm thế ở tâm.",
            () => ChemistryHelpExamples.Document(ChemSketch.Domain.Geometry.ProjectionFactory.Create(ProjectionKind.Fischer, default))));
        ChemistryHelp.Attach(AtomLabelKindInput, new("Nhóm biến R / điểm nối *", "R, R1 hoặc X là tên nhóm chưa xác định; * đánh dấu điểm nối. Chúng là nhãn quy ước để bạn hoàn thiện cấu trúc.",
            () => ChemistryHelpExamples.Atom(Element.Carbon, new AtomNotation { LabelKind = AtomLabelKind.Query, QueryLabel = "R1" })));
        ChemistryHelp.Attach(ShowCarbonLabelCheckBox, new("Hiện C · công thức khung", "Trong công thức khung, mỗi đỉnh hoặc đầu nét không ghi nguyên tố thường là carbon. Bật Hiện C cho riêng carbon đã chọn; carbon mang điện tích luôn có nhãn.",
            () => ChemistryHelpExamples.Bond()));

        AttachPickerHelp(BondStereoInput, index =>
        {
            string[] labels = ["", "E", "Z", "cis", "trans"];
            var label = labels[index];
            return new(label.Length == 0 ? "Nhãn lập thể Bond" : label,
                label is "cis" or "trans" ? "cis: hai nhóm tham chiếu cùng phía; trans: khác phía. Đây là nhãn bạn đặt, không phải kết luận app tự tính."
                    : "E: hai nhóm ưu tiên cao ở khác phía; Z: cùng phía liên kết đôi, theo quy tắc CIP. App chưa tự tính nhãn này.",
                () => ChemistryHelpExamples.BondConfiguration(label));
        });
        AttachPickerHelp(ChairRoleInput, index => new(index == 0 ? "Axial" : "Equatorial",
            index == 0 ? "Nhóm thế axial hướng gần song song trục vòng. Trên Chair, các vị trí axial Up/Down xen kẽ quanh vòng. R trong hình ở vị trí axial."
                : "Nhóm thế equatorial hướng ra vành vòng. Equatorial không luôn là Up hoặc Down; mặt phụ thuộc vị trí Atom và dáng Chair. R trong hình ở vị trí equatorial.",
            () => ChemistryHelpExamples.Chair(index == 0)));
        AttachPickerHelp(ChairFaceInput, index => new(index == 0 ? "Up" : "Down",
            "Up/Down là mặt của nhóm thế so với vòng, khác với Axial/Equatorial. Khi lật Chair hợp lệ, mặt được giữ còn vai trò axial/equatorial đổi.",
            () => ChemistryHelpExamples.Chair(index == 0)));
    }

    private static void AttachPickerHelp(ComboBox picker, Func<int, ChemistryHelpContent> getHelp)
    {
        for (var index = 0; index < picker.Items.Count; index++)
        {
            if (picker.Items[index] is Control item)
                ChemistryHelp.Attach(item, getHelp(index));
        }
        void UpdateHelp()
        {
            if (picker.SelectedIndex >= 0 && picker.SelectedIndex < picker.Items.Count)
                ChemistryHelp.Attach(picker, getHelp(picker.SelectedIndex));
        }
        picker.SelectionChanged += (_, _) => UpdateHelp();
        UpdateHelp();
    }
}
