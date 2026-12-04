# ChemSketch - Product Proposal

> Trạng thái hiện tại: editor 2D đã có xuất PNG/SVG, căn chỉnh, lưu/khôi phục, vừa khung và tra tên/CID qua PubChem có nguồn, không cần API key. Tra cứu là tích hợp bản ghi, chưa phải AI sinh cấu trúc. Xem [CAPABILITIES.md](CAPABILITIES.md), [WORKFLOWS.md](WORKFLOWS.md), [PUBCHEM_LOOKUP.md](PUBCHEM_LOOKUP.md) và [LEARNING_GUIDE.md](LEARNING_GUIDE.md); các mục AI/PDF bên dưới là định hướng dài hạn.

## 1. Tổng quan

ChemSketch là ứng dụng desktop đa nền tảng viết bằng C#/.NET. Ứng dụng kế thừa nhiều cách tương tác quen thuộc của ChemDraw để người dùng có thể vẽ và chỉnh sửa cấu trúc hóa học dễ dàng.

ChemSketch hướng đến một editor hóa học rộng hơn: có thể biểu diễn chất hữu cơ, chuỗi phản ứng và các nội dung hóa học nâng cao, đồng thời hỗ trợ AI tạo cấu trúc từ tên chất.

## 2. Vấn đề cần giải quyết

Việc vẽ chất hữu cơ và chuỗi phản ứng cho tài liệu, bài tập hoặc đề thi thường tốn nhiều thời gian. Người dùng phải tự tìm hoặc tự vẽ từng chất, căn chỉnh liên kết, thêm điều kiện phản ứng và xuất hình ảnh.

ChemSketch giữ lại trải nghiệm vẽ quen thuộc nhưng rút ngắn các thao tác lặp lại bằng AI và các công cụ hỗ trợ chuyên biệt.

## 3. Khác biệt so với ChemDraw

| Nội dung        | ChemDraw                         | ChemSketch                                               |
| --------------- | -------------------------------- | -------------------------------------------------------- |
| Mục tiêu        | Vẽ hóa học tổng quát             | Vẽ, chỉnh sửa và tạo nhanh nội dung hóa học              |
| Cách sử dụng    | Phần lớn thao tác thủ công       | Có AI tạo cấu trúc từ tên chất                           |
| Đối tượng chính | Phân tử và bản vẽ                | Phân tử, chuỗi phản ứng và sơ đồ nhiều bước              |
| Mở rộng         | Tập trung vào khả năng biểu diễn | Hướng đến hóa học lập thể, quang hoạt và cơ chế phản ứng |
| Kết quả         | Hình vẽ hóa học                  | Hình vẽ có thể chỉnh sửa, lưu và xuất PDF/PNG            |
| Định hướng      | Công cụ hoàn thiện               | Editor linh động, phát triển dần theo nhu cầu            |

ChemSketch kế thừa lõi tương tác của ChemDraw nhưng không đặt mục tiêu thay thế toàn bộ ChemDraw trong phiên bản đầu.

## 4. Chức năng chính

| Nhóm chức năng   | Nội dung                                                                 | Mức ưu tiên |
| ---------------- | ------------------------------------------------------------------------ | ----------- |
| Editor hóa học   | Vẽ nguyên tử, liên kết đơn/đôi/ba, vòng và nhóm chức                     | Bắt buộc    |
| Chỉnh sửa        | Chọn, di chuyển, sao chép, xóa, đổi liên kết và chỉnh điện tích          | Bắt buộc    |
| Canvas           | Zoom, pan, căn chỉnh, bố cục và undo/redo                                | Bắt buộc    |
| Chuỗi phản ứng   | Mũi tên, thuốc thử, dung môi, nhiệt độ, xúc tác và nhiều bước            | Cao         |
| AI tạo chất      | Nhập tên chất, tạo cấu trúc trên canvas và cho phép chỉnh sửa            | Sau bộ biểu diễn |
| Biểu diễn chất   | Nhãn atom, Lewis, đồng vị, nhóm chức, lập thể, hình chiếu, ngoặc/polymer | Ưu tiên hiện tại |
| Xuất nội dung    | Export PNG và PDF để chèn vào Word, Markdown, LaTeX hoặc tài liệu đề thi | Bắt buộc    |

### AI tạo cấu trúc từ tên chất

Người dùng nhập tên chất, ví dụ:

```text
benzene
ethanol
2-methylpropene
axit axetic
```

Ứng dụng tạo cấu trúc tương ứng trên canvas. Cấu trúc này có thể chỉnh sửa như cấu trúc được vẽ thủ công: di chuyển nguyên tử, đổi liên kết, thêm nhóm chức, sửa điện tích và đưa vào chuỗi phản ứng.

