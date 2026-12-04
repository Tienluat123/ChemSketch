# Xuất hình, sắp xếp và lưu bản vẽ

## Xuất PNG/SVG và sao chép hình

Bấm **Xuất…** trên thanh đầu để mở cửa sổ xem trước. Chọn PNG hoặc SVG, toàn bản vẽ hoặc phần đã chọn, nền trong suốt hoặc nền trắng; hình và kích thước cập nhật theo thiết lập. Với PNG, chọn hệ số 1–4 rồi bấm **Lưu PNG…** hoặc **Sao chép hình**. Với SVG, bấm **Lưu SVG…**; hệ số PNG và sao chép ảnh không áp dụng. PNG mặc định có hệ số 2; SVG chứa đường vector và nhãn dạng text để phóng lớn khi đưa vào tài liệu. Nhãn tham chiếu font Inter, không nhúng font; ứng dụng mở SVG có thể dùng font thay thế nếu máy chưa có Inter.

Bản xuất tự cắt theo nội dung có nhãn/ngoặc/mũi tên, không có lưới, viền chọn hay preview. **Chỉ xuất phần đã chọn** lấy toàn bộ Molecule liên thông của Atom/Bond đang chọn, hoặc một đối tượng sơ đồ đang chọn. Cách này giữ nguyên các liên kết và số H của chất. Bỏ tùy chọn này để xuất cả trang vẽ. Sau **Sao chép hình**, dùng Ctrl/Cmd+V trong ứng dụng nhận ảnh.

`Rendering/Documents/DocumentDrawingBounds.cs` đo nội dung ở tọa độ tài liệu; `Export/DocumentExportVisual.cs` vẽ bằng renderer chung. `DocumentImageExporter` tạo PNG hoặc dùng Skia SVG canvas với Avalonia để giữ dữ liệu vector. Giới hạn kích thước ảnh được kiểm tra trước khi cấp phát; xuất quá lớn sẽ yêu cầu giảm hệ số hoặc chọn ít cấu trúc hơn.

Nền ô caro trong khung xem trước biểu diễn vùng trong suốt, không được ghi vào PNG/SVG. Viền khung xem trước cũng không có trong tệp. Hệ số PNG thay kích thước pixel, giữ nguyên bố cục; số pixel hiển thị dùng cùng bounds tài liệu với renderer, không phụ thuộc làm tròn layout/DPI của cửa sổ. Xem trước dùng vector để không phải cấp phát toàn bộ bitmap khi bạn đang chỉnh tùy chọn.

Khi chưa chọn đối tượng trên canvas, tùy chọn Phần đã chọn bị khóa và có hướng dẫn. Bản vẽ trống hoặc PNG vượt giới hạn dung lượng không cho lưu/sao chép. Hủy hộp chọn tệp giữ cửa sổ xem trước mở để tiếp tục; lưu xong cũng có thể đổi định dạng và xuất tiếp. Thiết lập được nhớ trong lần chạy app hiện tại. Cửa sổ khóa thiết lập/đóng trong lúc đang ghi để tránh trạng thái lệch nhau.

`Views/MainWindow.Export.cs` chụp toàn bản vẽ và lựa chọn rồi mở `ExportPreviewDialog`. Dialog điều phối thiết lập/preview; partial `.Actions.cs` ghi tệp hoặc sao chép hình. `Controls/TransparencyBackdrop` chỉ vẽ ô caro trong preview; `Export/DocumentExportVisual` được dùng cho cả preview và tệp. Clipboard bitmap được cửa sổ chính giữ sau khi dialog đóng. Không tạo command hoặc bước Undo cho thao tác xuất.

## Căn chỉnh nhiều chất

Quét chọn các chất cần căn, hoặc bỏ chọn để dùng toàn bản vẽ. Mở **Sắp xếp** rồi chọn căn trên/giữa/dưới hoặc giãn đều theo chiều ngang/dọc. Mỗi chất được lấy theo graph liên thông, vì vậy gắn Group, nhãn và tọa độ tương đối trong chất được giữ nguyên. Khoảng giãn có mức tối thiểu để tránh chồng các nhãn.

**Xếp chuỗi phản ứng** sắp toàn bộ các chất, mũi tên và dấu cộng theo thứ tự trái sang phải hiện tại, cùng một hàng và có khoảng cách. Nhãn reagents/conditions di chuyển cùng mũi tên; các chú thích Text độc lập giữ vị trí. Đây là sắp xếp hình vẽ, chưa gán vai trò hóa học reactant/product hoặc dự đoán phản ứng.

