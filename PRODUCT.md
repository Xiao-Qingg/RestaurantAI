# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

- **Customer (Khách hàng):** Thực khách tìm hiểu Nhà hàng Sen Việt, xem thực đơn, gửi đánh giá món ăn/trải nghiệm (1–5 sao) và theo dõi phản hồi từ nhà hàng.
- **Manager (Quản lý nhà hàng):** Chủ hoặc quản lý vận hành cần theo dõi chất lượng dịch vụ tổng quan, quản lý thông tin nhà hàng, thực đơn, hồ sơ nhân viên nội bộ, tiếp nhận/import đánh giá CSV, kiểm duyệt hiệu chỉnh nhãn AI và phản hồi khách hàng.
- **Admin (Quản trị viên hệ thống):** Quản trị tài khoản và phân quyền RBAC, theo dõi kết nối AI Service, cấu hình nhà cung cấp LLM/mô hình, theo dõi thử nghiệm và nhật ký hoạt động.

## Product Purpose

Hệ thống **Quản lý Nhà hàng tích hợp AI hỗ trợ phân tích đánh giá chất lượng dịch vụ** cho **Nhà hàng Sen Việt** — vừa phục vụ **bảo vệ Đồ án tốt nghiệp** (minh chứng quy trình phân tích cảm xúc theo khía cạnh ABSA tiếng Việt và so sánh mô hình), vừa **sẵn sàng vận hành thực tế** với giao diện rõ ràng, dễ hiểu cho chủ nhà hàng.

## Positioning

Kết hợp **cổng trải nghiệm khách hàng hoàn toàn tách biệt khỏi dữ liệu nghiên cứu/AI** với **bộ công cụ quản trị vận hành và kiểm duyệt Human-in-the-Loop** trên cùng một hệ thống: bảo toàn kết quả dự đoán gốc từ hai phương pháp (`Baseline` TF-IDF + Logistic Regression và `LLM/API` Gemini) để Manager đối chiếu, hiệu chỉnh và xác nhận nhãn hiệu lực chính thức trước khi tổng hợp lên Dashboard.

## Operating Context

- Một nhà hàng duy nhất: **Nhà hàng Sen Việt** (`RES-001`).
- **Môi trường phát triển/demo local:** Vue 3 + Vite (`:5173`), ASP.NET Core 8 Web API (`:5050`), FastAPI AI Service (`:8000`), SQL Server 2022 (`RestaurantAIReviewDB`).
- **Môi trường triển khai thực tế:** VPS native ARM64 (`https://nhahangsenviet.bug.io.vn/`, SQLite snapshot, không dùng Docker).
- Phân biệt rõ 2 nguồn dữ liệu đánh giá bằng `DataOrigin`: `ResearchDataset` (dữ liệu nghiên cứu huấn luyện/so sánh mô hình) và `Operational` (khách hàng gửi thực tế hoặc Manager import CSV).
- Quy trình quy tắc: sửa nội dung đánh giá đã phân tích sẽ đánh dấu `NeedsReanalysis = true`; nhãn hiệu lực lưu tách biệt khỏi dự đoán AI gốc.

## Capabilities and Constraints

