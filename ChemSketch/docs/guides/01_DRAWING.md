# 01 Vẽ cấu trúc và cơ chế

Các thao tác dùng Chỉnh sửa làm trạng thái mặc định. Giữ Shift khi đặt để tiếp tục công cụ; Esc hủy preview. Xem [README](../../../README.md) để chạy app và tra phím tắt.

## Atom và Bond

Chọn Atom/nguyên tố rồi nhấp vùng trống để thêm; nhấp trúng Atom để thay nguyên tố, giữ các Bond cũ. Trong Thuộc tính Atom chỉnh H, charge, isotope, electron và nhãn; bật/tắt C theo vị trí. Bond hỗ trợ click hai Atom hoặc kéo, chỉnh order/style/kind trong bảng thuộc tính.

Kéo Atom để chỉnh riêng đỉnh; kéo Bond hoặc bên trong vòng để dịch cả chất liên thông. Nhấp đúp để chọn Molecule rồi copy/xoay. Quét vùng trống hoặc Shift+click để chọn nhiều Atom.

## Group

**Me → tên Group → tìm/lọc → chọn → click Atom để gắn hoặc vùng trống để đặt.** Thư viện gồm 54 mẫu. Chọn anchor rồi **Cấu trúc → Bung nhóm/Thu gọn nhóm**; Atom ẩn vẫn đi theo khi kéo/xoay.

| Loại | Số mẫu | Group |
| --- | --- | --- |
| Alkyl / Aryl | 12 | Me, Et, nPr, iPr, nBu, iBu, sBu, tBu, Ph, Bn, Vinyl (CH=CH₂), Ethynyl (C≡CH) |
| Oxygen | 8 | OH, OMe, OEt, OiPr, OtBu, OPh, OBn, OAc |
| Carbonyl | 8 | CHO, Ac, Bz, COOH, COOMe, COOEt, CONH₂, COCl |
| Nitrogen | 6 | NH₂, NHMe, NMe₂, CN, NO₂, N₃ |
| Sulfur | 5 | SH, SMe, SO₃H, SO₂Me, SO₂NH₂ |
| Halogenated | 3 | CF₃, CCl₃, OCF₃ |
| Protecting groups | 8 | Boc, Cbz, TMS, TBS, Ts, Ms, OTs, OMs |
| Ionic | 4 | COO⁻, SO₃⁻, NH₃⁺, NMe₃⁺ |

- Bn gắn qua CH₂; Bz/Ac/Boc/Cbz qua carbonyl; OAc qua O. Ts/Ms qua S, OTs/OMs qua O; CN qua C, NO₂/N₃ qua N.
- NO₂ dùng N⁺(=O)–O⁻; N₃ dùng N=N⁺=N⁻. Khi thu gọn, renderer cộng charge các Atom; không nhúng charge vào alias lần nữa.
- Mỗi mẫu có một điểm gắn qua Bond đơn. Đặt rời vẫn là mảnh chờ nối; H của anchor theo mẫu, carbon bên trong dùng H tự động.

Thêm mẫu tại `FunctionalGroupKind/Catalog/Factory`; giao diện giữ khóa enum trong Tag để tìm/lọc không đổi lựa chọn.

## Ring

**R → tên mẫu → tìm/lọc → rê canvas → click đặt.** Atom được ưu tiên ghép chung đỉnh; Bond phù hợp cho ghép cạnh theo phía con trỏ. Polygon chọn 3–24 đỉnh, phím 3–8 chọn nhanh; các mẫu cố định tự lấy kích thước. ←/→ xoay mẫu 30°.

| Mẫu | Số Atom | Biểu diễn |
| --- | --- | --- |
| Polygon | 3–24 | Đa giác đều, Bond đơn |
| Benzene | 6 | Ba Bond đôi xen kẽ |
| Aromatic circle | 6 | Bond aromatic và vòng tròn |
| Chair A / Chair B | 6 mỗi mẫu | Hai hình ghế cyclohexane |
| Boat / Twist boat | 6 mỗi mẫu | Hình thuyền và thuyền xoắn cyclohexane |
| Norbornane | 7 | Chu trình cơ sở 6 Atom và một Atom cầu |
| Envelope | 5 | Hình biểu diễn envelope của cyclopentane |
| Twist-chair | 7 | Hình biểu diễn twist-chair của cycloheptane |
| Boat-chair / Crown | 8 mỗi mẫu | Hai hình biểu diễn cấu dạng cyclooctane |

