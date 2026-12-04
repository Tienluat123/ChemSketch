# ChemSketch - Kiến trúc đề xuất

> Bản đồ file hiện tại và thứ tự học nằm ở [LEARNING_GUIDE.md](LEARNING_GUIDE.md). Khả năng đã triển khai và giới hạn xem [CAPABILITIES.md](CAPABILITIES.md); các cấu trúc thư mục phía dưới có phần là định hướng dài hạn.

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

Hiện tại `DocumentSession.Execute(command)` là điểm thực thi và ghi lịch sử cho `AddAtomCommand`, `ChangeAtomElementCommand`, `AddBondCommand`, `AddRingCommand`, `AddRingOnBondCommand`, `AddRingOnAtomCommand`, `MoveAtomCommand`, `DeleteAtomCommand`, `DeleteBondCommand`, `ChangeBondOrderCommand` và `SetCarbonLabelVisibilityCommand`. Snapshot sao chép độc lập toàn bộ tài liệu, giữ nguyên ID atom/bond. Command thất bại sẽ khôi phục trạng thái trước và giữ nguyên lịch sử. Thao tác mới sau undo sẽ xóa nhánh redo.

Tool `Ring` có danh sách chọn 3–24 atom, mặc định là 6. Chọn số atom cũng bật tool Ring, chỉ đổi trạng thái công cụ và preview, không sửa vòng đã đặt hoặc tạo bước undo. Một click trái là tâm vòng trong tọa độ tài liệu. Canvas đổi tọa độ màn hình qua `CanvasViewport.ToDocument`, phát `RingPlacementRequested`, rồi ViewModel gọi `Session.Execute(new AddRingCommand(center, SelectedRingSize))` đúng một lần. Command tạo số carbon và liên kết đơn tương ứng, bao gồm liên kết từ atom cuối về atom đầu. Khi đặt vòng độc lập, command thêm atom/bond mới vào molecule đang hoạt động, không dùng lại atom hoặc bond có sẵn. Các atom mới dùng carbon và các bond mới dùng liên kết đơn bất kể element/bond order đang chọn. Vì đây là atom/bond thông thường, renderer, chọn/kéo/xóa và lưu/mở JSON dùng lại luồng hiện có; undo/redo khôi phục cả vòng trong một bước, giữ nguyên ID. Số atom đã chọn là tùy chọn của tool, không phải trường mới trong JSON. Giữ Space để pan được ưu tiên trước việc đặt vòng.

Khi tool Ring hoạt động và con trỏ nằm trong canvas, renderer hiển thị vòng xem trước với opacity 40% theo số atom đang chọn. Canvas giữ vị trí con trỏ theo màn hình và đổi sang tọa độ tài liệu mỗi lần render, nên preview luôn ở dưới con trỏ sau zoom/pan. `Domain/Geometry/RingGeometry.CreateVertices(center, ringSize)` dùng chung cho preview và `AddRingCommand`, bảo đảm cùng tâm, kích thước và hướng vòng. Hàm kiểm tra số cạnh trong khoảng 3–24 và tính bán kính bằng `72 / (2 * sin(PI / ringSize))` để mọi cạnh dài 72 đơn vị. Preview dùng nét liên kết theo công thức khung, không vẽ chữ C hoặc hình tròn cho các carbon mới, không tạo atom/bond hay ID tạm, không tham gia hit-test, lưu file hoặc undo. Rời canvas, đổi tool hoặc giữ Space để pan sẽ ẩn preview; click trái vẫn chỉ gọi command một lần. Đồng bộ picker từ ViewModel có cờ chặn sự kiện để không tự đổi tool khi cập nhật giao diện.

