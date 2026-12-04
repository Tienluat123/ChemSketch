# Quy tắc tổ chức code

## 1. Cấu trúc thư mục

```text
ChemSketch.slnx
ChemSketch/                         Project desktop Avalonia
  Program.cs, App.axaml(.cs)        Khởi động ứng dụng
  Views/                          MainWindow.axaml(.cs), partial theo chức năng và hộp thoại
  ViewModels/                     MainWindowViewModel và các partial theo chức năng
  Themes/                         Token giao diện và style control dùng chung
  Controls/                       Control tùy chỉnh, gồm MoleculeCanvas.cs
  Input/                          CanvasTool.cs, MoleculeHitTester.cs và RingPlacementResolver.cs
  Rendering/                      Vẽ atom/bond, gồm MoleculeRenderer.cs
                                  CanvasViewport.cs quản lý zoom, pan và đổi tọa độ
  Export/                         Xuất PNG/SVG bằng renderer chung của desktop
  docs/                           Proposal, kiến trúc và quy tắc code
src/
  ChemSketch.Domain/              Dữ liệu phân tử và quy tắc toàn vẹn
  ChemSketch.Application/         Command, phiên tài liệu và undo/redo
  ChemSketch.Infrastructure/      Adapter file, JSON, export và dịch vụ ngoài
```

## 2. Quy tắc file

- Mỗi class chính nằm trong một file riêng.
- Tên file trùng với tên class: `Molecule.cs` chứa `Molecule`.
- View dùng cặp file: `MainWindow.axaml` và `MainWindow.axaml.cs`.
- ViewModel đặt hậu tố `ViewModel`: `MainWindowViewModel.cs`.
- Interface đặt tiền tố `I`: `IDocumentSerializer.cs`.
- Thư mục gốc project desktop giữ phần khởi động và shell của cửa sổ chính; control và input đặt trong thư mục tương ứng.
- Namespace theo project và thư mục, ví dụ `ChemSketch.Views`, `ChemSketch.ViewModels`, `ChemSketch.Controls` và `ChemSketch.Application.Commands.Atoms`.
- `.editorconfig` giữ indent, xuống dòng và dấu ngoặc nhất quán; khi format chỉ bao gồm các file liên quan đến phần đang làm.
- `MoleculeCanvas` kế thừa `Control` và tự vẽ bằng C#, nên không cần file `.axaml` riêng. Canvas nhận input, giữ preview và phát yêu cầu; thay đổi dữ liệu thật đi qua command.
- `MoleculeRenderer` nhận document và tọa độ hiển thị từ canvas để vẽ atom/bond, bao gồm preview khi kéo. Renderer không thay đổi document hoặc thực thi command.
- Công thức khung là quy tắc hiển thị ở renderer: carbon trung hòa đã nối và không bật `ShowCarbonLabel` không có nhãn/hình tròn, atom có nhãn thì bond phải chừa khoảng trống. Preview dùng cùng cách vẽ và dữ liệu atom chung, không thay đổi hit-test hoặc Domain.
- `Atom.ShowCarbonLabel` lưu lựa chọn hiện C theo từng atom; chỉ sửa qua `SetCarbonLabelVisibilityCommand`, sao chép khi clone và lưu trong JSON. File cũ thiếu trường này mặc định false; carbon có điện tích, đồng vị, electron hoặc nhãn đặc biệt phải giữ nhãn.
- `CanvasViewport` giữ zoom và độ dịch của khung nhìn, đổi giữa tọa độ tài liệu và màn hình. Zoom/pan không sửa document, không lưu vào JSON và không tạo bước undo.

## 3. Quy tắc phụ thuộc

```text
Presentation → Application → Domain
Infrastructure → Application/Domain
Domain → không phụ thuộc tầng nào
```

