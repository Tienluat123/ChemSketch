# Vẽ cơ chế chuyển electron

## Thao tác

1. Chọn **Sơ đồ** (phím T), chọn **Cặp electron (2e⁻)** hoặc **Electron đơn (1e⁻)**.
2. Giữ chuột từ nguồn electron và kéo đến nơi nhận. Với **Bám Atom/Bond** bật, vòng xanh trong preview báo đầu đã bám; có thể bắt đầu ngay trên vị trí Lone pair quanh Atom hoặc trên Bond. Tắt checkbox để đặt đầu tự do. Giữ Shift khi thả để vẽ tiếp.
3. Sau khi đặt, kéo nút **hình thoi** để uốn đường cong; kéo hai nút **tròn** để đổi đầu mút và điểm bám. Các nút và đường cong đang chọn được ưu tiên trước Atom/Bond ở dưới.
4. Bảng **Mũi tên cơ chế** có Độ cong (-2 đến 2), Đảo phía cong và Bỏ điểm bám. Áp dụng ghi một bước Undo; áp dụng lại cùng dữ liệu không tạo lịch sử.
5. Kéo thân mũi tên để dịch tự do và bỏ cả hai điểm bám. Esc hoặc mất capture hủy thao tác đang kéo. Ctrl/Cmd+Z hoàn tác một lần thả chuột.

Đầu đầy có hai nhánh biểu diễn chuyển một cặp electron; đầu móc fishhook có một nhánh biểu diễn chuyển một electron. Hình giải thích xuất hiện khi rê chuột trên mục tương ứng. Quy ước tham chiếu: [IUPAC, curly arrow](https://goldbook.iupac.org/terms/view/08160), [electron pushing](https://goldbook.iupac.org/terms/view/08166/plain).

## Điểm bám và lịch sử

- Atom/Bond được tham chiếu bằng ID. Kéo/xoay chất làm hai đầu bám đi theo; đầu tự do giữ tọa độ của nó. Preview dùng cùng phép tính với dữ liệu sau khi thả.
- Offset quanh Atom dùng hướng của một Bond cấu trúc tham chiếu, nên điểm đặt ở Lone pair xoay theo chất. Atom cô lập dùng offset theo trục trang.
- Xóa Atom, Bond đích hoặc Bond tham chiếu sẽ xóa mũi tên liên quan. Một lần Undo khôi phục cả cấu trúc lẫn mũi tên.
- Sao chép Molecule đem theo mũi tên nếu mọi điểm bám đều nằm trong phần chọn; ID Atom/Bond và Bond tham chiếu được remap khi dán. Mũi tên nối sang cấu trúc ngoài phần chọn được bỏ khỏi bản sao để tránh liên kết tới chất gốc.
- Sao chép riêng mũi tên tạo bản dán tự do. Xuất riêng mũi tên cũng bỏ điểm bám trong snapshot, giữ nguyên hình tại thời điểm xuất. Xuất Molecule chọn gồm các mũi tên bám hoàn toàn trong phần đó.
- PNG/SVG và Vừa khung đo cả độ cong và đầu mũi tên. Sắp xếp chuỗi phản ứng chỉ sắp mũi tên phản ứng/chất; mũi tên cơ chế đi theo điểm bám, không bị coi là một bước phản ứng riêng.

## Dữ liệu và luồng code để học

| File | Trách nhiệm |
| --- | --- |
| `src/ChemSketch.Domain/Documents/DiagramItem.cs` | Loại đầu mũi tên, hai đầu, độ cong và hai điểm bám |
| `src/ChemSketch.Domain/Documents/DiagramAnchor.cs` | ID đích, vị trí trên Bond, offset và Bond tham chiếu |
| `src/ChemSketch.Domain/Geometry/QuadraticCurve.cs` | Đường Bézier bậc hai, tiếp tuyến, hit-test và vùng bao |
| `src/ChemSketch.Domain/Geometry/MechanismGeometry.cs` | Từ điểm bám ra tọa độ; tạo đường cong từ độ cong |
| `src/ChemSketch.Domain/Documents/ChemicalDocument.Mechanisms.cs` | Kiểm tra tham chiếu, đồng bộ sau command, chọn mũi tên đi kèm |
| `src/ChemSketch.Application/Documents/DocumentSession.cs` | Đồng bộ trong cùng transaction trước khi ghi lịch sử |
| `ChemSketch/Controls/MoleculeCanvas.Mechanisms.cs` | Snap, nhận nút kéo, preview điểm bám; không sửa document thật |
| `ChemSketch/Rendering/Mechanisms/MechanismArrowRenderer.cs` | Cắt đường cong trước nhãn Atom, vẽ đầu đầy/fishhook và ba nút chỉnh |
| `ChemSketch/Views/MainWindow.Editing.cs` | Đọc control, gọi ViewModel và cập nhật bảng thuộc tính |

Đường dẫn trong bảng tính từ gốc repository. Một thao tác cụ thể: **kéo nút hình thoi → Canvas tính Bend trong preview → thả phát DiagramEditRequested → ViewModel bỏ qua nếu không đổi → EditDiagramItemCommand → DocumentSession đồng bộ điểm bám → lưu một snapshot Undo → renderer vẽ lại**.

`Bend` là khoảng cách có dấu từ trung điểm đường thẳng nối hai đầu đến nút hình thoi, chia cho độ dài đoạn nối. Điểm điều khiển Bézier cách trung điểm gấp đôi khoảng này, vì đường Bézier tại t=0.5 chỉ nhận một nửa độ dịch của điểm điều khiển. Đổi dấu Bend đổi phía cong.

JSON ghi **bản 4**, đọc **1/2/3/4**. File cũ thiếu Bend/điểm bám mặc định 0/null. Clone, Undo/Redo, khôi phục và copy/paste giữ dữ liệu cơ chế. Chưa tự suy luận hay đổi graph từ các mũi tên; sản phẩm, điện tích và electron vẫn do người vẽ chỉ định. Orbital và chế độ trình chiếu là phần tiếp theo.

Mở [`examples/Mechanisms/SN2.json`](../../examples/Mechanisms/SN2.json) để sửa mẫu; có PNG/SVG đi kèm.

## Kiểm tra đợt triển khai

Build solution thành công, 0 lỗi/cảnh báo. Chương trình kiểm tra tạm đã chạy 113 kiểm tra dữ liệu và cửa sổ Avalonia: tọa độ/độ cong, điểm bám lúc kéo/xoay và preview, remap copy/paste, xóa/Undo, transaction bị từ chối, JSON 4 và mặc định bản cũ, thao tác đặt/uốn/kéo hai đầu, ưu tiên mũi tên đang chọn, Shift, click không kéo, tắt snap, mất capture/hủy, zoom 200%, trường thuộc tính/Áp dụng không tạo lịch sử dư, xuất riêng mũi tên/Molecule, PNG trong suốt không bị cắt và SVG vector. Bố cục cửa sổ thật đã xem ở 800×500, 1100×720 và 1440×720.

Lần chạy mặc định gặp lỗi `Avalonia.Native RenderTimer (-6661)` của macOS; kiểm tra cửa sổ sau đó dùng chế độ Software trong harness tạm, không thay cấu hình khởi động của app. Không thêm project test hay dependency vào repository; giữ ảnh xem lại, xóa harness sau khi hoàn tất.
