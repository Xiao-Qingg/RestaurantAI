# ĐỀ CƯƠNG ĐỒ ÁN TỐT NGHIỆP

**Đề tài:** Xây dựng hệ thống quản lý nhà hàng tích hợp AI hỗ trợ phân tích đánh giá chất lượng dịch vụ  
*(Building an AI-Integrated Restaurant Management System Supporting Service Quality Review Analysis)*

---

## 1. LÝ DO CHỌN ĐỀ TÀI

Trong lĩnh vực dịch vụ ẩm thực (F&B), đánh giá của khách hàng trên website và các nền tảng trực tuyến phản ánh trực tiếp chất lượng món ăn, thái độ phục vụ, không gian, vệ sinh và mức giá của nhà hàng. Tuy nhiên, một đánh giá tiếng Việt thường chứa đồng thời nhiều khía cạnh với sắc thái cảm xúc trái ngược nhau (ví dụ: *"món ăn ngon nhưng phục vụ chậm, giá hơi cao"*). Việc chỉ dựa vào điểm sao trung bình hoặc đọc thủ công từng nhận xét khiến quản lý khó phát hiện chính xác khía cạnh yếu kém cần ưu tiên cải thiện và khó theo dõi xu hướng dịch vụ theo thời gian.

Bên cạnh đó, việc áp dụng AI hoàn toàn tự động mà thiếu kiểm duyệt của con người dễ gây sai lệch thống kê khi mô hình dự đoán nhầm, gặp câu mỉa mai hoặc câu không chứa khía cạnh dịch vụ. Vì vậy, kết hợp hệ thống web quản lý nhà hàng với bài toán **Phân tích cảm xúc theo khía cạnh (Aspect-Based Sentiment Analysis – ABSA)** bằng hai phương pháp (**Baseline tự huấn luyện** và **LLM/API**) đi kèm cơ chế kiểm duyệt – hiệu chỉnh của quản lý (*human-in-the-loop*) mang lại giá trị ứng dụng thực tiễn cao và ý nghĩa học thuật rõ rệt.

---

## 2. MỤC TIÊU ĐỀ TÀI

### 2.1. Mục tiêu tổng quát
Xây dựng hoàn chỉnh hệ thống web quản lý cho 01 nhà hàng (mô phỏng **Nhà hàng Sen Việt**) tích hợp AI hỗ trợ phân tích khía cạnh và cảm xúc đánh giá tiếng Việt theo hai phương pháp (Baseline và LLM/API), cho phép quản lý kiểm duyệt – hiệu chỉnh kết quả AI, phản hồi khách hàng và theo dõi chất lượng dịch vụ qua Dashboard thống kê.

### 2.2. Mục tiêu cụ thể
- Khảo sát và phân tích dữ liệu thực tế từ bộ dữ liệu **VN-MSASar v3** (lọc `place_type = restaurant`, `language = vi`), kiểm chứng 0 rò rỉ dữ liệu theo `review_id`, chốt taxonomy 09 khía cạnh gốc và quy tắc ánh xạ cảm xúc.
- Thiết kế kiến trúc tách lớp (Vue.js 3 – ASP.NET Core 8 – FastAPI – SQL Server), cơ sở dữ liệu quan hệ chuẩn hóa, RESTful API, ma trận phân quyền RBAC và 06 quy tắc nghiệp vụ cốt lõi.
- Xây dựng và cài đặt đầy đủ chức năng cho 03 vai trò (**Customer**, **Manager**, **Admin**): Cổng Khách hàng 04 màn hình, quản lý & import đánh giá chống trùng, phân tích AI đơn/lô (tách câu, kết quả rỗng, kết quả chính thức), duyệt/hiệu chỉnh nhãn hiệu lực (bảo toàn dự đoán gốc), Dashboard ECharts và quản lý thử nghiệm mô hình.
- Kiểm thử chức năng, phân quyền, tích hợp end-to-end và đánh giá định lượng so sánh Baseline với LLM/API trên cùng tập kiểm thử bằng các chỉ số Precision, Recall, Micro-F1, Macro-F1, Exact Match, Accuracy, Confusion Matrix, thời gian suy luận và chi phí API.