Presentation đo nhãn để tạo các `LayoutObject` không phụ thuộc Avalonia. `Application/Commands/Layout/LayoutPlanner` tính độ dịch; `ArrangeDrawingCommand` kiểm tra rồi áp dụng toàn bộ trong một bước Undo. Cấu trúc đã căn đúng hoặc chỉ có một đối tượng không tạo lịch sử thừa.

## Lưu, Lưu thành và khôi phục

- **Lưu / Ctrl/Cmd+S** ghi vào tệp đang mở. Bản mới chưa có đường dẫn sẽ hỏi vị trí lần đầu.
- **Tệp → Lưu thành… / Ctrl/Cmd+Shift+S** chọn tệp khác và chuyển đường dẫn hiện tại sau khi ghi thành công.
- Tên tệp và dấu `*` xuất hiện ở thanh đầu. Ctrl/Cmd+S vẫn dùng được khi con trỏ đang trong ô thuộc tính Atom.
- Khi mở tệp khác hoặc đóng cửa sổ có thay đổi, chọn **Lưu / Bỏ thay đổi / Hủy**. Hủy hộp chọn nơi lưu cũng giữ bản vẽ hiện tại.
- Khi có thay đổi chưa lưu, ứng dụng tạo bản khôi phục mỗi 15 giây. Lần mở app tiếp theo sẽ đề nghị khôi phục bản nháp gần nhất; có thể chọn Khôi phục, Xóa bản nháp hoặc Để sau.

Bản khôi phục lưu riêng theo ID tài liệu, không ghi đè tệp gốc và không đổi trạng thái chưa lưu hoặc Undo. Bản được phục hồi vẫn có dấu `*`. Lưu thành công bản hiện tại hoặc xác nhận bỏ thay đổi sẽ dọn bản khôi phục tương ứng. Những thay đổi phát sinh trong lúc lưu vẫn giữ trạng thái chưa lưu vì dịch vụ lưu chụp snapshot và revision trước khi ghi.

`Views/MainWindow.Files.cs` điều phối hộp chọn tệp và phím tắt; `.Recovery.cs` điều phối khôi phục và đóng cửa sổ. `Infrastructure/Recovery/RecoveryStore` dùng ghi tệp tạm rồi thay thế, cùng cơ chế với tệp JSON chính. Vị trí mặc định là thư mục `ChemSketch/Recovery` bên trong `Environment.SpecialFolder.LocalApplicationData`. Biến môi trường `CHEMSKETCH_DATA_DIR` cho phép đổi thư mục bản nháp, dùng để cô lập khi kiểm tra.

Khôi phục là bản chụp định kỳ; phần chỉnh sửa sau lần chụp gần nhất có thể chưa nằm trong bản nháp khi ứng dụng kết thúc bất ngờ. Nó bổ sung cho thao tác Lưu.

## Vừa khung bản vẽ

Bấm biểu tượng bốn góc cạnh số phần trăm zoom hoặc nhấn **Home** khi đang ở canvas. Toàn bộ nội dung được đặt vào vùng nhìn hiện tại, kể cả tọa độ âm, nhãn và mũi tên. Thao tác này chỉ thay zoom/pan; không đổi tọa độ tài liệu, không tạo Undo hoặc dấu `*`. Zoom hỗ trợ 1–400% để chứa các bản vẽ rộng.

## Kiểm tra

Đợt bàn giao đã qua 81 kiểm tra dữ liệu và cửa sổ thật: PNG trắng/trong suốt, SVG vector, xuất cấu trúc được chọn, layout và Undo, fit không sửa document, snapshot khi lưu đồng thời chỉnh sửa, đường dẫn hiện tại, khôi phục lúc khởi động, hủy đóng/chuyển tài liệu, bỏ bản nháp, phím lưu trong ô nhập và luồng PubChem. Header được kiểm tra ở 800/1100/1440; tệp thử và chương trình kiểm tra được đặt riêng trong thư mục tạm.

Cửa sổ Xuất có xem trước đã qua 37 kiểm tra trên cửa sổ thật và tệp PNG/SVG thực tế, gồm kích thước pixel, nền trắng/alpha, hủy hộp lưu, đổi phạm vi, nhớ thiết lập, khóa khi bận và dữ liệu/lịch sử không đổi. Bộ kiểm tra nằm trong thư mục tạm và đã được xóa; không thêm project test.
