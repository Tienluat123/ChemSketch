using System;
using Avalonia.Controls;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Controls.Help;

public static class ChemistryHelp
{
    public static void Attach(Control control, ChemistryHelpContent help)
    {
        ToolTip.SetTip(control, new ChemistryHelpCard(help));
        ToolTip.SetShowDelay(control, 650);
        ToolTip.SetShowOnDisabled(control, true);
    }

    public static ChemistryHelpContent Style(BondStyle style) => new(style switch
    {
        BondStyle.SolidWedge => "Solid wedge · nêm đặc",
        BondStyle.HashedWedge => "Hashed wedge · nêm đứt",
        BondStyle.Wavy => "Wavy · nét lượn",
        BondStyle.Dashed => "Dashed · nét đứt",
        BondStyle.Dotted => "Dotted · nét chấm",
        BondStyle.Bold => "Bold · nét đậm",
        _ => "Plain · nét thường"
    }, style switch
    {
        BondStyle.SolidWedge => "Nêm đặc: liên kết hướng ra trước mặt phẳng giấy, về phía người nhìn. Đầu rộng ở phía gần bạn.",
        BondStyle.HashedWedge => "Nêm đứt: liên kết hướng ra sau mặt phẳng giấy, xa người nhìn. Dùng cùng nêm đặc để biểu diễn lập thể.",
        BondStyle.Wavy => "Nét lượn: chưa chỉ định rõ hướng lập thể của liên kết này. Không đồng nghĩa với liên kết đôi.",
        BondStyle.Dashed => "Nét đứt là lựa chọn cách vẽ. Muốn khai báo liên kết hydrogen, chọn H-bond ở loại Bond.",
        BondStyle.Dotted => "Nét chấm là lựa chọn cách vẽ; không tự đổi bậc hoặc ý nghĩa hóa học của Bond.",
        BondStyle.Bold => "Nét đậm có thể nhấn cạnh gần trong hình phối cảnh. Nét đậm riêng lẻ không gán R/S cho phân tử.",
        _ => "Nét thường nằm trong mặt phẳng hình vẽ. Bậc Single/Double/Triple được chọn riêng."
    }, () => ChemistryHelpExamples.Bond(style));

    public static ChemistryHelpContent Order(BondOrder order) => new(order + " Bond", order switch
    {
        BondOrder.Double => "Liên kết đôi, vẽ bằng hai nét. Chọn hai Atom hoặc kéo để tạo Bond; phím 2 chọn bậc đôi.",
        BondOrder.Triple => "Liên kết ba, vẽ bằng ba nét. Phím 3 chọn bậc ba trong công cụ Bond.",
        BondOrder.Aromatic => "Liên kết thuộc hệ thơm. Mẫu Aromatic circle tạo vòng có đủ Bond aromatic để hiện vòng tròn.",
        _ => "Liên kết đơn, vẽ bằng một nét. Click hai Atom hoặc kéo từ Atom ra chỗ trống. Giữ Shift để vẽ tiếp."
    }, () => order == BondOrder.Aromatic ? ChemistryHelpExamples.Document(ChemistryHelpExamples.RingMolecule(RingTemplate.Aromatic)) : ChemistryHelpExamples.Bond(order: order));

    public static ChemistryHelpContent Kind(BondKind kind) => new(kind switch
    {
        BondKind.Coordinate => "Coordinate · liên kết cho–nhận",
        BondKind.Hydrogen => "H-bond · liên kết hydrogen",
        BondKind.Interaction => "Interaction · đường tương tác",
        _ => "Covalent · liên kết cộng hóa trị"
    }, kind switch
    {
        BondKind.Coordinate => "Liên kết cho–nhận: mũi tên đi từ phía cho cặp electron đến phía nhận. Có thể đảo hướng ở thuộc tính Bond.",
        BondKind.Hydrogen => "H-bond biểu diễn liên kết hydrogen. Nó không gộp hai chất thành một Molecule liên thông khi kéo hoặc xoay.",
        BondKind.Interaction => "Đường tương tác giữa hai Atom. Nó không tính như Bond cấu trúc trong phép chọn, kéo và tính H.",
        _ => "Liên kết cộng hóa trị. Bậc liên kết và kiểu nét là hai lựa chọn riêng."
    }, () => ChemistryHelpExamples.Bond(kind: kind));