- **3 vai trò đăng nhập cố định:** `Customer`, `Manager`, `Admin`. **Không** mở vai trò đăng nhập `Staff`; nhân viên được quản lý dưới dạng hồ sơ nội bộ (`/employees` — Admin & Manager).
- **Cổng khách hàng tại `/` trực tiếp** (không dùng `/portal`); chi tiết đánh giá tại `/danh-gia/:id`.
- **Không lộ thông tin liên hệ** (số điện thoại, địa chỉ) trên API và giao diện công khai.
- **Không lộ chỉ số, nhãn khía cạnh hay thuật ngữ AI/đồ án** trên Cổng khách hàng.
- **Trang đăng nhập (`/login`)** không hiển thị tài khoản demo và không điền sẵn mật khẩu.
- **Đăng xuất** ở mọi vai trò đều chuyển thẳng về trang chủ `/`.
- **Taxonomy cố định:** 9 khía cạnh (`FOOD`, `SERVICE`, `PRICE`, `OVERALL`, `AMBIANCE`, `LOCATION`, `CLEANLINESS`, `AMENITIES`, `ROOM`) và 3 nhãn cảm xúc (`Negative`, `Neutral`, `Positive`).
- **Quy tắc nghiệp vụ bắt buộc (BR01–BR06):** chống trùng đánh giá; sửa sau phân tích gắn `NeedsReanalysis`; bảo toàn dự đoán AI gốc; quy tắc chọn lần chạy chính thức; Dashboard mặc định ưu tiên nhãn đã kiểm duyệt; mẫu số tính tỷ lệ cảm xúc nhất quán.
- Không xây dựng module quản lý tồn kho, nguyên vật liệu, POS hay đa chi nhánh.

## Brand Commitments

- Tên thương hiệu: **Nhà hàng Sen Việt** (`RES-001`).
- Biểu trưng: **hoa sen nở** (`frontend/src/components/LotusLogo.vue`).
- Typography ràng buộc: duy nhất một họ chữ **`Be Vietnam Pro`** trên toàn hệ thống.
- Hình ảnh ràng buộc: chỉ sử dụng **ảnh chụp thật** (từ Pexels/Wikimedia) và **mọi hình ảnh món ăn phải khớp đúng với tên món ăn**; gắn phiên bản query string khi cập nhật ảnh để tránh cache trình duyệt/CDN.
- Bảo mật kho mã: không đưa dữ liệu nghiên cứu, mô hình `.joblib`, `.env`, API key, file đề cương `.docx` hay tài liệu QA tự tạo lên GitHub.

## Evidence on Hand

- **Thực đơn thật đã đồng bộ local:** 52 món (`GET /api/menu`), trong đó 28 món đang kinh doanh hiển thị công khai (`GET /api/public/menu`), 32 file ảnh thật trong `frontend/public/images/` đã xác minh tải `HTTP 200`.
- **Nhân sự nội bộ:** 10 hồ sơ nhân viên mẫu (`NV-001` – `NV-010`) tại `/api/employees`.
- **Đánh giá & AI:** 49 đánh giá hoạt động, dữ liệu kiểm thử thực nghiệm mô hình thật trong DB; chưa lưu benchmark cuối cùng vào `PRODUCT.md`.
- **Logo SVG:** `frontend/src/components/LotusLogo.vue`.

## Product Principles

1. **Dễ dùng cho chủ nhà hàng, đủ sâu cho hội đồng:** ngôn ngữ tiếng Việt đời thường, phân tách rõ lớp vận hành hàng ngày với lớp nghiên cứu/thử nghiệm AI.
2. **Tách biệt công khai và nội bộ tuyệt đối:** khách hàng chỉ thấy thông tin giới thiệu, thực đơn và đánh giá thực tế; không rò rỉ dữ liệu liên hệ nhạy cảm hay thông tin AI.
3. **Human-in-the-Loop minh bạch:** AI hỗ trợ gợi ý, con người kiểm duyệt và chịu trách nhiệm nhãn hiệu lực; không bao giờ ghi đè dự đoán gốc.
4. **Trung thực dữ liệu và hình ảnh:** mọi số liệu, nhãn, trạng thái và ảnh món ăn hiển thị phải khớp đúng thực tế.
5. **Nhất quán trải nghiệm toàn hệ thống:** cùng một thương hiệu, cùng một font `Be Vietnam Pro` và luồng điều hướng rõ ràng trên mọi vai trò.

## Accessibility & Inclusion

- Toàn bộ giao diện tiếng Việt chuẩn có dấu, độ tương phản văn bản dễ đọc (WCAG ≥ 4.5:1), hỗ trợ điều hướng bàn phím (`:focus-visible`), tôn trọng `prefers-reduced-motion`, và hiển thị đầy đủ trên màn hình desktop lẫn thiết bị di động.