---

## 3. ĐỐI TƯỢNG VÀ PHẠM VI

### 3.1. Đối tượng nghiên cứu/đối tượng sử dụng
- **Đối tượng nghiên cứu:** Bài toán phân tích cảm xúc theo khía cạnh (ABSA) trên đánh giá nhà hàng tiếng Việt (`VN-MSASar v3`) và kiến trúc tích hợp AI vào hệ thống web quản lý dịch vụ nhà hàng có vòng kiểm soát của con người.
- **Đối tượng sử dụng:** Khách hàng (`Customer`), Quản lý nhà hàng (`Manager`) và Quản trị hệ thống (`Admin`).

### 3.2. Phạm vi đề tài
- **Phạm vi nghiệp vụ/chuyên môn:** Quản lý thông tin & thực đơn 01 nhà hàng duy nhất; quản lý tài khoản & bảng phân quyền; Cổng Khách hàng 04 màn hình (Trang chủ, Gửi đánh giá 1–5 sao, Danh sách đánh giá, Chi tiết & Phản hồi từ nhà hàng); quản lý & import CSV đánh giá (chống trùng, xử lý sửa nội dung sau phân tích `NeedsReanalysis`); phân tích AI theo 09 khía cạnh gốc (`FOOD`, `SERVICE`, `PRICE`, `OVERALL`, `AMBIANCE`, `LOCATION`, `CLEANLINESS`, `AMENITIES`, `ROOM`) và 03 nhãn cảm xúc cố định (`Negative`, `Neutral`, `Positive`); duyệt/hiệu chỉnh nhãn hiệu lực; thống kê Dashboard & xuất CSV; theo dõi kết quả thử nghiệm mô hình và cấu hình cơ bản/nhật ký hoạt động.
- **Đối tượng người dùng:** 03 vai trò gồm Quản trị hệ thống (`Admin`), Quản lý nhà hàng (`Manager`) và Khách hàng (`User/Customer`).
- **Phạm vi dữ liệu:** Bộ dữ liệu **VN-MSASar v3** (`phamluan/vn_msa_sar_v3`), sau khi lọc `place_type = restaurant` và `language = vi` thu được **5.869 dòng** (**1.530 đánh giá**, **5.316 câu**), giữ nguyên chia tập theo `review_id` (`train`: 4.571 dòng, `validation`: 655 dòng, `test`: 643 dòng; **0 mẫu rò rỉ**) kết hợp dữ liệu đánh giá vận hành từ người dùng.
- **Phạm vi công nghệ:** Vue.js 3 (Vite, Pinia, Vue Router, ECharts), ASP.NET Core 8 Web API (EF Core, JWT, BCrypt), Python 3.12 + FastAPI + scikit-learn + LLM/API Adapter (Gemini / OpenAI-compatible), Microsoft SQL Server.
- **Nội dung chưa thực hiện:** Không triển khai thanh toán trực tuyến/cổng thanh toán, quản lý kho – nguyên vật liệu, đặt bàn/sơ đồ bàn/POS bán hàng, hệ thống đa chi nhánh và không xây dựng nền tảng MLOps huấn luyện trực tiếp trên giao diện web (huấn luyện & đánh giá chạy bằng script CLI).

---

## 4. PHƯƠNG PHÁP VÀ CÔNG NGHỆ DỰ KIẾN

