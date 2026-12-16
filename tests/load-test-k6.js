/**
 * Kịch bản kiểm thử tải nhẹ bằng k6 (100 người dùng ảo đồng thời)
 * Cài k6: https://k6.io/docs/get-started/installation/  (hoặc winget install k6 --source winget)
 * Chạy:
 *   k6 run tests/load-test-k6.js
 *   k6 run -e BASE_URL=http://localhost:5050 tests/load-test-k6.js
 */

import http from 'k6/http'
import { check, sleep } from 'k6'

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5050'

export const options = {
  stages: [
    { duration: '15s', target: 30 },   // Tăng dần lên 30 VU
    { duration: '30s', target: 100 },  // Đạt đỉnh 100 người dùng đồng thời
    { duration: '30s', target: 100 },  // Duy trì tải 100 VU trong 30 giây
    { duration: '15s', target: 0 }     // Hạ tải dần về 0
  ],
  thresholds: {
    http_req_failed: ['rate<0.02'],    // Tỷ lệ lỗi < 2%
    http_req_duration: ['p(95)<1500']  // 95% request phản hồi < 1.5 giây
  }
}

export default function () {
  // 1. Healthcheck hệ thống
  const health = http.get(`${BASE_URL}/health`)
  check(health, {
    'health HTTP 200': (r) => r.status === 200
  })

  // 2. Khách hàng truy cập Trang chủ Nhà hàng Sen Việt & Thực đơn
  const portal = http.get(`${BASE_URL}/api/public/restaurant`)
  check(portal, {
    'public restaurant HTTP 200': (r) => r.status === 200
  })

  // 3. Khách hàng xem danh sách đánh giá công khai (có phân trang)
  const reviews = http.get(`${BASE_URL}/api/public/reviews?page=1&pageSize=10`)
  check(reviews, {
    'public reviews HTTP 200': (r) => r.status === 200
  })

  sleep(1)
}