Khi rê gần phần giữa của bond đơn và nằm ngoài vùng hit-test atom, `Input/RingPlacementResolver` trả về `RingPlacement` gồm tọa độ con trỏ, ID bond và các đỉnh preview. Canvas dùng cùng resolver khi render và click. `RingGeometry.CreateVerticesOnBond` giữ hai đỉnh đầu là hai đầu bond, chọn phía vòng bằng tích có hướng với con trỏ và xoay lần lượt các cạnh để đóng vòng. Độ dài cạnh của vòng ghép bằng độ dài bond chung. Đưa con trỏ sang hai phía bond để chọn hướng vòng; bond được tô xanh khi snap. Preview chỉ thêm các atom/bond còn thiếu và tránh vẽ đè ký hiệu nguyên tố của hai atom cũ.

ViewModel chọn `AddRingOnAtomCommand` khi placement có ID atom, `AddRingOnBondCommand` khi có ID bond, hoặc `AddRingCommand` khi đặt tự do. Command ghép tìm đúng molecule chứa bond, chỉ nhận bond đơn với hai vị trí phân biệt, giữ nguyên hai atom và bond chung rồi thêm `ringSize - 2` carbon và `ringSize - 1` bond đơn. Ví dụ vòng 6 thêm 4 atom và 5 bond. Cả lần ghép dùng một bước undo; redo giữ nguyên ID mới. Command thất bại được session rollback và không thêm lịch sử. Chưa đổi thứ tự bond chung, gộp các atom khác bị trùng vị trí hoặc tự tránh cấu trúc có sẵn.

Resolver ưu tiên atom trước bond. Trong vùng hit-test atom, `RingGeometry.CreateVerticesOnAtom` giữ đỉnh đầu đúng vị trí atom chung và đặt tâm vòng theo hướng từ atom đến con trỏ. Di chuyển con trỏ quanh atom để xoay preview; khi con trỏ đúng tâm atom, hướng mặc định là sang phải. Các cạnh dài 72 đơn vị, giống vòng độc lập. `RingPlacement` mang ID atom hoặc bond cùng các đỉnh và danh sách `SharedAtoms` đọc từ document; `SharedAtomCount` bằng 0/1/2 để renderer chỉ vẽ phần mới, tô viền xanh atom chung hoặc tô xanh bond chung, không che nhãn nguyên tố cũ.

`AddRingOnAtomCommand` tìm đúng molecule chứa atom, giữ nguyên ID/nguyên tố/điện tích/vị trí của atom và mọi bond cũ, rồi thêm `ringSize - 1` carbon và `ringSize` bond đơn để đóng vòng. Ví dụ vòng 6 dùng chung một atom sẽ thêm 5 carbon và 6 bond. Command dùng cùng phép tính với preview, đi qua một bước undo/redo và không tạo bản sao atom chung. Lưu/mở JSON tiếp tục dùng atom/bond thông thường. Thao tác vẫn ưu tiên Space để pan, và rê giữa bond đơn vẫn ghép qua bond như trước.

Khi chọn một carbon trung hòa bằng tool Select, checkbox `Show C` cho phép bật/tắt chữ C riêng cho atom đó. `Atom.ShowCarbonLabel` mặc định false; `SetCarbonLabelVisibilityCommand` chỉ sửa cờ trên đúng atom trung hòa đã chọn. ViewModel bỏ qua thao tác đặt lại cùng giá trị để không tạo bước undo hoặc xóa redo; không chọn carbon trung hòa thì checkbox bị vô hiệu hóa. Carbon mang điện tích vẫn luôn hiện nhãn, checkbox hiện checked nhưng không cho tắt. Đồng bộ checkbox từ ViewModel có cờ chặn sự kiện để việc đổi selection hoặc cập nhật giao diện không sửa document; Space khi checkbox đang focus dùng để bật/tắt checkbox.

`Molecule.DeepClone` sao chép `ShowCarbonLabel`, nên lịch sử undo/redo và snapshot khi Save giữ đúng lựa chọn. JSON version 1 ghi thêm `showCarbonLabel` cho atom; đọc file cũ thiếu trường này mặc định false, còn giá trị có mặt phải là boolean. Renderer dùng cùng cờ cho nhãn, khoảng hở đầu bond và preview ghép vòng: carbon bật nhãn hiện C, carbon khác vẫn theo công thức khung. ID, nguyên tố, điện tích và tọa độ được giữ nguyên.

