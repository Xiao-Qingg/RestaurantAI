# Hướng dẫn Đóng gói Docker Compose & Kiểm thử Hệ thống (TC01–TC08, k6)

Tài liệu này mô tả cách đóng gói, triển khai bằng **Docker Compose** và chạy bộ kiểm thử nghiệm thu **TC01–TC08** + kiểm thử tải **k6 (100 người dùng)** cho **Hệ thống quản lý nhà hàng tích hợp AI hỗ trợ phân tích đánh giá chất lượng dịch vụ (Nhà hàng Sen Việt)**.

---

## 1. Kiến trúc triển khai Docker Compose

Hệ thống giữ nguyên kiến trúc **4 thành phần chính + 1 container khởi tạo CSDL tự động**:

| Service trong `docker-compose.yml` | Công nghệ | Cổng | Vai trò & Healthcheck |
| :--- | :--- | :--- | :--- |
| `db` | Microsoft SQL Server 2022 Express | `1433` | Lưu trữ 21 bảng nghiệp vụ & AI (`sqldata` volume). Healthcheck qua `sqlcmd`. |
| `db-init` | SQL Server Tools (chạy 1 lần) | — | Tự động chạy tuần tự 11 script `database/01_*.sql` → `11_*.sql` nếu CSDL chưa tồn tại. |
| `ai-service` | Python 3.12 + FastAPI + scikit-learn | `8000` | Phân tích ABSA (Baseline TF-IDF+LR & LLM API). Endpoint: `GET /health`. |
| `backend` | ASP.NET Core 8 Web API | `5050` | Core API (Auth/RBAC, Thực đơn, Bàn, Đơn hàng, Khách hàng, Đánh giá, Hiệu chỉnh, Dashboard, Thử nghiệm). Endpoint: `GET /health`. |
| `web` | Vue 3 (Vite build) + Nginx 1.27 | `80` | Phục vụ giao diện SPA và Reverse Proxy `/api/*`, `/swagger`, `/health`, `/ai-health`. |

> **Thiết kế chịu lỗi (TC07):** Service `backend` **không** phụ thuộc cứng vào `ai-service` trong `depends_on`. Khi `ai-service` tạm dừng hoặc nâng cấp mô hình, toàn bộ nghiệp vụ vận hành nhà hàng (Quản lý bàn, Đơn hàng, Thực đơn, Khách hàng, Cổng khách hàng) vẫn hoạt động bình thường.

---

## 2. Triển khai từ máy sạch bằng Docker Compose

### Bước 1: Tạo file cấu hình môi trường `.env`
```bash
cp .env.example .env
```
*(Chỉnh `MSSQL_SA_PASSWORD`, `JWT_KEY`, và tùy chọn `GEMINI_API_KEY` nếu muốn bật LLM thực. Không đưa file `.env` lên Git.)*

### Bước 2: Build và khởi chạy toàn bộ hệ thống
```bash
docker compose up -d --build
```

### Bước 3: Kiểm tra trạng thái Healthcheck
```bash
docker compose ps
curl http://localhost/health
curl http://localhost/ai-health
```

- Giao diện Cổng khách hàng: `http://localhost/portal`
- Giao diện Quản trị / Nhân viên: `http://localhost/login`
- Swagger API: `http://localhost/swagger`

### Bước 4: Sao lưu CSDL định kỳ (SQL Server)
```bash
docker exec datn-sqlserver /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "RestaurantAI@2026!" -C \
  -Q "BACKUP DATABASE [RestaurantAIReviewDB] TO DISK = N'/var/opt/mssql/backup/RestaurantAIReviewDB.bak' WITH INIT, COMPRESSION"
```

---

## 3. Bộ kịch bản kiểm thử nghiệm thu (TC01–TC08)

| Mã | Kịch bản kiểm thử | Kết quả kỳ vọng |
| :--- | :--- | :--- |
| **TC01** | Khởi động & Healthcheck 3 service | Backend `/health` (`database: connected`), AI `/health` (`baseline_ready: true`), Frontend HTTP 200. |
| **TC02** | Đăng nhập & Phân quyền RBAC 4 vai trò | 4 tài khoản (`admin`, `manager1`, `staff1`, `customer1`) đăng nhập thành công; chặn `403 Forbidden` khi truy cập trái quyền. |
| **TC03** | Quản lý Bàn ăn & Quy trình Đơn hàng | Staff xem sơ đồ bàn, tạo đơn mới, chuyển trạng thái `Pending → Preparing → Completed`. |
| **TC04** | Khách hàng gửi đánh giá & AI phân tích ABSA | Khách gửi đánh giá qua `/api/customer/reviews`, hệ thống tự động gọi AI gán nhãn khía cạnh & cảm xúc. |
| **TC05** | Chống trùng lặp & Sửa nội dung sau phân tích | Gửi trùng cùng ngày trả `409 Conflict`; sửa nội dung đã phân tích chuyển sang `NeedsReanalysis`. |
| **TC06** | Kiểm duyệt, Hiệu chỉnh kết quả AI & Phản hồi | Manager phân tích lại, xác nhận nhãn hiệu lực (bảo toàn nhãn AI gốc) và gửi phản hồi cho khách hàng. |
| **TC07** | **Chịu lỗi khi dừng AI Service** | Dừng `ai-service` (`docker compose stop ai-service`), xác minh `/health`, quản lý bàn và tạo đơn hàng vẫn trả `200 OK`. |
| **TC08** | Dashboard thống kê & So sánh mô hình AI | Manager xem tổng quan KPI/tỷ lệ cảm xúc và danh sách kết quả thực nghiệm VN-MSASar v3. |

### Chạy kiểm thử tự động toàn bộ TC01–TC08:
```bash
node tests/run-tc01-tc08.mjs
```

### Chạy kiểm thử riêng TC07 khi tắt AI Service:
```bash
# Nếu chạy bằng Docker:
docker compose stop ai-service
ONLY_TC07=true node tests/run-tc01-tc08.mjs
docker compose start ai-service
```

---

## 4. Kiểm thử tải nhẹ bằng k6 (100 người dùng đồng thời)

Cài đặt k6 (Windows):
```powershell
winget install k6 --source winget
```

Chạy kịch bản tải tăng dần lên **100 người dùng đồng thời (100 VUs)**:
```bash
k6 run -e BASE_URL=http://localhost:5050 tests/load-test-k6.js
```
Tiêu chuẩn đạt (Thresholds):
- Tỷ lệ lỗi `http_req_failed < 2%`
- Thời gian phản hồi phân vị 95 (`p(95)`) `< 1500ms`
