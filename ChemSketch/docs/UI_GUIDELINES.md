# Quy chuẩn giao diện ChemSketch

Đây là bộ quy chuẩn dùng cho cửa sổ editor và hộp thoại của đồ án. Khi thêm chức năng, dùng lại các thành phần này trước khi tạo kiểu mới. Kích thước dưới đây là đơn vị layout của Avalonia (DIP), không phải pixel vật lý trên màn hình Retina.

## Nguồn dùng chung

| File | Trách nhiệm |
| --- | --- |
| `../Themes/DesignTokens.axaml` | Màu theo vai trò, kích thước, font, padding, bo góc và hình icon |
| `../Themes/Controls.axaml` | Kiểu nút, lựa chọn, ô nhập và trạng thái tương tác |
| `../App.axaml` | Nạp token, FluentTheme và style cho toàn ứng dụng |
| `../Views/MainWindow.axaml` | Bố cục và nội dung của editor |
| `../Views/MainWindow.Interface.cs` | Hiện/ẩn trường phụ thuộc, tiêu đề bảng thuộc tính và giữ đối tượng đang chọn trong vùng nhìn |

Token là giá trị có tên dùng lại được. Ví dụ `Size.Control` quy định chiều cao chung; sửa token sẽ cập nhật các control dùng nó. Style gom nhiều thuộc tính của một loại thành phần, còn View chỉ chọn class và bố trí nội dung.

## Kích thước và căn chỉnh

| Thành phần | Quy chuẩn |
| --- | --- |
| Nút lệnh, dropdown, ô số | Cao 32 (`Size.Control`) |
| Ô nhập chữ | Cao tối thiểu 32; nhiều dòng được tăng chiều cao |
| Nút công cụ cột trái | Vùng bấm 40 × 40; icon 20 |
| Icon trong thanh lệnh | 16; nút icon 32 × 32 |
| Cột công cụ | Rộng 56; nút nằm giữa, lề ngang 8 |
| Thanh file | Cao 48 |
| Thanh tùy chọn | Cao tối thiểu 48; padding ngang 12, dọc 8; được xuống dòng |
| Dòng trạng thái | Cao 32 |
| Bảng thuộc tính | Rộng 288; phần tiêu đề cao 64 |
| Bo góc | Control 6; popup 8 |

Dùng lưới khoảng cách 4: các giá trị thông thường là 4, 8, 12, 16, 20 và 24. Label cách ô nhập 4; các trường cách nhau 12; các phần trong form cách nhau 20. Nội dung bảng thuộc tính có lề 16. Đường phân cách dày 1 là ngoại lệ có chủ đích.

Căn giữa nội dung nút theo cả hai chiều, căn giữa theo chiều dọc các control cùng hàng. Các cột form dùng Grid chung và khoảng cách 12, không bù lệch bằng margin âm hoặc khoảng trắng trong text. Bật `UseLayoutRounding` để đường viền và vị trí control ổn định khi render.

NumericUpDown phải dành đủ chỗ cho phần chữ sau hai nút tăng/giảm. Ô góc xoay rộng 128 để hiện các giá trị như 47,5 hoặc 360; không chỉ kiểm tra chiều rộng tổng của control.

Thư viện Group dùng ô lựa chọn 204 × 56 (`Size.GroupTileWidth/Height`), hai dòng alias/tên và hai cột trong popup. Đây là thành phần thư viện, khác nút thao tác cao 32. Ô tìm kiếm, bộ lọc và phần kết quả cuộn độc lập để popup dùng được ở cửa sổ 800 × 500.

Thư viện Ring dùng ô 204 × 112 (`Size.RingTileWidth/Height`), thumbnail 160 × 56, tên và mô tả số Atom. Popup giữ hai cột, có tìm kiếm/bộ lọc và vùng cuộn 240. Thumbnail lấy hình học từ Domain và renderer chung, không dùng ảnh minh họa tách khỏi mẫu thực tế.

## Màu và chữ

