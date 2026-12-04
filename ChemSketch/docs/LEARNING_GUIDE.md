# Đọc và học lại ChemSketch

## Bắt đầu từ đâu

Đồ án có bốn project. Đọc dữ liệu và một thao tác nhỏ trước, rồi mới đọc canvas. Không cần hiểu toàn bộ `MoleculeCanvas` trong lần đầu.

| Thứ tự | File hoặc thư mục | Điều cần hiểu |
| --- | --- | --- |
| 1 | `../Program.cs`, `../App.axaml.cs` | Điểm vào, AppBuilder và cách mở cửa sổ |
| 2 | `../../src/ChemSketch.Domain/Geometry/Point2D.cs` | Record, tọa độ và dữ liệu thuần C# |
| 3 | `../../src/ChemSketch.Domain/Chemistry/Element.cs`, `Atom.cs`, `Bond.cs` | Thuộc tính, enum, ID và liên kết giữa đối tượng |
| 4 | `../../src/ChemSketch.Domain/Chemistry/Molecule.cs` | Quản lý graph, kiểm tra ID và xóa các liên kết liên quan |
| 5 | `../../src/ChemSketch.Domain/Documents/ChemicalDocument.cs` | Tài liệu gồm các cấu trúc và đối tượng sơ đồ |
| 6 | `../../src/ChemSketch.Application/Documents/DocumentSession.cs` | Snapshot, undo/redo và trạng thái chưa lưu |
| 7 | `../../src/ChemSketch.Application/Commands/Atoms/AddAtomCommand.cs` | Một command thay đổi tài liệu |
| 8 | `../ViewModels/MainWindowViewModel.cs` | Trạng thái công cụ và điều phối command |
| 9 | `../Views/MainWindow.axaml`, `.axaml.cs` | Bố cục và sự kiện đi từ UI đến ViewModel |
| 10 | `../Controls/MoleculeCanvas.cs` | Đổi tọa độ, nhận chuột và phát yêu cầu |
| 11 | `../Rendering/MoleculeRenderer.cs` | Duyệt graph và gọi bộ vẽ chuyên biệt |
| 12 | `../../src/ChemSketch.Infrastructure/Persistence/JsonDocumentSerializer.cs` | Chuyển tài liệu thành JSON và đọc file cũ |

Các đường dẫn trên tính từ thư mục `docs`; dùng Go to File trong IDE theo tên file để đọc.

## Bản đồ trách nhiệm

```text
ChemSketch/
  Program.cs, App.axaml(.cs)   Khởi động
  Views/                      Cửa sổ, XAML, event và panel
  ViewModels/                 Trạng thái thao tác và gọi use case
  Themes/                     DesignTokens.axaml và Controls.axaml dùng chung toàn UI
  Controls/                   Input canvas, capture và preview tạm
  Input/                      Hit-test và chọn vị trí đặt
  Rendering/
    Atoms/                    Nhãn H, đồng vị, điện tích, electron
    Bonds/                    Nét bond, nêm và liên kết đặc biệt
    Groups/                   Ngoặc và chỉ số đơn vị lặp
    MoleculeRenderer.cs       Phối hợp vẽ graph, nhóm và hình chiếu
    DiagramRenderer.cs        Chữ và mũi tên sơ đồ
    Documents/                Đo vùng nội dung, gồm nhãn chữ và ngoặc
  Export/                     Snapshot và vẽ PNG/SVG bằng renderer chung
src/
  ChemSketch.Domain/
    Chemistry/                Dữ liệu hóa học và metadata gắn với graph
    Geometry/                 Công thức vị trí, vòng, ghế và hình chiếu
    Documents/                Tài liệu và chữ/mũi tên độc lập
  ChemSketch.Application/
    Documents/                Phiên tài liệu và lịch sử
    Commands/
      Atoms/ Bonds/ Rings/     Thay đổi từng đối tượng hóa học
      Groups/ Projections/    Nhóm viết tắt, ngoặc và mẫu hình chiếu
      Selection/ Diagram/     Di chuyển/copy nhóm và sơ đồ phản ứng
      Layout/                 Tính và áp dụng vị trí các cấu trúc
    Persistence/              Quy trình lưu/mở, chưa biết định dạng cụ thể
  ChemSketch.Infrastructure/
    Persistence/              JSON và thao tác file thật
    Recovery/                 Bản nháp khôi phục theo ID tài liệu
    Lookup/                   PubChem HTTP và đọc graph 2D
```

