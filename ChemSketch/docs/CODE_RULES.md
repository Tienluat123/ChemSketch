# Quy tắc tổ chức code

## 1. Cấu trúc thư mục

```text
ChemSketch.slnx
ChemSketch/                         Project desktop Avalonia
  Program.cs, App.axaml(.cs)        Khởi động ứng dụng
  MainWindow.axaml(.cs)            Cửa sổ chính và input của cửa sổ
  MainWindowViewModel.cs           Trạng thái của cửa sổ chính
  Views/                          Hộp thoại giao diện, gồm UnsavedChangesDialog.axaml(.cs)
  Controls/                       Control tùy chỉnh, gồm MoleculeCanvas.cs
  Input/                          CanvasTool.cs và nhận diện vị trí click trong MoleculeHitTester.cs
  Rendering/                      Vẽ atom/bond, gồm MoleculeRenderer.cs
                                  CanvasViewport.cs quản lý zoom và đổi tọa độ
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
- Interface đặt tiền tố `I`: `IMoleculeSerializer.cs`.
- Thư mục gốc project desktop giữ phần khởi động và shell của cửa sổ chính; control và input đặt trong thư mục tương ứng.
- Namespace theo project và thư mục, ví dụ `ChemSketch.Controls` và `ChemSketch.Input`.
- `MoleculeCanvas` kế thừa `Control` và tự vẽ bằng C#, nên không cần file `.axaml` riêng. Canvas nhận input, giữ preview và phát yêu cầu; thay đổi dữ liệu thật đi qua command.
- `MoleculeRenderer` nhận document và tọa độ hiển thị từ canvas để vẽ atom/bond, bao gồm preview khi kéo. Renderer không thay đổi document hoặc thực thi command.
- `CanvasViewport` giữ zoom và độ dịch của khung nhìn, đổi giữa tọa độ tài liệu và màn hình. Zoom không sửa document, không lưu vào JSON và không tạo bước undo.

## 3. Quy tắc phụ thuộc

```text
Presentation → Application → Domain
Infrastructure → Application/Domain
Domain → không phụ thuộc tầng nào
```

- `Domain` không được tham chiếu Avalonia.
- Không đặt logic hóa học trong XAML.
- Code-behind chỉ xử lý lifecycle hoặc input đặc biệt của giao diện.
- Mọi thay đổi phân tử quan trọng đi qua command để hỗ trợ undo/redo.

## 4. Quy tắc phát triển

- Mỗi lần chỉ làm một chức năng nhỏ.
- Sau mỗi chức năng phải build. Trước khi thêm test phải trao đổi với người dùng, và chỉ thêm những test thật sự cần thiết.
- Không thêm AI hoặc chemistry nâng cao trước khi editor cơ bản ổn định.
- Không sửa nhiều module không liên quan trong cùng một bước.
- Tên biến và method phải rõ nghĩa, không dùng tên một ký tự.
- Dữ liệu phân tử phải tách khỏi cách hiển thị trên canvas.

## 5. Thứ tự phát triển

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
