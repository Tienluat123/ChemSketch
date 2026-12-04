# Tên chất → cấu trúc có nguồn PubChem

Bấm **Tra cứu** trên thanh đầu, nhập tên English như `aspirin`, `ethanol`, `L-alanine` hoặc CID như `2244`. Chọn **Tra cứu**, xem hình và thông tin bản ghi rồi bấm **Thêm vào bản vẽ**. Tính năng cần Internet, không cần API key.

Kết quả hiển thị công thức, CID, tên do PubChem cung cấp và nút mở bản ghi gốc. Tra cứu/xem trước không sửa tài liệu. Khi xác nhận, toàn bộ cấu trúc được đặt ở giữa vùng nhìn và được chọn để di chuyển/xoay; một lần Undo bỏ cả lần nhập. Có thể dừng yêu cầu đang chạy hoặc hủy cửa sổ. Đổi tên tìm kiếm sẽ vô hiệu hóa kết quả cũ để tránh nhập nhầm bản ghi.

## Gợi ý tên và lịch sử trên máy

- Gõ từ 2 ký tự: danh sách bên trái lấy gợi ý gần đúng từ PubChem sau khi ngừng gõ 350 ms. Có tối đa 8 mục, gồm kết quả online, tên Việt thông dụng và chất đã thêm trước đó. CID được tra trực tiếp, không gọi autocomplete.
- Click một gợi ý để tra và xem hình, hoặc nhấn ↓ từ ô tên để chọn rồi Enter. Trong danh sách, ↑/↓ chuyển mục, Enter xem cấu trúc và Esc quay về ô tên.
- Có thể gõ `axit axetic`, `etanol`, `benzen`, `cafein` hoặc tên Việt có dấu tương ứng với bảng alias hiện có. Đây là từ điển nhỏ có ánh xạ rõ, không phải bộ hiểu tiếng Việt tự do hoặc model AI. Không tự chọn chất khi chỉ nhập một mô tả mơ hồ.
- Khi đổi tên, kết quả đang xem bị vô hiệu hóa ngay; phản hồi cũ không được thay kết quả mới. Có thể sửa tên khi đang tra. Không lấy được autocomplete vẫn cho tra tên/CID trực tiếp và giữ gợi ý cục bộ.
- Sau khi cấu trúc được thêm thành công, app nhớ tối đa 12 CID gần nhất trong `lookup-history.json`. Mở lại Tra cứu với ô tên trống để xem; nút Xóa lịch sử dọn tệp này. Chỉ xem trước hoặc hủy không thêm lịch sử.
- Lịch sử là tùy chọn của app, không nằm trong bản vẽ hoặc Undo. Lịch sử không tự chứa cấu trúc nên tra lại vẫn cần mạng. Vị trí lưu dùng `CHEMSKETCH_DATA_DIR` nếu có, nếu không dùng `LocalApplicationData/ChemSketch`.

`IStructureSuggestionProvider`/`StructureSuggestion` ở Application định nghĩa hợp đồng. `PubChemSuggestionProvider` ở Infrastructure gọi autocomplete, cache tối đa 32 truy vấn trong 5 phút; `CompoundNameAliases` giữ ánh xạ tên Việt. `StructureLookupHistory` ghi qua tệp tạm rồi thay thế bằng adapter file chung. `StructureLookupDialog.Suggestions.cs` chỉ điều phối debounce, hủy, danh sách và bàn phím; parser cấu trúc không thay đổi.

Không cài AI runtime, tải model hoặc thêm package cho phần gợi ý này. Hướng phát triển AI qua mạng vẫn tùy chọn về sau.

## Xử lý dữ liệu

1. `Application/Documents/IStructureResolver` định nghĩa hợp đồng lấy cấu trúc; `ResolvedStructure` chứa kết quả chưa đưa vào document.
2. `Infrastructure/Lookup/PubChemStructureResolver` gọi PubChem PUG REST với bản ghi 2D. Nó xử lý timeout, hủy, không tìm thấy và phản hồi dịch vụ bận. Tên có nhiều bản ghi cần được làm rõ bằng CID.
3. `PubChemStructureParser` kiểm tra ID, nguyên tố, tọa độ, Bond order và annotation. Wedge-up/down được ánh xạ thành Solid/Hashed wedge, giữ hướng đầu Bond. Ký hiệu aromatic giữ cách viết Kekulé trong dữ liệu gốc.
4. Công thức được tính từ graph bằng quy tắc H hiện có và đối chiếu với công thức nguồn, kể cả điện tích tổng. H thông thường được chuyển sang H ẩn; H đồng vị và H gắn Bond lập thể được giữ. Công thức được kiểm tra lại sau bước này.
5. Tọa độ được đổi trục và chuẩn hóa chiều dài Bond trung bình về 72 đơn vị. Các chu trình graph tìm được được lưu dưới dạng Ring Polygon để hỗ trợ thao tác trên vùng vòng; bước này không gán cấu dạng hay lập thể.
6. Khi người dùng xác nhận, `PasteFragmentCommand` tạo ID mới và đưa cấu trúc vào tài liệu trong một giao dịch Undo.

