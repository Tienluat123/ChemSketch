# 03 Tra cứu PubChem

## Cách dùng

**Tra cứu → nhập tên English/CID → xem preview và nguồn → Thêm vào bản vẽ.** Ví dụ `aspirin`, `L-alanine`, `2244`; một số tên Việt như `axit axetic`, `cafein` có alias. Cần Internet, không cần API key.

Gõ từ 2 ký tự, ngừng 350 ms để lấy tối đa 8 gợi ý. Dùng ↑/↓/Enter để chọn; Esc quay về ô tên. CID được tra trực tiếp. Đổi truy vấn vô hiệu hóa kết quả cũ; hủy hoặc xem trước không sửa bản vẽ. Nhập thành công tạo một Undo và đặt chất ở giữa vùng nhìn.

Lịch sử giữ tối đa 12 CID đã nhập trong `lookup-history.json`, ở `LocalApplicationData/ChemSketch` hoặc `CHEMSKETCH_DATA_DIR`. Có nút Xóa lịch sử; tra lại vẫn cần mạng. Cache gợi ý giữ tối đa 32 truy vấn trong 5 phút; khi autocomplete lỗi, vẫn có gợi ý cục bộ và tra trực tiếp.

## Luồng dữ liệu

1. `MainWindow.Lookup` mở `StructureLookupDialog`; Application định nghĩa `IStructureResolver` và `IStructureSuggestionProvider`.
2. `PubChemStructureResolver` gọi bản ghi 2D; parser kiểm tra ID, nguyên tố, Bond/annotation, công thức và H.
3. H thông thường chuyển thành H ẩn; giữ H đồng vị/lập thể. Wedge giữ hướng, aromatic giữ cách viết Kekulé từ nguồn. Tọa độ đổi trục, chuẩn hóa Bond trung bình 72; chu trình tạo Ring Polygon, không suy luận cấu dạng.
4. Preview chưa sửa tài liệu. Xác nhận mới gọi `PasteFragmentCommand` để remap ID và metadata.

`StructureLookupDialog.Suggestions` xử lý debounce/hủy/phản hồi cũ; `CompoundNameAliases` là từ điển tên Việt hữu hạn. Đây là tích hợp dữ liệu, chưa có AI hiểu mô tả tự do.

## Nguồn và giới hạn

- Bản ghi tối đa 500 Atom/1000 Bond. Annotation, radical hoặc công thức/H không ánh xạ được sẽ bị từ chối trước khi nhập.
- Đối chiếu công thức kiểm tra thành phần; không xác định đầy đủ tính đúng hóa học hoặc CIP. Tên mơ hồ cần kiểm tra CID/preview.
- `StructureOrigin` giữ CID, tên, công thức, thời điểm và tập Atom. Clone/JSON/copy nguyên tập giữ nguồn; xóa hoặc copy thiếu tập không gắn nguồn toàn chất.
- Chọn Atom → **Tệp → Xem nguồn khởi tạo** để mở PubChem. Bản vẽ đã sửa có thể khác bản ghi gốc.

## Nguồn kỹ thuật

- [PUG REST](https://pubchem.ncbi.nlm.nih.gov/docs/pug-rest) và [autocomplete](https://pubchem.ncbi.nlm.nih.gov/docs/autocomplete).
- [NCBI Bond annotation](https://www.ncbi.nlm.nih.gov/ieb/ToolBox/CPP_DOC/asn_spec/PC-BondAnnotation.html).
- Bản ghi tham chiếu: [ethanol 702](https://pubchem.ncbi.nlm.nih.gov/compound/702), [aspirin 2244](https://pubchem.ncbi.nlm.nih.gov/compound/2244), [L-alanine 5950](https://pubchem.ncbi.nlm.nih.gov/compound/5950), [nitrobenzene 7416](https://pubchem.ncbi.nlm.nih.gov/compound/7416).
