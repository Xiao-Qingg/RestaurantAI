# Bộ Specs Nghiệm thu Giao diện (UI Acceptance Specs)

Chạy lệnh kiểm chứng tự động bất cứ lúc nào sau khi sửa giao diện:
```powershell
cd D:\DA\DATN\frontend
npm run verify:ui
```
Kết quả báo cáo chi tiết từng tiêu chí được xuất ra `D:\DA\DATN\harness\reports\latest-verification.json`.

## Vòng 1 (ROUND-1): Design System, Luxury Palette & Anti-Slop
- **UI-01 (Critical)**: 0 chuỗi mojibake tiếng Việt (`Ã`, `Â`, `áº`, `á»`) trong toàn bộ `frontend/src/`.
- **UI-02 (High)**: Không sử dụng màu lạc tông (`#2563eb`, `#7c3aed`, `#8b5cf6`) trong `frontend/src/`.
- **UI-03 (High)**: Tải đủ cặp font `Playfair Display` (tiêu đề thương hiệu/Hero) + `Be Vietnam Pro` (UI) và áp dụng `font-variant-numeric: tabular-nums` cho số liệu.
- **UI-04 (High)**: Loại bỏ emoji trong thanh điều hướng chính (`App.vue` Sidebar & `CustomerPortalView.vue` Topbar), thay bằng hệ thống SVG icon nét mảnh (`AppIcon.vue`).

## Vòng 2 (ROUND-2): Motion, Micro-interactions & A11y
- **UI-05 (High)**: Khai báo `@media (prefers-reduced-motion: reduce)` để tôn trọng thiết lập người dùng.
- **UI-09 (Medium)**: Có `<Transition>` mượt khi chuyển trang/tab và hiệu ứng staggered reveal (`@keyframes fadeUpIn`) mượt bằng GPU (`transform`, `opacity`).

## Vòng 3 (ROUND-3): Layout Symmetry & Regression Guards
- **UI-06 (High)**: Các widget Dashboard chia đều cột, bằng chiều cao (`align-items: stretch`, `height: 100%`, `min-width: 0`, `overflow: hidden`).
- **UI-07 (High)**: Nút `Xem đánh giá` trong bảng Khía cạnh tiêu cực nổi bật có `white-space: nowrap` (không bị xuống dòng).
- **UI-08 (Medium)**: Thanh lọc Dashboard chỉ có tối đa 1 ô chọn ngày (`input type="date"`).

## Vòng 4 (ROUND-4): Assets & Build Gate
- **UI-10 (High)**: Đủ 7 ảnh minh họa (`hero-restaurant.jpg` + 6 ảnh món ăn) trong `frontend/public/images/`.
- **UI-11 (Critical)**: `vite build` pass 100% (exit code 0).