Một bản ghi hỗ trợ tối đa 500 Atom và 1000 Bond. Các trường hợp không ánh xạ được annotation, radical, công thức/H hoặc hóa trị sẽ được từ chối trước khi document thay đổi. Đối chiếu công thức là kiểm tra tính nhất quán thành phần, không phải thuật toán xác định toàn bộ tính đúng hóa học hoặc tính CIP. Người dùng xác nhận đúng chất và đúng thông tin nguồn ở bước xem trước.

## Lưu nguồn khởi tạo

`Molecule.Origins` chứa `StructureOrigin`: CID, tên, công thức, thời điểm truy xuất và danh sách Atom của lần nhập. Nguồn được giữ khi lưu JSON, clone, Undo/Redo và copy toàn cấu trúc với ID được remap. Tệp cũ thiếu `origins` đọc thành danh sách rỗng; định dạng JSON hiện ghi bản 4, đọc bản 1/2/3/4.

Chọn một Atom của chất rồi mở **Tệp → Xem nguồn khởi tạo** để mở PubChem. Metadata ghi nguồn khởi tạo; bản vẽ sau chỉnh sửa có thể khác bản ghi gốc. Khi xóa Atom thuộc bản ghi, origin không còn đầy đủ sẽ được loại bỏ. Copy chỉ một phần của tập Atom không gắn nhầm nguồn toàn chất cho phần đó.

## Trình bày trong CV

Tính năng này là tích hợp dữ liệu hóa học có kiểm tra và truy vết nguồn. Có thể giới thiệu theo hướng:

> Built a C#/.NET Avalonia chemical editor with PubChem name-to-structure lookup, formula consistency checks, stereochemical bond mapping, provenance-preserving JSON persistence, and transactional undo/redo imports.

Demo gợi ý: tra aspirin → chỉ CID/công thức và bản ghi nguồn → xác nhận nhập → gắn một Group → di chuyển/xoay → Undo → xuất SVG để phóng lớn → lưu/mở lại và xem nguồn. Có thể minh họa L-alanine để cho thấy việc giữ Bond dạng wedge từ bản ghi.

Không gọi đây là mô hình AI tự tạo phân tử. Chưa có sinh cấu trúc từ mô tả tự do, tự tính R/S theo CIP hoặc dự đoán sản phẩm. Những phần đó có thể xây sau trên hợp đồng `IStructureResolver` nhưng cần mô hình và quy trình đánh giá riêng.

## Nguồn kỹ thuật

- [PubChem autocomplete](https://pubchem.ncbi.nlm.nih.gov/docs/autocomplete): gợi ý tên gần đúng.
- [PubChem PUG REST](https://pubchem.ncbi.nlm.nih.gov/docs/pug-rest): endpoint tra tên/CID và bản ghi 2D.
- [NCBI PC-BondAnnotation](https://www.ncbi.nlm.nih.gov/ieb/ToolBox/CPP_DOC/asn_spec/PC-BondAnnotation.html): mã wedge, aromatic và các annotation.
- Bản ghi thật đã đối chiếu: [ethanol — CID 702](https://pubchem.ncbi.nlm.nih.gov/compound/702), [aspirin — CID 2244](https://pubchem.ncbi.nlm.nih.gov/compound/2244), [L-alanine — CID 5950](https://pubchem.ncbi.nlm.nih.gov/compound/5950), [nitrobenzene — CID 7416](https://pubchem.ncbi.nlm.nih.gov/compound/7416).

Kiểm tra đã dùng dữ liệu thật và một lượt gọi trực tiếp PubChem bằng CID, cùng fake resolver để kiểm tra giao diện/hủy yêu cầu mà không phụ thuộc mạng cho từng thao tác UI. Không thêm project test thường trực.

Đợt nâng cấp gợi ý/hướng dẫn đã qua 161 kiểm tra dữ liệu và cửa sổ thật, gồm một lượt autocomplete trực tiếp PubChem, hủy/đổi truy vấn, bàn phím, lịch sử và nhập/Undo. Không thêm project test hoặc package; chương trình kiểm tra chỉ chạy trong thư mục tạm.
