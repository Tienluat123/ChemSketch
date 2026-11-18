# ChemSketch - Kiến trúc đề xuất

## 1. Quyết định kiến trúc

ChemSketch sử dụng kiến trúc **Modular Monolith + Clean Architecture + MVVM**.

- **Modular Monolith**: ban đầu là một ứng dụng desktop duy nhất, dễ chạy và dễ debug.
- **Clean Architecture**: business logic không phụ thuộc Avalonia, file system hay AI.
- **MVVM**: tách giao diện khỏi trạng thái và use case.
- **Command-based editing**: mọi thay đổi trên tài liệu đi qua command để hỗ trợ undo/redo.

Không bắt đầu bằng microservices hoặc plugin system. Các ranh giới được thiết kế đủ rõ để sau này có thể tách module khi cần.

## 2. Cấu trúc solution hợp nhất

Khi phần shell ổn định, solution nên được tổ chức như sau:

```text
ChemSketch.sln
  src/
    ChemSketch.Domain/
    ChemSketch.Application/
    ChemSketch.Infrastructure/
    ChemSketch.Desktop/
  tests/
    ChemSketch.Domain.Tests/
    ChemSketch.Application.Tests/
    ChemSketch.Integration.Tests/
  docs/
```

### 2.1. Domain

Project thuần C#, không tham chiếu Avalonia, AI, database hoặc file system.

```text
ChemSketch.Domain/
  Documents/
    ChemicalDocument.cs
    DocumentItem.cs
    Molecule.cs
    Reaction.cs
  Chemistry/
    Atom.cs
    Bond.cs
    Element.cs
    BondOrder.cs
    Charge.cs
  Geometry/
    Point2D.cs
    Size2D.cs
  Rules/
    ValenceRule.cs
    StructureRuleResult.cs
  Errors/
```

Domain là nơi trả lời câu hỏi: “Cấu trúc hóa học và tài liệu có ý nghĩa gì?”.

### 2.2. Application

Chứa use case và quy trình thao tác, nhưng không biết UI cụ thể được vẽ bằng Avalonia hay công nghệ nào khác.

```text
ChemSketch.Application/
  Documents/
    DocumentSession.cs
    DocumentState.cs
  Commands/
    AddAtomCommand.cs
    AddBondCommand.cs
    MoveSelectionCommand.cs
    DeleteSelectionCommand.cs
  History/
    IUndoRedoService.cs
  Editing/
    SelectionState.cs
    ToolState.cs
  Reactions/
  StructureGeneration/
    IStructureGenerator.cs
    StructureGenerationRequest.cs
  Persistence/
    IDocumentSerializer.cs
    IDocumentFileStore.cs
    SaveDocumentService.cs
    OpenDocumentService.cs
  Export/
    IDocumentExporter.cs
  DependencyInjection/
```

Application là nơi trả lời câu hỏi: “Người dùng đang thực hiện thao tác gì trên tài liệu?”.

### 2.3. Infrastructure

Chứa các adapter thay thế được cho công nghệ bên ngoài.

```text
ChemSketch.Infrastructure/
  Persistence/
    JsonDocumentSerializer.cs
    LocalDocumentFileStore.cs
  Export/
    PngDocumentExporter.cs
    PdfDocumentExporter.cs
  Chemistry/
    NameResolverAdapter.cs
    ChemistryToolkitAdapter.cs
  AI/
    AiStructureGenerator.cs
    AiClient.cs
  DependencyInjection/
```

Infrastructure triển khai các interface được định nghĩa ở Application. Application không gọi trực tiếp API AI hay thư viện export.

### 2.4. Desktop

Project chứa Avalonia và là entry point của ứng dụng.