- Dùng `Brush.Surface` cho form, `Brush.Chrome` cho cột công cụ, `Brush.Canvas` và `Brush.Grid` cho nền vẽ.
- Dùng `Brush.Text`, `Brush.TextSecondary`, `Brush.TextMuted` theo thứ bậc thông tin. Không dùng màu disabled cho hướng dẫn vẫn cần đọc.
- `Brush.Accent` là màu nhấn chính; `Brush.Selection` đánh dấu lựa chọn; `Brush.Danger` dành cho thao tác xóa/bỏ thay đổi.
- Không khai báo mã màu riêng trong View. Màu nhãn nguyên tố và nét hóa học thuộc renderer; chúng có ý nghĩa riêng với bản vẽ.
- Font dùng chung là Inter qua cấu hình App: nội dung/ô nhập 13, control/label 12, chú thích 11, tên ứng dụng 16. Tiêu đề nhóm dùng semibold; tiêu đề bảng thuộc tính 14. Nút lệnh và label dùng medium, hành động chính dùng semibold; nội dung nhập và lời giải thích giữ normal.
- Bộ hiện tại dùng giao diện sáng. Thêm giao diện tối phải cung cấp đủ token và kiểm tra lại trạng thái, không chỉ đổi màu nền.

## Ngôn ngữ hiển thị

- Phần thao tác thông thường dùng tiếng Việt: Mở, Lưu, Hoàn tác, Làm lại, Sao chép, Dán, Xóa, Áp dụng, Hủy. Hướng dẫn, tooltip, tên truy cập và thông báo thao tác cũng dùng tiếng Việt.
- Giữ thuật ngữ hóa học tiếng Anh: Atom, Bond, Ring, Molecule, Chair A/B, Boat, Twist boat, axial/equatorial, Up/Down, Fischer, Newman, Haworth, Formal charge, Lone pairs và Partial charge. Giữ ký hiệu nguyên tố, nhóm viết tắt và nhãn R/S, E/Z, cis/trans.
- Ghép thành nhãn tự nhiên như “Thuộc tính Atom”, “Lật Chair”, “Sao chép Molecule”. Không buộc dịch mọi thuật ngữ hoặc viết toàn bộ hướng dẫn bằng tiếng Anh.
- Quy ước này áp dụng trực tiếp cho giao diện hiện tại; không cần công tắc đổi ngôn ngữ. Chuỗi hiển thị không được thay khóa JSON, tên enum, Tag hoặc ID. Nội dung bản vẽ người dùng đã nhập không tự dịch. Chi tiết lỗi kỹ thuật từ thư viện/tầng dữ liệu có thể giữ nguyên để chẩn đoán, sau thông báo thao tác bằng tiếng Việt.

## Thành phần và trạng thái

| Thành phần | Classes |
| --- | --- |
| Nút lệnh | `command` |
| Hành động chính, ví dụ Lưu khi có thay đổi / Áp dụng | `command primary` |
| Hành động phụ cần thấy rõ vùng bấm, mở thư viện | `command outlined` |
| Lệnh trong menu, căn trái | `command menuItem` |
| Nút chỉ có icon | `command icon` |
| Nút icon nhỏ ở dòng trạng thái | `command smallIcon` |
| Thao tác xóa/bỏ thay đổi | `command danger` hoặc `command icon danger` |
| Lựa chọn bật/tắt | `choice` |
| Công cụ cột trái | `choice tool` |
| Nguyên tố trên thanh / trong popup | `choice element` / `choice paletteElement` |
| Ô chữ, dropdown, ô số, checkbox | `field` |
| Ô chữ nhiều dòng | `field multiline` |
| Label / tiêu đề nhóm / chú thích | `fieldLabel` / `sectionTitle` / `caption` |

Các class dùng chung xử lý normal, hover, pressed, checked, disabled và focus bàn phím. Chỉ thêm style có phạm vi rõ, ví dụ `Button.command`; tránh đổi mọi `Button` khiến nút con bên trong NumericUpDown bị ảnh hưởng.

Nút icon dùng `StreamGeometry` từ `Icon.*`, có tooltip và `AutomationProperties.Name` mô tả hành động. Chữ C/O/Me là ký hiệu hóa học, được giữ dưới dạng chữ. Không dùng emoji hoặc ký tự hệ thống để thay icon giao diện.

## Phân cấp và điểm nhấn

