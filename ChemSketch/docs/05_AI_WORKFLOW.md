# 05 Cách làm việc với AI

Quy trình phát triển ChemSketch có hỗ trợ AI. Thiết kế cần được hiểu và thống nhất trước khi giao phần viết code và kiểm tra cho AI. Mỗi lượt giải quyết một vấn đề có kết quả kiểm tra được.

## Sáu bước

1. **Nêu kết quả mong muốn**
   Mô tả vấn đề và một ví dụ đúng, xác định phạm vi và điều kiện hoàn thành. Chỉ làm rõ thêm khi thông tin còn thiếu ảnh hưởng cách làm.

2. **Hiểu và thống nhất thiết kế**
   Đọc file liên quan, lần theo một thao tác cụ thể: dữ liệu đi đâu, tầng/class nào chịu trách nhiệm, vì sao chọn cách đó và đánh đổi gì. Dùng sơ đồ ngắn khi có ích. Xác nhận đã hiểu và thống nhất thiết kế trước khi viết code cho tính năng mới hoặc thay đổi thiết kế. Việc nhỏ theo thiết kế đã thống nhất thì tiếp tục thực hiện.

3. **Triển khai theo thiết kế**
   Tạo nhánh riêng từ `main` đã cập nhật, như `feat/ten-tinh-nang`, `fix/ten-loi` hoặc `docs/ten-tai-lieu`. Dùng AI viết các hàm và phần kết nối cần thiết, giữ thay đổi nhỏ và cùng mục đích. Nếu phải đổi thiết kế hoặc mở rộng phạm vi đáng kể, giải thích và thống nhất phần thay đổi trước khi triển khai tiếp. Tự viết code là lựa chọn khi muốn thực hành.

4. **Kiểm tra bằng bằng chứng**
   Build và thử hành vi, gồm tình huống lỗi ban đầu. UI xem trên cửa sổ thật; chỉnh document kiểm tra Undo/Redo và dữ liệu. Docs kiểm tra liên kết, định dạng. Trao đổi trước khi thêm test, chỉ thêm phần cần thiết. Chưa đạt thì tìm nguyên nhân và sửa phần liên quan; báo rõ phần chưa kiểm tra được.

5. **Đọc diff và hiểu một luồng**
   Rà diff theo yêu cầu và đối chiếu code với thiết kế đã chốt. Làm rõ đầu vào, xử lý, thay đổi dữ liệu và đầu ra của phần cần học sâu. Giải thích chi tiết từng hàm qua chat khi cần; không yêu cầu tự viết lại mới được tiếp tục.

6. **Chốt một phần việc**
   Ghi rõ kết quả, bằng chứng kiểm tra và giới hạn. Commit/push khi đã được yêu cầu trong phiên, chia theo mục đích và dùng `git add -p` nếu cần; mỗi commit code giữ dự án build được. Push nhánh riêng, tạo PR vào `main`; không push trực tiếp hoặc bypass check. Chỉ merge khi các check bắt buộc đạt và đã được yêu cầu merge. Phát hành theo [hướng dẫn Release](guides/05_RELEASING.md) khi được yêu cầu.

## Mẫu giao việc ngắn

```text
Mục tiêu: sửa hoặc thêm điều gì
Ví dụ đạt: một thao tác và kết quả mong muốn
Giới hạn: điều cần giữ, phần chưa muốn làm
Phần thiết kế chưa rõ: luồng, trách nhiệm hoặc lựa chọn cần giải thích trước
```

Có thể trao đổi tự nhiên qua chat để làm rõ yêu cầu. Chỉ cập nhật docs khi quy tắc hoặc hành vi đổi. Quy tắc code ở [03_CODE_RULES](03_CODE_RULES.md).

## Nguồn tham khảo

Giao việc rõ phạm vi và tiêu chí hoàn thành dựa trên [hướng dẫn GitHub Copilot](https://docs.github.com/en/copilot/tutorials/cloud-agent/get-the-best-results). Kiểm tra kết quả bằng lệnh chạy hoặc giao diện thật, rà theo yêu cầu dựa trên [hướng dẫn Claude Code](https://code.claude.com/docs/en/best-practices). Ngữ cảnh phù hợp, lập kế hoạch cho việc khó và hướng dẫn dùng lại trong repo dựa trên [hướng dẫn OpenAI](https://learn.chatgpt.com/guides/best-practices).