## Theo dấu một thao tác

### Click để thêm O

1. `Views/MainWindow.axaml` nối nút nguyên tố vào `SelectElementClick`.
2. `Views/MainWindow.axaml.cs` chuyển ký hiệu sang `Element` và gọi ViewModel.
3. `ViewModels/MainWindowViewModel.cs` giữ nguyên tố và tool Atom.
4. `Controls/MoleculeCanvas.cs` nhận tọa độ chuột, đổi về tọa độ tài liệu rồi phát `AtomPlacementRequested`.
5. ViewModel tạo `Commands/Atoms/AddAtomCommand`; `DocumentSession.Execute` chụp dữ liệu trước khi chạy.
6. Command thêm `Atom` vào `Molecule`.
7. `UpdateView` cập nhật canvas; `MoleculeRenderer` và `Atoms/AtomLabelRenderer` vẽ lại. H đi kèm lấy từ `HydrogenCalculator`, trừ khi người dùng nhập số H riêng.

### Sửa đồng vị, điện tích hoặc electron

`Views/MainWindow.Notation.cs` đọc các ô nhập → `ViewModels/MainWindowViewModel.Notation.cs` so sánh với dữ liệu hiện tại → `SetAtomNotationCommand` kiểm tra rồi sửa `Atom.Notation` và `Charge` → renderer dựng nhãn → clone/JSON giữ các giá trị đó.

### Đặt Group từ thư viện

`Chemistry/FunctionalGroupCatalog.cs` cung cấp tên/alias/loại cho `Views/MainWindow.Groups.cs`. Nhập tìm kiếm chỉ lọc nút hiển thị; khi chọn, Tag của nút cung cấp khóa Group cho ViewModel. Canvas tính vị trí anchor rồi `AddFunctionalGroupCommand` gọi `Geometry/FunctionalGroupFactory.cs` để tạo graph và nối với Atom cha. `ChemicalGroup` lưu các ID và anchor để bung/thu gọn. Khi thu gọn, renderer dùng điện tích tổng của nhóm; khi bung, từng Atom hiện điện tích riêng. Danh sách và ý nghĩa điểm gắn xem [GROUP_LIBRARY.md](GROUP_LIBRARY.md).

### Đặt vòng và lật ghế

`RingPlacementResolver` chọn atom/cạnh/vùng trống → `RingTemplateGeometry` tính preview → command tương ứng dùng cùng hình học → `RingBuilder` tạo graph. `FlipChairCommand` dùng `ChairGeometry`, `RingFrame` và dữ liệu `RingSubstituent`; thao tác không suy đoán Up/Down khi dữ liệu chưa có.

Để đọc thư viện Ring: bắt đầu ở `RingTemplateCatalog` để biết tên/kích thước → `Views/MainWindow.Rings.cs` để theo dấu chọn bằng Tag → `RingConformationGeometry` để xem thứ tự đỉnh 2D → `RingTemplateGeometry` để hiểu ánh xạ cạnh chung. `RingTemplateThumbnail` dùng cùng renderer với preview canvas. Bốn mẫu Envelope/Twist-chair/Boat-chair/Crown có 5/7/8 đỉnh tương ứng; đừng áp quy tắc 6 đỉnh cho tất cả mẫu. Xem [RING_LIBRARY.md](RING_LIBRARY.md) để đối chiếu luồng và giới hạn biểu diễn.

### Sửa mũi tên

`MoleculeCanvas.Editing.cs` giữ bản preview khi kéo → phát `DiagramEditRequested` → ViewModel gọi `EditDiagramItemCommand` → `ChemicalDocument.DiagramItems` đổi → `DiagramRenderer` vẽ. Nhãn trên/dưới thuộc mũi tên nên di chuyển cùng nó.

### Kéo cả Molecule

Trong Chỉnh sửa, kéo cạnh Bond hoặc bên trong vòng để di chuyển cả cấu trúc liên thông. `MoleculeHitTester.FindEnclosingRing` nhận vùng bên trong mẫu vòng; canvas giữ điểm neo và preview qua `BeginAtomDrag`/`UpdateDragPreview`. Với Bond, nhấp vẫn chọn thuộc tính; chỉ khi kéo vượt ngưỡng mới gọi `FragmentSelectionRequested` để chọn cả cấu trúc. Khi thả, `FragmentMoveRequested` → `MainWindow.Editing.cs` → `MainWindowViewModel.MoveFragment` → `MoveFragmentCommand` dịch các Atom trong một bước Undo. Kéo Atom riêng vẫn chỉnh Atom đó, trừ khi đang chọn nhiều Atom. Tọa độ con trỏ khi kéo tính theo cửa sổ để không nhảy khi bảng thuộc tính hoặc thanh tùy chọn đổi kích thước. Esc hoặc mất capture hủy preview.

