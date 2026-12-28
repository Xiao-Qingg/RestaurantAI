# Hệ thống Quản lý Nhà hàng tích hợp AI hỗ trợ Phân tích Đánh giá Chất lượng Dịch vụ

> **Nhà hàng mô phỏng (Single Restaurant):** **Nhà hàng Sen Việt (`RES-001`)**  
> **Kiến trúc:** Vue 3 + Vite + Pinia + ECharts · ASP.NET Core 8 Web API (EF Core) · Python FastAPI AI Service (scikit-learn + Gemini/OpenAI LLM Adapter) · Microsoft SQL Server

---

## 1. Tổng quan & Vai trò người dùng

Hệ thống triển khai mô hình **quản lý 1 nhà hàng duy nhất** (không mở rộng đa chi nhánh) với **3 vai trò** rõ ràng và luồng khép kín:

`User gửi đánh giá (1–5★)` → `Backend lưu SQL Server` → `AI phân tích Aspect & Sentiment` → `Manager kiểm duyệt, hiệu chỉnh & phản hồi` → `User theo dõi phản hồi & Dashboard thống kê`

| Vai trò | Phạm vi chức năng chính |
|---|---|
| **User – Khách hàng (`Customer`)** | Xem Trang chủ giới thiệu Nhà hàng Sen Việt (không hiển thị chỉ số phân tích nội bộ), duyệt Thực đơn **28 món** có ảnh thật khớp tên món, chọn món để gửi đánh giá 1–5 sao, xem Danh sách đánh giá công khai/cá nhân (có phân trang) và theo dõi **Phản hồi chính thức từ nhà hàng**. |
| **Manager – Quản lý nhà hàng (`Manager`)** | Xem Dashboard tổng quan & báo cáo theo khía cạnh/cảm xúc/thời gian, quản lý nhà hàng & thực đơn, quản lý nhân viên (`/employees`), quản lý & import đánh giá (chống trùng, xử lý sửa nội dung sau phân tích), kích hoạt phân tích AI (Baseline / LLM / So sánh cả 2), kiểm duyệt & hiệu chỉnh nhãn hiệu lực (thêm/sửa/gỡ/xác nhận hàng loạt), gửi phản hồi khách hàng và có nút **`← Về quản lý`** khi xem trang chủ `/`. |
| **Admin – Quản trị hệ thống (`Admin`)** | Toàn quyền quản lý tài khoản & bảng ma trận phân quyền, quản lý nhân viên (`/employees`), **đọc đánh giá của khách & phản hồi trực tiếp (`/reviews`)**, quản lý Taxonomy 9 khía cạnh, xem trạng thái kết nối AI/LLM API (read-only), theo dõi kết quả thử nghiệm & dự đoán mô hình, xem Nhật ký hoạt động và có nút **`← Về quản trị`** khi xem trang chủ `/`. |

---

## Hệ màu & Giao diện mới (Fine-Dining Sen Việt)

Giao diện đã được nâng cấp đồng bộ trên toàn bộ module và cả 3 vai trò theo phong cách ẩm thực Việt cao cấp, sử dụng font **`Be Vietnam Pro`** và bảng màu đạt chuẩn tương phản WCAG AA:

| Vai trò màu | Mã màu | Ứng dụng |
|---|---|---|
| **Ngà ấm (Warm Alabaster Linen)** | `#f6f3ee` / `#fbf9f5` / `#ffffff` | Nền trang, thanh điều hướng phụ, thẻ nội dung |
| **Mực sơn mài (Espresso Lacquer)** | `#1f1916` / `#3d3530` | Tiêu đề, số liệu KPI, văn bản chính |
| **Ngọc lục bảo sâu (Deep Jade Emerald)** | `#1f4a3c` (hover `#143127`, tint `#edf4f1`) | Nút chính, mục đang chọn, thương hiệu, biểu đồ & nhãn **Tích cực** |
| **Đồng cổ (Burnished Antique Brass)** | `#9a7332` / `#b69050` (tint `#f8f2e6`) | Điểm sao, *Món đặc sắc*, *Chờ duyệt*, series **Trung tính** & cột **LLM** |
| **Đỏ rượu vang (Oxblood Burgundy)** | `#7e2c2b` (tint `#f8eded`) | Nút xóa, nhãn & thanh cảnh báo **Tiêu cực** |