```text
ChemSketch.Desktop/
  App.axaml
  App.axaml.cs
  Program.cs
  Views/
    MainWindow.axaml
    MainWindow.axaml.cs
  ViewModels/
    MainWindowViewModel.cs
    CanvasViewModel.cs
  Controls/
    MoleculeCanvas.axaml
    MoleculeCanvas.axaml.cs
  Rendering/
    ChemicalDocumentRenderer.cs
  Input/
    CanvasInputController.cs
  Themes/
  Assets/
```

Desktop là nơi trả lời câu hỏi: “Hiển thị và nhận thao tác chuột/bàn phím như thế nào?”.

Hiện project desktop vẫn là `ChemSketch/`. Control tự vẽ nằm ở `Controls/MoleculeCanvas.cs` với namespace `ChemSketch.Controls`, không cần file `.axaml` riêng. Enum `CanvasTool` nằm ở `Input/CanvasTool.cs` với namespace `ChemSketch.Input`. Phần vẽ atom/bond nằm ở `Rendering/MoleculeRenderer.cs` với namespace `ChemSketch.Rendering`; canvas giữ input và preview kéo, rồi cung cấp tọa độ hiển thị cho renderer. Renderer dùng `Bond.Order` để vẽ liên kết đơn/đôi/ba bằng 1/2/3 nét song song. Input controller riêng là hướng mở rộng cho các bước sau.

## 3. Mô hình dữ liệu cốt lõi

### ChemicalDocument

Đây là tài liệu người dùng đang chỉnh sửa. Không nên coi canvas là dữ liệu chính.

```text
ChemicalDocument
  Id
  Title
  Items
  Metadata

DocumentItem
  Molecule
  Reaction
  TextAnnotation
  Arrow
  Group
```

### Molecule

```text
Molecule
  Id
  Atoms
  Bonds
  Position
  Properties

Atom
  Id
  Element
  Position: Point2D
  Charge
  Isotope
  Labels

Bond
  Id
  StartAtomId
  EndAtomId
  Order
  Stereo
```

### Reaction

```text
Reaction
  Id
  Reactants
  Reagents
  Products
  Arrow
  Conditions
  Position
```

Tọa độ trong Domain dùng `Point2D` riêng, không dùng `Avalonia.Point`. Nhờ vậy cùng một tài liệu có thể được render lên canvas, PNG hoặc PDF.

## 4. Luồng dữ liệu chuẩn

```text
Người dùng thao tác
        ↓
Desktop Input Controller
        ↓
Application Command
        ↓
ChemicalDocument thay đổi
        ↓
DocumentSession phát trạng thái mới
        ↓
ViewModel cập nhật
        ↓
Canvas render lại
```

Canvas không tự thêm atom hoặc bond trực tiếp vào danh sách. Canvas chỉ chuyển thao tác chuột thành command.

## 5. Undo và redo

Giai đoạn đầu dùng `IDocumentCommand` kết hợp lịch sử trạng thái:

```text
Execute command → lưu trạng thái trước → thay đổi document → push history
Undo            → khôi phục trạng thái trước
Redo            → áp dụng lại trạng thái sau
```

Có thể dùng snapshot ở phiên bản đầu vì dễ hiểu và ít lỗi. Khi tài liệu lớn, chuyển sang lưu delta/operation để giảm bộ nhớ.

Hiện tại `DocumentSession.Execute(command)` là điểm thực thi và ghi lịch sử cho `AddAtomCommand`, `AddBondCommand`, `MoveAtomCommand`, `DeleteAtomCommand`, `DeleteBondCommand` và `ChangeBondOrderCommand`. Snapshot sao chép độc lập toàn bộ tài liệu, giữ nguyên ID atom/bond. Command thất bại sẽ khôi phục trạng thái trước và giữ nguyên lịch sử. Thao tác mới sau undo sẽ xóa nhánh redo.