Tool Atom nhận click trái, hit-test atom trước: nếu trúng atom, phát `AtomReplacementRequested`; vùng trống mới phát `AtomPlacementRequested`. Vì vậy chọn O rồi click một đỉnh carbon là đổi nguyên tố, không tạo atom chồng lên. Trong Select, chọn atom rồi bấm C/O/N cũng gọi `ChangeAtomElementCommand` và giữ tool Select. Command giữ nguyên ID, vị trí, điện tích, lựa chọn hiện C và các bond; ViewModel bỏ qua thao tác đặt lại cùng nguyên tố và báo kết quả ở thanh trạng thái. Nút Atom/phím A chủ động chuyển về vẽ atom mới, tách khỏi thao tác đổi nguyên tố đang chọn. Đây là thay nguyên tố thủ công; chưa có kiểm tra hóa trị tự động.

Thanh công cụ chia nhóm công cụ, nguyên tố, tùy chọn và thao tác tài liệu. Tool/nguyên tố hiện tại có trạng thái checked; Select phản ánh nguyên tố của atom đang chọn. Chỉ hiện danh sách bond khi dùng Bond hoặc chọn bond, và danh sách kích thước vòng khi dùng Ring. Renderer có hover atom/bond để nhìn thấy mục tiêu trước khi click, kể cả carbon ẩn nhãn; Canvas chỉ giữ trạng thái hover, không sửa document. Dòng hướng dẫn theo tool nằm dưới canvas cùng trạng thái và zoom.

Phím V/A/B/R chọn Select/Atom/Bond/Ring. C/O/N chọn nguyên tố vẽ hoặc đổi atom đang chọn. Phím 1/2/3 chọn loại bond; trong Ring, 3–24 chọn số cạnh. Esc hủy kéo/preview, xóa lựa chọn hoặc atom đang chờ nối và về Select, không tạo command. Nút Delete dùng cùng luồng với Delete/Backspace. Phím tắt tool không xử lý khi đang nhập TextBox hoặc dùng ComboBox; Space trên checkbox vẫn dành cho checkbox. Chuột phải không tạo atom/bond/ring.

Trong tool Select, `Delete` hoặc `Backspace` gọi `DeleteSelection()` trong ViewModel. Nếu chọn atom, `DeleteAtomCommand` gọi `Molecule.RemoveAtom` để xóa atom cùng mọi bond nối với nó. Nếu chọn bond, `DeleteBondCommand` gọi `Molecule.RemoveBond` để chỉ xóa liên kết và giữ nguyên các atom. Một lần undo khôi phục đúng đối tượng đã xóa, bao gồm ID và loại bond. Không có lựa chọn thì không tạo bước lịch sử.

Tool Select cũng cho phép chọn bond: `Input/MoleculeHitTester.cs` nhận diện atom trước, sau đó tìm bond gần vị trí click. Atom và bond dùng trạng thái chọn riêng và không được chọn đồng thời. Chọn bond sẽ tô xanh các nét của bond và hiển thị loại hiện tại trong danh sách Single/Double/Triple. Đổi loại thực thi `ChangeBondOrderCommand` trong một bước lịch sử; chọn bond hoặc chọn lại cùng loại không tạo bước undo. Khi đồng bộ danh sách từ ViewModel, Desktop bỏ qua sự kiện thay đổi lựa chọn để tránh vô tình sửa dữ liệu.

`MarkSaved()` ghi nhận revision đã lưu; undo/redo về revision này sẽ đưa `IsDirty` về `false`. Khi document được khôi phục, Desktop gán lại document cho canvas và xóa atom đang chờ nối. Giao diện hỗ trợ nút Undo/Redo, `Cmd+Z` / `Cmd+Shift+Z` trên macOS và `Ctrl+Z` / `Ctrl+Shift+Z` hoặc `Ctrl+Y` trên các hệ điều hành khác.