### 4.1. Phương pháp thực hiện
- **Khảo sát tài liệu và các công trình liên quan:** Nghiên cứu bài toán ABSA tiếng Việt, phương pháp TF-IDF + One-vs-Rest Logistic Regression, kỹ thuật Prompt Engineering ràng buộc JSON schema cho LLM và kiến trúc web tách lớp.
- **Thu thập, phân tích yêu cầu và khảo sát dữ liệu:** Khảo sát schema thực tế của VN-MSASar v3, lọc đúng miền nhà hàng tiếng Việt, ánh xạ cảm xúc từ thang `-3..+3` về 3 nhãn (`Negative`/`Neutral`/`Positive`) và kiểm tra 0 rò rỉ dữ liệu theo `review_id`.
- **Phân tích, thiết kế hệ thống và mô hình:** Thiết kế kiến trúc 4 tầng, biểu đồ Use Case, Activity, State, Sequence, Class, ERD SQL Server, RESTful API và ma trận phân quyền RBAC trước khi lập trình.
- **Xây dựng sản phẩm và tiến hành thực nghiệm:** Huấn luyện Baseline trên tập `train`, dò ngưỡng tối ưu trên `validation` (`0.56`); xây dựng FastAPI AI Service tích hợp Baseline & LLM/API; xây dựng Backend ASP.NET Core 8 và Frontend Vue.js 3.
- **Kiểm thử, đánh giá và phân tích kết quả:** Kiểm thử chức năng, phân quyền, import CSV, hiệu chỉnh, tích hợp end-to-end, kiểm chứng UI Harness và đánh giá định lượng Baseline vs LLM trên tập `test` đầy đủ & tập `test` tự nhiên (`source != other`).

### 4.2. Công nghệ, công cụ dự kiến

| Hạng mục | Công nghệ/công cụ dự kiến | Mục đích sử dụng |
|---|---|---|
| Ngôn ngữ lập trình | C#, Python 3.12, JavaScript (ES6+), SQL | Phát triển Backend nghiệp vụ, AI Service/ML, giao diện web và truy vấn CSDL |
| Cơ sở dữ liệu | Microsoft SQL Server 2022 | Lưu trữ tài khoản, phân quyền, nhà hàng, thực đơn, đánh giá, kết quả AI, nhãn hiệu lực, lịch sử hiệu chỉnh và thử nghiệm |
| Framework/nền tảng | ASP.NET Core 8 Web API, Entity Framework Core, Vue.js 3 (Vite, Pinia, ECharts), FastAPI, scikit-learn, Joblib | Xây dựng RESTful API, giao diện SPA & biểu đồ thống kê, dịch vụ suy luận AI (Baseline & LLM/API) |
| Thiết kế/kiểm thử | Mermaid UML/ERD, Swagger/OpenAPI, Postman, Script kiểm thử UI Harness (Node.js) | Thiết kế kiến trúc/CSDL, kiểm thử API, kiểm chứng tự động giao diện và build |
| Quản lý mã nguồn | Git / GitHub | Quản lý phiên bản mã nguồn, tài liệu và script thực nghiệm |

*(Công nghệ có thể được điều chỉnh trong quá trình thực hiện sau khi thống nhất với giảng viên hướng dẫn.)*

---

## 5. NỘI DUNG THỰC HIỆN