Trong tool Select, `Delete` hoặc `Backspace` gọi `DeleteSelection()` trong ViewModel. Nếu chọn atom, `DeleteAtomCommand` gọi `Molecule.RemoveAtom` để xóa atom cùng mọi bond nối với nó. Nếu chọn bond, `DeleteBondCommand` gọi `Molecule.RemoveBond` để chỉ xóa liên kết và giữ nguyên các atom. Một lần undo khôi phục đúng đối tượng đã xóa, bao gồm ID và loại bond. Không có lựa chọn thì không tạo bước lịch sử.

Tool Select cũng cho phép chọn bond: `Input/MoleculeHitTester.cs` nhận diện atom trước, sau đó tìm bond gần vị trí click. Atom và bond dùng trạng thái chọn riêng và không được chọn đồng thời. Chọn bond sẽ tô xanh các nét của bond và hiển thị loại hiện tại trong danh sách Single/Double/Triple. Đổi loại thực thi `ChangeBondOrderCommand` trong một bước lịch sử; chọn bond hoặc chọn lại cùng loại không tạo bước undo. Khi đồng bộ danh sách từ ViewModel, Desktop bỏ qua sự kiện thay đổi lựa chọn để tránh vô tình sửa dữ liệu.

`MarkSaved()` ghi nhận revision đã lưu; undo/redo về revision này sẽ đưa `IsDirty` về `false`. Khi document được khôi phục, Desktop gán lại document cho canvas và xóa atom đang chờ nối. Giao diện hỗ trợ nút Undo/Redo, `Cmd+Z` / `Cmd+Shift+Z` trên macOS và `Ctrl+Z` / `Ctrl+Shift+Z` hoặc `Ctrl+Y` trên các hệ điều hành khác.

Chức năng Save hiện tại dùng nút Save hoặc `Cmd+S` / `Ctrl+S`. Mỗi lần lưu, Desktop mở hộp chọn file JSON qua Avalonia `StorageProvider`, rồi ViewModel gọi `SaveDocumentService`. Application chụp `DocumentState`, nhờ `IDocumentSerializer` tạo nội dung và `IDocumentFileStore` ghi file. Sau khi ghi thành công, phiên tài liệu đánh dấu đúng revision của snapshot là đã lưu; những chỉnh sửa phát sinh trong lúc chờ ghi vẫn được giữ ở trạng thái chưa lưu. Lưu file không tạo bước undo. Hủy hộp thoại hoặc ghi lỗi không thay đổi mốc đã lưu.

Infrastructure triển khai `JsonDocumentSerializer` và `LocalDocumentFileStore`. JSON UTF-8 có `formatVersion: 1` và `document`, gồm ID/tên tài liệu, danh sách molecule, atom (ID, element, tọa độ, điện tích) và bond (ID, hai đầu atom, loại liên kết dạng tên). Ghi nội dung vào file tạm trong cùng thư mục trước khi thay thế file đích. Tiêu đề cửa sổ có dấu `*` khi còn thay đổi chưa lưu.

Nút Open hoặc `Cmd+O` / `Ctrl+O` chọn một file JSON. `OpenDocumentService` đọc qua `IDocumentFileStore` rồi khôi phục document qua `IDocumentSerializer.Deserialize`. `JsonDocumentSerializer` kiểm tra version, trường bắt buộc, ID trùng/rỗng, tọa độ hữu hạn và loại bond; các overload `Molecule.AddAtom(Atom)` và `AddBond(Bond)` giữ ID gốc và kiểm tra cấu trúc liên kết. File không hợp lệ không thay document hoặc lịch sử hiện tại.

Chỉ sau khi đọc hợp lệ, Desktop kiểm tra `Session.IsDirty` và hiện `Views/UnsavedChangesDialog` nếu còn thay đổi chưa lưu. Chọn Cancel hoặc đóng hộp thoại giữ nguyên bản vẽ; chọn Open without saving cho phép thay thế. ViewModel tạo `DocumentSession` mới ở trạng thái đã lưu, chuyển sang Select, xóa selection và bắt đầu lịch sử undo/redo mới. Save/Open dùng chung trạng thái bận để ngăn hai thao tác file chạy đồng thời.

