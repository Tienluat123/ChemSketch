# Phạm vi biểu diễn hóa học

Mục tiêu là cung cấp bộ công cụ để dựng các biểu diễn 2D của chất. Mẫu vẽ, dữ liệu hóa học và thuật toán suy luận cấu hình là những khả năng riêng.

## Đợt mở rộng đã triển khai

| Nhóm | Khả năng | Tình trạng |
| --- | --- | --- |
| Atom | Đủ ký hiệu nguyên tố, điện tích, đồng vị, D/T, H tự động hoặc nhập tay | Đã kiểm tra |
| Lewis | Cặp electron, electron độc thân, điện tích riêng phần | Đã kiểm tra |
| Nhãn | Nhãn R/S gắn atom; E/Z, cis/trans gắn bond; R/R1/X và điểm nối * | Đã kiểm tra |
| Nhóm chức | 54 Group theo tám loại, tìm kiếm/lọc; graph thật, bung/thu gọn | Đã kiểm tra |
| Liên kết | Cộng hóa trị, phối trí có hướng, H-bond, tương tác; nét đứt/chấm/đậm | Đã kiểm tra |
| Vòng | Gallery 12 mẫu: Polygon 3–24, benzen/thơm, Chair A/B, Boat/Twist boat, Norbornane, Envelope 5, Twist-chair 7, Boat-chair/Crown 8 | Đã kiểm tra |
| Ghế | Gắn nhóm thế Up/Down, chọn axial/equatorial, lật ghế giữ mặt nhóm thế | Đã kiểm tra |
| Hình chiếu | Fischer, Newman xen kẽ/che khuất, sawhorse, Haworth 5/6 | Đã kiểm tra |
| Ngoặc | Vuông/tròn/nhọn cong, điện tích, chỉ số n/m và điểm nối polymer | Đã kiểm tra |
| Cơ chế | Mũi tên cong 2e⁻/fishhook 1e⁻, kéo uốn, bám Atom/Bond, clone/copy/Undo/JSON/xuất hình | Đã kiểm tra; xem MECHANISMS.md |
| Lưu | JSON bản 4, đọc 1/2/3/4, đường dẫn hiện tại, Lưu thành, snapshot và bản khôi phục định kỳ | Đã kiểm tra |
| Xuất | Cửa sổ xem trước, PNG trắng/trong suốt, SVG vector, kích thước pixel, sao chép hình, xuất cấu trúc chọn | Đã kiểm tra preview/tệp |
| Sắp xếp | Căn trên/giữa/dưới, giãn ngang/dọc, xếp chuỗi phản ứng bằng một Undo | Đã kiểm tra |
| Khung nhìn | Zoom/pan và Vừa khung bản vẽ (Home), không sửa document | Đã kiểm tra |
| Tra cứu | Tên/CID PubChem → gợi ý gần đúng/tên Việt thông dụng/lịch sử → preview → nhập có Undo và nguồn JSON | Đã kiểm tra |
| Hướng dẫn | Tooltip có hình cho Bond/Ring/Group/Projection, Atom và Chair; ví dụ dựng khi mở | Đã kiểm tra |

## Đã có nền trước đợt này

Atom/bond đơn–đôi–ba/thơm, công thức khung, nêm đặc/đứt/lượn, ghép vòng chung đỉnh/cạnh, chọn/kéo/copy phần liên thông, zoom/pan, sơ đồ phản ứng với mũi tên/chữ/điều kiện và undo/redo.

## Ranh giới

- Chưa tính R/S hoặc E/Z theo CIP và chưa tự chuyển qua lại các hình chiếu từ một chất bất kỳ.
- Không tự gán hóa trị/H cho mọi phức kim loại; người dùng có thể nhập H riêng.
- Mẫu nhóm và hình chiếu có thể chứa đầu nối hoặc nhóm R; người dùng hoàn thiện cấu trúc cụ thể.
- Chỉ định mặt nhóm thế trước khi lật ghế; hệ ghế fused/spiro hoặc nhánh nối nhiều vị trí cần xử lý hình học riêng.
- Đã vẽ được mũi tên cơ chế bằng tay; chưa tự suy luận cơ chế, mô phỏng 3D, orbital, cân bằng hay dự đoán phản ứng. Đã có xuất PNG/SVG và tra cứu bản ghi PubChem. PDF, sinh cấu trúc từ mô tả tự do bằng AI và suy luận hóa học còn là hướng phát triển.

## Nguồn quy ước

