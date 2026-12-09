# 04 Quy chuẩn giao diện

Áp dụng cho editor, dialog và tooltip. Kích thước tính bằng DIP; dùng tài nguyên chung, không đặt màu/kích thước riêng trong từng View.

## Nguồn và kích thước

[DesignTokens](../Themes/DesignTokens.axaml) giữ giá trị; [Controls](../Themes/Controls.axaml) giữ style; [MainWindow](../Views/MainWindow.axaml) bố trí control. `MainWindow.Interface.cs` điều phối hiển thị theo lựa chọn.

Các form Atom/Bond/sơ đồ ở `Views/Inspectors`; mỗi form giữ nội dung đang nhập và phần Áp dụng cố định. Khi cập nhật trạng thái không thay đối tượng, giữ bản nhập; sau Undo chọn lại đối tượng để đọc dữ liệu đã khôi phục.

| Thành phần | Giá trị |
| --- | --- |
| Control / ô chữ tối thiểu | Cao 32; ô nhiều dòng có thể cao hơn |
| Công cụ cột trái / icon | Vùng bấm 40×40 / icon 20 |
| Nút icon thường / icon | 32×32 / icon 16 |
| Cột công cụ / thanh file / trạng thái | 56 / 48 / 32 |
| Thanh tùy chọn | Cao tối thiểu 48; padding 12 ngang, 8 dọc; được xuống dòng |
| Thông báo thao tác | Lề 12, padding 12 ngang/8 dọc, vùng chữ cao tối đa 128 rồi cuộn |
| Inspector / tiêu đề | Rộng 288 / cao 64 |
| Bo góc control / popup | 6 / 8 |
| Group tile / Ring tile / thumbnail Ring | 204×56 / 204×112 / 160×56 |
| Tooltip / hình minh họa | Rộng 280 / cao 112 |
| Ô góc xoay | Rộng 128 để đủ chỗ chữ sau spinner |
| Checkbox / khoảng cách tới nhãn | Vùng bấm cao tối thiểu 32 / cách ô tick 8 |

Lưới khoảng cách 4: ưu tiên 4/8/12/16/20/24. Label cách field 4, các field cách 12, các phần cách 20; lề form 16. Căn bằng Grid/StackPanel và alignment, không dùng margin âm/khoảng trắng để bù lệch. Giữ `UseLayoutRounding`.

## Màu, chữ và ngôn ngữ

- Dùng `Brush.Surface/Chrome/Canvas/Grid`, `Text/TextSecondary/TextMuted`, `Accent/Selection/Danger` đúng vai trò. Màu nguyên tố thuộc renderer.
- Font Inter: nội dung 13, control/label 12, caption 11, tên app 16, tiêu đề inspector 14. Tiêu đề/hành động chính semibold; nội dung normal.
- Công cụ đang chọn và hành động chính dùng Accent đậm/OnAccent; tile nguyên tố/thư viện dùng Selection và viền Accent. Hover/pressed/disabled/focus dùng style chung.
- Thao tác bằng tiếng Việt; giữ Atom, Bond, Ring, Group, Molecule, Chair, projection và thuật ngữ hóa học. Không đổi khóa enum/JSON hoặc nội dung bản vẽ của người dùng.

## Style và tương tác

| Vai trò | Classes |
| --- | --- |
| Nút thường / chính / phụ có viền | `command` / `command primary` / `command outlined` |
| Menu / icon / icon nhỏ / xóa | `command menuItem` / `command icon` / `command smallIcon` / `command danger` |
| Lựa chọn / công cụ / nguyên tố | `choice` / `choice tool` / `choice element` |
| Ô nhập / nhiều dòng | `field` / `field multiline` |
| Label / tiêu đề phần / chú thích | `fieldLabel` / `sectionTitle` / `caption` |