### Xoay Molecule đã vẽ

Chọn Atom/Bond hoặc cả Molecule → nhập góc ở thanh Xoay → bấm nút trái/phải. `MainWindow.Editing.cs` đọc góc và gọi `MainWindowViewModel.RotateSelection`. ViewModel lấy toàn bộ Atom liên thông của các cấu trúc đã chọn, kể cả Atom bên trong nhóm thu gọn, rồi thực thi `Commands/Selection/RotateFragmentCommand`. Command từ chối tập Atom cắt ngang một Bond cấu trúc; `Domain/Geometry/RotationGeometry.cs` tính vị trí mới quanh trung bình tọa độ các Atom. Với trục Y hướng xuống, góc dương xoay phải, góc âm xoay trái. Command chỉ gán tọa độ sau khi toàn bộ kết quả hợp lệ; một lần bấm là một bước Undo. Nhãn, ID, thứ tự vòng và thông tin nhóm thế giữ nguyên; JSON tiếp tục lưu tọa độ như trước. Góc 0° hoặc tròn 360° không tạo lịch sử qua ViewModel.

### Xuất hình và vừa khung

`MainWindow.Export.cs` lấy snapshot toàn trang và mở rộng lựa chọn theo `MolecularGraph.ConnectedAtoms` → `ExportPreviewDialog` giữ `ImageExportOptions` và đổi hình theo thiết lập → `DocumentDrawingBounds` đo nhãn/nét → `DocumentExportVisual` gọi renderer chung → `ExportPreviewDialog.Actions.cs` dùng `DocumentImageExporter` tạo PNG/SVG hoặc sao chép. `TransparencyBackdrop` là lớp ô caro của preview, không đi vào dữ liệu xuất. Đi theo nhánh `MainWindow.Layout.cs` → `MoleculeCanvas.FitToDrawing` → `CanvasViewport.Fit` để thấy cùng vùng đo được dùng cho khung nhìn. Hai thao tác không sửa graph hoặc lịch sử.

### Căn chỉnh, lưu và khôi phục

`MainWindow.Layout.cs` gom từng thành phần liên thông và tính bounds → `LayoutPlanner` tính độ dịch → `ArrangeDrawingCommand` ghi một lần. Với lưu: `MainWindow.Files.cs` chọn đường dẫn → `MainWindowViewModel.SaveAsync` → `SaveDocumentService` chụp snapshot/revision → Infrastructure ghi JSON → chỉ revision đã ghi được đánh dấu đã lưu. `MainWindow.Recovery.cs` tạo bản nháp mỗi 15 giây và điều phối đóng cửa sổ; `RecoveryStore` không tham gia lịch sử Undo. Xem [WORKFLOWS.md](WORKFLOWS.md) trước khi đọc phần xử lý hủy/lưu đồng thời.

### Đọc hướng dẫn có hình

`MainWindow.Help.cs` nối các trường và mục dropdown với `Controls/Help/ChemistryHelp`. Catalog này cung cấp tên, giải thích và một hàm tạo ví dụ. `ChemistryHelpCard` chỉ tạo graph khi cần vẽ; `ChemistryHelpExamples` dùng hình học/factory ở Domain và `MoleculeRenderer`. Graph minh họa độc lập với `DocumentSession` nên rê chuột không sửa bản vẽ hoặc tạo Undo. Group/Ring gallery gắn hướng dẫn trong các partial tương ứng.

### Tra tên chất bằng PubChem

`MainWindow.Lookup.cs` mở `StructureLookupDialog` → `IStructureResolver.ResolveAsync` → `PubChemStructureResolver` gọi endpoint → `PubChemStructureParser` kiểm tra bản ghi, công thức/H và Bond annotation → preview. Sau xác nhận, `PasteFragmentCommand` remap graph và `StructureOrigin`, rồi nhập trong một Undo. Chọn Atom và mở nguồn khởi tạo để thấy metadata được đọc lại.