Nét Bold biểu diễn phối cảnh, không tự gán R/S hoặc Up/Down. Với Chair A/B, chọn Bond ra ngoài vòng để đặt Up/Down hoặc axial/equatorial, rồi dùng **Cấu trúc → Lật Chair**. Nhánh nối nhiều vị trí/hệ ghế fused hoặc spiro chưa được xử lý tổng quát.

`RingTemplateCatalog` phân biệt số đỉnh chu trình và tổng Atom (Norbornane: 6/7). `RingTemplateGeometry` dùng chung cho thumbnail/preview/command; các mẫu cấu dạng là sơ đồ 2D, không phải kết quả tối ưu năng lượng.

## Cơ chế

1. **T → Cặp electron (2e⁻) / Electron đơn (1e⁻)**; kéo từ nguồn electron đến nơi nhận. Đầu đầy có hai nhánh, fishhook một nhánh.
2. Bật **Bám Atom/Bond** để gắn đầu mút; vòng xanh báo đã bám. Có thể đặt trên vị trí Lone pair quanh Atom; tắt checkbox để vẽ tự do.
3. Kéo hình thoi để uốn, nút tròn để đổi đầu mút. Inspector có Độ cong (-2 đến 2), Đảo phía cong và Bỏ điểm bám. Các nút/thân mũi tên đang chọn được ưu tiên trước Atom/Bond bên dưới.
4. Kéo thân để dịch tự do và bỏ hai điểm bám. Một lần thả tạo một Undo; Esc/mất capture hủy preview.

Điểm bám tham chiếu ID và offset trong hệ trục Bond; Atom cô lập dùng trục trang. Đầu bám đi theo khi kéo/xoay, đầu tự do giữ tọa độ. Xóa Atom/Bond đích hoặc Bond tham chiếu xóa mũi tên cùng transaction; Undo khôi phục cả hai.

Copy Molecule đem theo mũi tên nếu mọi điểm bám nằm trong phần chọn, remap cả ID tham chiếu. Copy/xuất riêng mũi tên tạo hình tự do. Preview, hit-test và vùng bao dùng chung đường cong; vùng xuất tính cả đầu mũi tên.

`Bend` là độ dịch có dấu của nút giữa chia cho khoảng cách hai đầu; điểm điều khiển Bézier dịch gấp đôi để Q(0.5) nằm ở nút đó. Các mũi tên biểu diễn thủ công; sản phẩm/charge/Bond không tự đổi. Thử [mẫu SN2](../../../examples/Mechanisms/SN2.json).

## Điểm vào code

| Phần | Đường đi |
| --- | --- |
| Group | `MainWindow.Groups` → `FunctionalGroupCatalog/Factory` → `AddFunctionalGroupCommand` |
| Ring | `MainWindow.Rings` → `RingPlacementResolver` → `RingTemplateGeometry` → `Commands/Rings` |
| Hình chiếu | `MainWindow.Templates` → `ProjectionFactory` → `Commands/Projections` |
| Cơ chế | `MoleculeCanvas.Mechanisms` → `MechanismGeometry/QuadraticCurve` → diagram command → `MechanismArrowRenderer` |

Catalog/hình học ở Domain; UI và renderer ở desktop. `ChemicalDocument.Mechanisms` kiểm tra/đồng bộ điểm bám trong `DocumentSession`; xem [ARCHITECTURE](../02_ARCHITECTURE.md).

## Nguồn quy ước

- [IUPAC 2008, biểu diễn cấu trúc](https://publications.iupac.org/pac/pdf/2008/pdf/8002x0277.pdf); [IUPAC 2013, nhóm bảo vệ](https://publications.iupac.org/pac/pdf/2013/pdf/8501x0307.pdf).
- [IUPAC, cấu hình lập thể](https://publications.iupac.org/publications/pac/2006/7810/7810x1897.html); [bảng nguyên tố](https://iupac.org/what-we-do/periodic-table-of-elements/); [OpenSMILES, quy tắc H](https://opensmiles.org/opensmiles.html).
- [PubChem, azidobenzene](https://pubchem.ncbi.nlm.nih.gov/compound/69319); [CCDC, cấu dạng vòng](https://www.ccdc.cam.ac.uk/media/ring_conformations_teaching_subset.pdf).
- [IUPAC, curly arrow](https://goldbook.iupac.org/terms/view/08160) và [electron pushing](https://goldbook.iupac.org/terms/view/08166/plain).
