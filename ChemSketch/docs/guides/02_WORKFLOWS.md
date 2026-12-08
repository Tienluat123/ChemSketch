# 02 Lưu, xuất và sắp xếp

## Lưu và khôi phục

- **Lưu / Ctrl/Cmd+S** ghi tệp hiện tại; lần đầu hỏi vị trí. **Tệp → Lưu thành… / Ctrl/Cmd+Shift+S** chọn tệp khác.
- Khi đóng/mở bản khác có thay đổi, chọn Lưu/Bỏ thay đổi/Hủy. Hủy hộp chọn nơi lưu cũng hủy việc chuyển bản vẽ.
- App tạo bản nháp sau mỗi 15 giây khi có thay đổi; lần mở sau có Khôi phục/Xóa bản nháp/Để sau. Bản khôi phục vẫn được xem là chưa lưu.
- Nháp nằm trong `LocalApplicationData/ChemSketch/Recovery`; `CHEMSKETCH_DATA_DIR` cho đổi thư mục dữ liệu app. Lưu thành công hoặc xác nhận bỏ thay đổi dọn nháp tương ứng.
- Lưu dùng snapshot/revision; thay đổi phát sinh khi đang ghi vẫn giữ dấu `*`. Nháp không ghi đè tệp gốc hoặc tạo Undo; phần sửa sau lần chụp gần nhất có thể chưa được phục hồi.

## Kiểu bản vẽ

Vào **Tệp → Kiểu bản vẽ…**; xem bằng mẫu minh họa hoặc bỏ chọn mẫu để xem tài liệu hiện tại. Chỉ bấm **Áp dụng** mới đổi kiểu; **Hủy** giữ kiểu cũ.

| Kiểu | Cách trình bày |
| --- | --- |
| Bản in đề thi (mặc định) | Đen trắng; nhãn hóa học Arial, đoạn chữ Times New Roman; nét Bond mảnh; ẩn lưới |
| Màu nguyên tố | O/N/S/halogen có màu; font Inter, nét đậm hơn; hiện lưới |
| Trình chiếu | Chữ lớn hơn, nét đậm và màu nguyên tố; ẩn lưới |

Có thể chỉnh riêng font nhãn/đoạn chữ, cỡ chữ Atom (14–24), độ dày nét (1–4), khoảng cách nét Bond đôi (3–8), màu nguyên tố và lưới. Nhãn điều kiện phản ứng dùng font hóa học; các chỉ số/điện tích đổi cỡ theo nhãn. Khoảng cách nét đôi phải lớn hơn độ dày nét.

Kiểu áp dụng cho canvas, preview tra cứu/thư viện, xem trước xuất, PNG/SVG và clipboard. Chỉ giữ trong phiên app; không ghi vào JSON/bài giảng, không sửa tọa độ, dirty state hoặc Undo. Font Arial/Times có fallback theo máy; SVG tham chiếu font thực tế, không nhúng font. Bản in đề thi là lựa chọn trình bày tham khảo, không phải mẫu định dạng chính thức của kỳ thi.

## Xuất PNG/SVG

1. Bấm **Xuất…**, chọn định dạng, phạm vi và nền trắng/trong suốt.
2. Xem preview; PNG có hệ số 1–4 (mặc định 2) và số pixel tương ứng. SVG giữ vector, không dùng hệ số PNG.
3. Chọn Lưu PNG/SVG hoặc Sao chép hình. Hủy hộp chọn tệp giữ preview mở; thiết lập được nhớ trong phiên app.

Phần đã chọn lấy cả cấu trúc liên thông của Atom/Bond hoặc một đối tượng sơ đồ. Mũi tên cơ chế đi kèm khi các điểm bám nằm trong phần chọn; xuất riêng mũi tên giữ hình và bỏ tham chiếu trong snapshot.

Bản xuất tự cắt theo nhãn/ngoặc/đường cong với font của kiểu đã chọn, không có lưới/viền chọn/ô caro. Bản vẽ trống hoặc ảnh quá lớn không cho lưu; dùng ít nội dung hơn hoặc giảm hệ số. Xuất không sửa tài liệu/lịch sử.

## Sắp xếp và khung nhìn

- **Sắp xếp:** quét chọn các chất, hoặc bỏ chọn để dùng toàn bản vẽ; căn trên/giữa/dưới, giãn ngang/dọc hoặc xếp chuỗi phản ứng. Một lần áp dụng tạo một Undo.
- Chất được xác định bằng graph liên thông. Xếp chuỗi giữ thứ tự trái–phải; chữ độc lập giữ vị trí, mũi tên cơ chế đi theo điểm bám. Chức năng chưa gán vai trò reactant/product.
- **Home** hoặc nút bốn góc: vừa khung toàn nội dung. Trackpad/cuộn để pan; pinch hoặc Ctrl/Cmd+cuộn để zoom 1–400%; Space+kéo để pan. Zoom/fit không đổi dữ liệu hay dirty state.

## Điểm vào code

| Việc | File/nhóm chính |
| --- | --- |
| Lưu/mở | `Views/MainWindow.Files` → `SaveDocumentService/OpenDocumentService` → `Infrastructure/Persistence` |
| Khôi phục | `Views/MainWindow.Recovery` → `Infrastructure/Recovery/RecoveryStore` |
| Xuất | `MainWindow.Export` → `ExportPreviewDialog` → `DocumentImageExporter/DocumentExportVisual` |
| Kiểu bản vẽ | `MainWindow.Appearance` → `DrawingStyleDialog` → `MainWindowViewModel.Appearance` → `Rendering/Styles/DrawingStyle` |
| Vùng đo | `Rendering/Documents/DocumentDrawingBounds` |
| Sắp xếp | `MainWindow.Layout` → `LayoutPlanner` → `ArrangeDrawingCommand` |

Xem [kiến trúc](../02_ARCHITECTURE.md) và [quy chuẩn UI](../04_UI_GUIDELINES.md) khi thay đổi luồng.
