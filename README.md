# ChemSketch

**Vẽ cấu trúc hóa học. Soạn hình cho bài giảng và đề thi.**

ChemSketch là ứng dụng desktop giúp bạn dựng phân tử 2D, sơ đồ phản ứng và cơ chế chuyển electron. Từ một cấu trúc đơn giản đến chuỗi chuyển hóa hữu cơ, bạn có thể chỉnh sửa trực tiếp và xuất hình để đưa vào tài liệu.

[**Tải ứng dụng**](https://github.com/Tienluat123/ChemSketch/releases) · [Bản dùng thử](https://github.com/Tienluat123/ChemSketch/actions/workflows/build-release.yml) · [Cách sử dụng](#bắt-đầu) · [Bản vẽ mẫu](#bản-vẽ-mẫu)

![ChemSketch: bản vẽ hóa học và bảng chỉnh thuộc tính](ChemSketch/docs/images/editor.png)

## Tải ứng dụng

Mở [GitHub Releases](https://github.com/Tienluat123/ChemSketch/releases), chọn phiên bản mới nhất và tải gói **ChemSketch** đúng máy của bạn. Các gói đã kèm .NET, không cần cài thêm SDK hoặc runtime.

| Máy của bạn | Gói tải | Cách mở |
| --- | --- | --- |
| Windows x64 | `ChemSketch-…-win-x64.zip` | Giải nén toàn bộ, mở `ChemSketch.exe` |
| Mac Apple Silicon (M1/M2/M3…) | `ChemSketch-…-osx-arm64.zip` | Giải nén, kéo `ChemSketch.app` vào Applications |
| Mac Intel | `ChemSketch-…-osx-x64.zip` | Giải nén, kéo `ChemSketch.app` vào Applications |
| Linux x64 | `ChemSketch-…-linux-x64.tar.gz` | Giải nén, chạy `./ChemSketch` trong phiên desktop |

Gói gồm ứng dụng, mẫu bản vẽ, hướng dẫn mở và thông tin phiên bản. `SHA256SUMS.txt` trong Release dùng để kiểm tra tệp tải về. Linux cần các thư viện desktop/font của hệ thống; macOS hướng tới phiên bản 15 trở lên.

Bản hiện tại chưa có chữ ký nhà phát hành xác minh hoặc Apple notarization. Windows/macOS có thể yêu cầu xác nhận khi mở; trên Mac, kiểm tra đúng nguồn tải rồi dùng **System Settings → Privacy & Security → Open Anyway** nếu hệ thống chặn ứng dụng.

Nếu chưa có Release hoặc muốn thử thay đổi mới, vào **Actions → Build and release → lượt chạy thành công → Artifacts**. Bản dùng thử được tạo sau mỗi lần push và giữ trong 3 ngày; bản có phiên bản được giữ ở Releases. Với repository riêng tư, cần đăng nhập GitHub và có quyền truy cập.

## Bạn có thể làm gì?

**Dựng cấu trúc hữu cơ**
Vẽ công thức khung, thay nguyên tố ngay trên đỉnh, nối liên kết đơn/đôi/ba và aromatic. Có 12 mẫu vòng, các dạng Chair/Boat và 54 Group để gắn nhanh.

**Biểu diễn lập thể**
Dùng nêm đặc, nêm đứt, nhãn R/S và E/Z; dựng các hình chiếu Fischer, Newman, Sawhorse và Haworth.

**Soạn phản ứng và cơ chế**
Thêm mũi tên phản ứng, cân bằng, reagents, điều kiện và chú thích. Mũi tên cong 2e⁻ hoặc fishhook 1e⁻ có thể bám Atom/Bond và đi theo cấu trúc khi di chuyển.

**Tìm chất theo tên**
Tra tên chất hoặc CID từ PubChem, xem trước rồi thêm vào bản vẽ. Có gợi ý khi gõ và một số tên Việt thông dụng; không cần API key.

**Chọn kiểu trình bày**
Bản in đề thi đen trắng, Màu nguyên tố hoặc Trình chiếu. Tùy chỉnh font, cỡ chữ và nét; canvas và hình xuất dùng cùng kiểu đã chọn.

**Lưu và xuất hình**
Lưu bản vẽ để chỉnh sửa tiếp, tự tạo bản nháp khôi phục, xem trước và xuất PNG/SVG với nền trắng hoặc trong suốt. Có thể xuất riêng một chất hoặc sao chép hình để dán vào tài liệu.

## Bắt đầu

1. Mở **Tệp → Mở…**, chọn mẫu `examples/Mechanisms/SN2.json` đi kèm gói tải.
2. Nhấn **Home** hoặc nút Vừa khung cạnh mức zoom để xem toàn bộ.
3. Kéo một cạnh Bond hoặc bên trong vòng để di chuyển cả chất. Kéo Atom để chỉnh riêng đỉnh.
4. Vào **Tệp → Kiểu bản vẽ…** để chọn cách trình bày.
5. Chọn **Xuất…**, xem trước rồi lưu PNG/SVG hoặc sao chép hình.

Các thao tác vẽ, lưu và xuất chạy offline. Tra cứu PubChem cần kết nối Internet.

| Thao tác | Phím hoặc cử chỉ |
| --- | --- |
| Chỉnh sửa / Atom / Bond / Ring / Sơ đồ | `V` / `A` / `B` / `R` / `T` |
| Chọn nhanh C / O / N | `C` / `O` / `N` |
| Tiếp tục công cụ sau khi đặt | Giữ `Shift` ở thao tác cuối |
| Chọn nhiều đối tượng | Kéo vùng trống hoặc `Shift` + click |
| Di chuyển khung nhìn | Vuốt hai ngón hoặc `Space` + kéo |
| Phóng to / thu nhỏ | Chụm/tách hai ngón hoặc `Ctrl/Cmd` + cuộn |
| Sao chép / dán | `Ctrl/Cmd+C` / `Ctrl/Cmd+V` |
| Hoàn tác / làm lại | `Ctrl/Cmd+Z` / `Ctrl/Cmd+Shift+Z` |
| Lưu / lưu thành | `Ctrl/Cmd+S` / `Ctrl/Cmd+Shift+S` |
| Hủy thao tác đang kéo | `Esc` |

Hướng dẫn chi tiết: [vẽ cấu trúc và cơ chế](ChemSketch/docs/guides/DRAWING.md) · [lưu và xuất hình](ChemSketch/docs/guides/WORKFLOWS.md) · [tra cứu chất](ChemSketch/docs/guides/PUBCHEM.md).

## Bản vẽ mẫu

| Mẫu | Nội dung |
| --- | --- |
| [Cơ chế SN2](examples/Mechanisms) | Hydroxide và bromomethane; minh họa hai mũi tên chuyển cặp electron trong cùng một bước |
| [Quinidine và squaramide](examples/HSGQG-2025-2026-Quinidine) | Sơ đồ dựng lại từ Câu III, đề HSGQG Hóa 2025–2026; có cấu trúc, reagents và điều kiện |

Mỗi mẫu có JSON chỉnh sửa được, PNG/SVG và nguồn đối chiếu. Bạn có thể mở mẫu rồi dùng **Lưu thành…** để tạo tài liệu của riêng mình.

## Thư viện bài giảng

Lưu các bản vẽ theo tên, chủ đề và mô tả để tìm lại, xem trước và mở tiếp. Tính năng này dùng dịch vụ cục bộ tùy chọn: tải gói **ChemSketch-LessonLibrary** cùng nền tảng trong Release, giải nén và chạy dịch vụ trước khi mở **Tệp → Thư viện bài giảng…**. Danh sách ban đầu trống; lưu bản vẽ đầu tiên bằng **Lưu thành bài mới**.

Editor vẫn dùng bình thường khi dịch vụ chưa chạy. Xem [hướng dẫn thư viện](ChemSketch/docs/guides/LESSON_LIBRARY.md).

## Phạm vi

ChemSketch hỗ trợ soạn hình hóa học 2D. Nhãn lập thể và mũi tên cơ chế do người vẽ chỉ định; ứng dụng chưa tự suy luận sản phẩm, tính R/S theo CIP hoặc mô phỏng 3D. Kiểu trình bày hiện được giữ trong phiên làm việc.

Được xây dựng bằng **C# · .NET 10 · Avalonia UI**, tích hợp dữ liệu **PubChem**. [Báo lỗi hoặc góp ý](https://github.com/Tienluat123/ChemSketch/issues).