- [IUPAC — graphical representation standards](https://iupac.qmul.ac.uk/drawing/drawing.html).
- [IUPAC — stereochemical configuration](https://publications.iupac.org/publications/pac/2006/7810/7810x1897.html).
- [IUPAC — bảng nguyên tố](https://iupac.org/what-we-do/periodic-table-of-elements/).
- [OpenSMILES — quy tắc hóa trị và H](https://opensmiles.org/opensmiles.html), tham khảo cho phần H tự động; app không phải SMILES parser.

## Cách truy cập

- **Cơ chế:** Sơ đồ → Cặp electron (2e⁻) / Electron đơn (1e⁻). Kéo để đặt, kéo hình thoi để uốn. Xem [MECHANISMS.md](MECHANISMS.md) và mẫu SN2.

- Thanh đầu: **Tệp** (Mở/Lưu thành/nguồn khởi tạo), **Xuất** (PNG/SVG/sao chép hình), **Sắp xếp**, **Tra cứu**, **Lưu**. Xem [WORKFLOWS.md](WORKFLOWS.md) và [PUBCHEM_LOOKUP.md](PUBCHEM_LOOKUP.md).
- Biểu tượng bốn góc ở dòng trạng thái hoặc **Home** đưa toàn bộ bản vẽ vừa khung.

- **Di chuyển cả Molecule:** trong Chỉnh sửa (V), giữ và kéo cạnh Bond hoặc phần bên trong vòng. Các nhánh nối với vòng đi theo; cấu trúc rời giữ nguyên. Nhấp Bond vẫn mở thuộc tính; kéo riêng một Atom để chỉnh vị trí Atom đó. Nhấp đúp Atom/Bond hoặc nút Molecule chọn cả cấu trúc để kéo/copy.
- **Xoay Molecule:** chọn một Atom/Bond của chất hoặc cả Molecule; ở thanh **Xoay**, nhập góc (mặc định 15°) rồi bấm nút trái/phải. Toàn bộ cấu trúc liên thông, gồm nhánh và nhóm thu gọn, xoay quanh tâm chung. Mỗi lần bấm là một bước Undo. Đây là xoay hình vẽ 2D; chức năng Lật Chair vẫn riêng biệt.
- Chọn một atom: panel **Thuộc tính Atom** sửa nguyên tố, charge, isotope, H, electron, nhãn lập thể và nhóm R. Bấm **Áp dụng** để ghi một thao tác.
- **Khác**: tìm nguyên tố bằng ký hiệu hoặc số hiệu nguyên tử.
- Nút **Me** ở cột trái: bấm tên Group trên thanh tùy chọn để mở thư viện 54 mẫu có tìm kiếm và lọc theo loại; chọn rồi click Atom để gắn hoặc vùng trống để đặt. **Cấu trúc** có Bung nhóm/Thu gọn nhóm. Danh sách và điểm gắn xem [GROUP_LIBRARY.md](GROUP_LIBRARY.md).
- Nút **Projection** (icon hình chiếu ở cột trái): chọn mẫu hình chiếu; click để đặt, Left/Right đổi hướng mẫu. Với Newman, **Cấu trúc → Chọn Atom phía sau** cho chọn carbon phía sau.
- **Ring**: bấm tên mẫu để mở gallery có thumbnail, tìm kiếm và lọc số Atom. Mẫu cố định tự chọn đúng kích thước; Polygon cho chọn 3–24. Chi tiết xem [RING_LIBRARY.md](RING_LIBRARY.md). Chọn một Bond ra ngoài Chair A/B để đặt **Up/Down** hoặc **Axial/Equatorial**, bấm **Áp dụng vị trí**; chọn Atom trong ghế rồi **Cấu trúc → Lật Chair**.
- Kéo vùng trống trong Chỉnh sửa để quét chọn; Shift+click thêm/bớt atom. **Cấu trúc** thêm/sửa ngoặc, chỉ số lặp và điện tích; `*` ở Thuộc tính Atom tạo điểm nối đơn vị lặp.
- Chọn bond để sửa loại liên kết và nhãn E/Z, cis/trans. Liên kết phối trí có tùy chọn đảo hướng.

Các nhãn R/S và E/Z là annotation do người vẽ chọn, không phải kết luận tự động về cấu hình của chất.

## Kiểm tra bản bàn giao

- Mũi tên cơ chế qua 113 kiểm tra dữ liệu/UI/xuất hình; ảnh cửa sổ ở 800/1100/1440, kiểm tra native dùng Software trong harness do lỗi RenderTimer của macOS. Không đổi cấu hình app hoặc thêm project test. Xem [MECHANISMS.md](MECHANISMS.md).

- Build solution thành công, 0 lỗi và 0 cảnh báo.
- 475 kiểm tra dữ liệu/command đã qua: H/Lewis, metadata, clone, copy/paste, undo/redo, file cũ, lưu/mở và lật ghế.
- Đợt chuẩn hóa giao diện đã chạy cửa sổ Avalonia thật, qua 496 kiểm tra layout/trạng thái ở các độ rộng 800/1100/1440 với chín trạng thái công cụ/lựa chọn. Có ảnh chụp form atom/bond/phản ứng và thanh công cụ để xem lại.
- Ngôn ngữ giao diện: thao tác/hướng dẫn dùng tiếng Việt, thuật ngữ hóa học giữ tiếng Anh theo UI_GUIDELINES.
- Bản sửa kéo Molecule đã qua 161 kiểm tra trên cửa sổ thật: sự kiện nhấn/kéo/thả ở ba độ rộng, kéo từ cạnh và trong vòng, nhánh gắn/rời, preview, một bước Undo/Redo, Esc, mất capture, zoom và quét chọn.
- Chức năng xoay đã qua 137 kiểm tra: chiều/góc xoay, tâm và độ dài Bond, cấu trúc rời, nhóm thu gọn, metadata, Newman, Undo/Redo, JSON, dữ liệu không hợp lệ và nút xoay thật ở 800/1100/1440. Ô nhập góc được kiểm tra cả vùng hiển thị chữ.
- Thư viện Group đã qua 1398 kiểm tra dữ liệu/UI: công thức tham chiếu và hóa trị của 54 mẫu, điểm gắn, charge, hướng đặt, bung/thu gọn, JSON, copy/paste, Undo/Redo; popup thật ở 800/1100/1440, tìm ký hiệu/tên, bộ lọc, chọn bằng khóa ổn định, Esc và nhãn điện tích tổng.
- Thư viện Ring đã qua 709 kiểm tra: dữ liệu của 12 mẫu, preview/commit độc lập và ghép đỉnh/cạnh hai phía, gắn Group, di chuyển/xoay, copy/paste, xóa, JSON và lịch sử; gallery và click đặt mẫu mới trên cửa sổ thật ở 800/1100/1440.
- Cửa sổ xuất có xem trước đã qua 37 kiểm tra: chọn phạm vi/nền/hệ số/định dạng, kích thước PNG khớp preview, alpha không chứa ô caro, SVG vector, hủy lưu và khóa thao tác trong lúc ghi, nhớ thiết lập, bản vẽ trống/ảnh quá lớn; bố cục ở 640×440, 800×560 và 1000×680. Không đổi document, trạng thái chưa lưu hoặc Undo.
- Đợt hoàn thiện giao diện qua 98 kiểm tra layout/trạng thái trên cửa sổ thật: phân cấp nút chính/phụ, công cụ đang chọn, hover/pressed/disabled, menu/thư viện, bảng thuộc tính và Tra cứu; bố cục không đổi dữ liệu hoặc tạo lịch sử. Quy chuẩn giữ bảng màu hiện tại, control bo 6 và popup bo 8.
- Đợt gợi ý/hướng dẫn qua 161 kiểm tra: autocomplete PubChem thật, tên Việt có dấu, cache/giới hạn, debounce và phản hồi cũ, chọn bằng ↑/↓/Enter, lịch sử lưu/xóa, nhập một Undo, tooltip thật và hình minh họa cho toàn bộ Group/Ring/Projection cùng trường Atom/Chair. Hộp tra cứu được kiểm tra ở 640×440, 760×520, 900×620 và header ở 800/1100/1440.
- Đợt workflow/PubChem qua 81 kiểm tra: mạng thật bằng CID, bốn bản ghi tham chiếu, graph/H/wedge/nguồn, nhập và Undo, PNG alpha/SVG vector, lưu đồng thời chỉnh sửa, đường dẫn tệp, khôi phục lúc mở app, hủy đóng/chuyển, căn chỉnh, fit và header ở ba kích thước.
- Token, style và cách thêm UI được quy định trong [UI_GUIDELINES.md](UI_GUIDELINES.md); bảng thuộc tính nằm cạnh canvas, form có nút Apply cố định và thanh tùy chọn tự xuống dòng.
- Lượt chạy bổ sung sau đó bị lỗi khởi tạo `Avalonia.Native RenderTimer (-6661)` trên macOS trước khi vào cửa sổ. Vì vậy kiểm tra tự pan khi thu hẹp canvas không đổi dữ liệu/trạng thái chưa lưu/lịch sử chưa chạy được trong lượt này.
- Không thêm project test vào repository. Chương trình kiểm tra tạm đã được xóa; chỉ giữ PNG xem lại.
