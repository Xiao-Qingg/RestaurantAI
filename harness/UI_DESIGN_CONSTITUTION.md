# UI Design Constitution (Astryx • Taste • Hallmark • Unslop • UI-UX-Pro-Max)

Tài liệu này là bộ chuẩn thiết kế bắt buộc cho toàn bộ giao diện **Nhà hàng Sen Việt (RestaurantAI)**. Mọi thay đổi UI phải vượt qua bộ kiểm thử tự động `npm run verify:ui` trong `harness/verify-ui.mjs`.

## 1. Anti-Slop & Taste Discipline (`unslop` + `taste-skill`)
- **Không dùng emoji làm icon hệ thống** trong thanh điều hướng (Sidebar/Topbar), nút hành động chính, tiêu đề card quản trị. Thay bằng **SVG icon nét mảnh (`stroke-width="1.75"`)** đồng nhất.
- **Kỷ luật bảng màu Fine-Dining Luxury**:
  - Nền ấm (Warm Ivory): `#f6f4ef`
  - Bề mặt (Surface): `#ffffff`, viền mảnh `#e6e1d8`
  - Khối đậm (Obsidian Charcoal): `#121821` / `#1a2230`
  - Điểm nhấn (Champagne Gold): `#c59d5f` / `#a87f3d`
  - Ngữ nghĩa cảm xúc: Positive `#1f6f5b` (Deep Forest Emerald), Neutral `#c59d5f` (Champagne Gold), Negative `#9f2b3a` (Burgundy Wine)
  - **Cấm** các màu đại trà/AI slop: `#2563eb` (xanh dương mặc định), `#7c3aed` / `#8b5cf6` (tím neon), gradient cầu vồng.
- **Typography Pairing**:
  - Tiêu đề thương hiệu & Hero: `Playfair Display` (Serif tiếng Việt sang trọng)
  - Nội dung UI & Bảng dữ liệu: `Be Vietnam Pro` + `font-variant-numeric: tabular-nums` cho mọi con số KPI, phần trăm, giá tiền.

## 2. Layout Symmetry & Overflow Guard (`hallmark` + `ui-ux-pro-max`)
- Mọi widget trong grid (`dash-kpi-grid`, `dash-widget-grid`) phải có `height: 100%`, `min-width: 0`, `overflow: hidden` để chiều cao bằng nhau và không tràn khung.
- Mọi nút hành động trong cột cuối của bảng phải có `white-space: nowrap` để không bao giờ bị bẻ xuống 2 dòng.
- Bộ lọc phải gọn gàng, không để trùng lặp hoặc dư thừa ô nhập cùng chức năng.

## 3. Motion & Micro-interactions (`Astryx` + `ui-ux-pro-max`)
- Chỉ animate thuộc tính GPU-accelerated (`transform`, `opacity`). Không animate `width`, `height`, `top`, `left`.
- Timing curve chuẩn editorial: `cubic-bezier(0.22, 1, 0.36, 1)`, thời lượng 180ms–360ms.
- Có `<Transition>` chuyển trang mượt, staggered reveal nhẹ cho thẻ KPI & món ăn, modal pop-in mượt, và **bắt buộc** khai báo `@media (prefers-reduced-motion: reduce)`.
