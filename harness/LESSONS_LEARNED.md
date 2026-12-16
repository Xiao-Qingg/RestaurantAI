# Lessons Learned & Automated Guards (Harness Engineering)

> Nguyên tắc: **Agent = Model + Harness**. Mỗi khi hệ thống hoặc agent mắc lỗi, ghi lại nguyên nhân gốc và xây một cơ chế chặn tự động để lỗi đó không bao giờ tái phạm.
>
> **Nguyên tắc bất biến của dự án:** Đề cương đồ án ([DE_CUONG_DO_AN_TOT_NGHIEP.md](file:///D:/DA/DATN/docs/DE_CUONG_DO_AN_TOT_NGHIEP.md) & [De_cuong_DATN_hoan_chinh.docx](file:///D:/DA/DATN/De_cuong_DATN_hoan_chinh.docx)) luôn được giữ nguyên làm **nguồn chuẩn gốc (Single Source of Truth)**. Mọi thay đổi thiết kế, mã nguồn hay chức năng đều phải bám sát Đề cương làm chính, không tự ý sửa đổi Đề cương.

| # | Lỗi đã từng xảy ra | Nguyên nhân gốc | Cơ chế Harness đã dựng |
|---|---|---|---|
| L01 | Tiếng Việt trong SQL Server bị lỗi mã hóa (`Quáº£n trá»‹...`) | Chạy `sqlcmd -i` thiếu cờ UTF-8 `-f 65001` | Rule `UI-01` trong `verify-ui.mjs` quét mojibake tự động; mọi script SQL chạy kèm `-f 65001`. |
| L02 | `CREATE INDEX` / `UPDATE` trên bảng có filtered index báo Msg 1934 | `sqlcmd` mặc định không bật `QUOTED_IDENTIFIER ON` | Chuẩn hóa đầu mọi file SQL có `SET ANSI_NULLS ON; SET QUOTED_IDENTIFIER ON; GO` và chạy kèm `-I`. |
| L03 | `robocopy /XD bin` xóa nhầm `node_modules\vite\bin` | Exclude tên thư mục `bin` quá rộng | Không exclude `bin` khi copy `frontend/`; luôn kiểm tra `vite build` sau khi di chuyển. |
| L04 | Nút `Xem đánh giá` trong bảng Dashboard bị bẻ xuống 2 dòng | Cột thao tác thiếu `white-space: nowrap` | Rule `UI-07` trong `verify-ui.mjs` kiểm tra bắt buộc `white-space: nowrap` trên nút hành động bảng. |
| L05 | Widget Dashboard lệch chiều cao & nội dung sát viền | Grid thiếu `align-items: stretch`, `height: 100%`, `min-width: 0` | Rule `UI-06` trong `verify-ui.mjs` kiểm tra CSS grid symmetry & overflow guard. |
| L06 | Thanh lọc Dashboard thừa 2 ô chọn ngày không nhãn | Đặt cả `fromDate` và `toDate` gây rối | Rule `UI-08` giới hạn tối đa 1 `<input type="date">` trong toolbar Dashboard. |
| L07 | Màu sắc chưa đủ sang & dùng emoji làm icon điều hướng (AI slop) | Dùng màu `#2563eb`/`#f59e0b` chói và emoji trực tiếp trong nav | Rules `UI-02`, `UI-03`, `UI-04`, `UI-05` chặn màu cấm, chặn emoji trong navigation, bắt buộc font Serif + tabular-nums + `prefers-reduced-motion`. |
