# BE-MyTaiga

Backend API cho dự án MyTaiga, xây dựng bằng ASP.NET Core và Entity Framework Core.

## Cấu trúc repository

- `backend/MyTaigaAPI/` — mã nguồn Web API.
- `Database/` — schema và các script migration SQL Server.
- `docs/BACKEND_PROGRESS.md` — tiến độ triển khai và ghi chú kiểm chứng backend.
- `tests/` — kiểm tra và kịch bản tích hợp.

## Phát triển

Mở solution/project trong `backend/MyTaigaAPI/` bằng .NET SDK tương ứng với target framework của project. Cấu hình chuỗi kết nối và các thiết lập môi trường theo hướng dẫn trong tài liệu của repo trước khi chạy API hoặc kiểm tra tích hợp.

Các script trong `Database/` có thể cần được áp dụng theo thứ tự và theo hướng dẫn migration tương ứng; không chạy lại trên cơ sở dữ liệu đang dùng nếu chưa xác nhận trạng thái schema.

## Tiến độ

Xem [`docs/BACKEND_PROGRESS.md`](docs/BACKEND_PROGRESS.md) để biết các API, thay đổi dữ liệu và tình trạng kiểm chứng mới nhất.