Phần gợi ý nằm ở `StructureLookupDialog.Suggestions.cs`: TextChanged → hủy tác vụ cũ → đợi 350 ms → `IStructureSuggestionProvider` → `PubChemSuggestionProvider` → danh sách có kiểm tra truy vấn hiện tại. Tên Việt lấy từ `CompoundNameAliases`; lịch sử chỉ ghi ở `MainWindow.Lookup.cs` sau khi command nhập thành công. Xem [PUBCHEM_LOOKUP.md](PUBCHEM_LOOKUP.md) cho giới hạn và nguồn quy ước.

## Những file partial dùng để làm gì

Một class vẫn là một đối tượng, nhưng các phần liên quan được nhóm theo chức năng:

- `MainWindowViewModel.cs`: công cụ cơ bản, save/open, undo/redo.
- `MainWindowViewModel.Editing.cs`: chọn/copy graph, nêm và sơ đồ.
- `MainWindowViewModel.Notation.cs`: thuộc tính atom/bond.
- `MainWindowViewModel.Templates.cs`: nhóm viết tắt, ngoặc, hình chiếu và ghế.
- Các file tương ứng trong `Views` chuyển dữ liệu UI sang các method trên.
- `Views/MainWindow.Files.cs` và `.Recovery.cs`: thao tác tệp, phím lưu, bản nháp và xác nhận đóng/mở.
- `Views/MainWindow.Export.cs`, `.Layout.cs`, `.Lookup.cs`: điều phối xuất hình, căn chỉnh và tra cứu; thuật toán nằm trong các class có trách nhiệm riêng.
- `Views/MainWindow.Interface.cs` chỉ phụ trách trạng thái menu đang mở, hiển thị bảng thuộc tính, trường phụ thuộc và vùng nhìn khi bố cục đổi; không sửa dữ liệu hóa học.
- `MoleculeCanvas.Editing.cs` và `.Templates.cs` giữ những phiên kéo/đặt và preview; chúng không thực thi command.
- `Molecule.Annotations.cs` giữ các annotation gắn với graph; graph cơ bản ở `Molecule.cs`.

Khi học một tính năng, đọc chuỗi file của tính năng đó thay vì đọc tất cả partial từ đầu đến cuối.

## Đọc phần giao diện

Đọc [UI_GUIDELINES.md](UI_GUIDELINES.md) trước, rồi theo thứ tự `Themes/DesignTokens.axaml` → `Themes/Controls.axaml` → `App.axaml` → `Views/MainWindow.axaml`. Token trả lời “dùng giá trị nào”, style trả lời “một loại control trông ra sao”, View trả lời “đặt ở đâu và làm gì”. Ví dụ nút Save chỉ cần class `command primary`; màu và chiều cao lấy từ bộ dùng chung.

## Cách tự đọc mỗi file

Trả lời năm câu: class có nhiệm vụ gì; giữ dữ liệu nào; ai gọi nó; nó gọi ai; dữ liệu thật đổi ở đâu. Sau đó chọn một thao tác và đặt breakpoint ở ViewModel, `DocumentSession.Execute` và command. So sánh ID trước/sau thao tác và sau Undo.

Lưu ý phân biệt: `private` là phạm vi truy cập; `static` là thành viên thuộc kiểu; `readonly` giới hạn việc gán lại; `record` hỗ trợ so sánh theo giá trị các thuộc tính (record class vẫn là kiểu tham chiếu); `partial` chia một class thành nhiều file. Chúng giải quyết các việc khác nhau, không thay thế lẫn nhau.

## Giới hạn cần nhớ

Đây là editor 2D. Nhãn R/S, E/Z do người dùng nhập; template hình chiếu là graph có thể chỉnh, chưa tự chuyển một phân tử bất kỳ thành hình chiếu đúng cấu hình. Quy tắc H tự động chỉ áp dụng cho các nguyên tố/hóa trị được hỗ trợ; có ô nhập H thủ công. Lật ghế yêu cầu chỉ định mặt nhóm thế và không áp dụng tùy tiện cho hệ vòng khóa cứng.

## Học phần cơ chế

Đọc `DiagramItem.cs` và `DiagramAnchor.cs` trước, rồi `MechanismGeometry.cs` để hiểu dữ liệu được chuyển thành tọa độ như thế nào. Sau đó theo luồng kéo nút hình thoi trong [MECHANISMS.md](MECHANISMS.md); `MoleculeCanvas.Mechanisms.cs` giữ tương tác, `MechanismArrowRenderer.cs` chỉ vẽ. Điểm bám đi theo ID nên không cần sửa riêng từng command di chuyển/xoay: `DocumentSession.Execute` gọi đồng bộ trong cùng transaction.