Chức năng Save hiện tại dùng nút Save hoặc `Cmd+S` / `Ctrl+S`. Desktop chỉ mở hộp chọn JSON khi chưa có đường dẫn hoặc khi dùng Lưu thành; các lần Lưu sau ghi vào tệp hiện tại qua `SaveDocumentService`. Application chụp `DocumentState`, nhờ `IDocumentSerializer` tạo nội dung và `IDocumentFileStore` ghi file. Sau khi ghi thành công, phiên tài liệu đánh dấu đúng revision của snapshot là đã lưu; những chỉnh sửa phát sinh trong lúc chờ ghi vẫn được giữ ở trạng thái chưa lưu. Lưu file không tạo bước undo. Hủy hộp thoại hoặc ghi lỗi không thay đổi mốc đã lưu.

Infrastructure triển khai `JsonDocumentSerializer` và `LocalDocumentFileStore`. JSON UTF-8 có `formatVersion: 1` và `document`, gồm ID/tên tài liệu, danh sách molecule, atom (ID, element, tọa độ, điện tích, showCarbonLabel) và bond (ID, hai đầu atom, loại liên kết dạng tên). Ghi nội dung vào file tạm trong cùng thư mục trước khi thay thế file đích. Tiêu đề cửa sổ có dấu `*` khi còn thay đổi chưa lưu.

Nút Open hoặc `Cmd+O` / `Ctrl+O` chọn một file JSON. `OpenDocumentService` đọc qua `IDocumentFileStore` rồi khôi phục document qua `IDocumentSerializer.Deserialize`. `JsonDocumentSerializer` kiểm tra version, trường bắt buộc, ID trùng/rỗng, tọa độ hữu hạn và loại bond; các overload `Molecule.AddAtom(Atom)` và `AddBond(Bond)` giữ ID gốc và kiểm tra cấu trúc liên kết. File không hợp lệ không thay document hoặc lịch sử hiện tại.

Chỉ sau khi đọc hợp lệ, Desktop kiểm tra `Session.IsDirty` và hiện `Views/UnsavedChangesDialog` nếu còn thay đổi chưa lưu. Chọn Hủy hoặc đóng hộp thoại giữ nguyên bản vẽ; chọn Bỏ thay đổi cho phép thay thế; chọn Lưu chỉ tiếp tục khi tệp đã lưu và không còn chỉnh sửa chưa lưu. ViewModel tạo `DocumentSession` mới ở trạng thái đã lưu, chuyển sang Select, xóa selection và bắt đầu lịch sử undo/redo mới. Save/Open dùng chung trạng thái bận để ngăn hai thao tác file chạy đồng thời.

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

Zoom hiện được quản lý bởi `Rendering/CanvasViewport.cs`, giới hạn từ 1% đến 400%. Khi giữ Ctrl/Cmd và cuộn chuột, điểm tài liệu dưới con trỏ giữ nguyên vị trí trên màn hình. Canvas áp dụng ma trận của viewport khi vẽ atom/bond; vị trí click được đổi ngược về tọa độ tài liệu trước khi hit-test hoặc thêm atom. Khi kéo atom, độ dịch chuột được chia cho mức zoom, còn ngưỡng bắt đầu kéo vẫn tính theo màn hình. Lưới đi cùng khung nhìn. Nút `100%` đặt lại cả zoom và độ dịch của khung nhìn; cuộn chuột trong lúc kéo atom được bỏ qua để tránh nhảy vị trí.

Zoom chỉ là trạng thái hiển thị trong Desktop, không thay đổi tọa độ Domain, không ghi vào JSON và không đi qua lịch sử undo/redo.

Canvas cũng nhận `PointerTouchPadGestureMagnify` để zoom bằng chụm/tách hai ngón trên trackpad macOS. Sự kiện này tách biệt với cuộn chuột; độ phóng đại của mỗi sự kiện được đổi thành hệ số `1 + Delta.Y`, rồi dùng chung phép zoom quanh con trỏ trong viewport. Cả hai cách zoom đều được bỏ qua trong lúc kéo atom.

