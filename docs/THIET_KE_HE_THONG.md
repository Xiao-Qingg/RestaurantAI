# TÀI LIỆU THIẾT KẾ HỆ THỐNG

**Đề tài:** Xây dựng hệ thống quản lý nhà hàng tích hợp AI hỗ trợ phân tích đánh giá chất lượng dịch vụ  
**Tài liệu gốc tham chiếu (Bất biến):** [DE_CUONG_DO_AN_TOT_NGHIEP.md](file:///D:/DA/DATN/docs/DE_CUONG_DO_AN_TOT_NGHIEP.md) & [De_cuong_DATN_hoan_chinh.docx](file:///D:/DA/DATN/De_cuong_DATN_hoan_chinh.docx)

> **Nguyên tắc xây dựng hệ thống (Design-First & Outline-Aligned):**  
> **Thiết kế hệ thống** là bước đầu tiên (Tuần 1 – M1) định hình kiến trúc, dữ liệu, quy tắc nghiệp vụ và giao diện trước khi lập trình để tránh đi sai hướng. Tài liệu này đồng bộ trực tiếp với Đề cương đồ án ([DE_CUONG_DO_AN_TOT_NGHIEP.md](file:///D:/DA/DATN/docs/DE_CUONG_DO_AN_TOT_NGHIEP.md) & [De_cuong_DATN_hoan_chinh.docx](file:///D:/DA/DATN/De_cuong_DATN_hoan_chinh.docx)).

---

## 1. Kiến trúc tổng thể hệ thống

Hệ thống được thiết kế theo mô hình **tách lớp 4 thành phần** cho **01 nhà hàng duy nhất (`Nhà hàng Sen Việt` – `RES-001`)**:

```mermaid
flowchart LR
    subgraph Client["Tầng Giao diện (Vue.js 3 + Vite + Pinia + ECharts)"]
        U["User / Khách hàng (4 màn hình Portal)"]
        M["Manager (Dashboard, Đánh giá, Duyệt AI, Thực đơn)"]
        A["Admin (Tài khoản, Quyền, Cấu hình, Thử nghiệm)"]
    end

    subgraph Backend["Backend Nghiệp vụ (ASP.NET Core 8 Web API :5050)"]
        API["RESTful Controllers - JWT Auth & RBAC"]
        EF["Entity Framework Core"]
    end

    subgraph AI["AI Service (Python 3.12 + FastAPI :8000)"]
        PRE["Tiền xử lý & Tách câu"]
        BASE["Baseline ML (TF-IDF + OvR Logistic Regression)"]
        LLM["LLM Adapter (Gemini / OpenAI / Mock Fallback)"]
        VAL["JSON Schema & Taxonomy Validator"]
    end

    subgraph Storage["Lưu trữ & Dữ liệu"]
        SQL[("Microsoft SQL Server - RestaurantAIReviewDB")]
        MODEL[("Model Artifacts - baseline_bundle.joblib")]
        DATA[("VN-MSASar v3 - restaurant + vi")]
    end

    U -->|"HTTP JSON / JWT"| API
    M -->|"HTTP JSON / JWT"| API
    A -->|"HTTP JSON / JWT"| API
    API --> EF
    EF --> SQL
    API -->|"POST /analyze, /analyze-batch, GET /status"| PRE
    PRE --> BASE
    PRE --> LLM
    BASE --> MODEL
    BASE --> VAL
    LLM --> VAL
    VAL -->|"Kết quả chuẩn hóa"| API
    DATA -->|"CLI train_baseline.py & run_experiment.py"| MODEL
    DATA -->|"POST /api/experiments/import"| API
```

### Phân vai trách nhiệm theo tầng
| Tầng | Công nghệ | Trách nhiệm chính |
|---|---|---|
| **Frontend** | Vue.js 3, Vite, Pinia, Vue Router, ECharts | Giao diện cho 3 vai trò (`Customer`, `Manager`, `Admin`), biểu đồ thống kê, kiểm duyệt trực quan, kiểm chứng bằng UI Harness (`npm run verify:ui`). |
| **Backend Nghiệp vụ** | ASP.NET Core 8 Web API, EF Core, BCrypt, JWT, CsvHelper | Xác thực, phân quyền RBAC, CRUD nghiệp vụ, chống trùng đánh giá, quản lý kết quả chính thức & nhãn hiệu lực, tổng hợp thống kê Dashboard, ghi nhật ký hoạt động. |
| **AI Service** | Python 3.12, FastAPI, scikit-learn, Joblib, httpx | Tiền xử lý & tách câu tiếng Việt, suy luận Baseline (`baseline-tfidf-lr-vnmsasar-v3.0`) và LLM/API theo cùng 9 khía cạnh & 3 nhãn cảm xúc, chuẩn hóa đầu ra, báo cáo trạng thái kết nối read-only. |
| **Cơ sở dữ liệu** | Microsoft SQL Server 2022 | Lưu trữ bền vững toàn bộ tài khoản, phân quyền, thông tin nhà hàng, thực đơn, đánh giá, phản hồi, dự đoán gốc AI, nhãn hiệu lực, lịch sử hiệu chỉnh, thử nghiệm & nhật ký. |

---

## 2. Thiết kế tác nhân, Use Case và Ma trận phân quyền (RBAC)

### 2.1. Ba vai trò người dùng
1. **User – Khách hàng (`Customer`)**: Xem trang chủ nhà hàng/dịch vụ/thực đơn, đăng ký/đăng nhập, gửi đánh giá kèm chấm điểm 1–5 sao, xem danh sách đánh giá công khai & cá nhân, xem chi tiết đánh giá và phản hồi từ nhà hàng.
2. **Manager – Quản lý nhà hàng (`Manager`)**: Xem Dashboard & xuất báo cáo CSV, quản lý/import đánh giá, chạy phân tích AI (Baseline / LLM / So sánh cả 2), kiểm duyệt/hiệu chỉnh nhãn hiệu lực, gửi phản hồi khách hàng, quản lý thực đơn món ăn, xem kết quả thử nghiệm và trạng thái AI.
3. **Admin – Quản trị hệ thống (`Admin`)**: Kế thừa toàn bộ quyền của Manager và quản trị tài khoản/phân quyền, cập nhật hồ sơ nhà hàng, quản lý Taxonomy 9 khía cạnh, thiết lập phương pháp AI mặc định, import/xóa kết quả thử nghiệm và xem Nhật ký hoạt động.

### 2.2. Biểu đồ Use Case tổng quát (Use Case Diagram)

```mermaid
flowchart LR
    Customer(["User / Khách hàng"])
    Manager(["Manager / Quản lý nhà hàng"])
    Admin(["Admin / Quản trị hệ thống"])
    LLM(["External LLM API - Gemini / OpenAI"])

    subgraph Sys["Hệ thống Quản lý Nhà hàng tích hợp AI (Nhà hàng Sen Việt)"]
        UC1["UC01: Đăng nhập / Đăng ký / Hồ sơ"]
        UC2["UC02: Xem Trang chủ, Dịch vụ & Thực đơn"]
        UC3["UC03: Gửi đánh giá 1-5 sao & Xem phản hồi"]
        UC4["UC04: Quản lý & Import đánh giá CSV"]
        UC5["UC05: Phân tích AI Baseline / LLM / Lô"]
        UC6["UC06: Duyệt, Hiệu chỉnh & Xác nhận hàng loạt"]
        UC7["UC07: Gửi phản hồi từ nhà hàng"]
        UC8["UC08: Xem Dashboard & Xuất báo cáo CSV"]
        UC9["UC09: Quản lý Thực đơn & Hồ sơ nhà hàng"]
        UC10["UC10: So sánh Mô hình & Xem dự đoán mẫu"]
        UC11["UC11: Quản lý Tài khoản & Ma trận phân quyền"]
        UC12["UC12: Cấu hình Taxonomy, Trạng thái AI & Nhật ký"]
    end

    Customer --- UC1
    Customer --- UC2
    Customer --- UC3

    Manager --- UC1
    Manager --- UC4
    Manager --- UC5
    Manager --- UC6
    Manager --- UC7
    Manager --- UC8
    Manager --- UC9
    Manager --- UC10

    Admin --- UC1
    Admin --- UC9
    Admin --- UC10
    Admin --- UC11
    Admin --- UC12
    Admin -.->|"Kế thừa quyền nghiệp vụ"| Manager

    UC3 -.->|"include"| UC5
    UC5 --- LLM
```

### 2.3. Ma trận phân quyền chính thức (`Roles` × `Permissions`)

| Module | Mã quyền (`PermissionCode`) | Admin | Manager | Customer |
|---|---|:---:|:---:|:---:|
| Tài khoản | `users.manage` (Quản lý tài khoản & phân quyền) | ✓ | — | — |
| Nhà hàng | `restaurants.view` (Xem thông tin nhà hàng) | ✓ | ✓ | Công khai |
| Nhà hàng | `restaurants.manage` (Cập nhật hồ sơ nhà hàng & xóa món) | ✓ | — | — |
| Đánh giá | `reviews.view` (Xem & tìm kiếm đánh giá) | ✓ | ✓ | Công khai |
| Đánh giá | `reviews.manage` (Thêm/sửa/ẩn/import đánh giá, phản hồi khách, sửa thực đơn) | ✓ | ✓ | — |
| Phân tích AI | `ai.analyze` (Phân tích đơn/lô, đặt kết quả chính thức) | ✓ | ✓ | Tự động khi gửi |
| Hiệu chỉnh | `corrections.review` (Duyệt, xác nhận hàng loạt, thêm/sửa/gỡ nhãn hiệu lực) | ✓ | ✓ | — |
| Thống kê | `dashboard.view` (Xem Dashboard & xuất CSV) | ✓ | ✓ | — |
| Mô hình | `experiments.view` (Xem kết quả thử nghiệm & dự đoán mẫu) | ✓ | ✓ | — |
| Mô hình | `experiments.manage` (Import/xóa thử nghiệm từ CLI) | ✓ | — | — |
| Cấu hình | `config.view` (Xem taxonomy & trạng thái AI/API read-only) | ✓ | ✓ | — |
| Cấu hình | `config.manage` (Bật/tắt khía cạnh & phương pháp mặc định) | ✓ | — | — |
| Cấu hình | `logs.view` (Xem nhật ký hoạt động) | ✓ | — | — |
| Khách hàng | `customer.reviews.create` (Gửi đánh giá dịch vụ 1–5★) | ✓ | — | ✓ |
| Khách hàng | `customer.reviews.view_own` (Xem lịch sử đánh giá cá nhân) | ✓ | — | ✓ |

---

## 3. Thiết kế quy tắc nghiệp vụ cốt lõi

1. **Phân biệt nguồn dữ liệu (`DataOrigin`):** Tách rõ `Operational` (đánh giá vận hành từ khách hàng/nhập tay) và `ResearchDataset` (dữ liệu nhập từ VN-MSASar v3) để không trộn lẫn khi thống kê.
2. **Quy tắc chống trùng lặp đánh giá:**
   - Nếu có `ExternalReviewKey`: trùng khi tồn tại bản ghi `Active` cùng `(RestaurantID, ExternalReviewKey)` (cưỡng chế bằng Filtered Unique Index `UX_Reviews_ExternalKey`).
   - Nếu không có `ExternalReviewKey`: chuẩn hóa nội dung (lowercase, gộp khoảng trắng) → tính `ContentHash` (SHA-256); trùng khi tồn tại bản ghi `Active` cùng `(RestaurantID, ContentHash, ngày đánh giá)`.
3. **Sửa nội dung sau khi đã phân tích (`NeedsReanalysis`):**
   - Nếu `ReviewText` thay đổi (khác `ContentHash` cũ) trên đánh giá đã từng phân tích: tăng `ContentVersion`, cập nhật `ContentEditedAt`, chuyển `AnalysisStatus = 'NeedsReanalysis'`, và đánh dấu toàn bộ bản phân tích cũ `IsOutdated = 1` (không xóa lịch sử).
4. **Tách câu, kết quả rỗng & quy tắc kết quả chính thức (`IsOfficial`):**
   - AI Service tách đoạn đánh giá thành từng câu (`SentencesJson`, `SentenceCount`) trước khi suy luận.
   - Không phát hiện khía cạnh hợp lệ nào → lưu tường minh `Status = 'CompletedEmpty'` (`Review.AnalysisStatus = 'AnalyzedEmpty'`), không coi là lỗi.
   - Mỗi review tại một thời điểm có tối đa **01 bản phân tích chính thức** (`UX_AIAnalyses_OneOfficialPerReview`). Bản thành công mới tự động thay thế nếu chưa có bản chính thức hoặc bản cũ bị `Outdated`/`PendingReview`; ngược lại lưu làm bản phụ để đối chiếu và Manager có thể chọn qua `POST /api/analyses/{id}/set-official`.
5. **Tách dự đoán gốc bất biến và Nhãn hiệu lực:**
   - `AIAnalysisItems` lưu dự đoán gốc của AI và **không bao giờ bị ghi đè**.
   - `EffectiveAnalysisLabels` lưu nhãn hiệu lực dùng cho thống kê và hiển thị công khai (`AIOriginal`, `ManagerModified`, `ManagerAdded`, hoặc `IsRemoved = 1` khi gỡ nhãn thừa). Mọi thao tác xác nhận đơn/hàng loạt, thêm/sửa/gỡ đều ghi audit trail vào `ReviewCorrections`.
6. **Định nghĩa 02 tầng chỉ số "Tỷ lệ cảm xúc" trên Dashboard:**
   - *Chỉ số chính (Aspect-Level Sentiment Ratio):* Tỷ lệ `Positive / Neutral / Negative` tính trên tổng số **cặp (Khía cạnh – Cảm xúc) hiệu lực** (`IsRemoved = 0`) thuộc các bản phân tích chính thức còn hiệu lực (`IsOfficial = 1`, `IsOutdated = 0`).
   - *Chỉ số bổ sung (Review-Level Rollup):* Phân loại từng đánh giá đã phân tích thành `Positive`, `Neutral`, `Negative`, `Mixed`, hoặc `NoAspect`.

---

## 4. Biểu đồ Hoạt động, Trạng thái và Tuần tự (UML Diagrams)

### 4.1. Biểu đồ Hoạt động (Activity Diagram) — Luồng Phân tích AI & Hiệu chỉnh Nhãn hiệu lực

```mermaid
flowchart TD
    Start(["Bắt đầu: Có đánh giá cần phân tích"]) --> Split["AI Service: Chuẩn hóa & Tách câu (split_sentences)"]
    Split --> Choose{"Chọn phương pháp AI"}
    Choose -->|"Baseline"| RunBase["TF-IDF + OvR Logistic Regression (threshold = 0.56)"]
    Choose -->|"LLM"| RunLLM["Gọi Gemini / OpenAI API (Prompt 9 khía cạnh, JSON Schema)"]
    RunLLM --> Valid{"JSON & Taxonomy hợp lệ?"}
    Valid -->|"Sai / Timeout"| Retry{"Còn lượt retry?"}
    Retry -->|"Có"| RunLLM
    Retry -->|"Hết"| MarkFail["Lưu AIAnalyses: Status = Failed, ghi ErrorMessage"]
    Valid -->|"Hợp lệ"| CheckEmpty
    RunBase --> CheckEmpty{"Phát hiện ít nhất 1 khía cạnh?"}
    CheckEmpty -->|"Không"| SaveEmpty["Lưu Status = CompletedEmpty, AnalysisStatus = AnalyzedEmpty"]
    CheckEmpty -->|"Có"| SaveItems["Lưu AIAnalysisItems (Bất biến) & khởi tạo EffectiveAnalysisLabels"]
    SaveEmpty --> CheckOfficial
    SaveItems --> CheckOfficial{"Cập nhật kết quả chính thức?"}
    CheckOfficial -->|"Chưa có Official / Outdated / Pending"| SetOfficial["Đặt IsOfficial = 1, ReviewStatus = PendingReview"]
    CheckOfficial -->|"Đã có Official được duyệt cùng version"| KeepAlt["Lưu bản phụ (IsOfficial = 0) để Manager chọn thủ công"]
    SetOfficial --> MgrReview{"Manager kiểm duyệt"}
    MgrReview -->|"Đúng"| Confirm["Xác nhận đơn / Hàng loạt (ReviewStatus = Confirmed)"]
    MgrReview -->|"Cần chỉnh"| EditEff["Thêm / Sửa / Gỡ EffectiveAnalysisLabels & ghi ReviewCorrections"]
    Confirm --> Done(["Cập nhật Dashboard thống kê"])
    EditEff --> Done
    KeepAlt --> Done
    MarkFail --> Done
```

### 4.2. Biểu đồ Hoạt động — Luồng Import CSV chống trùng & Sửa nội dung đánh giá

```mermaid
flowchart TD
    S(["Manager tải lên file CSV"]) --> CheckHdr{"Có cột review_text / text?"}
    CheckHdr -->|"Không"| ErrHdr["Trả HTTP 400: Thiếu cột nội dung"]
    CheckHdr -->|"Có"| CreateBatch["Tạo bản ghi ImportBatches"]
    CreateBatch --> LoopRow["Đọc từng dòng CSV"]
    LoopRow --> EmptyCheck{"Nội dung rỗng?"}
    EmptyCheck -->|"Có"| IncFail["Tăng FailedRows + Ghi lỗi dòng"]
    EmptyCheck -->|"Không"| HashText["Chuẩn hóa & tính SHA-256 ContentHash"]
    HashText --> DupCheck{"Trùng ExternalReviewKey hoặc (RestaurantID + ContentHash + Ngày)?"}
    DupCheck -->|"Trùng"| IncDup["Tăng DuplicateRows (Bỏ qua)"]
    DupCheck -->|"Hợp lệ"| InsertRev["Lưu Reviews (AnalysisStatus = NotAnalyzed), tăng SuccessRows"]
    IncFail --> NextRow{"Còn dòng tiếp?"}
    IncDup --> NextRow
    InsertRev --> NextRow
    NextRow -->|"Có"| LoopRow
    NextRow -->|"Hết"| SaveBatch["Cập nhật thống kê ImportBatches & ActivityLogs"]
    SaveBatch --> EndNode(["Trả báo cáo Tổng / Thành công / Trùng / Lỗi"])
```

### 4.3. Biểu đồ Trạng thái (State Diagram) — Vòng đời Đánh giá & Bản phân tích AI

```mermaid
stateDiagram-v2
    [*] --> NotAnalyzed : Tạo mới hoặc Import CSV
    NotAnalyzed --> Analyzing : Kích hoạt phân tích AI
    Analyzing --> Analyzed : Thành công - có ít nhất 1 khía cạnh
    Analyzing --> AnalyzedEmpty : Thành công - 0 khía cạnh
    Analyzing --> Failed : Lỗi kết nối hoặc Timeout
    Failed --> Analyzing : Thử phân tích lại
    Analyzed --> NeedsReanalysis : Sửa nội dung ReviewText - đánh dấu bản cũ Outdated
    AnalyzedEmpty --> NeedsReanalysis : Sửa nội dung ReviewText
    NeedsReanalysis --> Analyzing : Phân tích lại trên ContentVersion mới
    Analyzed --> Hidden : Manager ẩn mềm đánh giá
    AnalyzedEmpty --> Hidden : Manager ẩn mềm đánh giá
    Hidden --> Analyzed : Khôi phục trạng thái Active
```

### 4.4. Biểu đồ Tuần tự (Sequence Diagrams)

#### SD-01: Đăng nhập, Cấp JWT & Kiểm tra Phân quyền RBAC

```mermaid
sequenceDiagram
    actor Client as Người dùng (Vue 3)
    participant Auth as AuthController
    participant Cur as CurrentUserService
    participant DB as SQL Server

    Client->>Auth: POST /api/auth/login (username, password)
    Auth->>DB: Truy vấn Users + Roles + RolePermissions
    DB-->>Auth: Thông tin User & danh sách PermissionCodes
    Auth->>Auth: BCrypt.Verify(password, PasswordHash)
    alt Sai mật khẩu hoặc tài khoản bị khóa
        Auth-->>Client: HTTP 401 / 403
    else Hợp lệ
        Auth->>Cur: GenerateJwt(user, permissions)
        Cur-->>Auth: JWT Bearer Token (chứa Role & Permission claims)
        Auth->>DB: Ghi ActivityLogs (LOGIN)
        Auth-->>Client: HTTP 200 (token, user, roleCode, permissions)
        Client->>Client: Lưu token vào Pinia + Điều hướng (/portal hoặc /dashboard)
    end
```

#### SD-02: Luồng khép kín — Khách hàng gửi đánh giá → AI phân tích → Manager duyệt & phản hồi → Dashboard

```mermaid
sequenceDiagram
    actor User as Khách hàng (Vue 3 Portal)
    participant API as ASP.NET Core 8 API
    participant DB as SQL Server
    participant AI as FastAPI AI Service
    actor Mgr as Manager (Vue 3 Admin)

    User->>API: POST /api/customer/reviews (reviewText, rating 1-5)
    API->>DB: Kiểm tra trùng ContentHash + Lưu Reviews (Operational)
    API->>AI: POST /analyze (text, method, 9 active aspects)
    AI->>AI: Tách câu → Suy luận Baseline/LLM → Validate Schema
    AI-->>API: JSON (status, sentences, items[])
    API->>DB: Lưu AIAnalyses (IsOfficial=1), AIAnalysisItems, EffectiveAnalysisLabels
    API-->>User: Trả kết quả phân tích khía cạnh tức thì

    Mgr->>API: GET /api/corrections/queue (PendingReview)
    Mgr->>API: PUT/POST/DELETE nhãn hiệu lực hoặc POST bulk-confirm
    API->>DB: Cập nhật EffectiveAnalysisLabels + Ghi ReviewCorrections (giữ nguyên AIAnalysisItems)
    Mgr->>API: POST /api/reviews/{id}/reply (phản hồi nhà hàng)
    API->>DB: Lưu ReviewReplies

    User->>API: GET /api/public/reviews/{id}
    API-->>User: Nội dung + Điểm sao + Nhãn hiệu lực + Phản hồi nhà hàng

    Mgr->>API: GET /api/dashboard/summary (filters, dataMode)
    API->>DB: Tổng hợp cặp Khía cạnh-Cảm xúc hiệu lực & xu hướng
    API-->>Mgr: KPI + Dữ liệu biểu đồ ECharts
```

#### SD-03: Manager/Admin Import CSV & Phân tích AI hàng loạt (Batch)

```mermaid
sequenceDiagram
    actor Mgr as Manager / Admin
    participant RevAPI as ReviewsController
    participant AnaAPI as AnalysesController
    participant AI as FastAPI AI Service
    participant DB as SQL Server

    Mgr->>RevAPI: POST /api/reviews/import (file.csv, dataOrigin)
    RevAPI->>DB: Tạo ImportBatches + Lọc trùng + Lưu Reviews hợp lệ
    RevAPI-->>Mgr: Báo cáo (total, success, duplicate, failed)

    Mgr->>AnaAPI: POST /api/analyses/batch (reviewIds[], method)
    loop Từng ReviewID trong lô (tối đa MaxBatchSize)
        AnaAPI->>AI: POST /analyze (text, method, activeAspects)
        AI-->>AnaAPI: Kết quả chuẩn hóa (Completed / CompletedEmpty / Failed)
        AnaAPI->>DB: Lưu AIAnalyses, AIAnalysisItems, EffectiveAnalysisLabels
    end
    AnaAPI->>DB: Ghi ActivityLogs (ANALYZE_BATCH)
    AnaAPI-->>Mgr: Tổng hợp (completed, emptyCount, failed)
```

#### SD-04: Thực nghiệm & So sánh mô hình Baseline vs LLM (CLI → Web)

```mermaid
sequenceDiagram
    actor Dev as Sinh viên / Admin (CLI)
    participant CLI as Python Scripts (train_baseline / run_experiment)
    participant DS as VN-MSASar v3 (restaurant + vi)
    participant API as ASP.NET Core 8 API
    participant DB as SQL Server

    Dev->>CLI: prepare_vn_msasar.py
    CLI->>DS: Lọc restaurant + vi, ánh xạ -3..+3, kiểm tra 0 leakage
    Dev->>CLI: train_baseline.py
    CLI->>DS: Train TF-IDF+LR trên train, dò ngưỡng trên validation
    CLI-->>CLI: Lưu models/baseline_bundle.joblib
    Dev->>CLI: run_experiment.py --method Baseline/LLM --split test
    CLI->>DS: Đánh giá trên test (596 câu / 559 câu tự nhiên)
    CLI->>API: POST /api/experiments/import (metrics + predictions[])
    API->>DB: Lưu ModelExperiments + ExperimentPredictions
```

---

## 5. Biểu đồ Lớp (Class Diagram) & Cơ sở dữ liệu (ERD)

### 5.1. Biểu đồ Lớp miền nghiệp vụ (Domain Class Diagram)

```mermaid
classDiagram
    class User {
        +int UserID
        +string Username
        +string PasswordHash
        +string FullName
        +string Email
        +int RoleID
        +bool IsActive
    }
    class Role {
        +int RoleID
        +string RoleCode
        +string RoleName
    }
    class Permission {
        +int PermissionID
        +string PermissionCode
        +string ModuleName
    }
    class Restaurant {
        +int RestaurantID
        +string Code
        +string Name
        +string Address
        +string Phone
        +string Category
    }
    class MenuItem {
        +int MenuItemID
        +string Code
        +string Name
        +string Category
        +decimal Price
        +string ImageUrl
        +bool IsSignature
        +bool IsAvailable
    }
    class Review {
        +int ReviewID
        +string ReviewText
        +string ContentHash
        +int Rating
        +string DataOrigin
        +int ContentVersion
        +string RecordStatus
        +string AnalysisStatus
        +string ReviewStatus
        +int OfficialAnalysisID
    }
    class ReviewReply {
        +int ReplyID
        +string ReplyText
        +int RepliedBy
        +DateTime CreatedAt
    }
    class AIAnalysis {
        +int AnalysisID
        +string Method
        +string ModelVersion
        +string Status
        +bool IsOfficial
        +bool IsOutdated
        +int SentenceCount
        +int LatencyMs
    }
    class AIAnalysisItem {
        +int AnalysisItemID
        +int SentenceIndex
        +int AspectID
        +string SentimentCode
        +decimal Confidence
    }
    class EffectiveAnalysisLabel {
        +int EffectiveLabelID
        +int SourceAnalysisItemID
        +int AspectID
        +string SentimentCode
        +string OriginType
        +bool IsRemoved
    }
    class ReviewCorrection {
        +int CorrectionID
        +string ActionType
        +int OriginalAspectID
        +string OriginalSentimentCode
        +int NewAspectID
        +string NewSentimentCode
    }
    class ModelExperiment {
        +int ExperimentID
        +string Name
        +string Method
        +string ModelVersion
        +string SplitName
        +string MetricsJson
    }
    class ExperimentPrediction {
        +int PredictionID
        +string SampleKey
        +string TrueLabelsJson
        +string PredictedLabelsJson
        +bool IsFullExactMatch
    }

    Role "1" --> "*" User
    Role "*" --> "*" Permission : RolePermissions
    Restaurant "1" --> "*" MenuItem
    Restaurant "1" --> "*" Review
    Review "1" --> "*" ReviewReply
    Review "1" --> "*" AIAnalysis
    AIAnalysis "1" --> "*" AIAnalysisItem
    AIAnalysis "1" --> "*" EffectiveAnalysisLabel
    AIAnalysis "1" --> "*" ReviewCorrection
    ModelExperiment "1" --> "*" ExperimentPrediction
```

### 5.2. Sơ đồ thực thể kết hợp (ERD – SQL Server `RestaurantAIReviewDB`)

```mermaid
erDiagram
    Roles ||--o{ RolePermissions : has
    Permissions ||--o{ RolePermissions : granted_to
    Roles ||--o{ Users : assigned
    Restaurants ||--o{ MenuItems : serves
    Restaurants ||--o{ Reviews : receives
    ImportBatches ||--o{ Reviews : imports
    Users ||--o{ Reviews : creates
    Reviews ||--o{ ReviewReplies : receives_reply
    Users ||--o{ ReviewReplies : writes
    Reviews ||--o{ AIAnalyses : analyzed_by
    AIAnalyses ||--o{ AIAnalysisItems : raw_predictions
    AspectCategories ||--o{ AIAnalysisItems : classifies
    AIAnalyses ||--o{ EffectiveAnalysisLabels : effective_labels
    AspectCategories ||--o{ EffectiveAnalysisLabels : classifies
    AIAnalyses ||--o{ ReviewCorrections : audit_trail
    Users ||--o{ ReviewCorrections : corrects
    ModelExperiments ||--o{ ExperimentPredictions : stores_samples
    Users ||--o{ ActivityLogs : performs
```

### 5.3. Đặc tả tóm tắt các bảng chính (18 bảng)

| Nhóm | Bảng | Khóa chính & Ràng buộc nổi bật | Vai trò |
|---|---|---|---|
| **Module 1** | `Roles`, `Permissions`, `RolePermissions`, `Users` | `RoleCode` UNIQUE, `PermissionCode` UNIQUE, `Username`/`Email` UNIQUE | Quản lý tài khoản và ma trận phân quyền RBAC 3 vai trò (`Admin`, `Manager`, `Customer`). |
| **Module 2** | `Restaurants`, `MenuItems` | `Restaurants.Code` UNIQUE, `MenuItems.Code` UNIQUE | Hồ sơ 01 nhà hàng duy nhất (`RES-001`) và thực đơn món ăn (`Price`, `ImageUrl`, `IsSignature`, `IsAvailable`). |
| **Module 3** | `ImportBatches`, `Reviews`, `ReviewReplies` | `UX_Reviews_ExternalKey` (filtered), `IX_Reviews_Dedup_Hash` (filtered), `CK_Reviews_Rating (1..5)` | Quản lý đánh giá (kèm `ContentHash`, `ContentVersion`, 3 chiều trạng thái, `Rating`) và phản hồi chính thức từ nhà hàng. |
| **Module 4** | `AIAnalyses`, `AIAnalysisItems` | `UX_AIAnalyses_OneOfficialPerReview` (`WHERE IsOfficial = 1`), `CK_AIAnalyses_Status` | Lưu từng lần phân tích AI (`SentencesJson`, `Status`, `IsOfficial`, `IsOutdated`, `LatencyMs`) và dự đoán gốc bất biến. |
| **Module 5** | `EffectiveAnalysisLabels`, `ReviewCorrections` | `CK_EffectiveLabels_Origin` (`AIOriginal`/`ManagerAdded`/`ManagerModified`), `IsRemoved` | Lưu nhãn hiệu lực tách khỏi dự đoán gốc và nhật ký mọi thao tác duyệt/hiệu chỉnh. |
| **Module 7** | `ModelExperiments`, `ExperimentPredictions` | FK Cascade `ExperimentID` | Lưu metric thực nghiệm và từng dòng dự đoán mẫu phục vụ so sánh Baseline vs LLM & phân tích lỗi. |
| **Module 8** | `AspectCategories`, `SystemSettings`, `ActivityLogs` | `AspectCode` UNIQUE (9 mã chuẩn VN-MSASar v3), `SettingKey` PK | Taxonomy khía cạnh, thiết lập vận hành cơ bản (`DefaultAnalysisMethod`, `MaxBatchSize`) và nhật ký hoạt động. |

---

## 6. Thiết kế RESTful API

### 6.1. Backend ASP.NET Core 8 (`http://localhost:5050/api`)

| Nhóm API | Các Endpoint chính | Phân quyền |
|---|---|---|
| **Auth** | `POST /api/auth/login`, `POST /api/auth/register`, `POST /api/auth/logout`, `GET /api/auth/me`, `PUT /api/auth/profile`, `POST /api/auth/change-password` | Public (login/register) / Authorize |
| **Users** | `GET /api/users/permissions-matrix`, `GET/POST /api/users`, `PUT /api/users/{id}`, `PATCH /api/users/{id}/status` | `users.manage` (Admin) |
| **Restaurants & Menu** | `GET/PUT /api/restaurants/profile`, `GET /api/public/menu`, `GET/POST /api/menu`, `PUT/DELETE /api/menu/{id}`, `PATCH /api/menu/{id}/availability` | Public (`/public/menu`) / Staff |
| **Reviews** | `GET/POST /api/reviews`, `GET/PUT /api/reviews/{id}`, `PATCH /api/reviews/{id}/status`, `POST /api/reviews/import`, `POST /api/reviews/{id}/reply` | `reviews.view` / `reviews.manage` |
| **AI Analyses** | `POST /api/analyses/reviews/{reviewId}`, `POST /api/analyses/batch`, `POST /api/analyses/{analysisId}/set-official` | `ai.analyze` |
| **Corrections** | `GET /api/corrections/queue`, `GET /api/corrections/{analysisId}`, `POST /api/corrections/{analysisId}/confirm`, `POST /api/corrections/bulk-confirm`, `POST /api/corrections/{analysisId}/labels`, `PUT/DELETE /api/corrections/labels/{id}` | `corrections.review` |
| **Dashboard** | `GET /api/dashboard/summary`, `GET /api/dashboard/export-csv` | `dashboard.view` |
| **Experiments** | `GET /api/experiments`, `GET /api/experiments/{id}`, `GET /api/experiments/compare`, `POST /api/experiments/import`, `DELETE /api/experiments/{id}` | `experiments.view` / `experiments.manage` |
| **Config & Logs** | `GET/PUT /api/config/aspects`, `GET/PUT /api/config/settings/{key}`, `GET /api/config/ai-status`, `GET /api/config/logs` | `config.view` / `config.manage` / `logs.view` |
| **Customer Portal** | `GET /api/public/restaurant`, `GET /api/public/reviews`, `GET /api/public/reviews/{id}`, `GET /api/customer/my-reviews`, `POST /api/customer/reviews` | Public (`/public/*`) / Authorize (`/customer/*`) |

### 6.2. AI Service FastAPI (`http://localhost:8000`)
- `GET /health`: Kiểm tra sống dịch vụ.
- `GET /status`: Trả trạng thái sẵn sàng của Baseline, phiên bản model, LLM provider/model và cờ boolean `llm_api_key_configured` (**không bao giờ trả về API key**).
- `POST /analyze`: Phân tích 01 đánh giá theo `method` (`Baseline` | `LLM`) và danh sách `allowed_aspects` động từ CSDL.
- `POST /analyze-batch`: Phân tích theo lô, trả tổng số `succeeded`, `empty_count`, `failed` và danh sách kết quả chuẩn hóa.

---

## 7. Thiết kế Giao diện người dùng (Sitemap & Chuẩn UI)

| Phân hệ | Route | Màn hình | Chức năng trọng tâm |
|---|---|---|---|
| **Chung** | `/login` | Đăng nhập & Đăng ký | Đăng nhập 3 vai trò, tự đăng ký tài khoản `Customer`, link nhanh sang `/portal`. |
| **User Portal** | `/portal` | 1. Trang chủ | Hero Nhà hàng Sen Việt, điểm sao & tỷ lệ tích cực AI, dịch vụ nổi bật, thực đơn lọc theo 5 danh mục & tìm kiếm. |
| **User Portal** | `/portal` (tab) | 2. Gửi đánh giá | Chấm điểm 1–5 sao, chip gợi ý nhanh, nhập nội dung → AI phân tích khía cạnh tức thì. |
| **User Portal** | `/portal` (tab) | 3. Danh sách đánh giá | Xem đánh giá công khai & đánh giá cá nhân, lọc theo khía cạnh/cảm xúc/số sao. |
| **User Portal** | `/portal/reviews/:id` | 4. Chi tiết đánh giá | Nội dung gốc, điểm sao, nhãn AI hiệu lực và **Phản hồi chính thức từ nhà hàng**. |
| **Manager / Admin** | `/dashboard` | Dashboard & Thống kê | Bộ lọc, 4 KPI, biểu đồ Donut / Stacked Bar / Line (ECharts), bảng Khía cạnh tiêu cực nổi bật & xuất CSV. |
| **Manager / Admin** | `/reviews` | Đánh giá & Phân tích AI | Lọc đa chiều, thêm/sửa/ẩn, Import CSV, chạy AI đơn/lô/cả 2, đặt kết quả chính thức & gửi phản hồi khách. |
| **Manager / Admin** | `/corrections` | Duyệt & Hiệu chỉnh AI | Xác nhận hàng loạt, đối chiếu 2 cột Dự đoán gốc AI vs Nhãn hiệu lực (thêm/sửa/gỡ) & Audit Trail. |
| **Manager / Admin** | `/restaurants` | Thông tin Nhà hàng & Thực đơn | Hồ sơ Nhà hàng Sen Việt (Admin sửa) & CRUD thực đơn món ăn đồng bộ Cổng Khách hàng. |
| **Manager / Admin** | `/experiments` | Mô hình & Thử nghiệm | So sánh định lượng Baseline vs LLM (bảng + biểu đồ ECharts) & xem từng dòng `ExperimentPredictions`. |
| **Admin** | `/users` | Tài khoản & Phân quyền | CRUD người dùng, khóa/mở khóa và tab **Ma trận phân quyền**. |
| **Manager / Admin** | `/config` | Cấu hình & Nhật ký | Trạng thái AI/API (read-only), quản lý Taxonomy 9 khía cạnh, phương pháp mặc định & Nhật ký hoạt động. |
| **Manager / Admin** | `/profile` | Thông tin cá nhân | Cập nhật họ tên/email và đổi mật khẩu. |

**Chuẩn giao diện & Kiểm chứng tự động (UI Harness):**  
Toàn bộ giao diện tuân thủ [UI_DESIGN_CONSTITUTION.md](file:///D:/DA/DATN/harness/UI_DESIGN_CONSTITUTION.md) (bảng màu Fine-Dining Luxury: Warm Ivory `#f6f4ef`, Obsidian `#121821`, Champagne Gold `#c59d5f`, Emerald `#1f6f5b`, Burgundy `#9f2b3a`; cặp font `Playfair Display` + `Be Vietnam Pro`; icon SVG nét mảnh `AppIcon.vue`; animation GPU hỗ trợ `prefers-reduced-motion`) và được kiểm chứng tự động qua 11 tiêu chí nghiệm thu bằng lệnh `npm run verify:ui` ([UI_ACCEPTANCE_SPECS.md](file:///D:/DA/DATN/docs/UI_ACCEPTANCE_SPECS.md)).

### 7.1. Minh họa Giao diện thực tế của hệ thống

#### A. Giao diện Khách hàng (Customer Portal)
| Trang chủ giới thiệu Nhà hàng Sen Việt | Thực đơn đặc sắc (chọn món để đánh giá) |
| :---: | :---: |
| ![Trang chủ Khách hàng](screenshots/01-portal-home.png) | ![Thực đơn đặc sắc](screenshots/02-portal-menu.png) |

| Form Gửi đánh giá món ăn (1–5 sao) | Danh sách đánh giá công khai & Phân trang |
| :---: | :---: |
| ![Form Gửi đánh giá](screenshots/03-portal-submit.png) | ![Danh sách đánh giá](screenshots/04-portal-reviews.png) |

#### B. Giao diện Đăng nhập, Quản lý (Manager) & Quản trị (Admin)
| Đăng nhập & Đăng ký | Dashboard Thống kê chất lượng dịch vụ (ECharts) |
| :---: | :---: |
| ![Đăng nhập](screenshots/05-login.png) | ![Dashboard](screenshots/06-dashboard.png) |

| Quản lý Đánh giá, Import CSV 2 bước & Phân tích AI | Kiểm duyệt & Hiệu chỉnh kết quả AI |
| :---: | :---: |
| ![Quản lý Đánh giá](screenshots/07-reviews-manage.png) | ![Kiểm duyệt AI](screenshots/08-corrections.png) |

#### C. Thử nghiệm Mô hình AI (Baseline vs LLM) & Ma trận nhầm lẫn (Confusion Matrix)
![Thử nghiệm AI](screenshots/09-experiments-v2.png)

---

## 8. Biểu đồ Triển khai (Deployment Diagram), Bảo mật và Quản trị rủi ro

### 8.1. Biểu đồ Triển khai hệ thống (Deployment Diagram)

```mermaid
flowchart TB
    subgraph ClientNode["Thiết bị Người dùng (Browser)"]
        SPA["Vue.js 3 SPA (Customer Portal / Manager / Admin)"]
    end

    subgraph AppServer["Máy chủ Ứng dụng (Docker / Local Server)"]
        FE["Nginx / Vite Server - Port 80 / 5173"]
        BE["ASP.NET Core 8 Web API - Port 5050"]
        AI["Python 3.12 + FastAPI (Uvicorn) - Port 8000"]
        MODEL[("Local Disk - baseline_bundle.joblib & images")]
    end

    subgraph DbServer["Máy chủ Cơ sở dữ liệu"]
        SQL[("Microsoft SQL Server 2022 - Port 1433 - RestaurantAIReviewDB")]
    end

    subgraph Cloud["Dịch vụ bên ngoài (Tùy chọn qua .env)"]
        LLM["Gemini API / OpenAI-compatible API (HTTPS)"]
    end

    SPA -->|"HTTP :80 / :5173"| FE
    FE -->|"Proxy /api sang :5050"| BE
    BE -->|"TDS / EF Core :1433"| SQL
    BE -->|"HTTP JSON :8000"| AI
    AI --> MODEL
    AI -.->|"HTTPS khi có API Key"| LLM
```

### 8.2. Thiết kế bảo mật, phi chức năng và quản trị rủi ro

- **Bảo mật xác thực & phân quyền:** Mật khẩu băm bằng `BCrypt`; phiên làm việc dùng `JWT Bearer` có thời hạn; kiểm tra phân quyền ở tầng Backend API trên mọi endpoint (không chỉ ẩn nút ở Frontend).
- **Bảo mật khóa API LLM:** `GEMINI_API_KEY` / `OPENAI_API_KEY` chỉ lưu trong biến môi trường (`ai-service/.env`), không lưu CSDL và không hiển thị lên giao diện web.
- **Độ tin cậy & kiểm soát lỗi AI:** Ràng buộc JSON schema + danh sách khía cạnh hợp lệ; timeout và retry có giới hạn; khi lỗi API hệ thống lưu `Status = 'Failed'` kèm `ErrorMessage`, không làm hỏng dữ liệu hiện có.
- **Chống rò rỉ dữ liệu & tái lập thực nghiệm:** Giữ nguyên split theo `review_id` (0 mẫu trùng giữa train/val/test), chỉ dò ngưỡng trên `validation`, dùng `test` cho đánh giá cuối cùng (báo cáo song song tập đầy đủ 596 câu và tập tự nhiên `source != other` 559 câu).
