# 02 Kiến trúc

Mô tả code hiện tại. Phạm vi và hướng phát triển nằm ở [CAPABILITIES](01_CAPABILITIES.md); thứ tự đọc file ở [LEARNING_GUIDE](00_LEARNING_GUIDE.md).

## Các tầng

| Project | Trách nhiệm | Không phụ trách |
| --- | --- | --- |
| `ChemSketch.Domain` | Atom/Bond, graph, metadata và hình học | Avalonia, HTTP, đọc/ghi file |
| `ChemSketch.Application` | Command, phiên tài liệu, Undo/Redo, hợp đồng dịch vụ | Control giao diện và adapter cụ thể |
| `ChemSketch.Infrastructure` | JSON, file, khôi phục và PubChem HTTP | Trạng thái công cụ trên canvas |
| `ChemSketch` | Giao diện Avalonia, input, preview, render và xuất hình | Quy tắc toàn vẹn graph |
| `ChemSketch.Api` | ASP.NET Core host, HTTP endpoint và DI của thư viện bài giảng | Control desktop và renderer |

```mermaid
flowchart TD
    Desktop["ChemSketch · Desktop"] --> Application["Application"]
    Desktop --> Infrastructure["Infrastructure"]
    Desktop --> Domain["Domain"]
    Infrastructure --> Application
    Infrastructure --> Domain
    Application --> Domain
    Api["ChemSketch.Api"] --> Application
    Api --> Infrastructure
```

`DesktopServices` lắp ghép adapter và truyền dịch vụ vào cửa sổ/ViewModel bằng constructor. API dùng DI container của ASP.NET Core. `MainWindowViewModel` phát `INotifyPropertyChanged`; XAML binding điều khiển tiêu đề, trạng thái, nút tệp và Undo/Redo. Một thao tác đồng bộ chỉ phát thông báo sau khi hoàn tất. `EditorCanvasPresenter` đồng bộ input/document sang canvas ngay; inspector được gom cập nhật trong một lượt dispatcher.

## Thư mục desktop

| Thư mục | Nội dung |
| --- | --- |
| `Views/` | XAML, sự kiện control, vòng đời cửa sổ và dialog |
| `Views/Inspectors/` | Form Atom/Bond/sơ đồ, bản nhập chưa áp dụng và tooltip; gọi ViewModel khi Áp dụng |
| `ViewModels/` | Công cụ, lựa chọn, trạng thái thao tác và gọi command |
| `Controls/` | Canvas, capture con trỏ và preview tạm |
| `Input/` | Hit-test và xác định vị trí đặt mẫu |
| `Rendering/` | Vẽ Atom/Bond, nhãn, Group, hình chiếu và cơ chế |
| `Presentation/` | Chuyển trạng thái ViewModel sang canvas tùy biến; không sửa document |
| `Export/` | Tạo PNG/SVG bằng renderer chung |
| `Themes/` | Token và style; xem [UI_GUIDELINES](04_UI_GUIDELINES.md) |

## Dữ liệu

- `ChemicalDocument` chứa các `Molecule` và `DiagramItem`.
- `Molecule` quản lý Atom, Bond cùng metadata Ring, Group, ngoặc, hình chiếu, nhóm thế và nguồn khởi tạo.
- Atom/Bond có ID ổn định; metadata tham chiếu theo ID. Mỗi Atom có tọa độ tài liệu, nguyên tố, điện tích và notation.
- `Molecule` là container; một chất khi chọn/kéo được xác định bằng các Atom liên thông qua Bond cấu trúc trong `MolecularGraph`.
- `DiagramItem` chứa chữ, dấu cộng, mũi tên phản ứng hoặc mũi tên cơ chế. `DiagramAnchor` cho đầu mũi tên bám Atom/Bond.

## Luồng chỉnh sửa

**Canvas phát yêu cầu → View gọi ViewModel → `DocumentSession.Execute` → Command sửa Domain → thông báo thay đổi → binding/presenter → Renderer.**

Khi kéo, Canvas chỉ giữ preview. Thả chuột mới thực thi một command; Esc hoặc mất capture hủy preview. Zoom/pan thuộc `CanvasViewport`, không thay dữ liệu tài liệu.

`CanvasNavigationController` giữ pointer capture của pan và quy tắc wheel/pinch; canvas giữ quyết định khi nào gesture vẽ đang hoạt động. Các inspector là UserControl riêng, không còn là các khối form trong `MainWindow.axaml`. Form giữ bản nhập chưa áp dụng qua cập nhật trạng thái; khi model/selection thay đổi, đọc lại đối tượng hiện tại từ ViewModel.

