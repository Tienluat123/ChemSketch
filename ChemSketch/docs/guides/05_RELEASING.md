# 05 Build và phát hành

## Chạy từ source

SDK được chọn bởi `global.json`: .NET 10, cho phép các feature band ổn định mới hơn.

```bash
dotnet build ChemSketch.slnx
dotnet run --project ChemSketch/ChemSketch.csproj
```

## GitHub Actions

Mỗi tính năng, bản sửa lỗi hoặc cập nhật tài liệu dùng nhánh riêng, push nhánh đó và tạo PR vào `main`. Không push trực tiếp lên `main`; quy tắc áp dụng cả chủ repo. Chỉ merge khi `CI ready` và `SonarCloud Code Analysis` đạt. Không bắt buộc approval từ người khác cho dự án một người; check lỗi phải được xem xét và xử lý trước khi merge.

Workflow [build-release.yml](../../../.github/workflows/build-release.yml) chạy trên PR vào `main`, push vào `main` sau merge, tag phiên bản và build thủ công. Push nhánh tính năng chưa có PR không kích hoạt workflow. PR từ fork chỉ có quyền đọc. Code/cấu hình thay đổi thì build Release trên Windows x64, macOS ARM64/Intel và Linux x64, tạo artifact desktop giữ 3 ngày. `workflow_dispatch` còn build dịch vụ thư viện.

Runner macOS đồng bộ giờ bằng `sntp` với `time.windows.com` ngay trước bước đóng gói/ký ad-hoc, giới hạn 1 phút. Lỗi `codesign` dạng “timestamps differ” có thể do đồng hồ runner bị lệch; xem [báo cáo GitHub runner](https://github.com/actions/runner/issues/2996). Đồng bộ thất bại thì job dừng; gói vẫn phải qua `codesign --verify --deep --strict` và chạy thử bản đã giải nén.

PR hoặc merge chỉ sửa Markdown (`**/*.md`), `ChemSketch/docs/**` hoặc `docs/**` chạy bước phát hiện thay đổi và `CI ready`, bỏ qua build app. Check này luôn có kết quả để bảo vệ nhánh không treo ở Pending. Có file ngoài các nhóm này thay đổi thì phải build; không bỏ qua ảnh của app hoặc mẫu trong `examples/`. Tag phiên bản và build thủ công luôn build đầy đủ. SonarCloud là check chất lượng độc lập, không nằm trong `CI ready`.

Tag `vMAJOR.MINOR.PATCH` hoặc `vMAJOR.MINOR.PATCH-beta.1` tạo Release. Commit được gắn tag phải có trong `main`. Workflow chỉ công bố sau khi cả bốn nền tảng thành công, đủ tám gói desktop/dịch vụ và kiểm tra SHA-256. Release được tạo dạng draft, tải đủ asset rồi mới công bố; rerun chỉ thay asset trong draft. Phiên bản đã công bố phải dùng tag mới, không ghi đè. Prerelease không thay latest ổn định.

Ví dụ khi đã commit và push thay đổi được duyệt:

```bash
git tag v0.1.0
git push origin v0.1.0
```

Commit ở máy chưa kích hoạt CI; cần push. Repository hiện công khai để người dùng tải Release. Workflow hủy bản build cũ cùng nhánh khi có push mới đủ điều kiện chạy. Các action được cố định bằng SHA; không dùng PAT hoặc quyền ghi ở job build.

## Nội dung gói

- Desktop luôn self-contained, đúng RID; bỏ `.pdb`/debug symbol, kèm ví dụ, hướng dẫn, `VERSION.json`, thông báo giấy phép phụ thuộc và checksum.
- Windows là ZIP chạy trực tiếp; Linux là tar.gz giữ quyền executable. Đây không phải installer MSI/DEB.
- macOS là `.app` trong ZIP, gồm Info.plist, Resources/Frameworks và chữ ký ad-hoc. Giữ chữ ký có sẵn của thư viện native và xác minh bằng `codesign --verify --strict`; chỉ ký ad-hoc thư viện chưa ký, thư viện đã ký nhưng không hợp lệ làm dừng đóng gói. Host và bundle được ký sau cùng, kiểm tra sâu cả trước và sau giải nén. Chưa có Developer ID/notarization; ad-hoc chỉ kiểm tra toàn vẹn, không xác minh nhà phát hành. Chưa có Authenticode cho Windows.
- Dịch vụ thư viện là gói riêng để desktop không phải mang ASP.NET runtime khi không dùng. Dữ liệu bài giảng nằm ở thư mục người dùng và không đóng vào gói.
- Giữ chế độ publish thông thường; chưa bật trimming/AOT hoặc single-file compression. CLI `--check-installation` xác nhận runtime/thư viện native mà không cần màn hình; không thay cho kiểm tra GUI.

## Kiểm tra cục bộ một nền tảng

```bash
dotnet publish ChemSketch/ChemSketch.csproj -c Release -r osx-arm64 --self-contained true -o publish/desktop -p:Version=0.1.0-local -p:DebugType=None -p:DebugSymbols=false
python3 tools/package_release.py pack --input publish/desktop --output publish/dist --rid osx-arm64 --version 0.1.0-local --smoke
```

Đổi RID theo máy đang chạy; macOS bundle cần macOS/`codesign`/`ditto`. `--smoke` chạy bản đã giải nén, không chạy chéo kiến trúc. Dịch vụ dùng project `src/ChemSketch.Api/ChemSketch.Api.csproj` và `--component library`. Release `v0.1.0` đã qua build và kiểm tra gói trên cả bốn runner; kiểm tra CLI không thay cho kiểm tra GUI. Không tạo tag/phát hành chỉ để kiểm tra script.

Nguồn: [GitHub runners](https://docs.github.com/en/actions/reference/runners/github-hosted-runners), [macOS Avalonia](https://docs.avaloniaui.net/docs/deployment/macos), [.NET publish](https://learn.microsoft.com/en-us/dotnet/core/deploying/).