- `Domain` không được tham chiếu Avalonia.
- Đo vùng nội dung có chữ thuộc `Rendering/Documents/DocumentDrawingBounds` ở Desktop. Xuất PNG/SVG ở `Export` dùng cùng renderer với canvas, không vẽ lại quy tắc hóa học trong adapter riêng.
- Căn chỉnh dùng `DrawingBox` thuần Domain và `LayoutPlanner` ở Application; UI cung cấp kích thước nhãn rồi `ArrangeDrawingCommand` dịch cả cấu trúc liên thông trong một bước Undo.
- Hướng dẫn có hình ở `Controls/Help`, dùng graph ví dụ độc lập và renderer chung; chỉ dựng khi hiển thị, không đưa ví dụ vào lịch sử hay tài liệu người dùng.
- Autocomplete đi qua `IStructureSuggestionProvider`; debounce/hủy/kết quả cũ được xử lý trong partial Suggestions của dialog. Alias tiếng Việt phải có ánh xạ rõ; lịch sử tra cứu thuộc cấu hình app và chỉ ghi sau nhập thành công.
- Tra cứu đi qua `IStructureResolver`; HTTP, kiểm tra bản ghi PubChem và chuẩn hóa dữ liệu ở Infrastructure/Lookup. Xem trước chưa sửa document; xác nhận mới thực thi `PasteFragmentCommand`.
- `StructureOrigin` ghi nguồn khởi tạo của tập Atom. Phải remap khi copy, giữ trong clone/JSON, bỏ khi tập Atom không còn đầy đủ. Không coi metadata nguồn là chứng nhận bản vẽ đã sửa vẫn trùng CID.
- Lưu và khôi phục dùng snapshot/revision; zoom/fit, xuất và bản nháp định kỳ không tạo Undo. Chỉ đổi đường dẫn hiện tại sau khi thao tác tệp thành công.
- Không đặt logic hóa học trong XAML.
- Code-behind chỉ xử lý lifecycle hoặc input đặc biệt của giao diện.
- Mọi thay đổi phân tử quan trọng đi qua command để hỗ trợ undo/redo.
- Đổi nguyên tố atom dùng `ChangeAtomElementCommand`, giữ ID, vị trí, điện tích, nhãn C và các bond cũ; reset notation đặc thù nguyên tố cũ và bung nhóm viết tắt nếu cấu trúc bên trong đã đổi. Tool Atom click trúng atom thì thay nguyên tố; chỉ click vùng trống mới tạo atom mới. Đặt lại cùng nguyên tố không tạo lịch sử.
- Edit (`CanvasTool.Select`) là chế độ mặc định. Sau khi tạo bond, đặt vòng hoặc thay nguyên tố bằng click, ViewModel tự về Edit; giữ Shift lúc click cuối để tiếp tục công cụ. Đổi tool và chọn đối tượng không tạo command hoặc bước undo; command thất bại giữ nguyên tool. Atom ở vùng trống vẫn đặt liên tiếp.
- Thêm vòng dùng `AddRingCommand` cho vòng độc lập, `AddRingOnBondCommand` để ghép qua bond phù hợp hoặc `AddRingOnAtomCommand` để dùng chung một atom. Mỗi command tạo toàn bộ phần mới trong một bước lịch sử. Canvas dùng `RingPlacementResolver` để phát yêu cầu giống vị trí preview, ưu tiên atom trước bond và không tự sửa document.
- `RingGeometry` ở Domain/Geometry tính đỉnh vòng đều 3–24 cạnh để command và preview dùng chung. Vòng độc lập hoặc ghép qua atom có cạnh 72 đơn vị; vòng ghép qua bond giữ độ dài của bond chung. Preview được renderer vẽ trực tiếp, không tạo atom/bond trong document.