- Giữ nguyên bảng màu xanh hiện có. Dùng sắc đậm của `Brush.Accent` cho công cụ cột trái đang chọn và hành động chính; chữ/icon trên nền đậm dùng `Brush.OnAccent`.
- Element và ô thư viện đang chọn giữ nền nhạt `Brush.Selection` với viền Accent để hình hóa học và dòng mô tả vẫn dễ đọc. Mục trong danh sách gợi ý dùng cùng cách nhấn này.
- Nút mở Ring/Group/Cấu trúc và Tra cứu dùng viền mảnh, chữ Accent. Các menu Tệp/Sắp xếp có chevron; khi mở, class `menuOpen` giữ nền nhạt và viền Accent. Thao tác bấm và đổi selection vẫn dùng các handler cũ.
- Nút Lưu chuyển từ `outlined` sang `primary` khi tài liệu có thay đổi; tên tệp chưa lưu cũng đậm màu hơn và giữ dấu `*`. Không vô hiệu hóa thao tác lưu bản mới chỉ vì chưa sửa gì.
- Trong Tra cứu, lúc chưa có kết quả thì nút Tra cứu là primary. Khi xem được cấu trúc, Tra cứu chuyển outlined và Thêm vào bản vẽ là primary. Khi sửa truy vấn, ưu tiên quay lại Tra cứu và vô hiệu hóa kết quả cũ.
- Disabled dùng `Brush.DisabledSurface`/`Brush.DisabledText`; hover/pressed của công cụ đã chọn dùng AccentHover/AccentPressed. Chỉ sửa phần spinner bên trong `NumericUpDown.field`, không thay kích thước hay template của mọi nút tăng/giảm.
- Header dùng dấu vòng 18 trong nền nhạt 28; không thêm hình nền hoặc trang trí cạnh tranh với cấu trúc hóa học. Bảng thuộc tính có phần đầu nền Chrome, tiêu đề 14 và chân Áp dụng cố định. Hộp thoại dùng nền Surface, tooltip có padding 12 và bo góc 8.

## Bố cục theo ngữ cảnh

- Thanh tùy chọn dùng WrapPanel: từng nhóm thao tác xuống dòng cùng nhau khi thiếu chỗ. Chỉ hiện nhóm liên quan đến công cụ/đối tượng hiện tại.
- Bảng thuộc tính chiếm một cột cạnh canvas. Không đặt form nổi đè lên vùng vẽ. Mỗi thời điểm chỉ có một form atom, bond hoặc sơ đồ.
- Nội dung form cuộn độc lập; nút Apply ở chân bảng luôn nhìn thấy. Chỉ hiện nhập H thủ công khi tắt H tự động, trường query khi chọn query, đảo hướng bond khi là liên kết phối trí.
- Khi mở bảng hoặc thu nhỏ cửa sổ, giữ điểm đang chọn trong vùng nhìn bằng pan của viewport. Không sửa tọa độ tài liệu hoặc tạo bước undo cho thay đổi bố cục.
- Dòng trạng thái chứa kết quả thao tác, hướng dẫn và zoom; text dài rút gọn bằng dấu ba chấm và có tooltip đầy đủ.

## Tệp, xuất và tra cứu

- Header giữ lệnh thường dùng Lưu và Tra cứu; Tệp và Sắp xếp mở flyout theo nhóm; Xuất… mở hộp xem trước, dùng control cao 32 từ token. Tên tệp dài rút gọn và có tooltip đường dẫn.
- Hộp Xuất có cột thiết lập 192 và vùng xem trước bên phải, mặc định 800 × 560, nhỏ nhất 640 × 440. Nền ô caro chỉ xuất hiện trong preview; kích thước PNG hiển thị ở dưới. Chọn PNG/SVG thay nhãn nút Lưu và trạng thái hệ số/sao chép. Nút Lưu là primary, Sao chép là outlined, Đóng là lệnh phụ. Cột thiết lập có thể cuộn ở cửa sổ nhỏ, ba nút dưới luôn hiện.
- Phần đã chọn lấy cả chất liên thông; nếu chưa có lựa chọn, khóa mục này và giải thích cách chọn trước. Không cho lưu khi preview không hợp lệ. Hủy hộp chọn tệp giữ preview mở. Vừa khung của canvas dùng icon bốn góc ở footer và phím Home.
- Hộp tra cứu có ô tên/CID, trạng thái chờ/lỗi, vùng preview, công thức và nguồn trước nút Thêm vào bản vẽ. Khi đang tìm vẫn cho sửa tên hoặc dừng; khi đổi truy vấn phải bỏ kết quả cũ. Hủy không sửa document.
- Tên PubChem và mô tả nguồn dài có giới hạn chiều cao/ellipsis hoặc vùng cuộn và tooltip; chúng không được đẩy nút xác nhận ra ngoài cửa sổ.
- Ctrl/Cmd+S và Ctrl/Cmd+Shift+S dùng được trong ô thuộc tính; shortcut vẽ/copy/undo vẫn nhường ô nhập đang focus. Hộp thay đổi chưa lưu có Lưu, Bỏ thay đổi và Hủy; hủy hộp chọn đường dẫn cũng hủy chuyển tài liệu.
- Đã kiểm tra header và workflow trên cửa sổ thật ở 800/1100/1440; ảnh preview tra cứu dùng dữ liệu aspirin thật.