- **Tìm hiểu cơ sở lý thuyết và các giải pháp liên quan:** Nghiên cứu bài toán ABSA, mô hình Baseline (`TF-IDF + One-vs-Rest Logistic Regression`), LLM/API với JSON schema, cùng nền tảng ASP.NET Core 8, Vue.js 3, FastAPI và SQL Server.
- **Khảo sát và phân tích yêu cầu:** Phân tích nhu cầu 03 vai trò (`Customer`, `Manager`, `Admin`), 08 module nghiệp vụ, 06 quy tắc nghiệp vụ cốt lõi và khảo sát bộ dữ liệu `VN-MSASar v3` (`restaurant + vi`).
- **Thiết kế giải pháp:** Xây dựng tài liệu Thiết kế hệ thống hoàn chỉnh gồm kiến trúc 4 tầng, Use Case, Activity, State, Sequence, Class Diagram, ERD SQL Server, RESTful API, ma trận phân quyền RBAC và thiết kế giao diện.
- **Xây dựng/triển khai:** Huấn luyện Baseline, tích hợp LLM/API và hoàn thiện FastAPI AI Service; triển khai CSDL SQL Server, Backend ASP.NET Core 8 và Frontend Vue.js 3 (Cổng Khách hàng, Quản lý và Quản trị).
- **Kiểm thử/thực nghiệm:** Kiểm thử chức năng, phân quyền, import CSV, `NeedsReanalysis`, hiệu chỉnh nhãn hiệu lực, dashboard; thực nghiệm so sánh Baseline và LLM/API trên tập `test` (596 câu đầy đủ và 559 câu tự nhiên).
- **Hoàn thiện sản phẩm và báo cáo:** Đóng gói mã nguồn, hướng dẫn cài đặt/chạy (`README.md`), hoàn thiện báo cáo đồ án tốt nghiệp 05 chương, slide thuyết trình và kịch bản demo bảo vệ.

---

## 6. SẢN PHẨM DỰ KIẾN

- [x] **Báo cáo đồ án tốt nghiệp** đầy đủ 05 chương và slide thuyết trình bảo vệ.
- [x] **Mã nguồn chương trình:** Frontend Vue.js 3, Backend ASP.NET Core 8 Web API, Python FastAPI AI Service và các script CLI huấn luyện/đánh giá mô hình.
- [x] **Hệ thống/ứng dụng hoàn chỉnh:** Web quản lý Nhà hàng Sen Việt hỗ trợ 03 vai trò (`Customer`, `Manager`, `Admin`) cùng 02 mô hình AI (Baseline & LLM/API).
- [x] **Cơ sở dữ liệu và bộ dữ liệu:** Bộ script khởi tạo SQL Server (`RestaurantAIReviewDB`) và tập dữ liệu đã chuẩn hóa từ `VN-MSASar v3` (5.869 dòng, 1.530 review, 5.316 câu).
- [x] **Kết quả thực nghiệm/đánh giá:** Bảng so sánh định lượng Baseline vs LLM/API trên tập `test` và dữ liệu dự đoán từng mẫu (`ExperimentPredictions`) phục vụ phân tích lỗi.
- [x] **Tài liệu hướng dẫn cài đặt và sử dụng:** `README.md`, tài liệu Thiết kế hệ thống (`THIET_KE_HE_THONG.md`) và bộ kiểm chứng giao diện tự động (UI Harness).

---

## 7. TIÊU CHÍ ĐÁNH GIÁ KẾT QUẢ

1. **Đáp ứng đầy đủ yêu cầu chức năng và phân quyền:** 03 vai trò (`Customer`, `Manager`, `Admin`) đăng nhập và thao tác đúng ma trận quyền; hoàn thành trọn vẹn luồng end-to-end từ Khách hàng gửi đánh giá (1–5★) / Import CSV → AI phân tích → Manager kiểm duyệt, hiệu chỉnh nhãn hiệu lực & phản hồi → Dashboard thống kê.
2. **Độ chính xác và độ tin cậy của thành phần AI:** Cả Baseline và LLM/API đều trả kết quả đúng JSON schema & taxonomy 09 khía cạnh (không tự sinh nhãn ngoài danh mục), xử lý tốt tách câu và kết quả rỗng (`CompletedEmpty`); mô hình Baseline đạt `Aspect Micro-F1 >= 0.80` và `Sentiment Accuracy >= 0.80` trên tập `test` VN-MSASar v3.
3. **Tính toàn vẹn dữ liệu nghiệp vụ:** Không ghi đè dự đoán gốc `AIAnalysisItems` khi quản lý hiệu chỉnh; chống trùng lặp khi import CSV; tự động đánh dấu `NeedsReanalysis` & `IsOutdated` khi sửa nội dung đánh giá đã phân tích; số liệu Dashboard khớp 100% với truy vấn SQL.
4. **Chất lượng kiểm thử và giao diện:** Vượt qua toàn bộ kịch bản kiểm thử chức năng, phân quyền, kiểm thử tích hợp và đạt 100% PASS trên bộ kiểm chứng giao diện tự động UI Harness (bao gồm `vite build` 0 lỗi).