## 6. AI tạo cấu trúc

AI không được chỉnh sửa canvas trực tiếp.

```text
Tên chất người dùng nhập
        ↓
StructureGenerationRequest
        ↓
IStructureGenerator
        ↓
Name Resolver / AI Adapter
        ↓
Molecule candidate
        ↓
Domain validation
        ↓
Preview và xác nhận
        ↓
AddMoleculeCommand
        ↓
ChemicalDocument
```

Quy tắc quan trọng:

- AI chỉ trả về candidate, không có quyền ghi thẳng vào document.
- Candidate phải được validation trước khi hiển thị chính thức.
- Tên mơ hồ phải trả về nhiều lựa chọn hoặc cảnh báo.
- Người dùng luôn có thể chỉnh sửa kết quả.
- Mất mạng không được làm mất tài liệu đang mở.

## 7. Canvas và rendering

Canvas gồm ba phần tách biệt:

1. **Input**: nhận click, kéo, zoom, pan và phím tắt.
2. **State**: đọc selection, tool và document từ ViewModel/Application.
3. **Rendering**: chuyển Domain model thành hình ảnh.

Zoom hiện được quản lý bởi `Rendering/CanvasViewport.cs`, giới hạn từ 25% đến 400%. Khi cuộn chuột, điểm tài liệu dưới con trỏ giữ nguyên vị trí trên màn hình. Canvas áp dụng ma trận của viewport khi vẽ atom/bond; vị trí click được đổi ngược về tọa độ tài liệu trước khi hit-test hoặc thêm atom. Khi kéo atom, độ dịch chuột được chia cho mức zoom, còn ngưỡng bắt đầu kéo vẫn tính theo màn hình. Lưới đi cùng khung nhìn. Nút `100%` đặt lại cả zoom và độ dịch của khung nhìn; cuộn chuột trong lúc kéo atom được bỏ qua để tránh nhảy vị trí.

Zoom chỉ là trạng thái hiển thị trong Desktop, không thay đổi tọa độ Domain, không ghi vào JSON và không đi qua lịch sử undo/redo.

Canvas không chứa:

- Logic hóa trị.
- Logic gọi AI.
- Logic lưu file.
- Logic quyết định phân tử có hợp lệ hay không.

## 8. Quy tắc phụ thuộc

```text
ChemSketch.Desktop
        ↓
ChemSketch.Application
        ↓
ChemSketch.Domain

ChemSketch.Infrastructure → Application + Domain
```

Quy tắc bắt buộc:

- Domain không tham chiếu layer nào.
- Application không tham chiếu Avalonia.
- Infrastructure không được chứa use case.
- Desktop không tự thao tác trực tiếp với file hoặc AI.
- Interface đặt ở Application, implementation đặt ở Infrastructure.

## 9. Lộ trình áp dụng kiến trúc

Không cần tạo toàn bộ project/layer ngay lập tức. Áp dụng theo từng bước:

1. Giữ shell hiện tại chạy được.
2. Tách solution thành `Domain`, `Application`, `Infrastructure`, `Desktop`.
3. Tạo `ChemicalDocument`, `Molecule`, `Atom`, `Bond`.
4. Tạo canvas chỉ render một document rỗng.
5. Thêm `AddAtomCommand`.
6. Thêm `AddBondCommand`.
7. Thêm undo/redo.
8. Thêm Reaction.
9. Thêm export PNG/PDF.
10. Thêm `IStructureGenerator` và AI adapter.

## 10. Kết luận

Kiến trúc này giữ được trải nghiệm desktop đơn giản của Avalonia nhưng không khóa business logic vào UI. Phần khó và có giá trị lâu dài là `ChemicalDocument`, command editing, validation và các interface cho resolver/AI/export. Những phần đó cần ổn định trước khi thêm nhiều chức năng giao diện.