Giữ `Space` và kéo bằng nút chuột trái để pan. Canvas hiện con trỏ bàn tay và ưu tiên pan trước thao tác của tool hiện tại; tool, selection và atom đang chờ nối không bị đổi. Độ dịch chuột trên màn hình được cộng thẳng vào offset của `CanvasViewport`, vì vậy tốc độ pan không phụ thuộc mức zoom. Thả `Space`, mất focus hoặc cửa sổ bị vô hiệu hóa sẽ kết thúc pan và nhả pointer capture; bắt đầu pan hủy preview kéo atom đang có. Đổi document/tool hoặc bấm `100%` cũng kết thúc lượt kéo. Zoom được bỏ qua trong lúc đang kéo để pan. Pan không đi qua command và không thay đổi document hay lịch sử undo/redo.

Vuốt hai ngón trên trackpad cũng pan trực tiếp theo cả hai trục: `PointerWheelChanged` dùng cả `Delta.X` và `Delta.Y`, đổi đơn vị cuộn sang độ dịch màn hình rồi gọi `CanvasViewport.PanBy`. Cuộn không giữ phím bổ trợ dùng để pan; giữ Ctrl hoặc Cmd khi cuộn dùng để zoom. Chụm/tách hai ngón vẫn dùng sự kiện magnify riêng để zoom. Cuộn để pan được bỏ qua trong lúc đang kéo atom hoặc đang pan bằng Space để tránh nhảy vị trí.

Renderer hiển thị công thức khung: carbon trung hòa đã có bond và không bật `ShowCarbonLabel` không vẽ nhãn C hoặc hình tròn, các bond gặp nhau đúng tại tọa độ carbon. Carbon đứng riêng có chấm nhỏ bán kính 3 để tìm được khi chỉnh sửa; chọn carbon hoặc chọn atom đầu để nối bond vẫn có dấu tâm và viền xanh/vàng. Các nguyên tố khác hiển thị ký hiệu bằng chữ màu, không có nền tròn. Carbon có điện tích vẫn hiện C kèm dấu điện tích, và các atom khác cũng hiển thị điện tích nếu có. Bond chừa khoảng trống quanh atom có nhãn; nhãn có nền trắng nhỏ để tránh nét vẽ/lưới che chữ.

Preview vòng dùng cùng quy tắc: carbon mới chỉ là các đỉnh của nét vòng. Các atom chung được truyền vào renderer để xác định đầu bond có cần chừa khoảng cho nhãn hay không; nối vào carbon trung hòa không để khoảng hở như khi còn hình tròn. Nhãn và điện tích của atom chung được vẽ lại rõ sau các nét preview. Đây chỉ là cách hiển thị của Desktop, không thay đổi tọa độ, ID, dữ liệu JSON, hit-test hay lịch sử command. Chưa tự tính/hiển thị hydrogen ngầm.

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

## 10. Thao tác editor hiện tại