- `RingTemplateGeometry` mở rộng hình học cho Benzene/Aromatic/Chair; `RingBuilder` tạo graph và `Ring` metadata chung. Xóa cạnh/đỉnh phải bỏ metadata vòng bị phá. Renderer chỉ vẽ vòng tròn nếu đủ cạnh aromatic.
- `BondStyle` và `StereoReversed` lưu riêng với bậc liên kết. Đổi kiểu lập thể đi qua `ChangeBondStyleCommand`; chuyển sang bậc khác Single phải bỏ kiểu nêm.
- `MolecularGraph` xác định nhóm liên thông để chọn/kéo/copy cả phân tử. Clipboard nội bộ dùng snapshot và remap ID khi paste; chọn đối tượng không tạo lịch sử.
- Trong Chỉnh sửa, kéo Bond thuộc cấu trúc hoặc bên trong mẫu vòng sẽ di chuyển Molecule liên thông; nhấp Bond vẫn chọn thuộc tính. Kéo Atom riêng và kéo phần đã chọn giữ hành vi tương ứng. Preview không sửa tài liệu, thả chuột ghi một `MoveFragmentCommand`; Esc/mất capture hủy preview. Dùng tọa độ cửa sổ cho khoảng kéo để thay đổi bố cục không làm nhảy cấu trúc.
- Xoay cấu trúc đã vẽ dùng `RotateFragmentCommand` và `RotationGeometry`; ViewModel mở rộng lựa chọn thành các cấu trúc liên thông hoàn chỉnh để giữ độ dài Bond. Xoay quanh trung bình tọa độ Atom, giữ nguyên ID và metadata, một lần bấm ghi một bước Undo. Xoay mẫu sắp đặt (`RotateRing`) là thao tác riêng, không sửa tài liệu.
- Cơ chế dùng `DiagramAnchor` tham chiếu Atom/Bond và offset trong hệ trục Bond; `MechanismGeometry`/`QuadraticCurve` thuần Domain dùng chung cho preview, commit và hit-test. `DocumentSession.Execute` đồng bộ/xóa điểm bám hỏng trong cùng transaction. Copy/paste remap cả Bond tham chiếu; PNG/SVG đo cả đường cong. Luồng học và giới hạn xem [MECHANISMS.md](MECHANISMS.md).
- `DiagramItem` lưu mũi tên/chữ/dấu cộng riêng trong tài liệu. Thêm/sửa/xóa đi qua command; renderer và canvas không sửa đối tượng thật khi preview. JSON bản mới phải đọc được các bản cũ thiếu metadata mới.
- Các partial `.Editing.cs` nhóm phần chỉnh sửa mở rộng của MainWindow, MainWindowViewModel và MoleculeCanvas. Không đặt command hoặc công thức hình học vào code-behind.

## 4. Quy tắc phát triển

- Có thể làm một đợt nhiều chức năng liên quan khi người dùng yêu cầu; chia thành các mốc có thể build và kiểm tra.
- Sau mỗi chức năng phải build. Trước khi thêm test phải trao đổi với người dùng, và chỉ thêm những test thật sự cần thiết.
- Ưu tiên hoàn thiện khả năng biểu diễn chất trước UX, AI và tiện ích. Dữ liệu phải clone/lưu/undo đúng cùng lúc với từng chức năng.
- Không sửa nhiều module không liên quan trong cùng một bước.
- Tên biến và method phải rõ nghĩa, không dùng tên một ký tự.
- Dữ liệu phân tử phải tách khỏi cách hiển thị trên canvas.

## 5. Tài liệu học và phạm vi

- `LEARNING_GUIDE.md` là bản đồ đọc code theo thao tác và trách nhiệm.
- `WORKFLOWS.md` mô tả xuất hình, căn chỉnh, lưu/khôi phục và fit; `PUBCHEM_LOOKUP.md` ghi luồng tên/CID, giới hạn dữ liệu và ví dụ trình bày CV. Tra cứu PubChem là tích hợp dữ liệu, không quảng bá như AI sinh phân tử.
- `CAPABILITIES.md` phân biệt chức năng đã có, đang kiểm tra và giới hạn.
- `GROUP_LIBRARY.md` liệt kê Group, điểm gắn và đường đi từ catalog/factory đến command. Thêm nhóm phải dùng graph thật và khóa ổn định; lựa chọn trong thư viện dùng Tag, không dùng vị trí đã lọc/sắp xếp làm enum.
- `RING_LIBRARY.md` liệt kê mẫu Ring và luồng đặt/ghép. Số đỉnh cố định lấy từ `RingTemplateCatalog`, không mặc định mọi mẫu là 6. Thumbnail, preview và command phải dùng cùng hình học và kiểu nét; không suy luận lập thể từ nét phối cảnh Bold.
- `UI_GUIDELINES.md` quy định bố cục, kích thước, màu, font và trạng thái giao diện. Khi sửa UI phải đọc tài liệu này và dùng lại token/style trong `Themes`; không tự đặt màu hoặc chiều cao khác cho từng màn hình.
- Skill `$chemsketch-development` dùng các tài liệu này làm nguồn quy tắc của repo.
- Command được đặt trong thư mục theo tính năng, namespace theo thư mục. Không gom mọi thay đổi vào canvas hay ViewModel gốc.
- Nhãn H, điện tích, đồng vị, electron, nhóm viết tắt, ngoặc và lập thể phải gắn vào dữ liệu phù hợp; free text chỉ dành cho chú thích độc lập.

## 6. Thứ tự phát triển

```text
Program/App
→ MainWindow
→ Layout giao diện
→ Domain model
→ Canvas
→ Vẽ atom/bond
→ Undo/redo
→ Chuỗi phản ứng
→ AI tạo chất
→ Export PNG/PDF
```