---

## 8. KẾ HOẠCH THỰC HIỆN

| Tuần/giai đoạn | Nội dung công việc | Kết quả dự kiến | Xác nhận GVHD |
|---|---|---|---|
| Tuần 1 (07/12–13/12/2026) | Phân tích yêu cầu & Thiết kế hệ thống: Kiến trúc 4 tầng, Use Case, Activity/State/Sequence, ERD SQL Server, RESTful API, Sitemap giao diện & quy tắc nghiệp vụ. | M1 – Tài liệu Thiết kế hệ thống hoàn chỉnh | |
| Tuần 2 (14/12–20/12/2026) | Tải VN-MSASar v3; lọc `restaurant + vi` (5.869 dòng), ánh xạ sentiment (`-3..+3`), kiểm tra 0 leakage theo `review_id`, đồng bộ taxonomy 09 khía cạnh. | M2 – Bộ dữ liệu `train/val/test` chuẩn & Taxonomy | |
| Tuần 3 (21/12–27/12/2026) | Triển khai CSDL SQL Server; xây ASP.NET Core 8 Web API cho Auth/JWT/RBAC, Hồ sơ nhà hàng, Thực đơn, Quản lý & Import đánh giá chống trùng. | M3 – CSDL & Backend CRUD hoạt động | |
| Tuần 4 (28/12–03/01/2027) | Huấn luyện Baseline (`TF-IDF + OvR Logistic Regression`) trên `train`, dò ngưỡng tối ưu trên `validation` (`0.56`), đóng gói artifact. | M4 – Mô hình Baseline & Metric validation | |
| Tuần 5 (04/01–10/01/2027) | Thiết kế prompt LLM/API theo taxonomy 09 nhãn, validate JSON; hoàn thiện FastAPI AI Service (tách câu, kết quả rỗng, `/analyze`, `/analyze-batch`, `/status`). | M5 – AI Service hỗ trợ 02 phương pháp | |
| Tuần 6 (11/01–17/01/2027) | Tích hợp AI vào Backend: phân tích đơn/lô, kết quả chính thức (`IsOfficial`), nhãn hiệu lực, xác nhận hàng loạt, phản hồi khách, Dashboard & Experiments. | M6 – Backend API hoàn chỉnh | |
| Tuần 7 (18/01–24/01/2027) | Xây dựng Frontend Vue.js 3: Cổng Khách hàng 04 màn hình, Dashboard ECharts, Đánh giá & Phân tích AI, Duyệt/Hiệu chỉnh. | M7 – Bản demo End-to-End chạy được | |
| Tuần 8 (25/01–31/01/2027) | Hoàn thiện màn hình Admin (Tài khoản & Ma trận quyền, Thực đơn, So sánh Mô hình, Cấu hình/Nhật ký), tối ưu UI & UI Harness. | M8 – Phiên bản hệ thống hoàn thiện | |
| Tuần 9 (01/02–07/02/2027) | Kiểm thử tổng thể: chức năng, phân quyền RBAC, import CSV, `NeedsReanalysis`, hiệu chỉnh, phản hồi khách, đối chiếu số liệu Dashboard & UI Harness. | M9 – Báo cáo kết quả kiểm thử & sửa lỗi | |
| Tuần 10 (08/02–14/02/2027) | Chạy thực nghiệm cuối Baseline vs LLM trên tập `test` (596 câu đầy đủ & 559 câu tự nhiên), phân tích lỗi và hoàn thiện 05 chương báo cáo. | M10 – Báo cáo đồ án & Bảng thực nghiệm | |
| Tuần 11 (15/02–22/02/2027) | Rà soát báo cáo, thiết kế slide trình bày, đóng gói mã nguồn, kiểm tra hướng dẫn cài đặt và kịch bản bảo vệ. | M11 – Slide, mã nguồn & Nộp đồ án | |

