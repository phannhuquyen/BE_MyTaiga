# Cập nhật 27/10/2026

Nhánh mới nhất be/cloudinary-missing-data. 722 kiểm tra qua 18 bộ đạt trên database
thử và Cloudinary test double. Script 16 đã áp dụng vào ScrumbanDB thật ngày 27/10/2026 sau xác nhận của chủ dự án.
Cloudinary thật đã kiểm thử upload/delivery cho avatar, Task, Chat. Đã chuyển 1 avatar cũ
trong ScrumbanDB, giữ bản gốc. Sau sửa signed URL, 154 kiểm tra hồi quy liên quan đều đạt.
Chi tiết: [Báo cáo cloud thật](CLOUDINARY_LIVE_REPORT_2026-10-27.md).

[Báo cáo cập nhật](MISSING_DATA_UPDATE_REPORT_2026-10-27.md) · [Hợp đồng FE](FRONTEND_RESPONSE_CONTRACT.md)
· [Cấu hình Cloudinary](CLOUDINARY_SETUP.md)

## Tiến độ trước đợt cập nhật

# Tiến độ backend Chương 2

Cập nhật 26/10/2026. Nhánh mới nhất: be/chapter2-verification; kế thừa toàn bộ các
nhánh chức năng trước, chưa merge main.

[Báo cáo kết quả và giới hạn](CHAPTER2_REPORT.md) · [126 UC / 35 Epic](CHAPTER2_COVERAGE.md)
· [Kết quả máy đọc được](test-results-2026-10-26.json) · [OpenAPI](openapi.json)

Tổng lượt hồi quy cuối: **693 kiểm tra đạt**, 17 bộ.

| Bộ chức năng | Kiểm tra |
|---|---|
| projects | PASS ALL: 42 checks |
| members | PASS ALL: 39 checks |
| departments | PASS ALL: 39 checks |
| epics | PASS ALL: 38 checks |
| backlog | PASS ALL: 43 checks |
| sprints | PASS ALL: 58 checks |
| tasks | PASS ALL: 61 checks |
| board | PASS ALL: 34 checks |
| wip | PASS ALL: 32 checks |
| flow | PASS ALL: 61 checks |
| bugs | PASS ALL: 64 checks |
| comments | PASS ALL: 28 checks |
| attachments | PASS ALL: 33 checks |
| notifications | PASS ALL: 23 checks |
| chat | PASS ALL: 33 checks |
| admin | PASS ALL: 29 checks |
| auth | PASS ALL: 36 checks |

Các phần giao diện thu gọn cột/đánh dấu màu/vẽ biểu đồ thuộc frontend. Không quy đổi
entity/schema có sẵn thành tính năng đã kiểm thử; bằng chứng là script và log liên kết.

## Cập nhật 03/12/2026 — Trạng thái BUG

Thống nhất `OPEN` và `REOPENED` về trạng thái `NEW`; API liệt kê và cập nhật BUG chấp nhận
`NEW`, `IN_PROGRESS`, `RESOLVED`, `CLOSED`. Chạy `Database/18_BugNewStatus.sql` để chuyển
các bản ghi cũ sang `NEW` sau `Database/17_BugOptionalTask.sql`.

## Cập nhật 04/12/2026 — Bình luận riêng cho BUG

Thêm `BugComment` và API đọc/phân trang, tạo bình luận theo `BugId`. Bình luận được phân
quyền theo thành viên project, lưu tác giả và thời điểm, đồng thời ghi ActivityLog riêng;
không phụ thuộc Task hay bảng `Comment` hiện hữu. Migration: `Database/20_BugComments.sql`.

## Cập nhật 06/12/2026 — Mở lại dự án

Thêm `PATCH /api/v1/projects/{projectId}/reopen`. Quyền được kiểm tra từ DB: Project
Manager hoặc System Admin; chỉ cho phép `CLOSED` chuyển sang `ACTIVE`. Ghi ActivityLog
`PROJECT_REOPENED`; không cần migration dữ liệu.
