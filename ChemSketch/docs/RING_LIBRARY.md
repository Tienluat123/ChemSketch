# Thư viện Ring

Thư viện có 12 mẫu, gồm vòng đều, vòng thơm, các hình biểu diễn cấu dạng và hệ cầu Norbornane. Các mẫu cấu dạng là hình vẽ 2D có thể chỉnh sửa; ứng dụng không tính năng lượng hay suy luận cấu hình 3D từ chúng.

## Cách dùng

1. Bấm **Ring** ở cột trái hoặc phím **R**.
2. Bấm tên mẫu trên thanh tùy chọn để mở bảng có hình xem trước. Tìm bằng tên hoặc lọc theo số Atom. Esc đóng bảng.
3. Chọn mẫu, rê lên canvas để xem preview rồi nhấp để đặt. Rê sát Atom để dùng chung đỉnh, hoặc giữa Bond phù hợp để ghép qua cạnh; phía con trỏ quyết định phía đặt vòng.
4. Với Polygon, chọn 3–24 Atom bằng ô số; phím 3–8 chọn nhanh khi dùng Polygon. Các mẫu khác tự lấy đúng kích thước. Nếu lọc số Atom rồi chọn Polygon trong thư viện, Polygon dùng số vừa lọc.
5. **←/→** xoay mẫu 30° trước khi đặt. Giữ Shift để đặt tiếp; thả Shift thì sau khi đặt ứng dụng trở về Chỉnh sửa.

Sau khi đặt, có thể gắn Group, kéo cả Molecule từ cạnh/phần bên trong vòng, xoay bằng thanh Xoay, copy/paste và Undo như cấu trúc thông thường.

## Danh sách mẫu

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

Các nét Bold ở phía trước của bốn mẫu mới thể hiện phối cảnh. Chúng vẫn là Bond đơn, không tự gán R/S hoặc Up/Down. **Lật Chair** chỉ áp dụng cho Chair A/B với metadata nhóm thế phù hợp, không được dùng thay cho chuyển đổi các cấu dạng vòng 5/7/8.

## Đường đi của code

- `Domain/Chemistry/RingTemplate.cs`: khóa mẫu; các giá trị cũ giữ nguyên thứ tự, mẫu mới nối cuối enum.
- `Domain/Chemistry/RingTemplateCatalog.cs` và `RingTemplateInfo.cs`: tên, số đỉnh chu trình, tổng số Atom và kiểu nét cạnh. Phân biệt Norbornane có 6 đỉnh chu trình cơ sở nhưng 7 Atom tổng cộng.
- `Domain/Geometry/RingConformationGeometry.cs`: đỉnh có thứ tự của bốn hình mới; đặt tâm theo trung bình tọa độ và chuẩn hóa độ dài cạnh trung bình thành 72 đơn vị. Độ dài từng cạnh trong hình chiếu có thể khác nhau.
- `RingTemplateGeometry.cs`: xoay/dịch và ánh xạ đỉnh chung hoặc cạnh chung. Cạnh chung giữ nguyên hai đầu và độ dài, rồi hình được đặt về phía con trỏ.
- `Input/RingPlacementResolver.cs`: chọn vùng trống, Atom hoặc Bond để tính preview.
- `Application/Commands/Rings`: tạo graph và Ring metadata trong một bước lịch sử; `RingBuilder` dùng kiểu nét cạnh từ cùng catalog với renderer.
- `Controls/RingTemplateThumbnail.cs`: dùng cùng hình học và `MoleculeRenderer.RenderRingPreview` để tạo hình trong thư viện.
- `Views/MainWindow.Rings.cs`: tìm kiếm, bộ lọc, lựa chọn qua Tag ổn định và cập nhật hình Polygon theo số Atom. Các thao tác chọn mẫu không sửa tài liệu.

JSON hiện ghi bản 4 và đọc bản 1/2/3/4. Clone/copy giữ tên template, remap ID và kiểu nét cạnh; xóa đỉnh/cạnh sẽ bỏ metadata vòng bị phá. Không thêm trường dữ liệu cho hình thumbnail.

## Kiểm tra

Đã qua 709 kiểm tra dữ liệu/UI: graph và công thức của 12 mẫu, preview khớp khi đặt độc lập/ghép đỉnh/ghép cạnh ở cả hai phía, gắn Group vào mẫu mới, di chuyển/xoay, copy/paste, xóa, JSON, Undo/Redo và kích thước không hợp lệ. Cửa sổ thật ở 800/1100/1440 đã kiểm tra gallery, thumbnail, tìm kiếm, bộ lọc, chọn mẫu, click canvas và Esc. Chương trình kiểm tra chỉ ở thư mục tạm và đã được dọn.

Các hình mới tham khảo [CCDC — Conformations of Rings](https://www.ccdc.cam.ac.uk/media/ring_conformations_teaching_subset.pdf), các phần cyclopentane, cycloheptane và cyclooctane. Tọa độ trong code là sơ đồ phục vụ vẽ, không phải tọa độ thực nghiệm hay kết quả tối ưu hình học.