## Hướng dẫn có hình khi rê chuột

- `Controls/Help/ChemistryHelpCard` gồm tên, hình 2D và lời giải thích ngắn bằng tiếng Việt. Tooltip mở sau 650 ms; hình rộng theo thẻ 280, cao 112, lấy từ token `Size.HelpWidth`/`Size.HelpPreviewHeight`.
- Hình minh họa được tạo khi tooltip thực sự được vẽ. Dùng Domain factory/hình học và renderer hiện có; không tải ảnh từ mạng, không chụp màn hình và không tạo command trên tài liệu người dùng.
- Hướng dẫn có ở các mục Bond order/style/kind, Projection, Ring/Group và các trường thuật ngữ của Atom/Chair. Tooltip của dropdown đóng phản ánh lựa chọn hiện tại; từng mục trong danh sách cũng có hướng dẫn riêng.
- Hình của Group cho thấy cấu trúc đã bung; các nhãn R1… là nhóm thế cần thay. Giải thích phân biệt nêm, phối cảnh, R/S do người dùng đặt và cấu hình tự tính.
- Hộp Tra cứu dùng danh sách gợi ý bên trái và preview bên phải. Giữ nút Thêm vào bản vẽ dưới cùng; danh sách tự cuộn, tên dài rút gọn kèm tooltip đầy đủ. Thử ở 640 × 440, 760 × 520 và 900 × 620.

## Khi thêm hoặc sửa giao diện

1. Đặt control vào đúng vùng và chọn class dùng chung. Dùng resource cho màu/kích thước đã có; chỉ thêm token mới khi có vai trò riêng cần duy trì.
2. Giữ thay đổi dữ liệu qua ViewModel và command. `MainWindow.Interface.cs` chỉ điều phối hiển thị.
3. Build rồi kiểm tra giao diện ở 800 × 500, 1100 × 720 và 1440 × 720; kiểm tra cả trạng thái không chọn, chọn atom/bond/mũi tên và các công cụ có nhiều tùy chọn.
4. Kiểm tra không tràn thanh tùy chọn, không đè canvas, form cuộn được, Apply còn nhìn thấy; kiểm tra hover/selected/disabled/focus, tooltip và phím tắt.
5. Cập nhật tài liệu này khi chủ đích thay quy chuẩn. Trao đổi trước khi thêm test theo `CODE_RULES.md`; không tự thêm project test vào đồ án.

Đợt chuẩn hóa đã chạy cửa sổ Avalonia thật, qua 496 kiểm tra layout/trạng thái ở ba độ rộng và chín trạng thái. Chương trình kiểm tra chỉ nằm trong thư mục tạm, không phải project của solution. Việc kiểm tra này không thay thế đánh giá trực quan và thử thao tác khi thêm thành phần mới.

Đợt hoàn thiện phong cách tối giản đã qua 98 kiểm tra trên cửa sổ thật: bảy trạng thái ở 800 × 500, 1100 × 720, 1440 × 720; header không chồng, canvas còn vùng dùng được, nút Áp dụng luôn trong cửa sổ; màu selected/hover/pressed/disabled, menu mở/đóng, thư viện Ring/Group, hộp xác nhận và Tra cứu ở 640/760/900. Phân cấp Lưu/Tra cứu/Thêm vào bản vẽ được kiểm tra theo trạng thái, đồng thời xác nhận dữ liệu và lịch sử không đổi do bố cục. Chương trình kiểm tra tạm được xóa sau khi hoàn tất; chỉ giữ ảnh xem lại.

## Thuộc tính mũi tên cơ chế

Sơ đồ thêm hai lựa chọn Cặp electron (2e⁻) và Electron đơn (1e⁻), cùng checkbox Bám Atom/Bond; nhóm tùy chọn dùng WrapPanel để có thể xuống dòng. Inspector chỉ hiện Độ cong, Đảo phía cong, tình trạng hai điểm bám và Bỏ điểm bám; phần lời giải thích cuộn, Áp dụng giữ cố định. Giữ token/style hiện có. Đầu mũi tên và hình thoi là ký hiệu bản vẽ, vẽ bằng renderer; tooltip dùng hình từ cùng đường cong. Đã kiểm tra ba kích thước chuẩn bằng cửa sổ Avalonia thật với rendering Software trong harness tạm.
