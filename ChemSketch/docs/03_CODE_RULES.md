# 03 Quy tắc phát triển

Áp dụng [quy trình làm việc với AI](05_AI_WORKFLOW.md) khi triển khai một yêu cầu. Tài liệu này giữ các quy tắc về code và dữ liệu.

## Tổ chức code

- Mỗi phần việc dùng nhánh riêng và PR; `main` không nhận push trực tiếp, kể cả từ chủ repo. PR phải đạt `CI ready` và `SonarCloud Code Analysis` trước khi merge; không bypass hoặc tắt check để merge. Dự án một người không bắt buộc approval từ người khác.
- Tầng và thư mục theo [ARCHITECTURE](02_ARCHITECTURE.md); Domain không phụ thuộc Avalonia, HTTP hoặc file.
- Mỗi class chính có file cùng tên; namespace theo thư mục. View dùng `.axaml`/`.axaml.cs`, ViewModel có hậu tố `ViewModel`, interface bắt đầu bằng `I`.
- Command chia theo chức năng trong `Application/Commands`. Partial nhóm một class theo chức năng; tách class khi có trách nhiệm độc lập, không tạo abstraction rỗng.
- `MoleculeCanvas` tự vẽ bằng C#, không cần XAML riêng. Canvas giữ input/preview, ViewModel điều phối, command sửa dữ liệu, renderer chỉ vẽ.
- Tên rõ nghĩa, comment giải thích quyết định khó. Theo `.editorconfig`; chỉ format phần liên quan.

## Dữ liệu và thao tác

- Mọi chỉnh sửa tài liệu đi qua command. Một hành động người dùng ghi một lần Undo; preview và lựa chọn không sửa tài liệu. Lỗi phải khôi phục dữ liệu và không thêm lịch sử.
- Giữ ID khi sửa Atom/Bond; khi paste tạo ID mới và remap metadata. Chọn/kéo Molecule theo graph liên thông, không dựa vào container.
- Thêm metadata phải cập nhật cùng lúc validation, clone, copy/paste, xóa, JSON và mặc định file cũ.
- Nhãn H, isotope, charge, electron, Group, Ring và lập thể gắn vào đối tượng tương ứng. Free text dành cho chú thích độc lập.
- Preview và commit dùng chung hình học Domain; render canvas/xuất hình dùng chung quy tắc ở desktop.
- Phân biệt Bond order, style, kind và nhãn lập thể. Không suy luận CIP, 3D hay tính đúng hóa học từ lựa chọn cách vẽ.
- Thay nguyên tố giữ ID/vị trí/charge/Bond, reset notation đặc thù và bung Group bị ảnh hưởng. Thao tác không đổi phải được bỏ qua trước khi tạo lịch sử.
- Sau đặt Bond/Ring/Group/sơ đồ thường về Chỉnh sửa; Shift giữ công cụ, Atom vùng trống cho đặt tiếp. Command lỗi giữ công cụ để sửa.
- `DiagramAnchor` bám theo ID và hệ trục Bond. `DocumentSession` đồng bộ/xóa điểm bám hỏng trong cùng transaction; copy phải remap cả Bond tham chiếu.
- Nguồn PubChem chỉ đi theo tập Atom đầy đủ. HTTP/gợi ý qua interface; hủy và phản hồi cũ không được ghi đè truy vấn mới.
- Lưu/khôi phục dùng snapshot/revision; zoom, fit và xuất không tạo Undo hoặc dirty state.

## Giao diện và kiểm tra

- Dùng token/style trong `Themes` theo [UI_GUIDELINES](04_UI_GUIDELINES.md). Tiếng Việt cho thao tác, giữ thuật ngữ hóa học.
- Form nằm cạnh canvas, có cuộn và Áp dụng cố định; tùy chọn tự xuống dòng. Bố cục không được sửa tọa độ tài liệu.
- Tham khảo nguồn hóa học có thẩm quyền khi thêm quy ước chuyên ngành; ghi rõ giới hạn của tính năng.
- Sau đổi chức năng, build và kiểm tra hành vi phù hợp. Thay UI cần xem cửa sổ thật ở các kích thước quy định.
- **Trao đổi trước khi thêm test; chỉ thêm phần cần thiết. Không tự thêm project test, package, commit/push hoặc đổi cấu hình ngoài phạm vi được yêu cầu.**

## Quy chuẩn tài liệu

- `README.md` ở gốc: giới thiệu sản phẩm, tải app, sử dụng và bản vẽ mẫu. Kiến trúc, học code và quy trình build/phát hành giữ trong `docs/`, không đưa vào luồng giới thiệu cho người dùng.
- `docs/` giữ 6 tài liệu nền theo thứ tự `00_LEARNING_GUIDE`, `01_CAPABILITIES`, `02_ARCHITECTURE`, `03_CODE_RULES`, `04_UI_GUIDELINES`, `05_AI_WORKFLOW`. `AGENTS.md` ở gốc trỏ tới quy trình để agent dùng lại; không chép lại nội dung thành nhiều bản.
- `docs/guides/` giữ hướng dẫn tính năng, đánh số riêng từ `01` đến `05` theo thứ tự vẽ, lưu/xuất, PubChem, thư viện bài giảng và phát hành. File dùng dạng `NN_UPPER_SNAKE_CASE.md`, thư mục chữ thường, tiêu đề tiếng Việt.
- Một nội dung có một nơi chính; dùng liên kết thay vì chép lại. Tách rõ đã có, giới hạn và định hướng.
- Cập nhật tài liệu liên quan khi hành vi đổi. Không nối thêm nhật ký bàn giao, số lượng kiểm tra hoặc bài học dài sau mỗi lần sửa; việc học diễn ra qua chat.
- Nguồn và cách dựng mẫu nằm cạnh mẫu trong `examples/`. Đổi tên/di chuyển tài liệu phải sửa và kiểm tra liên kết.