| Thao tác | Cách dùng |
| --- | --- |
| Chọn công cụ | Cột trái: Edit / Atom / Bond / Ring hoặc V / A / B / R; mở app mặc định Edit |
| Chọn nguyên tố | C/N/O và More hiện trong Atom hoặc Edit khi không chọn bond; ẩn trong Bond/Ring. More mở danh sách 118 nguyên tố có tìm kiếm, đóng bảng sau khi chọn và hiện ký hiệu đang chọn trên nút |
| Thêm atom | Chọn nguyên tố rồi click trái vùng trống trong Atom; nút Atom bên trái hiện nguyên tố dùng để vẽ |
| Thay nguyên tố | Chọn nguyên tố rồi click atom có sẵn, tự về Edit và chọn atom vừa đổi; giữ Shift để tiếp tục thay. Hoặc trong Edit chọn atom rồi chọn nguyên tố trên thanh hoặc trong bảng More |
| Chọn atom/bond | Trong Edit click trực tiếp; rê chuột để thấy mục tiêu được highlight |
| Bỏ chọn hoặc hủy thao tác | Esc để hủy kéo/atom chờ nối và về Edit; click trống trong Edit để bỏ chọn |
| Kéo atom | Trong Edit giữ chuột trái và kéo atom |
| Xóa atom/bond | Trong Edit chọn đối tượng, bấm Delete/Backspace hoặc nút thùng rác góc dưới trái; xóa atom cũng xóa bond gắn với nó |
| Tạo bond | Bond, chọn bậc/kiểu rồi click hai atom hoặc kéo ra vùng trống để thêm carbon; tự về Edit và chọn bond mới. Giữ Shift để tiếp tục nối |
| Đổi loại bond | Trong Edit chọn bond rồi chọn loại hoặc bấm 1/2/3 |
| Tạo vòng | Ring, chọn Polygon/Benzene/Aromatic circle/Chair, xem preview và click; Polygon có 3–24 cạnh, các mẫu khác 6. Giữ Shift để đặt tiếp |
| Ghép vòng qua atom | Ring, rê sát atom, chọn hướng bằng con trỏ rồi click |
| Ghép vòng qua bond | Ring, rê giữa bond đơn, đưa con trỏ sang phía muốn đặt vòng rồi click |
| Hiện chữ C riêng | Trong Edit chọn carbon trung hòa rồi bật/tắt Show C |
| Pan | Vuốt hai ngón trên trackpad hoặc giữ Space và kéo chuột trái |
| Zoom | Chụm/tách hai ngón hoặc Ctrl/Cmd + cuộn; giới hạn 1–400% |
| Đặt lại khung nhìn | Nút icon cạnh số phần trăm đặt zoom về 100% và độ dịch về gốc |
| Undo/redo | Nút Undo/Redo; Cmd+Z / Cmd+Shift+Z trên macOS, Ctrl+Z / Ctrl+Shift+Z hoặc Ctrl+Y trên Windows/Linux |
| Lưu JSON | Lưu hoặc Cmd/Ctrl+S dùng tệp hiện tại; Lưu thành dùng Cmd/Ctrl+Shift+S |
| Mở JSON | Open hoặc Cmd/Ctrl+O; file được kiểm tra trước khi thay document, có hỏi khi đang có thay đổi chưa lưu |

Phím C/N/O chọn nhanh ba nguyên tố chính. Phím 1/2/3 chọn loại bond; trong Ring, phím 3–24 chọn số cạnh. Phím tắt không dành cho lúc nhập văn bản, điều khiển dropdown hoặc đang mở bảng nguyên tố. Esc đóng bảng nguyên tố trước, lần tiếp theo hủy thao tác canvas. Edit là tên hiển thị của `CanvasTool.Select`. Tự đổi tool và chọn đối tượng không tạo bước undo; nếu command thất bại thì giữ tool để sửa thao tác. Atom vẫn cho đặt liên tiếp ở vùng trống. H có thể là atom tường minh hoặc nhãn đi kèm; bộ tính H tự động có phạm vi hỗ trợ và cho nhập tay, xem CAPABILITIES.md.

Quy chuẩn giao diện hiện tại xem [UI_GUIDELINES.md](UI_GUIDELINES.md): token/style nằm trong `Themes`, thanh tùy chọn tự xuống dòng và bảng thuộc tính chiếm cột riêng cạnh canvas. Không sao chép kích thước cũ từ các bản thiết kế trước. Đợt mở rộng bổ sung kéo bond, chọn/kéo/copy cả phân tử và sơ đồ phản ứng (mục 11). Xuất PNG/SVG, căn chỉnh, lưu/khôi phục và fit xem [WORKFLOWS.md](WORKFLOWS.md); tra cứu tên chất có nguồn xem [PUBCHEM_LOOKUP.md](PUBCHEM_LOOKUP.md). PDF và sinh cấu trúc bằng AI còn ở lộ trình.

## 11. Vòng mở rộng, lập thể và sơ đồ phản ứng