*(Tiến độ chi tiết có thể được cập nhật theo lịch thực tế của học kỳ sau khi thống nhất với giảng viên hướng dẫn.)*

---

## 9. DỰ KIẾN BỐ CỤC BÁO CÁO

- **Chương 1. Giới thiệu đề tài:** Trình bày bối cảnh ngành F&B, lý do chọn đề tài, mục tiêu tổng quát và cụ thể, đối tượng nghiên cứu/sử dụng, phạm vi triển khai – không triển khai, phương pháp thực hiện và bố cục báo cáo.
- **Chương 2. Cơ sở lý thuyết và các công trình liên quan:** Tổng quan bài toán phân tích cảm xúc theo khía cạnh (ABSA) tiếng Việt; cơ sở lý thuyết về TF-IDF, phân loại đa nhãn One-vs-Rest Logistic Regression và Mô hình ngôn ngữ lớn (LLM/API); khảo sát bộ dữ liệu `VN-MSASar v3` và nền tảng công nghệ (ASP.NET Core 8, Vue.js 3, FastAPI, SQL Server).
- **Chương 3. Phân tích và thiết kế giải pháp:** Phân tích yêu cầu 03 vai trò (`Customer`, `Manager`, `Admin`), 08 module nghiệp vụ và 06 quy tắc nghiệp vụ cốt lõi; trình bày kiến trúc 4 tầng, biểu đồ Use Case, Activity, State, Sequence, Class Diagram, thiết kế cơ sở dữ liệu (ERD), RESTful API, ma trận phân quyền RBAC và thiết kế giao diện.
- **Chương 4. Xây dựng, thực nghiệm hoặc triển khai:** Trình bày quá trình tiền xử lý dữ liệu `VN-MSASar v3` (`restaurant + vi`), huấn luyện & tinh chỉnh Baseline, tích hợp LLM/API và FastAPI AI Service; triển khai ứng dụng web (Cổng Khách hàng, Quản lý và Quản trị) và kịch bản kiểm thử, thực nghiệm.
- **Chương 5. Đánh giá kết quả và kết luận:** Tổng hợp kết quả kiểm thử hệ thống, bảng so sánh định lượng Baseline vs LLM/API trên tập `test` đầy đủ & tự nhiên, phân tích lỗi theo khía cạnh/cảm xúc; nêu kết quả đạt được, hạn chế của đề tài và hướng phát triển tiếp theo.

---

## 10. TÀI LIỆU THAM KHẢO DỰ KIẾN

1. Pham Luan, *"VN-MSASar v3: Multilingual Aspect-Based Sentiment and Sarcasm Dataset (Hotel & Restaurant Reviews),"* Hugging Face Datasets, https://huggingface.co/datasets/phamluan/vn_msa_sar_v3, 2026.
2. M. Pontiki et al., *"SemEval-2016 Task 5: Aspect Based Sentiment Analysis,"* Proceedings of the 10th International Workshop on Semantic Evaluation (SemEval-2016), pp. 19–30, 2016.
3. F. Pedregosa et al., *"Scikit-learn: Machine Learning in Python,"* Journal of Machine Learning Research, vol. 12, pp. 2825–2830, 2011.
4. Microsoft, *"ASP.NET Core 8 & Entity Framework Core Documentation,"* Microsoft Learn, https://learn.microsoft.com/aspnet/core, 2025.
5. Evan You & Vue Team, *"Vue.js 3 Official Documentation,"* https://vuejs.org/guide/introduction.html, 2025.
6. S. Ramírez, *"FastAPI Framework Documentation,"* https://fastapi.tiangolo.com, 2025.
