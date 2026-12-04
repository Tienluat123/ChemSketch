# HSGQG Hóa 2025–2026 · Câu III · Quinidine và squaramide S1

Mẫu dựng lại các chuyển hóa ở **Câu III.1 và III.3**, ngày thi thứ hai **26/12/2025**, từ đề và đáp án chính thức. Bố cục được sắp lại thành hai hàng để dùng trong ChemSketch.

- Nhánh trên: **D5 (quinidinone) → D1 (quinidine) → D2**.
- Nhánh dưới: **squaric acid → S2 (dimethyl squarate) → S3 → S1**. Chữ **D2** trên mũi tên cuối chỉ chất ở nhánh trên được đưa vào phản ứng với S3.

## Mở và thử trong app

1. Chạy ChemSketch, chọn **Tệp → Mở…** rồi mở `HSGQG-Cau-III-Quinidine.json` trong thư mục này.
2. Nhấn **Home** hoặc nút Vừa khung cạnh zoom để xem toàn bộ sơ đồ. Phóng lớn để đọc từng nhãn và điều kiện.
3. Trong Chỉnh sửa, kéo một cạnh Bond để di chuyển cả chất; nhấp đúp để chọn Molecule rồi dùng các nút xoay/copy.
4. Chọn mũi tên để sửa thuốc thử và điều kiện. Các nhãn OMe, CF₃ là Group có cấu trúc bên trong; chọn rồi dùng **Cấu trúc → Bung nhóm** để xem.
5. Bấm **Xuất…** để thử cửa sổ xem trước PNG/SVG. Dùng **Tệp → Lưu thành…** nếu muốn tạo một bản thực hành riêng.

## Tệp đi kèm

| Tệp | Nội dung |
| --- | --- |
| `HSGQG-Cau-III-Quinidine.json` | Tài liệu ChemSketch bản 3, chứa graph nguyên tử/liên kết và mũi tên/chữ có thể chỉnh sửa |
| `HSGQG-Cau-III-Quinidine.png` | Ảnh nền trắng xuất ở hệ số 2× bằng renderer của app |
| `HSGQG-Cau-III-Quinidine.svg` | Bản vector để xem/phóng lớn hoặc đưa vào tài liệu |

## Đối chiếu cấu trúc

| Ký hiệu | Chất | Công thức theo đề/đáp án |
| --- | --- | --- |
| D5 | Quinidinone | C20H22N2O2 |
| D1 | Quinidine | C20H24N2O2 |
| D2 | Amine thu được sau chuyển hóa ở C9 | C20H25N3O |
| — | Squaric acid | C4H2O4 |
| S2 | Dimethyl squarate | C6H6O4 |
| S3 | Mono-squaramide có nhánh benzyl mang hai CF3 ở vị trí 3,5 | C14H9F6NO3 |
| S1 | Xúc tác squaramide từ D2 và S3 | C33H30F6N4O3 |

Khung D1/D5 lấy từ bản ghi 2D PubChem. D2 được dựng theo đáp án bằng thay OH thành NH2 và đảo hướng lập thể ở C9. Squaric acid/S2 được vẽ lại hình vuông; S3/S1 được dựng bằng graph theo đáp án. Đoạn N–CH2–aryl có đỉnh gấp để thể hiện rõ carbon CH2.

Nguồn khởi tạo PubChem chỉ gắn cho các cấu trúc tương ứng D1, D5, squaric acid và S2. Không gắn CID của tiền chất cho D2/S3/S1. Dòng cấu hình **S1 (1S,3R,4S,8R,9R)** được ghi theo đáp án; app không tự tính CIP cho mẫu này.

Đã đối chiếu cả bảy công thức với graph/H bằng bộ kiểm tra công thức hiện có, lưu–đọc lại JSON qua serializer của app, mở trên cửa sổ Avalonia thật và xuất PNG/SVG. Tài liệu chứa 7 cấu trúc, 167 Atom và 22 đối tượng sơ đồ. Chương trình dựng/kiểm tra chỉ chạy ở thư mục tạm, không thêm project vào solution.

## Nguồn

- [Đề và đáp án chính thức HSGQG Hóa 2025–2026](https://bcp.cdnchinhphu.vn/334894974524682240/2026/1/19/03-hoahoc-1768813045719436633987.pdf): trang 14–15 của PDF là Câu III; trang 21 là đáp án D2/S2/S3 và cấu hình S1.
- [PubChem — Quinidine, CID 441074](https://pubchem.ncbi.nlm.nih.gov/compound/441074).
- [PubChem — Quinidinone, CID 84497](https://pubchem.ncbi.nlm.nih.gov/compound/84497).
- [PubChem — Squaric acid, CID 17913](https://pubchem.ncbi.nlm.nih.gov/compound/17913).
- [PubChem — Dimethyl squarate, CID 123227](https://pubchem.ncbi.nlm.nih.gov/compound/123227).