- **Chọn cả cấu trúc:** double-click atom trong Edit hoặc chọn atom rồi bấm Molecule. Tập được chọn lấy từ đồ thị liên thông, không gom các mảnh rời chỉ vì chúng cùng nằm trong một `Molecule`. Kéo một atom đang chọn để di chuyển toàn bộ; Copy/Paste hoặc Ctrl/Cmd+C/V sao chép nội bộ ứng dụng, tạo ID mới và giữ nguyên liên kết, điện tích, nhãn C, mẫu vòng và kiểu nêm. Delete xóa cả phần được chọn.
- **Kéo bond:** trong Bond, kéo từ atom ra vùng trống để thêm carbon và bond trong một command. Kéo từ vùng trống tạo đoạn C–C; thả vào atom có sẵn để nối. Đầu mới được căn góc 30° và dài 72 đơn vị. Cách click hai atom vẫn dùng được. Giữ Shift để tiếp tục công cụ.
- **Mẫu vòng:** Polygon (3–24 cạnh), Benzene (ba liên kết đôi xen kẽ), Aromatic circle (sáu bond aromatic và vòng tròn), Chair (hình chiếu vòng sáu dạng ghế). Left/Right hoặc nút xoay đổi hướng mẫu 30°; khi ghép qua bond, cạnh chung quyết định hướng và con trỏ quyết định phía. Vòng dùng chung đỉnh hoặc cạnh có preview khớp command.
- **Lập thể:** `Bond.Style` độc lập với `Bond.Order`, gồm Plain, SolidWedge, HashedWedge, Wavy. Nêm/nét lượn là kiểu của liên kết đơn. Chọn kiểu nêm sẽ chuyển bond sang Single; chuyển bậc sang Double/Triple/Aromatic sẽ bỏ nêm. Nút ⇄ đảo đầu nhọn của nêm đã chọn qua `StereoReversed`, giữ nguyên ID và hai đầu liên kết. Chưa có tự gán R/S hoặc suy luận tính quang hoạt.
- **Sơ đồ phản ứng:** nút → hoặc phím T mở Forward arrow / Equilibrium / Text / Plus sign. Kéo để tạo mũi tên; click để đặt mũi tên mặc định 144 đơn vị hoặc thêm chữ/dấu +. Edit chọn từng đối tượng; kéo thân để di chuyển, kéo đầu mũi tên để thay chiều dài/hướng. Panel bên phải sửa thuốc thử trên mũi tên, điều kiện bên dưới hoặc nội dung chữ, bấm Apply để ghi một command. Sơ đồ thể hiện bố cục người dùng vẽ, chưa có dự đoán sản phẩm hay liên kết ngữ nghĩa reactant/product.
- **Lưu/mở:** JSON ghi `formatVersion: 4`, đọc các bản 1, 2, 3 và 4. Bond cũ thiếu style mặc định Plain; file thiếu rings/diagramItems mặc định rỗng. `DeepClone` bao gồm tất cả metadata mới nên undo/redo và snapshot khi lưu không mất đối tượng.

`RingTemplateGeometry` dùng chung cho preview và command; `RingBuilder` ở Application tạo graph và metadata vòng. `Molecule.Rings` lưu thứ tự đỉnh để renderer đặt nét đôi vào trong vòng benzen và xác định vòng tròn thơm; xóa một cạnh hoặc đỉnh sẽ bỏ metadata của vòng bị phá. Vòng tròn chỉ hiện khi toàn bộ cạnh của vòng còn mang bậc Aromatic.

`DiagramItem` và `DiagramItemKind` ở Domain/Documents lưu tọa độ và chữ. `DiagramRenderer` ở Rendering vẽ và tính vùng chọn. Các command Add/Edit/DeleteDiagramItem xử lý lịch sử; chữ và mũi tên không nằm trong graph phân tử. Các file partial `.Editing.cs` nhóm phần tương tác mở rộng của canvas, ViewModel và cửa sổ; canvas chỉ giữ preview và phát yêu cầu, không thực thi command.