`Input/CanvasSelectionResolver` dùng chung thứ tự hit-test cho click và hover, gồm điểm điều khiển cơ chế, Atom, Bond, sơ đồ rồi Ring. `MoleculeCanvas.Feedback` xác định phạm vi sắp di chuyển từ graph/selection hiện tại và giao phần đo/vẽ khung cho `Rendering/CanvasFeedbackRenderer`. Renderer này nhóm phần chọn liên thông, đo đủ nhãn và giữ nét/đệm theo màn hình khi zoom. `MoleculeRenderer` chỉ vẽ chất, không nhận selection; khung canvas không đi vào hình xuất. `InteractionHintChanged` chỉ cập nhật lời nhắc ở View, không đi qua thông báo thay đổi document. `EditorCanvasPresenter` truyền nguyên tố đang chọn và làm mới phản hồi sau thay đổi công cụ/document. Kết quả thao tác nằm trong `StatusMessage`, hiển thị riêng và có thể đóng mà không tạo Undo.

`DocumentSession` chụp `DeepClone` trước command, đồng bộ điểm bám sau command, rồi đưa trạng thái cũ vào lịch sử Undo. Nếu command thất bại, phiên khôi phục snapshot và không thêm lịch sử. Undo/Redo đổi cả tài liệu và revision. ViewModel bỏ qua thao tác không thay đổi trước khi gọi command.

`DocumentHistory` giữ tối đa 100 bước mặc định, bỏ snapshot cũ nhất khi đầy; constructor của `DocumentSession` cho đổi giới hạn. Đây là giới hạn số bước, không phải ngân sách byte. Sự kiện `Changed` bao gồm sửa, Undo/Redo, đánh dấu đã lưu và khôi phục; đổi session phải gỡ đăng ký session cũ.

## Lưu và dịch vụ

- `SaveDocumentService` lưu snapshot/revision; chỉnh sửa phát sinh trong lúc ghi vẫn giữ trạng thái chưa lưu. Adapter file ghi tệp tạm rồi thay thế tệp đích.
- JSON hiện ghi bản **4**, đọc **1/2/3/4**. Trường mới cần giá trị mặc định khi đọc file cũ.
- PubChem đi qua `IStructureResolver` và `IStructureSuggestionProvider`; preview chỉ được nhập sau xác nhận, bằng một command.
- `DocumentDrawingBounds` đo cả nhãn và đường cong. Preview xuất, PNG/SVG và Vừa khung dùng chung renderer/vùng đo ở desktop.
- `Rendering/Styles/DrawingStyle` là cấu hình hiển thị bất biến của desktop. `MainWindowViewModel.DrawingAppearance` giữ kiểu trong phiên, presenter truyền vào canvas; preview/export và hit-test sơ đồ nhận cùng kiểu để đo đúng font. Đổi kiểu không đi qua command hoặc sửa JSON/graph/lịch sử.
- `MoleculeRenderIndex` tạo bảng tra Atom/vị trí/cạnh vòng cho từng frame. `AtomLabelRenderer` dùng cache tối đa 512 mẫu nhãn theo nguyên tố/notation/H/charge/alias; nhãn đo tương đối tại gốc rồi dịch khi vẽ. Key theo frame được dựng lại sau thay đổi graph/preview; thay kiểu tạo renderer mới. Cache không chứa tọa độ tài liệu.
- Thư viện: `LessonLibraryViewModel` → `ILessonLibrary` → HTTP client Infrastructure → API → `LessonLibraryService` → `ILessonRepository`. API kiểm tra bản vẽ bằng cùng `IDocumentSerializer`; file được thay thế nguyên tử và cập nhật/xóa đối chiếu phiên bản. Xem [thư viện bài giảng](guides/04_LESSON_LIBRARY.md).

## Điểm cần cân nhắc khi cải tiến

Snapshot toàn tài liệu giúp Undo/Redo dễ hiểu nhưng vẫn tốn bộ nhớ khi bản vẽ lớn; giới hạn số bước không thay cho giới hạn dung lượng. Các partial nhóm code của cùng một class; chúng không tự giảm số trách nhiệm của class. Khi refactor, đánh giá từng luồng và giữ nguyên hành vi trước khi thay thiết kế.

Build/publish và ranh giới bản dùng thử/Release nằm trong [RELEASING](guides/05_RELEASING.md). Dịch vụ thư viện được đóng gói riêng với desktop.
