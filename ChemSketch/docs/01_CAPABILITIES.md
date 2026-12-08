# 01 Chức năng và phạm vi

ChemSketch hỗ trợ dựng tài liệu hóa học 2D để học tập và giảng dạy. Cách chạy và demo nằm trong [README](../../README.md).

## Bài toán

Người soạn bài giảng hoặc đề thi cần dựng cấu trúc phân tử, sơ đồ phản ứng và cơ chế chuyển electron, chỉnh lại khi nội dung thay đổi rồi đưa hình vào tài liệu. Bản vẽ cần vừa chỉnh sửa tiếp được, vừa xuất rõ nét để sử dụng bên ngoài app.

ChemSketch tập trung vào luồng vẽ → chỉnh sửa → lưu → xem trước → xuất PNG/SVG. Vòng, nhóm chức và tra cứu PubChem hỗ trợ dựng cấu trúc; kiểu đen trắng, màu nguyên tố và trình chiếu phục vụ các cách trình bày khác nhau. Mục tiêu là hỗ trợ soạn hình, chưa có số liệu chứng minh mức tiết kiệm thời gian với người dùng thực tế.

## Đã triển khai

| Nhóm | Khả năng |
| --- | --- |
| Atom/Bond | Ký hiệu nguyên tố, công thức khung, bật/tắt C; liên kết đơn/đôi/ba/thơm, phối trí, H-bond và tương tác |
| Nhãn | Charge, isotope, D/T, H tự động/nhập tay, Lone pairs, electron độc thân, Partial charge, nhóm R và điểm nối polymer |
| Lập thể | Nêm đặc/đứt/lượn, nhãn R/S và E/Z do người vẽ chỉ định |
| Thư viện | 54 Group, 12 mẫu Ring; ghép vòng qua đỉnh/cạnh, Chair với nhóm thế và lật ghế |
| Hình chiếu | Fischer, Newman, Sawhorse, Haworth; ngoặc và chỉ số lặp |
| Sơ đồ | Mũi tên phản ứng/cân bằng, điều kiện, chữ, dấu cộng; mũi tên cong 2e⁻ và fishhook 1e⁻ bám Atom/Bond |
| Chỉnh sửa | Chọn/kéo/xoay phần liên thông, copy/paste, Undo/Redo, zoom/pan và căn chỉnh |
| Tra cứu | Tên/CID PubChem, gợi ý, tên Việt thông dụng, lịch sử và nguồn khởi tạo |
| Tệp/hình | JSON, bản nháp khôi phục; xem trước và xuất PNG/SVG, nền trắng/trong suốt, sao chép hình |
| Thư viện bài giảng | API ASP.NET Core cục bộ; tìm kiếm không dấu, phân trang, xem trước, lưu/tải/cập nhật/xóa bài; phát hiện xung đột phiên bản |
| Giao diện | Tiếng Việt giữ thuật ngữ hóa học, tooltip có hình, bảng thuộc tính theo lựa chọn; highlight phạm vi thao tác và lời nhắc theo chuột, kết quả/lỗi hiển thị riêng có thể đóng |
| Kiểu bản vẽ | Ba kiểu Bản in đề thi/Màu nguyên tố/Trình chiếu; xem trước, chỉnh font/cỡ chữ/nét/màu/lưới; dùng chung cho canvas và xuất hình |
| Đóng gói | Workflow build bản tự chạy cho bốn RID Windows/macOS ARM64/macOS Intel/Linux; artifact khi push code/cấu hình, bỏ qua cập nhật chỉ có tài liệu; Release theo tag, checksum, mẫu và dịch vụ thư viện riêng |

Hướng dẫn: [vẽ cấu trúc](guides/01_DRAWING.md), [lưu/xuất](guides/02_WORKFLOWS.md), [PubChem](guides/03_PUBCHEM.md).

## Giới hạn hiện tại

- Chưa tự tính R/S, E/Z theo CIP, suy luận cơ chế hoặc dự đoán sản phẩm. Mũi tên không tự đổi graph.
- Các cấu dạng và hình chiếu là biểu diễn 2D; chưa mô phỏng 3D hoặc tính năng lượng.
- H tự động có phạm vi hỗ trợ; các trường hợp hóa trị/phức kim loại đặc biệt cần nhập tay. Một số mẫu chứa nhóm R hoặc điểm nối để người vẽ hoàn thiện.
- Lật Chair cần dữ liệu mặt nhóm thế; chưa xử lý tổng quát hệ ghế fused/spiro hoặc nhánh nối nhiều vị trí.
- PubChem cần mạng và bản ghi có thể ánh xạ; chưa hiểu mô tả tự do bằng AI. Nguồn khởi tạo không chứng nhận bản vẽ sau chỉnh sửa còn trùng CID.
- Môi trường giao diện đã kiểm tra là macOS. CI đã build và kiểm tra gói trên cả bốn nền tảng; chưa xác nhận GUI trên Windows/Linux. Gói Windows/Linux là archive chạy trực tiếp, chưa có MSI/DEB; macOS ad-hoc chưa có Developer ID/notarization.
- Kiểu bản vẽ giữ trong phiên app; chưa lưu vào tài liệu hoặc cấu hình lâu dài. Font ngoài Inter có thể được thay bằng font có sẵn trên máy.
- Thư viện dùng file JSON cho một tiến trình API; chưa có database, tài khoản, phân quyền hoặc triển khai Internet. Editor vẫn vẽ/lưu trên máy khi API chưa chạy.

## Hướng tiếp theo

Tiếp tục học từng luồng và rà soát từng phần. Orbital, trình bày cơ chế theo bước, PDF và AI từ mô tả là định hướng chưa triển khai. Chưa có tạo đề/lời giải tự động, mô phỏng quantum hoặc cộng tác cloud.

## Tình trạng kiểm tra

Các đợt phát triển đã kiểm tra command, clone, JSON, Undo/Redo, binding, thao tác canvas và xuất hình bằng chương trình tạm. Inspector và pan/zoom đã kiểm tra trên cửa sổ thật; cache được đối chiếu ảnh và so với renderer mới sau chỉnh sửa. Release `v0.1.0` đã qua CI trên cả bốn nền tảng, gồm kiểm tra gói sau giải nén. Repository chưa có project test thường trực. Cấu hình render của app giữ nguyên.
