# 04 Thư viện bài giảng

## Chạy và sử dụng

Với bản tải sẵn, tải gói **ChemSketch-LessonLibrary** cùng hệ điều hành/CPU trong GitHub Release, giải nén rồi chạy `ChemSketch.Api.exe` (Windows) hoặc `./ChemSketch.Api` (macOS/Linux). Giữ dịch vụ mở trong khi dùng thư viện. Không cần SDK/.NET cài riêng. Hướng dẫn dưới đây dành cho chạy từ source.

Từ thư mục có `ChemSketch.slnx`, mở hai terminal:

```bash
dotnet run --project src/ChemSketch.Api/ChemSketch.Api.csproj
```

```bash
dotnet run --project ChemSketch/ChemSketch.csproj
```

API mặc định ở `http://127.0.0.1:5088`. Trong app chọn **Tệp → Thư viện bài giảng…**.

- Mở bản vẽ hoặc mẫu trong `examples/`; vào thư viện, nhập tên/chủ đề/mô tả và **Lưu thành bài mới**.
- Tìm theo tên/chủ đề/mô tả, có thể gõ không dấu; chọn bài để xem trước, bấm **Mở bài để chỉnh sửa**. App hỏi xử lý bản vẽ chưa lưu trước khi thay tài liệu.
- **Cập nhật từ bản vẽ hiện tại…** thay nội dung bài đã chọn bằng snapshot của editor lúc mở dialog. Xóa và cập nhật đều cần xác nhận.
- Bản tải về là tài liệu chưa lưu thành tệp trên máy. Lưu bài vào thư viện không tự đánh dấu tệp local là đã lưu.

## API

| Method | Đường dẫn | Kết quả |
| --- | --- | --- |
| GET | `/health` | Trạng thái dịch vụ |
| GET | `/api/lessons?query=&page=1&pageSize=12` | Metadata, tổng số và phân trang; tối đa 50 bài/trang |
| GET | `/api/lessons/{id}` | Metadata kèm `documentJson` |
| GET | `/api/lessons/{id}/document` | Tải tệp JSON |
| POST | `/api/lessons` | Tạo bài; trả 201 và Location |
| PUT | `/api/lessons/{id}` | Cập nhật; body cần `expectedVersion` hiện tại |
| DELETE | `/api/lessons/{id}?expectedVersion=1` | Xóa đúng phiên bản; trả 204 |

POST/PUT nhận `title`, `description`, `topic`, `documentJson` (chuỗi JSON ChemSketch); PUT thêm `expectedVersion`. Bản vẽ cần có nội dung, hợp lệ theo serializer và tối đa 2 MB đầu vào. 400 là dữ liệu không hợp lệ, 404 là bài không còn, 409 là xung đột phiên bản. Khi gặp 409, tải lại trước khi sửa tiếp.

## Lưu trữ và cấu hình

Dữ liệu ở `LocalApplicationData/ChemSketch/Lessons` theo hệ điều hành; tắt API rồi mở lại vẫn giữ bài. Đổi thư mục bằng `--Library:Directory=/duong/dan`, đổi cổng bằng `--urls http://127.0.0.1:5088`. Desktop đọc biến môi trường `CHEMSKETCH_LIBRARY_URL` nếu dùng địa chỉ khác.

Adapter hiện dùng file JSON, cổng ghi đồng bộ trong một tiến trình và thay tệp nguyên tử. Tìm kiếm phù hợp thư viện nhỏ; chưa có index/database, tài khoản hay phân quyền. Mặc định chỉ nghe localhost. Chưa đưa API này ra Internet; đó là bước triển khai riêng cần bổ sung xác thực và lưu trữ phù hợp.

Đường đi code nằm trong [LEARNING_GUIDE](../00_LEARNING_GUIDE.md); ranh giới tầng ở [ARCHITECTURE](../02_ARCHITECTURE.md).