Kết quả AI phải đi qua bộ phân giải tên chất và kiểm tra hóa học. Với tên mơ hồ hoặc kết quả không chắc chắn, ứng dụng phải cảnh báo và cho phép người dùng xác nhận hoặc sửa lại.

## 5. Kế hoạch phát triển

| Bản                      | Phạm vi chính                                                          | Kết quả cần đạt                             |
| ------------------------ | ---------------------------------------------------------------------- | ------------------------------------------- |
| Bản 1 - Editor cơ bản    | Canvas, nguyên tử, liên kết, vòng, chọn, di chuyển, xóa, undo/redo     | Vẽ và chỉnh sửa được phân tử cơ bản         |
| Bản 2 - Editor mở rộng   | Điện tích, đồng vị, chú thích, căn chỉnh và bố cục tự động             | Tạo được hình hóa học rõ ràng, dễ chỉnh sửa |
| Bản 3 - Biểu diễn chất   | Lewis, đồng vị, nhóm, hình chiếu, vòng và ngoặc/polymer               | Dựng được các dạng biểu diễn 2D đã xác định |
| Bản 4 - AI tạo chất      | Nhập tên chất, tạo cấu trúc, cảnh báo kết quả và chỉnh sửa thủ công    | Tạo nhanh chất hữu cơ từ tên                |
| Bản 5 - Tự động hóa nâng cao | Suy luận cấu hình, cơ chế và định dạng chuyên ngành              | Các thuật toán ngoài phần vẽ thủ công      |

## 6. Scope

### Trong scope phiên bản đầu

- Ứng dụng desktop chạy trên macOS.
- Canvas vẽ và chỉnh sửa cấu trúc hóa học.
- Nguyên tử, liên kết, vòng và nhóm chức phổ biến.
- Undo/redo, zoom và pan.
- Lưu/mở dữ liệu nội bộ.
- Chuỗi phản ứng ở mức biểu diễn.
- Export PNG và PDF.
- Nhập tên chất phổ biến để tạo cấu trúc có thể chỉnh sửa.

### Ngoài scope phiên bản đầu

- Template bài tập.
- Tạo đề, đáp án hoặc lời giải tự động.
- Mô phỏng phản ứng thực tế.
- Tự chứng minh cơ chế phản ứng.
- Tính toán quantum chemistry.
- Dự đoán chính xác sản phẩm của mọi phản ứng.
- Cơ sở dữ liệu đầy đủ của mọi hợp chất.
- Đồng bộ cloud và cộng tác nhiều người.

## 7. Công nghệ và cấu trúc dự kiến

- **C# / .NET 10**: ngôn ngữ và runtime chính.
- **Avalonia UI**: giao diện desktop đa nền tảng.
- **XAML và MVVM**: giao diện, binding và trạng thái.
- **JSON**: định dạng lưu trữ nội bộ ban đầu.
- **Skia/SVG/PDF**: render và xuất nội dung.
- **Chemistry toolkit**: mô hình hóa phân tử, liên kết và hóa trị.
- **Name resolver + AI**: phân tích tên chất và tạo cấu trúc.

```text
Domain          Atom, Bond, Molecule, Reaction
Application     Command, undo/redo, use case
Chemistry       Hóa trị, tên chất, validation
Presentation    Avalonia View, ViewModel, Canvas
Infrastructure  JSON, file, PNG/PDF, AI service
```

## 8. Rủi ro

| Rủi ro              | Tác động                                  | Cách xử lý                                                |
| ------------------- | ----------------------------------------- | --------------------------------------------------------- |
| AI tạo sai cấu trúc | Người dùng có thể sử dụng chất không đúng | Kết hợp AI với name resolver, validation và bước xác nhận |
| Tên chất mơ hồ      | Không xác định được cấu trúc duy nhất     | Hiển thị các khả năng và yêu cầu người dùng chọn          |
| Phụ thuộc mạng      | Không tạo được chất khi mất mạng          | Có fallback cho chất phổ biến và không làm mất dữ liệu    |
| Phạm vi quá rộng    | Dự án kéo dài, khó kiểm soát              | Phát triển theo từng bản, ưu tiên editor trước            |
| Canvas chậm         | Trải nghiệm kém khi sơ đồ lớn             | Tách model khỏi UI và tối ưu render theo vùng             |

## 9. Tiêu chí thành công ban đầu

Phiên bản đầu đạt yêu cầu khi người dùng có thể tự vẽ hoặc nhập tên một chất, chỉnh sửa cấu trúc, tạo một chuỗi phản ứng đơn giản, lưu lại và xuất PNG/PDF rõ ràng để chèn vào tài liệu.