- Tất cả các bảng dữ liệu quản trị (`/users`, `/employees`, `/experiments`, `/reviews`, `/corrections`) đã được tối ưu hiển thị trọn khung ở độ phân giải desktop **`1280×800`** (không tràn ngang, không cắt nút thao tác).
- Cổng khách hàng hiển thị đầy đủ các mục **Về Nhà hàng Sen Việt** (cam kết chất lượng), **Không gian đón tiếp**, thực đơn **28 món** và luồng gửi đánh giá trực tiếp qua `/api/customer/reviews`.

> **Lưu ý:** Ảnh chụp màn hình cũ dưới đây trong `docs/screenshots/` được lưu từ phiên bản trước khi đổi bảng màu Fine-Dining.

---

## Giao diện Hệ thống (Ảnh chụp thực tế)

### 1. Cổng Khách hàng (Customer Portal)
| Trang chủ giới thiệu Nhà hàng Sen Việt | Thực đơn đặc sắc & Đánh giá trực tiếp theo món |
| :---: | :---: |
| ![Trang chủ Khách hàng](docs/screenshots/01-portal-home.png) | ![Thực đơn đặc sắc](docs/screenshots/02-portal-menu.png) |

| Gửi đánh giá món ăn (1–5 sao) | Danh sách đánh giá công khai & Phân trang |
| :---: | :---: |
| ![Gửi đánh giá](docs/screenshots/03-portal-submit.png) | ![Danh sách đánh giá](docs/screenshots/04-portal-reviews.png) |

### 2. Đăng nhập & Phân hệ Quản lý / Quản trị (Manager & Admin)
| Trang Đăng nhập & Đăng ký (3 vai trò) | Dashboard Thống kê & Biểu đồ ECharts |
| :---: | :---: |
| ![Đăng nhập](docs/screenshots/05-login.png) | ![Dashboard](docs/screenshots/06-dashboard.png) |

| Quản lý Đánh giá, Import CSV 2 bước & Phân tích AI | Kiểm duyệt, Hiệu chỉnh nhãn hiệu lực & So sánh AI |
| :---: | :---: |
| ![Quản lý Đánh giá](docs/screenshots/07-reviews-manage.png) | ![Kiểm duyệt AI](docs/screenshots/08-corrections.png) |

### 3. So sánh Mô hình AI (Baseline vs LLM) & Ma trận nhầm lẫn (Confusion Matrix)
![Thử nghiệm AI & Confusion Matrix](docs/screenshots/09-experiments-v2.png)

---

## 2. Cấu trúc thư mục dự án (`D:\DA\DATN`)

