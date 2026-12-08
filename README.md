<h1 align="center">ChemSketch</h1>

<p align="center">Vẽ hóa học cho bài giảng và đề thi</p>

<p align="center">
  <a href="https://github.com/Tienluat123/ChemSketch/releases/latest"><strong>Tải ứng dụng</strong></a>
  &nbsp;&nbsp;&nbsp;
  <a href="examples">Xem bản vẽ mẫu</a>
</p>

![Giao diện ChemSketch với bản vẽ cơ chế SN2](ChemSketch/docs/images/editor.png)

## Vẽ và soạn hình

ChemSketch giúp bạn vẽ phân tử 2D, soạn sơ đồ phản ứng và minh họa cơ chế chuyển electron, sau đó xuất PNG hoặc SVG để đưa vào bài giảng và đề thi

Bạn có thể dựng vòng, gắn nhóm chức, thay nguyên tố trực tiếp trên cấu trúc và thêm các biểu diễn lập thể như Fischer, Newman hay Haworth

Khi cần tìm một chất, nhập tên để tra cứu PubChem rồi xem trước cấu trúc trước khi đưa vào bản vẽ

Chọn kiểu đen trắng cho bản in, màu nguyên tố hoặc trình chiếu, chỉnh font và nét vẽ theo cách bạn muốn

## Tải về và mở ứng dụng

Chọn bản phù hợp với máy trong [Release mới nhất](https://github.com/Tienluat123/ChemSketch/releases/latest), giải nén rồi mở ứng dụng

| Máy của bạn | Chọn gói có tên chứa | Cách mở |
| :--- | :--- | :--- |
| Windows x64 | `win-x64` | Mở `ChemSketch.exe` |
| Mac Apple Silicon | `osx-arm64` | Kéo `ChemSketch.app` vào Applications |
| Mac Intel | `osx-x64` | Kéo `ChemSketch.app` vào Applications |
| Linux x64 | `linux-x64` | Chạy `./ChemSketch` trong thư mục đã giải nén |

Không cần cài thêm .NET, macOS cần phiên bản 15 trở lên

<details>
<summary>Thông tin khi mở lần đầu</summary>

Ứng dụng hiện chưa có chữ ký nhà phát hành xác minh hoặc Apple notarization, nên Windows và macOS có thể hiển thị thông báo khi mở

Trên Mac, sau khi kiểm tra đúng nguồn tải, mở **System Settings → Privacy & Security → Open Anyway** nếu ứng dụng bị chặn

Linux cần môi trường desktop và font hệ thống, file `SHA256SUMS.txt` trong Release dùng để kiểm tra toàn vẹn gói tải

</details>

## Thử một bản vẽ

Trong ứng dụng, chọn **Tệp → Mở** rồi mở một mẫu trong thư mục `examples` đi kèm gói tải, nhấn **Home** để đưa toàn bộ bản vẽ vào khung nhìn

[Cơ chế SN2](examples/Mechanisms) minh họa chuyển electron giữa hydroxide và bromomethane

[Quinidine và squaramide](examples/HSGQG-2025-2026-Quinidine) là sơ đồ dựng lại từ đề HSGQG Hóa học 2025–2026

Bạn có thể sửa trực tiếp, lưu thành bản riêng rồi chọn **Xuất** để xem trước và lưu hình

## Sử dụng ChemSketch

Xem hướng dẫn [vẽ cấu trúc và cơ chế](ChemSketch/docs/guides/01_DRAWING.md), [lưu và xuất hình](ChemSketch/docs/guides/02_WORKFLOWS.md) hoặc [tra cứu chất](ChemSketch/docs/guides/03_PUBCHEM.md)

Vẽ, lưu và xuất hình hoạt động offline, tra cứu PubChem cần kết nối Internet

<details>
<summary>Lưu bản vẽ vào thư viện bài giảng</summary>

Thư viện giúp lưu bản vẽ theo tên, chủ đề và mô tả để tìm lại và mở tiếp

Tải thêm gói **ChemSketch-LessonLibrary** đúng nền tảng trong Release, chạy dịch vụ rồi mở **Tệp → Thư viện bài giảng** trong ứng dụng

Xem [hướng dẫn thư viện](ChemSketch/docs/guides/04_LESSON_LIBRARY.md) để bắt đầu

</details>

<details>
<summary>Phạm vi hỗ trợ</summary>

ChemSketch là công cụ soạn hình hóa học 2D, nhãn lập thể và mũi tên cơ chế do người vẽ chỉ định

Ứng dụng chưa tự suy luận sản phẩm phản ứng, tính R/S theo CIP hoặc mô phỏng 3D, kiểu trình bày hiện được giữ trong phiên làm việc

</details>

Nếu gặp lỗi hoặc có ý tưởng muốn bổ sung, bạn có thể [gửi góp ý tại đây](https://github.com/Tienluat123/ChemSketch/issues)

<p align="center"><sub>Được xây dựng với C#, .NET 10 và Avalonia UI</sub></p>
