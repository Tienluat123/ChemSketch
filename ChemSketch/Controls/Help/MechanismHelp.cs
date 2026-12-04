using System;
using ChemSketch.Domain.Documents;

namespace ChemSketch.Controls.Help;

public static class MechanismHelp
{
    public static ChemistryHelpContent For(DiagramItemKind kind) => new(
        kind == DiagramItemKind.ElectronPairArrow ? "Cặp electron · 2e⁻" : "Fishhook · 1e⁻",
        kind == DiagramItemKind.ElectronPairArrow
            ? "Đầu đầy: chuyển một cặp electron. Kéo từ Lone pair hoặc Bond đến nơi nhận; sau đó kéo nút hình thoi để uốn."
            : "Đầu móc: chuyển một electron, thường dùng cho cơ chế gốc tự do. Kéo từ nguồn đến nơi nhận; chọn phía cong trong thuộc tính.",
        () =>
    {
        var document = new ChemicalDocument(Guid.NewGuid(), "Minh họa mũi tên cơ chế");
        document.AddDiagramItem(new DiagramItem(Guid.NewGuid(), kind, new(0, 0), new(160, 0)) { Bend = -.35 });
        return document;
    });
}