```text
D:\DA\DATN
├── ai-service/                 # Python 3.12 + FastAPI AI Service & CLI ML
│   ├── app/                    # main.py, baseline.py, llm_client.py, text_utils.py, schemas.py
│   ├── data/                   # vn_msasar_restaurant_vi.csv (dữ liệu đã lọc restaurant + vi)
│   ├── models/                 # baseline_bundle.joblib (baseline-tfidf-lr-vnmsasar-v3.0)
│   └── scripts/                # prepare_vn_msasar.py, train_baseline.py, run_experiment.py
├── backend/RestaurantAI.Api/   # ASP.NET Core 8 Web API + EF Core + JWT + RBAC
│   ├── Controllers/            # Auth, Users, Restaurants, Reviews, Analyses, Corrections,
│   │                           # Dashboard, Experiments, Config, CustomerPortal
│   ├── Data/                   # AppDbContext.cs
│   ├── Models/                 # Entities.cs (kèm Rating & ReviewReplies)
│   └── Services/               # CurrentUserService.cs, AiClientService.cs, DbInitializer.cs
├── database/                   # Script SQL Server (chạy kèm cờ -I -f 65001)
│   ├── 01_schema.sql           # Schema cốt lõi & filtered indexes
│   ├── 02_seed.sql             # Roles, Permissions, Settings ban đầu
│   ├── 03_fix_utf8_seed.sql    # Chuẩn hóa UTF-8 tiếng Việt
│   ├── 04_sync_vn_msasar_taxonomy.sql  # Đồng bộ 9 khía cạnh gốc VN-MSASar v3
│   ├── 05_single_restaurant_mode.sql   # Chuẩn hóa mô hình 1 nhà hàng duy nhất
│   ├── 06_customer_role.sql    # Vai trò Customer & quyền khách hàng
│   └── 07_rating_and_replies.sql       # Cột Rating (1-5★) & bảng ReviewReplies
├── frontend/                   # Vue 3 + Vite + Pinia + Vue Router + ECharts
│   ├── public/images/          # Ảnh minh họa không gian & món ăn (28 món trên thực đơn)
│   └── src/                    # Views (CustomerPortal, Dashboard, Reviews, Corrections, Employees, ...)
├── PRODUCT.md                  # Tài liệu sản phẩm & ngữ cảnh thiết kế
├── .agent/ / .agents/          # Skill thiết kế giao diện project-scope (impeccable, unslop)
├── harness/                    # Kiểm chứng giao diện tự động (`npm run verify:ui`)
├── tests/                      # Kiểm thử tích hợp TC01–TC08 (`run-tc01-tc08.mjs`) & k6 (`load-test-k6.js`)
├── docs/                       # Thiết kế hệ thống, đề cương, ảnh giao diện & hướng dẫn Docker
├── docker-compose.yml          # Đóng gói triển khai toàn hệ thống (SQL Server, AI, API, Nginx)
└── .env.example                # Mẫu biến môi trường triển khai
```

---

## 3. Dữ liệu nghiên cứu & Kết quả Thực nghiệm (`VN-MSASar v3`)

- **Nguồn dữ liệu:** `phamluan/vn_msa_sar_v3` (76.785 dòng gốc) → lọc **`place_type = restaurant` & `language = vi`**:
  - **5.869 dòng** (cặp câu–khía cạnh), **1.530 review**, **5.316 câu** (`train`: 4.571 dòng / 4.119 câu; `validation`: 655 dòng / 601 câu; `test`: 643 dòng / 596 câu; **0 rò rỉ `review_id`** giữa các split).
  - **Taxonomy 9 khía cạnh gốc:** `FOOD`, `SERVICE`, `PRICE`, `OVERALL`, `AMBIANCE`, `LOCATION`, `CLEANLINESS`, `AMENITIES`, `ROOM`.
  - **Quy tắc ánh xạ cảm xúc (`-3..+3`):** `< 0` → `Negative`, `= 0` → `Neutral`, `> 0` → `Positive`.
- **Kết quả thực nghiệm so sánh Baseline vs LLM (`split=test`):**

| Mô hình / Tập đánh giá | Số câu | Aspect Precision | Aspect Recall | Aspect Micro-F1 | Exact Match | Sentiment Accuracy | Sentiment Macro-F1 | Latency TB | Tỷ lệ lỗi |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Baseline TF-IDF+LR** (test đầy đủ) | 596 | 0.8452 | 0.8149 | **0.8298** | 0.7265 | 0.8588 | 0.7209 | 10.29 ms | 0% |
| **Baseline TF-IDF+LR** (test tự nhiên) | 559 | **0.8520** | 0.8267 | **0.8392** | **0.7388** | 0.8563 | 0.7196 | **9.35 ms** | **0%** |
| **LLM Gemini 3.5 Flash Lite** (30 câu test) | 30 | 0.8108 | **0.8571** | **0.8333** | 0.7000 | **0.9000** | 0.5687 | 1.888 ms | **0%** |
| **LLM Gemini 3.5 Flash Lite** (100 câu test) | 100 | 0.8350 | 0.7227 | 0.7748 | 0.5700 | **0.9419** | **0.7625** | 2.460 ms | 24% *(rate-limit)* |

---

## 4. Tài khoản demo mặc định

