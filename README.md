# ChemSketch

**Trình soạn thảo cấu trúc hóa học 2D dành cho học tập và giảng dạy.**

Vẽ phân tử, biểu diễn lập thể, dựng sơ đồ phản ứng và minh họa chuyển electron trong một ứng dụng desktop viết bằng C#/.NET và Avalonia UI. Có thể tra tên chất từ PubChem, chỉnh sửa cấu trúc rồi xuất hình để đưa vào bài học hoặc tài liệu.

**C# · .NET 10 · Avalonia UI 12.1.6 · PNG/SVG · PubChem**

![Giao diện ChemSketch với mẫu SN2, mũi tên cơ chế và bảng chỉnh độ cong](ChemSketch/docs/images/editor.png)

*Ảnh chụp ứng dụng đang chạy; mẫu cơ chế trong hình có thể mở và chỉnh sửa từ thư mục [`examples/Mechanisms`](examples/Mechanisms).*

[Chạy ứng dụng](#chạy-ứng-dụng) · [Tính năng](#tính-năng) · [Bản vẽ mẫu](#bản-vẽ-mẫu) · [Kiến trúc](#kiến-trúc) · [Học code](#đọc-và-học-code)

## Tính năng

| Nhóm | Có thể làm gì? |
| --- | --- |
| **Vẽ cấu trúc** | Đặt và thay nguyên tố ngay trên Atom; nối Bond đơn, đôi, ba hoặc aromatic; dùng công thức khung và bật/tắt nhãn C theo vị trí. |
| **Nhãn hóa học** | Chỉnh Formal charge, isotope, H, Lone pairs, electron độc thân, Partial charge và nhãn nhóm R. |
| **Lập thể và hình chiếu** | Nêm đặc/đứt, nét lượn; nhãn R/S, E/Z; Fischer, Newman, Sawhorse và Haworth. |
| **Ring và Group** | Thư viện 12 mẫu vòng, gồm Chair A/B, Boat và các cấu dạng vòng khác; 54 mẫu Group có tìm kiếm, gắn vào cấu trúc và bung/thu gọn. |
| **Sơ đồ phản ứng** | Mũi tên thuận/cân bằng, reagents, điều kiện, văn bản và dấu cộng; căn chỉnh nhiều chất hoặc xếp thành hàng phản ứng. |
| **Cơ chế** | Mũi tên cong đầu đầy 2e⁻ và fishhook 1e⁻; kéo chỉnh độ cong, bám Atom/Bond và đi theo cấu trúc khi di chuyển hoặc xoay. |
| **Tra cứu PubChem** | Nhập tên hoặc CID, xem gợi ý và preview, rồi đưa cấu trúc vào bản vẽ; giữ thông tin nguồn khi lưu. Không cần API key. |
| **Chỉnh sửa** | Quét chọn, kéo cả Molecule, xoay, copy/paste và Undo/Redo; pan/zoom bằng chuột hoặc trackpad. |
| **Lưu và xuất** | Lưu/mở JSON, bản nháp khôi phục định kỳ; xem trước PNG/SVG, nền trắng/trong suốt, xuất toàn bản vẽ hoặc phần chọn, sao chép hình. |
| **Hướng dẫn** | Giao diện tiếng Việt, giữ thuật ngữ hóa học; tooltip có hình minh họa cho các lựa chọn chuyên ngành. |

Chi tiết và giới hạn của từng phần nằm trong [phạm vi chức năng](ChemSketch/docs/CAPABILITIES.md).

## Chạy ứng dụng

### Yêu cầu

- **.NET 10 SDK**. Kiểm tra bằng `dotnet --version`.
- Internet cho lần khôi phục NuGet đầu tiên và khi tra PubChem. Các thao tác vẽ, lưu và xuất hình chạy trên máy.
- Môi trường phát triển và các lượt kiểm tra giao diện hiện tại dùng **macOS**. Windows/Linux chưa được xác nhận trong đợt bàn giao này.

### Từ source

```bash
git clone https://github.com/Tienluat123/ChemSketch.git
cd ChemSketch
dotnet restore ChemSketch.slnx
dotnet build ChemSketch.slnx
dotnet run --project ChemSketch/ChemSketch.csproj
```

Chạy các lệnh trên từ **thư mục gốc repository**, nơi có `ChemSketch.slnx`. Nếu đã tải source vào thư mục khác, mở terminal tại thư mục đó và bắt đầu từ lệnh `dotnet restore`.

Repository hiện cung cấp source; chưa có bộ cài desktop đóng gói sẵn.

### Thử trong vài phút

1. Mở **Tệp → Mở…**, chọn [`examples/Mechanisms/SN2.json`](examples/Mechanisms/SN2.json), rồi nhấn **Home** để vừa khung.
2. Chọn đường cong và kéo nút hình thoi để uốn. Kéo hai nút tròn để đổi đầu mút hoặc điểm bám.
3. Chuyển về **Chỉnh sửa**, giữ và kéo một cạnh Bond để di chuyển cả chất. Nhấp đúp Atom/Bond để chọn Molecule, rồi thử xoay hoặc sao chép.
4. Mở **Tra cứu**, nhập `aspirin` hoặc CID `2244`, xem preview và chọn **Thêm vào bản vẽ**. Có thể thử một số tên Việt như `axit axetic` hoặc `cafein`.
5. Bấm **Xuất…** để xem trước PNG/SVG; dùng **Tệp → Lưu thành…** để giữ một bản thực hành riêng.

## Thao tác nhanh

Các phím vẽ áp dụng khi đang thao tác trên canvas; ô nhập văn bản giữ hành vi gõ thông thường.

| Thao tác | Phím hoặc cử chỉ |
| --- | --- |
| Chỉnh sửa / Atom / Bond / Ring / Sơ đồ | `V` / `A` / `B` / `R` / `T` |
| Chọn nhanh C / O / N | `C` / `O` / `N` |
| Tiếp tục dùng công cụ sau khi đặt | Giữ `Shift` khi thả/click cuối |
| Di chuyển cả Molecule | Kéo cạnh Bond hoặc bên trong vòng; nhấp đúp để chọn cả chất |
| Quét chọn / thêm bớt Atom | Kéo vùng trống / `Shift` + click |
| Di chuyển khung nhìn | Vuốt hai ngón trên trackpad, hoặc giữ `Space` và kéo |
| Zoom | Chụm/tách hai ngón, hoặc `Ctrl/Cmd` + cuộn |
| Vừa khung bản vẽ | `Home` hoặc nút bốn góc cạnh mức zoom |
| Sao chép / dán | `Ctrl/Cmd+C` / `Ctrl/Cmd+V` |
| Hoàn tác / làm lại | `Ctrl/Cmd+Z` / `Ctrl/Cmd+Shift+Z` |
| Lưu / lưu thành | `Ctrl/Cmd+S` / `Ctrl/Cmd+Shift+S` |
| Hủy thao tác đang kéo | `Esc` |

Xem [hướng dẫn workflow](ChemSketch/docs/WORKFLOWS.md) và [vẽ cơ chế](ChemSketch/docs/MECHANISMS.md) để biết cách lưu, khôi phục, xuất và chỉnh điểm bám.

## Bản vẽ mẫu

Mỗi mẫu có JSON chỉnh sửa được, PNG và SVG xuất từ renderer của ứng dụng.

| Mẫu | Nội dung | Tệp |
| --- | --- | --- |
| **Cơ chế SN2** | OH⁻ + CH₃Br → CH₃OH + Br⁻; hai mũi tên chuyển cặp electron có điểm bám. | [JSON](examples/Mechanisms/SN2.json) · [PNG](examples/Mechanisms/SN2.png) · [SVG](examples/Mechanisms/SN2.svg) · [Giải thích](examples/Mechanisms/README.md) |
| **HSGQG Hóa 2025–2026, Câu III** | Các chuyển hóa của quinidine và xúc tác squaramide; 7 cấu trúc, nhãn lập thể, reagents và điều kiện. | [JSON](examples/HSGQG-2025-2026-Quinidine/HSGQG-Cau-III-Quinidine.json) · [PNG](examples/HSGQG-2025-2026-Quinidine/HSGQG-Cau-III-Quinidine.png) · [SVG](examples/HSGQG-2025-2026-Quinidine/HSGQG-Cau-III-Quinidine.svg) · [Nguồn và đối chiếu](examples/HSGQG-2025-2026-Quinidine/README.md) |

<details>
<summary>Xem bản xuất sơ đồ HSGQG</summary>

![Sơ đồ chuyển hóa quinidine và squaramide dựng lại trong ChemSketch](examples/HSGQG-2025-2026-Quinidine/HSGQG-Cau-III-Quinidine.png)

</details>

## Kiến trúc

Đồ án chia thành bốn project để tách dữ liệu hóa học, thao tác chỉnh sửa, dịch vụ lưu/tra cứu và giao diện.

```text
ChemSketch.slnx
├── ChemSketch/                     Ứng dụng desktop Avalonia
│   ├── Views/                      Cửa sổ, dialog và xử lý sự kiện
│   ├── ViewModels/                 Trạng thái công cụ, lựa chọn và gọi command
│   ├── Controls/                   Canvas, thao tác chuột và preview
│   ├── Input/                      Hit-test và chọn vị trí đặt
│   ├── Rendering/                  Vẽ Atom/Bond, nhãn, hình chiếu và cơ chế
│   ├── Export/                     Tạo PNG/SVG bằng renderer chung
│   ├── Themes/                     Token và style giao diện
│   └── docs/                       Kiến trúc, quy tắc và hướng dẫn học
├── src/
│   ├── ChemSketch.Domain/          Graph hóa học, metadata và hình học
│   ├── ChemSketch.Application/     Command, DocumentSession, Undo/Redo và hợp đồng dịch vụ
│   └── ChemSketch.Infrastructure/  JSON, file, khôi phục và PubChem HTTP
└── examples/                       Bản vẽ thực hành và hình xuất
```

Một thao tác chỉnh sửa đi qua luồng sau:

```mermaid
flowchart LR
    Input["View / Canvas"] --> VM["ViewModel"]
    VM --> Session["DocumentSession"]
    Session --> Command["Command"]
    Command --> Data["Domain model"]
    Data --> Render["Renderer"]
    Render --> Input
```

- **Graph theo ID:** Atom và Bond có ID ổn định; Ring, Group, nhãn và điểm bám tham chiếu vào graph.
- **Một thao tác, một lần Undo:** `DocumentSession` chụp trạng thái trước command và khôi phục nếu command thất bại. Preview khi kéo không sửa tài liệu thật.
- **Hình học dùng chung:** preview và command dùng cùng dữ liệu hình học; canvas và bản xuất dùng chung renderer.
- **Copy có remap:** bản dán tạo ID mới cho cấu trúc và metadata liên quan, giữ các điểm bám thuộc phần được sao chép.
- **Lưu tương thích:** JSON hiện ghi bản 4, đọc các bản 1/2/3/4; có snapshot/revision cho lưu và khôi phục.
- **Tra cứu có nguồn:** PubChem được truy cập qua hợp đồng dịch vụ; bản nhập giữ CID, tên và nguồn khởi tạo. Debounce, hủy yêu cầu và kiểm tra phản hồi cũ giúp tránh nhập nhầm kết quả.

Xem thêm [kiến trúc](ChemSketch/docs/ARCHITECTURE.md), [quy tắc code](ChemSketch/docs/CODE_RULES.md) và [tích hợp PubChem](ChemSketch/docs/PUBCHEM_LOOKUP.md).

## Đọc và học code

Bắt đầu bằng dữ liệu và một thao tác nhỏ, rồi mới đi vào canvas:

1. [`Program.cs`](ChemSketch/Program.cs) → [`App.axaml.cs`](ChemSketch/App.axaml.cs): ứng dụng khởi động và mở cửa sổ như thế nào.
2. [`Point2D.cs`](src/ChemSketch.Domain/Geometry/Point2D.cs) → [`Atom.cs`](src/ChemSketch.Domain/Chemistry/Atom.cs) → [`Bond.cs`](src/ChemSketch.Domain/Chemistry/Bond.cs) → [`Molecule.cs`](src/ChemSketch.Domain/Chemistry/Molecule.cs): cấu trúc dữ liệu và quan hệ theo ID.
3. [`AddAtomCommand.cs`](src/ChemSketch.Application/Commands/Atoms/AddAtomCommand.cs) → [`DocumentSession.cs`](src/ChemSketch.Application/Documents/DocumentSession.cs): thêm một Atom và hoàn tác.
4. [`MainWindowViewModel.cs`](ChemSketch/ViewModels/MainWindowViewModel.cs) → [`MainWindow.axaml`](ChemSketch/Views/MainWindow.axaml): công cụ và sự kiện từ giao diện.
5. [`MoleculeCanvas.cs`](ChemSketch/Controls/MoleculeCanvas.cs) → [`MoleculeRenderer.cs`](ChemSketch/Rendering/MoleculeRenderer.cs): tọa độ, input, preview và vẽ lại.

[**LEARNING_GUIDE.md**](ChemSketch/docs/LEARNING_GUIDE.md) có bản đồ file, giải thích các partial và luồng đầy đủ cho từng tính năng.

| Tài liệu | Nội dung |
| --- | --- |
| [CAPABILITIES](ChemSketch/docs/CAPABILITIES.md) | Chức năng hiện có, giới hạn và ghi nhận kiểm tra |
| [UI_GUIDELINES](ChemSketch/docs/UI_GUIDELINES.md) | Màu, kích thước, trạng thái và bố cục giao diện |
| [GROUP_LIBRARY](ChemSketch/docs/GROUP_LIBRARY.md) | Thư viện Group và điểm gắn |
| [RING_LIBRARY](ChemSketch/docs/RING_LIBRARY.md) | Mẫu Ring, ghép vòng và cấu dạng |
| [MECHANISMS](ChemSketch/docs/MECHANISMS.md) | Mũi tên electron, điểm bám và hình học đường cong |
| [WORKFLOWS](ChemSketch/docs/WORKFLOWS.md) | Lưu, khôi phục, xuất hình và sắp xếp |
| [PUBCHEM_LOOKUP](ChemSketch/docs/PUBCHEM_LOOKUP.md) | Tra tên/CID, gợi ý và metadata nguồn |

## Trạng thái và hướng phát triển

ChemSketch là đồ án đang phát triển. Các lượt kiểm tra dữ liệu, tương tác và bố cục được ghi trong tài liệu chức năng; repository hiện chưa có project test tự động thường trực hoặc pipeline CI.

Các nhãn R/S và E/Z do người vẽ chỉ định; app chưa tự tính cấu hình theo CIP. Mũi tên cơ chế biểu diễn chuyển electron do người dùng vẽ, chưa tự thay đổi liên kết hay suy luận sản phẩm. Tra cứu PubChem là tích hợp dữ liệu, chưa có mô hình AI sinh cấu trúc từ mô tả tự do.

Hướng tiếp theo là rà soát cách tổ chức code, học và giải thích từng luồng; sau đó mở rộng công cụ orbital và trình bày cơ chế theo bước. Chi tiết quy ước hóa học và nguồn tham khảo nằm trong các tài liệu tính năng tương ứng.
