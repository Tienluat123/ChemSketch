# Lộ trình đọc code

Tài liệu này là bản đồ file; phần giải thích và luyện phỏng vấn thực hiện qua chat. Các đường dẫn dưới đây tính từ thư mục tài liệu.

## Từ rộng đến sâu

| Bước | Mục tiêu | File bắt đầu |
| --- | --- | --- |
| 1. Tổng quan | Kể được app giải quyết vấn đề gì | [README](../../README.md), [CAPABILITIES](CAPABILITIES.md) |
| 2. Kiến trúc | Phân biệt 4 project editor và API host | [ARCHITECTURE](ARCHITECTURE.md), [solution](../../ChemSketch.slnx) |
| 3. Khởi động | Theo dấu mở cửa sổ | [Program](../Program.cs), [App](../App.axaml.cs), [MainWindow](../Views/MainWindow.axaml.cs) |
| 4. Dữ liệu | Hiểu ID, tọa độ, Atom/Bond và graph | [Point2D](../../src/ChemSketch.Domain/Geometry/Point2D.cs), [Atom](../../src/ChemSketch.Domain/Chemistry/Atom.cs), [Bond](../../src/ChemSketch.Domain/Chemistry/Bond.cs), [Molecule](../../src/ChemSketch.Domain/Chemistry/Molecule.cs) |
| 5. Một thao tác | Theo click thêm Atom đến dữ liệu và hình vẽ | [ViewModel](../ViewModels/MainWindowViewModel.cs), [Canvas](../Controls/MoleculeCanvas.cs), [AddAtomCommand](../../src/ChemSketch.Application/Commands/Atoms/AddAtomCommand.cs), [Renderer](../Rendering/MoleculeRenderer.cs) |
| 6. Lịch sử | Hiểu snapshot, Undo/Redo và chi phí bộ nhớ | [DocumentSession](../../src/ChemSketch.Application/Documents/DocumentSession.cs), [DocumentState](../../src/ChemSketch.Application/Documents/DocumentState.cs) |
| 7. Tính năng sâu | Đọc lần lượt copy, lưu, hình học, PubChem | Các điểm vào bên dưới |
| 8. Cải tiến | Nêu vấn đề, lý do sửa và cách kiểm tra | [CODE_RULES](CODE_RULES.md) |

## Điểm vào theo tính năng

| Tính năng | Đường đi chính |
| --- | --- |
| Đổi nguyên tố | `MainWindowViewModel.ChangeAtomElement` → `Commands/Atoms/ChangeAtomElementCommand` → `Atom` |
| Chọn/kéo/copy | `MoleculeCanvas` → `MolecularGraph` → `Commands/Selection` |
| Pan/zoom | `MoleculeCanvas` → `Input/CanvasNavigationController` → `CanvasViewport` |
| Bảng thuộc tính | `Views/Inspectors/*InspectorView` → `MainWindowViewModel` → command; MainWindow chỉ điều phối panel |
| Ring/Group/Projection | `MainWindow.*` tương ứng → catalog/factory Domain → command → renderer |
| Cơ chế | `MoleculeCanvas.Mechanisms` → `MechanismGeometry` → `EditDiagramItemCommand` → `MechanismArrowRenderer` |
| Lưu/mở/khôi phục | `MainWindow.Files/Recovery` → `SaveDocumentService/OpenDocumentService` → adapter Infrastructure |
| Xuất/căn chỉnh | `MainWindow.Export/Layout` → `DocumentDrawingBounds` → exporter hoặc layout command |
| Kiểu bản vẽ | `MainWindow.Appearance` → `DrawingStyleDialog` → `MainWindowViewModel.Appearance` → presenter/renderer/exporter nhận `DrawingStyle` |
| Vẽ hiệu quả | `MoleculeRenderer` → `MoleculeRenderIndex` theo frame + cache nhãn tương đối trong `AtomLabelRenderer` |
| PubChem | `MainWindow.Lookup` → `StructureLookupDialog` → resolver/parser → `PasteFragmentCommand` |
| Giao diện | `Themes/DesignTokens` → `Themes/Controls` → XAML → `MainWindow.Interface` |
| Binding/trạng thái | `MainWindowViewModel.Notifications/Presentation` → `MainWindow.Presentation` → `EditorCanvasPresenter` |
| Thư viện bài giảng | `LessonLibraryDialog/ViewModel` → `HttpLessonLibrary` → `Api/LessonEndpoints` → `LessonLibraryService` → `FileLessonRepository` |

Command nằm trong `src/ChemSketch.Application/Commands`; model/hình học trong Domain; adapter trong Infrastructure. `MainWindow.*`, `MainWindowViewModel.*` và `MoleculeCanvas.*` là các partial của cùng class.

## Cách học mỗi phần

1. Thử một thao tác trong app và mô tả đầu vào/kết quả mong đợi.
2. Đọc một đoạn code nhỏ: trạng thái gì, ai gọi, thay đổi dữ liệu ở đâu?
3. Tự kể lại luồng và giải thích vì sao chọn cách thiết kế đó.
4. Chỉ sửa khi đã chỉ ra vấn đề cụ thể; kiểm tra hành vi sau sửa.

Tra thao tác ở [DRAWING](guides/DRAWING.md), [WORKFLOWS](guides/WORKFLOWS.md) và [PUBCHEM](guides/PUBCHEM.md).

Chạy từ source, build đa nền tảng và phát hành qua GitHub Actions: [RELEASING](guides/RELEASING.md).