    public static ChemistryHelpContent Ring(RingTemplate template)
    {
        var info = RingTemplateCatalog.Get(template);
        var description = template switch
        {
            RingTemplate.Chair or RingTemplate.ChairFlipped => "Dạng ghế của cyclohexane. Axial gần song song trục vòng; Equatorial hướng ra vành vòng. Click để đặt, rê vào Atom/Bond để ghép.",
            RingTemplate.Boat or RingTemplate.TwistBoat => "Dạng thuyền hoặc thuyền xoắn của cyclohexane. Đây là hình chiếu 2D; nét phối cảnh không tự xác định R/S.",
            RingTemplate.Norbornane => "Hệ vòng có cầu gồm 7 Atom. Hai đỉnh cầu nối qua một carbon bên trong; mẫu giữ graph thật để sửa và kéo.",
            RingTemplate.Envelope5 => "Dạng phong bì của cyclopentane, gồm 5 Atom. Nét đậm nhấn phối cảnh; không tự gán lập thể.",
            RingTemplate.TwistChair7 or RingTemplate.BoatChair8 or RingTemplate.Crown8 => "Mẫu cấu dạng vòng 7 hoặc 8 Atom. Hình là phép chiếu 2D; số Atom lấy từ mẫu, không mặc định là vòng 6.",
            RingTemplate.Benzene => "Vòng sáu có ba liên kết đôi xen kẽ theo cách viết Kekulé. Click để đặt; rê vào Atom hoặc Bond để ghép vòng.",
            RingTemplate.Aromatic => "Vòng sáu thơm, biểu diễn bằng vòng tròn bên trong. Các cạnh dùng bậc Aromatic.",
            _ => "Vòng đều 3–24 Atom. Chọn số đỉnh rồi click để đặt, hoặc rê vào Atom/Bond để ghép. Giữ Shift để đặt tiếp."
        };
        return new(info.Name, description, () => ChemistryHelpExamples.Document(ChemistryHelpExamples.RingMolecule(template)));
    }

    public static ChemistryHelpContent Group(FunctionalGroupKind kind)
    {
        var info = FunctionalGroupCatalog.Get(kind);
        return new(info.Alias + " · " + info.Name, "Hình cho thấy các Atom bên trong Group. Click một Atom để gắn nhóm, hoặc vùng trống để đặt. Có thể bung/thu gọn ở Cấu trúc.", () => ChemistryHelpExamples.Group(kind));
    }

    public static ChemistryHelpContent Projection(ProjectionKind kind) => new(kind switch
    {
        ProjectionKind.NewmanStaggered => "Newman staggered · xen kẽ",
        ProjectionKind.NewmanEclipsed => "Newman eclipsed · che khuất",
        ProjectionKind.Haworth5 => "Haworth · vòng 5",
        ProjectionKind.Haworth6 => "Haworth · vòng 6",
        _ => kind.ToString()
    }, kind switch
    {
        ProjectionKind.Fischer => "Hình chiếu Fischer: các nhánh ngang hướng ra trước, các nhánh dọc hướng ra sau mặt phẳng. R1–R4 là chỗ điền nhóm thế.",
        ProjectionKind.NewmanStaggered => "Nhìn dọc trục C–C; dấu chấm là C trước, vòng tròn là C sau. Dạng staggered có các nhánh trước/sau lệch nhau.",
        ProjectionKind.NewmanEclipsed => "Nhìn dọc trục C–C ở dạng eclipsed: các hướng nhánh trước/sau trùng nhau. Nhánh sau được kéo dài trong mẫu để vẫn chọn được.",
        ProjectionKind.Sawhorse => "Hình chiếu nghiêng dọc liên kết C–C, cho thấy các nhánh ở cả hai carbon. R1–R6 là nhóm thế bạn cần thay.",
        _ => "Hình chiếu Haworth của vòng có oxygen. Đây là khung vòng; bạn bổ sung nhóm thế và hướng của chúng cho chất cần vẽ."
    }, () => ChemistryHelpExamples.Document(ProjectionFactory.Create(kind, default)));
    public static void AttachPicker(ComboBox picker, Func<int, ChemistryHelpContent> getHelp)
    {
        for (var index = 0; index < picker.Items.Count; index++)
        {
            if (picker.Items[index] is Control item)
                Attach(item, getHelp(index));
        }
        void UpdateHelp()
        {
            if (picker.SelectedIndex >= 0 && picker.SelectedIndex < picker.Items.Count)
                Attach(picker, getHelp(picker.SelectedIndex));
        }
        picker.SelectionChanged += (_, _) => UpdateHelp();
        UpdateHelp();
    }
}