- Selector phải có phạm vi, ví dụ `Button.command`; không đổi mọi Button làm ảnh hưởng spinner/template con.
- Icon dùng `Icon.*`/StreamGeometry, có tooltip và `AutomationProperties.Name`. Ký hiệu C/O/Me giữ dạng chữ.
- Lưu đậm khi dirty; tên tệp có `*`. Tra cứu đậm trước kết quả; sau có preview, Thêm vào bản vẽ là hành động chính. Menu mở dùng `menuOpen`.
- Tooltip có hình dùng `ChemistryHelpCard`, trễ 650 ms; ví dụ độc lập, dựng khi hiển thị bằng cùng renderer, không sửa document.
- Hover làm nổi đúng phạm vi của thao tác sắp thực hiện: Atom/nhóm gắn liền, vùng đã chọn hoặc phần graph liên thông. Click và hover dùng chung hit-test, kể cả điểm điều khiển mũi tên. Giữ Shift/Ctrl/Cmd phải phản ánh đúng thao tác chọn thêm. Lời nhắc ở thanh dưới theo vị trí chuột; rời canvas thì trở về hướng dẫn công cụ.
- Phản hồi canvas dùng `Brush.Accent`: hover 45%, đã chọn/Atom chờ nối Bond 85%. Atom có khung bo góc ôm đủ nhãn, nhỏ nhất 18×18 DIP; các Atom được chọn liên thông có một khung ngoài, cách bản vẽ 12 DIP. Mảnh rời hoặc phần chọn không liền nhau có khung riêng. Nét 1,25 DIP, bo góc 4 DIP và khoảng đệm giữ kích thước màn hình khi zoom; không tô halo, vẽ vòng tròn lớn hoặc đổi màu nét hóa học. Khung theo vị trí preview khi kéo.
- `StatusMessage` hiển thị trong dải thông báo ở mép trên canvas, có xuống dòng, cuộn và nút đóng. Dải này không làm đổi kích thước hoặc gốc tọa độ canvas khi xuất hiện, không đè inspector. Hover không ghi đè kết quả thao tác; đóng thông báo không đổi document hoặc lịch sử.

## Bố cục theo ngữ cảnh

- Tùy chọn dùng WrapPanel, chỉ hiện nhóm liên quan. Inspector ở cột riêng, mỗi lần một form; nội dung cuộn, Áp dụng cố định.
- Chỉ hiện trường phù hợp: H thủ công, query label, đảo hướng phối trí, hoặc độ cong/điểm bám cơ chế. Giữ lựa chọn trong vùng nhìn bằng viewport, không đổi tọa độ document.
- Header giữ Lưu/Tra cứu/Tệp/Sắp xếp/Xuất; text dài rút gọn và có tooltip đầy đủ.
- Xuất: mặc định 800×560, nhỏ nhất 640×440; cột thiết lập 192 có cuộn, nút dưới luôn hiện. Ô caro chỉ ở preview; khóa ghi khi dữ liệu không hợp lệ hoặc đang lưu.
- Kiểu bản vẽ nằm trong Tệp; dialog 720×600, tối thiểu 600×480. Cột thiết lập 224 có cuộn, preview ở phải, Hủy/Áp dụng cố định ở chân. Cho xem mẫu hoặc tài liệu hiện tại; giá trị không hợp lệ khóa Áp dụng. Màu/font của bản vẽ nằm trong `Rendering/Styles/DrawingStyle`, độc lập với font/màu giao diện.
- Tra cứu: danh sách gợi ý và preview có vùng cuộn; Thêm vào bản vẽ ở chân. Khi đổi truy vấn, vô hiệu hóa kết quả cũ; khi tìm vẫn cho sửa/dừng.
- Phím lưu dùng được trong ô nhập; shortcut vẽ/copy/undo nhường ô văn bản đang focus. Hủy lưu/đóng phải giữ bản vẽ.

## Kiểm tra khi thay UI

Build rồi xem cửa sổ thật ở **800×500, 1100×720, 1440×720**, gồm không chọn/chọn Atom/Bond/mũi tên và công cụ nhiều tùy chọn. Kiểm tra không chồng control, form cuộn được, Apply hiện, đủ phần chữ trong NumericUpDown, trạng thái/tooltip/phím tắt và lịch sử không đổi do layout.

Kiểm tra phản hồi thay C bằng O, kéo Atom/vùng chọn/cả chất, mảnh rời trong cùng container, Shift, Esc và pan/zoom. Thông báo dài vẫn đọc được, đóng được, không làm bản vẽ nhảy vị trí; hover/đóng thông báo không thay revision, dirty state hoặc Undo.

Dialog Xuất thử ở 640×440/800×560/1000×680; Tra cứu ở 640×440/760×520/900×620. Nếu môi trường không chạy được native, ghi rõ phần chưa xác nhận; tuân thủ [quy tắc test](03_CODE_RULES.md).

Dialog Kiểu bản vẽ thử ở 600×480/720×600/900×680: form cuộn được, Hủy/Áp dụng luôn hiện, chữ/nét đổi trong preview; Hủy không áp dụng. Kiểm tra preset và tùy chỉnh, lưới chỉ trên canvas, font đo và font xuất đồng nhất.

Thư viện bài giảng: mặc định 940×650, tối thiểu 760×520; danh sách trái 240 DIP, preview và thông tin ở phải. Form cuộn độc lập, hành động Mở/Đóng luôn ở chân. Cập nhật ghi rõ lấy từ bản vẽ hiện tại; cập nhật/xóa có xác nhận. Khi mất kết nối, hiển thị thông báo và vẫn cho đóng dialog.