Quy ước biểu diễn tham khảo [IUPAC 2006 — stereochemical configuration](https://publications.iupac.org/publications/pac/2006/7810/7810x1897.html). Mẫu ghế không phải mô hình 3D. Đợt mở rộng bổ sung hai dáng ghế và metadata mặt Up/Down cho nhóm thế; vị trí axial/equatorial được xác định trong mẫu ghế đang chọn. Chưa tự suy luận mặt nhóm thế từ một hình vẽ bất kỳ.

## 12. Mở rộng biểu diễn và tổ chức để học

Code hiện tại tách `Views`, `ViewModels`, `Controls`, `Input` và `Rendering`. Command chia theo Atoms/Bonds/Rings/Groups/Projections/Selection/Diagram. Chi tiết đường đi của từng thao tác xem [hướng dẫn học](LEARNING_GUIDE.md).

- `AtomNotation` giữ isotope/H/electron/partial charge/nhãn R-S và ký hiệu query; `HydrogenCalculator` áp dụng quy tắc cục bộ có override. `AtomLabelRenderer` đặt nhãn quanh ký hiệu nguyên tố và tính khoảng chừa bond theo kích thước chữ.
- `BondKind` giữ riêng covalent/coordinate/hydrogen/interaction; cạnh hydrogen/interaction không gom thành một nhóm liên thông. `BondRenderer` phụ trách loại nét và nhãn bond.
- `ChemicalGroup` chứa tập atom thật và anchor. Thu gọn chỉ đổi cách nhìn; nội bộ vẫn có graph. Sửa thành phần atom sẽ bỏ/bung alias cần thiết để không che thông tin đã thay đổi.
- `ChemicalBracket` chứa IDs của atom trong vùng, kiểu ngoặc, nhãn lặp và charge; bounds tính lại khi atom di chuyển.
- `DrawingProjection` chứa các atom của hình chiếu. Với Newman, hai atom ở trục có vị trí hiển thị trùng nhau, cạnh trục ẩn và carbon phía sau có vòng tròn; di chuyển một tâm sẽ giữ hai tâm cùng vị trí.
- `RingSubstituent` giữ bond, ring, anchor và mặt Up/Down. Lật ghế tính lại hình học và nhánh gắn, giữ IDs và mặt nhóm thế; trạng thái không xác định hay hệ vòng bị khóa sẽ bị từ chối nguyên khối.
- `Molecule.Annotations.cs` kiểm tra và dọn các tham chiếu metadata. Clone và copy/paste dùng chung phép remap cho atom/bond/ring, tránh mất nhãn và tham chiếu cũ.

## 13. Workflow và tra cứu hiện tại

- Desktop `Export` dùng renderer Avalonia/Skia chung để tạo PNG/SVG; bounds có typography ở `Rendering/Documents`.
- Application `Commands/Layout` nhận bounds thuần dữ liệu, tính độ dịch và ghi cả bố cục trong một Undo.
- Desktop `MainWindow.Files`/`.Recovery` điều phối lưu, đường dẫn và lifecycle; Infrastructure `Recovery` ghi snapshot theo ID, không sửa tệp gốc hoặc lịch sử.
- `IStructureResolver` và `ResolvedStructure` ở Application tách hợp đồng tra cứu khỏi HTTP PubChem ở Infrastructure. Parser trả graph đã đối chiếu công thức; UI cho xem trước, xác nhận rồi nhập qua command. `StructureOrigin` ở Domain lưu nguồn khởi tạo, được clone/remap/lưu cùng graph.

Xem [WORKFLOWS.md](WORKFLOWS.md) và [PUBCHEM_LOOKUP.md](PUBCHEM_LOOKUP.md) cho luồng, giới hạn và kiểm tra. Sinh cấu trúc bằng AI và xuất PDF vẫn là định hướng.

## 14. Kết luận

Kiến trúc này giữ được trải nghiệm desktop đơn giản của Avalonia nhưng không khóa business logic vào UI. Phần khó và có giá trị lâu dài là `ChemicalDocument`, command editing, validation và các interface cho resolver/AI/export. Những phần đó cần ổn định trước khi thêm nhiều chức năng giao diện.