| Vai trò | Tài khoản | Mật khẩu | Trang đích |
|---|---|---|---|
| **Admin** | `admin` | `Admin@123` | `/dashboard` |
| **Manager** | `manager1` | `Manager@123` | `/dashboard` |
| **User (Khách hàng)** | `lethaovy` *(cùng `nguyenminhduc`, `tranhaianh`, `phamquochuy`, `vothimyduyen`, `hoangtuananh`)* | `Customer@123` | `/` |

---

## 5. Hướng dẫn khởi chạy (Windows — Luôn sẵn sàng 1 chạm)

### Cách nhanh nhất (1 chạm / tự động khi mở dự án)
- **Khi mở thư mục `D:\DA\DATN` bằng VS Code / Antigravity IDE:** Hệ thống đã cấu hình `.vscode/tasks.json` (`runOn: "folderOpen"`) tự động kiểm tra và bật ngầm đủ 3 dịch vụ (`AI Service :8000`, `Backend API :5050`, `Frontend :5173`) nếu chưa chạy.
- **Khi mở từ Windows Explorer hoặc Terminal:** Nháy đúp trực tiếp **`run.bat`** (hoặc chạy `.\run.bat`) để tự động kiểm tra SQL Server, bật toàn bộ 3 dịch vụ và mở ngay `http://localhost:5173/`.
- **Khi muốn tắt toàn bộ dịch vụ:** Nháy đúp **`stop.bat`** (hoặc chạy `.\stop.bat`).

### Khởi tạo cơ sở dữ liệu (chỉ cần chạy lần đầu trên máy mới)
Chạy lần lượt các file trong `database/` với cờ `-I` (`QUOTED_IDENTIFIER ON`) và `-f 65001` (UTF-8):
```powershell
sqlcmd -S localhost -E -I -f 65001 -i "D:\DA\DATN\database\01_schema.sql"
sqlcmd -S localhost -E -I -f 65001 -i "D:\DA\DATN\database\02_seed.sql"
sqlcmd -S localhost -E -I -f 65001 -i "D:\DA\DATN\database\04_sync_vn_msasar_taxonomy.sql"
sqlcmd -S localhost -E -I -f 65001 -i "D:\DA\DATN\database\05_single_restaurant_mode.sql"
sqlcmd -S localhost -E -I -f 65001 -i "D:\DA\DATN\database\06_customer_role.sql"
sqlcmd -S localhost -E -I -f 65001 -i "D:\DA\DATN\database\07_rating_and_replies.sql"
```

### Chạy 3 dịch vụ (mở 3 cửa sổ PowerShell)

**1. AI Service (cổng `8000`)**
```powershell
cd D:\DA\DATN\ai-service
.\.venv\Scripts\uvicorn.exe app.main:app --host 0.0.0.0 --port 8000
```
- FastAPI Docs: http://localhost:8000/docs

**2. Backend ASP.NET Core 8 Web API (cổng `5050`)**
```powershell
cd D:\DA\DATN\backend\RestaurantAI.Api
dotnet run --urls http://localhost:5050
```
- Swagger UI: http://localhost:5050/swagger

**3. Frontend Vue 3 (cổng `5173`)**
```powershell
cd D:\DA\DATN\frontend
npm run dev
```
- **Cổng Khách hàng (User):** http://localhost:5173/
- **Trang Đăng nhập / Quản trị (Manager & Admin):** http://localhost:5173/login

---

## 6. Lệnh CLI huấn luyện, thử nghiệm & kiểm thử UI Harness

### Huấn luyện & đánh giá mô hình AI (CLI)
```powershell
cd D:\DA\DATN\ai-service
.\.venv\Scripts\python.exe scripts\prepare_vn_msasar.py
.\.venv\Scripts\python.exe scripts\train_baseline.py --version baseline-tfidf-lr-vnmsasar-v3.0
.\.venv\Scripts\python.exe scripts\run_experiment.py --method Baseline --split test --name "Baseline Test VN-MSASar v3" --post-url http://localhost:5050/api/experiments/import
```

### Kiểm thử nghiệm thu giao diện tự động (UI Harness — 11 specs / 4 vòng)
```powershell
cd D:\DA\DATN\frontend
npm run verify:ui
```
