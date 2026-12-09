# 00 Lộ trình đọc code

Tài liệu này là bản đồ file; phần giải thích và luyện phỏng vấn thực hiện qua chat. Các đường dẫn dưới đây tính từ thư mục tài liệu.

## Thứ tự tài liệu

| Thứ tự | Tài liệu | Đọc để hiểu |
| --- | --- | --- |
| 00 | Tài liệu hiện tại | Chọn thứ tự học và lần theo từng luồng code |
| 01 | [Chức năng và phạm vi](01_CAPABILITIES.md) | Người dùng, bài toán, tính năng đã có và giới hạn |
| 02 | [Kiến trúc](02_ARCHITECTURE.md) | Trách nhiệm từng tầng và đường đi của một thao tác |
| 03 | [Quy tắc phát triển](03_CODE_RULES.md) | Cách sửa code và giữ dữ liệu nhất quán |
| 04 | [Quy chuẩn giao diện](04_UI_GUIDELINES.md) | Cách bố trí và kiểm tra giao diện |
| 05 | [Cách làm việc với AI](05_AI_WORKFLOW.md) | Giao việc, triển khai, kiểm tra, học code và chia commit |

Các hướng dẫn trong `guides/` được đánh số riêng: vẽ cấu trúc, lưu/xuất, PubChem, thư viện bài giảng, rồi build/phát hành. Chỉ mở phần liên quan khi học một tính năng.

## Trình bày đồ án

Kể theo thứ tự: người dùng → vấn đề → giải pháp → một quyết định kỹ thuật → cách kiểm tra → giới hạn. Bài toán chính là soạn hình hóa học 2D để đưa vào bài giảng và đề thi; không phải dự đoán phản ứng.

Ví dụ để đi sâu: thay C bằng O ngay trên đỉnh vòng, giữ ID và liên kết, bỏ notation đặc thù và Group không còn phù hợp, rồi hoàn tác qua `DocumentSession`. Đọc command và tự thử thao tác trước khi dùng ví dụ này trong phỏng vấn.

AI đã hỗ trợ đề xuất, viết code, sửa lỗi và refactor. Khi trình bày, phân biệt việc xác định yêu cầu, thử app và phản hồi lỗi của tác giả với phần mã được AI hỗ trợ; chỉ nhận đã hiểu những luồng tự giải thích được. Build thành công không đồng nghĩa toàn bộ hành vi đã đúng. Tra cứu tên chất trong app dùng PubChem, chưa phải AI hiểu mô tả.

## Từ rộng đến sâu

| Bước | Mục tiêu | File bắt đầu |
| --- | --- | --- |
| 1. Tổng quan | Kể được app giải quyết vấn đề gì | [README](../../README.md), [CAPABILITIES](01_CAPABILITIES.md) |
| 2. Kiến trúc | Phân biệt 4 project editor và API host | [ARCHITECTURE](02_ARCHITECTURE.md), [solution](../../ChemSketch.slnx) |
| 3. Khởi động | Theo dấu mở cửa sổ | [Program](../Program.cs), [App](../App.axaml.cs), [MainWindow](../Views/MainWindow.axaml.cs) |
| 4. Dữ liệu | Hiểu ID, tọa độ, Atom/Bond và graph | [Point2D](../../src/ChemSketch.Domain/Geometry/Point2D.cs), [Atom](../../src/ChemSketch.Domain/Chemistry/Atom.cs), [Bond](../../src/ChemSketch.Domain/Chemistry/Bond.cs), [Molecule](../../src/ChemSketch.Domain/Chemistry/Molecule.cs) |
| 5. Một thao tác | Theo click thêm Atom đến dữ liệu và hình vẽ | [ViewModel](../ViewModels/MainWindowViewModel.cs), [Canvas](../Controls/MoleculeCanvas.cs), [AddAtomCommand](../../src/ChemSketch.Application/Commands/Atoms/AddAtomCommand.cs), [Renderer](../Rendering/MoleculeRenderer.cs) |
| 6. Lịch sử | Hiểu snapshot, Undo/Redo và chi phí bộ nhớ | [DocumentSession](../../src/ChemSketch.Application/Documents/DocumentSession.cs), [DocumentState](../../src/ChemSketch.Application/Documents/DocumentState.cs) |
| 7. Tính năng sâu | Đọc lần lượt copy, lưu, hình học, PubChem | Các điểm vào bên dưới |
| 8. Cải tiến | Nêu vấn đề, lý do sửa và cách kiểm tra | [CODE_RULES](03_CODE_RULES.md) |

## Điểm vào theo tính năng

| Tính năng | Đường đi chính |
| --- | --- |
| Đổi nguyên tố | `MainWindowViewModel.ChangeAtomElement` → `Commands/Atoms/ChangeAtomElementCommand` → `Atom` |
| Chọn/kéo/copy | `MoleculeCanvas` → `MolecularGraph` → `Commands/Selection` |
| Pan/zoom | `MoleculeCanvas` → `Input/CanvasNavigationController` → `CanvasViewport` |
| Hover/phản hồi | `Input/CanvasSelectionResolver` → `MoleculeCanvas.Feedback` → `CanvasFeedbackRenderer`/`MainWindow.Presentation`; kết quả thao tác từ `StatusMessage` qua binding |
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
3. Hiểu và cùng thống nhất thiết kế theo [quy trình phối hợp](05_AI_WORKFLOW.md), rồi để AI triển khai; đối chiếu code với luồng và lý do đã chọn.
4. Chỉ sửa khi đã chỉ ra vấn đề cụ thể; kiểm tra hành vi sau sửa.

Tra thao tác ở [DRAWING](guides/01_DRAWING.md), [WORKFLOWS](guides/02_WORKFLOWS.md) và [PUBCHEM](guides/03_PUBCHEM.md).

Chạy từ source, build đa nền tảng và phát hành qua GitHub Actions: [RELEASING](guides/05_RELEASING.md).
