using Avalonia.Controls;
using ChemSketch.Controls.Help;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Views.Inspectors;

public partial class AtomInspectorView
{
    private void InitializeHelp()
    {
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

    }
}
