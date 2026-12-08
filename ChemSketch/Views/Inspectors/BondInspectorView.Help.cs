using Avalonia.Controls;
using ChemSketch.Controls.Help;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Views.Inspectors;

public partial class BondInspectorView
{
    private void InitializeHelp()
    {
        ChemistryHelp.AttachPicker(BondStereoInput, index =>
        {
            string[] labels = ["", "E", "Z", "cis", "trans"];
            var label = labels[index];
            return new(label.Length == 0 ? "Nhãn lập thể Bond" : label,
                label is "cis" or "trans" ? "cis: hai nhóm tham chiếu cùng phía; trans: khác phía. Đây là nhãn bạn đặt, không phải kết luận app tự tính."
                    : "E: hai nhóm ưu tiên cao ở khác phía; Z: cùng phía liên kết đôi, theo quy tắc CIP. App chưa tự tính nhãn này.",
                () => ChemistryHelpExamples.BondConfiguration(label));
        });
        ChemistryHelp.AttachPicker(ChairRoleInput, index => new(index == 0 ? "Axial" : "Equatorial",
            index == 0 ? "Nhóm thế axial hướng gần song song trục vòng. Trên Chair, các vị trí axial Up/Down xen kẽ quanh vòng. R trong hình ở vị trí axial."
                : "Nhóm thế equatorial hướng ra vành vòng. Equatorial không luôn là Up hoặc Down; mặt phụ thuộc vị trí Atom và dáng Chair. R trong hình ở vị trí equatorial.",
            () => ChemistryHelpExamples.Chair(index == 0)));
        ChemistryHelp.AttachPicker(ChairFaceInput, index => new(index == 0 ? "Up" : "Down",
            "Up/Down là mặt của nhóm thế so với vòng, khác với Axial/Equatorial. Khi lật Chair hợp lệ, mặt được giữ còn vai trò axial/equatorial đổi.",
            () => ChemistryHelpExamples.Chair(index == 0)));
    }
}
