# Thư viện Group

Thư viện có 54 mảnh nhóm dùng để gắn vào cấu trúc. Tên nhóm và thuật ngữ hóa học giữ tiếng Anh; thao tác và hướng dẫn dùng tiếng Việt theo `UI_GUIDELINES.md`.

## Cách dùng

1. Bấm **Me** ở cột công cụ để vào Group.
2. Bấm tên Group trên thanh tùy chọn để mở thư viện. Tìm bằng ký hiệu (`NO2`, `NH2`, `Boc`), tên (`Nitro`, `Benzyl`) hoặc chọn loại. Tìm với chữ số thường cũng khớp ký hiệu có chỉ số dưới.
3. Chọn một ô rồi nhấp Atom để gắn nhóm, hoặc vùng trống để đặt mảnh nhóm. Giữ Shift để đặt tiếp. Esc đóng thư viện.
4. Chọn anchor của nhóm, vào **Cấu trúc → Bung nhóm / Thu gọn nhóm** để xem hoặc ẩn graph bên trong. Kéo và xoay cả Molecule giữ các Atom ẩn đi cùng cấu trúc.

## Danh sách

| Loại | Số mẫu | Group |
| --- | --- | --- |
| Alkyl / Aryl | 12 | Me, Et, nPr, iPr, nBu, iBu, sBu, tBu, Ph, Bn, Vinyl (CH=CH₂), Ethynyl (C≡CH) |
| Oxygen | 8 | OH, OMe, OEt, OiPr, OtBu, OPh, OBn, OAc |
| Carbonyl | 8 | CHO, Ac, Bz, COOH, COOMe, COOEt, CONH₂, COCl |
| Nitrogen | 6 | NH₂, NHMe, NMe₂, CN, NO₂, N₃ |
| Sulfur | 5 | SH, SMe, SO₃H, SO₂Me, SO₂NH₂ |
| Halogenated | 3 | CF₃, CCl₃, OCF₃ |
| Protecting groups | 8 | Boc, Cbz, TMS, TBS, Ts, Ms, OTs, OMs |
| Ionic | 4 | COO⁻, SO₃⁻, NH₃⁺, NMe₃⁺ |

## Điểm gắn và điện tích

- **Bn** gắn qua carbon CH₂ của benzyl; **Bz** gắn qua carbon carbonyl của benzoyl.
- **Ac, Boc, Cbz** gắn qua carbon carbonyl; **OAc** gắn qua O. Ví dụ chọn N rồi đặt Boc sẽ tạo N–C(=O)–O–tBu.
- **Ts/Ms** gắn qua S; **OTs/OMs** gắn qua O. **CN** gắn qua C, **NO₂/N₃** gắn qua N.
- NO₂ dùng dạng tách điện tích N⁺(=O)–O⁻; N₃ dùng N=N⁺=N⁻. Khi thu gọn, nhãn hiển thị điện tích tổng của nhóm nên cả hai trung hòa.
- Nhóm ion lưu điện tích trên Atom thật. Dấu điện tích được renderer thêm một lần từ tổng điện tích các Atom; không nhúng dấu đó lần nữa vào alias lưu trong Group.
- Mẫu có một điểm gắn với một Bond đơn bên ngoài. Khi đặt ở vùng trống, nó vẫn là mảnh nhóm chờ nối. H của anchor được giữ theo mẫu; carbon bên trong dùng H tự động để khi bung nhóm có công thức khung.
- Hướng graph khi gắn theo hướng từ Atom cha đến anchor, giúp phần bung ra tiếp tục về phía ngoài cấu trúc.

## Tổ chức code

`Chemistry/FunctionalGroupKind.cs` giữ khóa ổn định; tám giá trị cũ giữ nguyên thứ tự. `FunctionalGroupCatalog.cs` và `FunctionalGroupInfo.cs` giữ alias, tên và loại. `Geometry/FunctionalGroupFactory.cs` dựng graph cùng vị trí cục bộ theo các họ nhóm. `Application/Commands/Groups/AddFunctionalGroupCommand.cs` đặt graph vào tài liệu và nối anchor qua một command. JSON lưu Atom/Bond/Group/Ring như trước, không cần phiên bản định dạng mới.

Giao diện thư viện nằm ở `Views/MainWindow.Groups.cs`. Mỗi nút giữ `FunctionalGroupKind` trong Tag; lọc hoặc sắp xếp không đổi ý nghĩa nhóm được chọn. Preview lấy alias từ cùng catalog. Muốn thêm nhóm: thêm khóa cuối enum, thông tin catalog và graph factory, sau đó kiểm tra điểm gắn, công thức, hóa trị, charge, bung/thu gọn, copy/paste và lịch sử.

## Quy ước tham khảo

- [IUPAC 2008 — graphical representation standards](https://publications.iupac.org/pac/pdf/2008/pdf/8002x0277.pdf), cách biểu diễn nhóm viết tắt và nitro.
- [IUPAC 2013 — protecting-group abbreviations](https://publications.iupac.org/pac/pdf/2013/pdf/8501x0307.pdf), phân biệt Bn/Bz và các nhóm bảo vệ.
- [PubChem — Azidobenzene](https://pubchem.ncbi.nlm.nih.gov/compound/69319), tham khảo liên kết và điện tích của azido.
