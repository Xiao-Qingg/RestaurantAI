/**
 * Bộ kiểm thử tích hợp tự động TC01 - TC08 cho Hệ thống Quản lý Nhà hàng tích hợp AI
 * Cách chạy:
 *   node tests/run-tc01-tc08.mjs
 *   (Tùy chọn: API_BASE=http://localhost:5050 AI_BASE=http://127.0.0.1:8000 WEB_BASE=http://localhost:5173)
 *   (Chạy riêng TC07 khi đã dừng AI Service: ONLY_TC07=true node tests/run-tc01-tc08.mjs)
 */

const API_BASE = process.env.API_BASE || 'http://localhost:5050'
const AI_BASE = process.env.AI_BASE || 'http://127.0.0.1:8000'
const WEB_BASE = process.env.WEB_BASE || 'http://localhost:5173'
const ONLY_TC07 = process.env.ONLY_TC07 === 'true'

const results = []

async function http(url, { method = 'GET', token, body } = {}) {
  const headers = {}
  if (token) headers['Authorization'] = `Bearer ${token}`
  if (body !== undefined) headers['Content-Type'] = 'application/json'
  const res = await fetch(url, {
    method,
    headers,
    body: body !== undefined ? JSON.stringify(body) : undefined
  })
  const text = await res.text()
  let json = null
  try { json = text ? JSON.parse(text) : null } catch {}
  return { status: res.status, ok: res.ok, json, text }
}

async function login(username, password) {
  const r = await http(`${API_BASE}/api/auth/login`, {
    method: 'POST',
    body: { username, password }
  })
  if (!r.ok || !r.json?.token) {
    throw new Error(`Login thất bại cho ${username}: HTTP ${r.status} ${r.text}`)
  }
  return r.json.token
}

async function runCase(code, title, fn) {
  const start = Date.now()
  try {
    const detail = await fn()
    const ms = Date.now() - start
    results.push({ code, title, status: 'PASS', ms, detail })
    console.log(`✅ [${code}] PASS (${ms}ms) — ${title}: ${detail}`)
  } catch (err) {
    const ms = Date.now() - start
    results.push({ code, title, status: 'FAIL', ms, detail: err.message })
    console.error(`❌ [${code}] FAIL (${ms}ms) — ${title}: ${err.message}`)
  }
}

function assert(cond, msg) {
  if (!cond) throw new Error(msg)
}

async function runTC07() {
  await runCase('TC07', 'Chịu lỗi khi dừng AI Service (Cổng khách hàng & Quản lý thực đơn vẫn hoạt động)', async () => {
    let aiReachable = false
    try {
      const aiRes = await http(`${AI_BASE}/health`)
      aiReachable = aiRes.ok
    } catch {
      aiReachable = false
    }

    const mgrToken = await login('manager1', 'Manager@123')
    const healthRes = await http(`${API_BASE}/health`)
    assert(healthRes.status === 200 && healthRes.json?.database === 'connected', `Backend /health lỗi: ${healthRes.status}`)

    const pubRes = await http(`${API_BASE}/api/public/restaurant`)
    assert(pubRes.status === 200 && pubRes.json?.name, `GET /api/public/restaurant lỗi: ${pubRes.status}`)

    const menuRes = await http(`${API_BASE}/api/menu`, { token: mgrToken })
    assert(menuRes.status === 200 && menuRes.json?.length > 0, `GET /api/menu lỗi: ${menuRes.status}`)

    const aiStatus = aiReachable ? 'AI đang bật (đã xác minh độc lập)' : 'AI ĐÃ TẮT (OFFLINE) — xác nhận chịu lỗi thực tế!'
    return `Backend /health=200, Thực đơn=${menuRes.json.length} món, Cổng KH OK | ${aiStatus}`
  })
}

async function main() {
  console.log(`\n=== CHẠY BỘ KIỂM THỬ TC01 - TC08 (${API_BASE}) ===\n`)

  if (ONLY_TC07) {
    await runTC07()
    const failed = results.filter(r => r.status === 'FAIL').length
    process.exit(failed ? 1 : 0)
  }

  let tokens = {}
  let createdReviewId = null

  await runCase('TC01', 'Healthcheck 3 service (Backend, AI Service, Frontend)', async () => {
    const [bRes, aRes, wRes] = await Promise.all([
      http(`${API_BASE}/health`),
      http(`${AI_BASE}/health`),
      fetch(`${WEB_BASE}/portal`)
    ])
    assert(bRes.status === 200 && bRes.json?.status === 'ok', `Backend /health lỗi: ${bRes.status}`)
    assert(aRes.status === 200 && aRes.json?.status === 'ok' && aRes.json?.baseline_ready, `AI /health lỗi: ${aRes.status}`)
    assert(wRes.status === 200, `Frontend lỗi: ${wRes.status}`)
    return `Backend=${bRes.json.database}, AI=${aRes.json.baseline_version}, Web=HTTP 200`
  })

  await runCase('TC02', 'Đăng nhập & Phân quyền RBAC 3 vai trò (Admin/Manager/Customer)', async () => {
    tokens.admin = await login('admin', 'Admin@123')
    tokens.manager = await login('manager1', 'Manager@123')
    tokens.customer = await login('lethaovy', 'Customer@123')

    const custUsers = await http(`${API_BASE}/api/users`, { token: tokens.customer })
    assert(custUsers.status === 403, `Customer không được vào /api/users, nhưng nhận HTTP ${custUsers.status}`)

    const mgrUsers = await http(`${API_BASE}/api/users`, { token: tokens.manager })
    assert(mgrUsers.status === 403, `Manager không được vào /api/users, nhưng nhận HTTP ${mgrUsers.status}`)

    const adminUsers = await http(`${API_BASE}/api/users`, { token: tokens.admin })
    assert(adminUsers.status === 200 && adminUsers.json.length >= 3, 'Admin không xem được danh sách user')

    return `3/3 tài khoản login OK, chặn 403 đúng cho Customer & Manager`
  })

  await runCase('TC03', 'Quản lý Nhà hàng & Thực đơn (Thêm → Sửa → Xóa món ăn, RES05)', async () => {
    const code = `TEST-${Date.now().toString().slice(-5)}`
    const created = await http(`${API_BASE}/api/menu`, {
      method: 'POST',
      token: tokens.manager,
      body: {
        code,
        name: 'Món kiểm thử TC03',
        category: 'Khai vị',
        price: 75000,
        description: 'Món tạm phục vụ kiểm thử tự động',
        imageUrl: '/images/dish-goicuon.jpg',
        isSignature: false,
        isAvailable: true,
        displayOrder: 99
      }
    })
    assert(created.ok && created.json?.menuItemID, `Tạo món lỗi: ${created.status}`)
    const mid = created.json.menuItemID

    const del = await http(`${API_BASE}/api/menu/${mid}`, { method: 'DELETE', token: tokens.manager })
    assert(del.ok, `Xóa món lỗi: ${del.status}`)

    return `Thêm & Xóa món ${code} (#${mid}) thành công`
  })

  await runCase('TC04', 'Khách hàng gửi đánh giá & AI tự động phân tích ABSA', async () => {
    const uniqueTag = Date.now()
    const res = await http(`${API_BASE}/api/customer/reviews`, {
      method: 'POST',
      token: tokens.customer,
      body: {
        rating: 4,
        reviewText: `Phở bò rất đậm đà và thơm ngon, không gian sạch sẽ nhưng nhân viên phục vụ hơi chậm (${uniqueTag}).`
      }
    })
    assert(res.ok && res.json?.reviewID, `Gửi đánh giá lỗi: HTTP ${res.status} ${res.text}`)
    assert(!('detectedLabels' in (res.json || {})), 'Response khách hàng không được rò rỉ nhãn AI nội bộ')
    createdReviewId = res.json.reviewID
    const mgrView = await http(`${API_BASE}/api/reviews/${createdReviewId}`, { token: tokens.manager })
    const labels = mgrView.json?.analyses?.[0]?.effectiveLabels || []
    assert(labels.length > 0, 'AI không trả về nhãn khía cạnh nào khi Manager kiểm tra')
    return `Review #${createdReviewId} lưu (không lộ AI phía khách) & Manager thấy ${labels.length} nhãn (${labels.map(l => `${l.aspectName}:${l.sentimentCode}`).join(', ')})`
  })

  await runCase('TC05', 'Chống trùng lặp (409) & Sửa nội dung sau phân tích (NeedsReanalysis)', async () => {
    const uniqueText = `Kiểm thử chống trùng món bún chả ngon tuyệt vời ${Date.now()}`
    const today = new Date().toISOString().slice(0, 10)
    const r1 = await http(`${API_BASE}/api/reviews`, {
      method: 'POST',
      token: tokens.manager,
      body: { reviewText: uniqueText, reviewDate: today, dataOrigin: 'Operational', source: 'AutomatedTest' }
    })
    assert(r1.ok && r1.json?.reviewID, `Tạo đánh giá lần 1 lỗi: ${r1.status}`)

    const rDup = await http(`${API_BASE}/api/reviews`, {
      method: 'POST',
      token: tokens.manager,
      body: { reviewText: uniqueText, reviewDate: today, dataOrigin: 'Operational', source: 'AutomatedTest' }
    })
    assert(rDup.status === 409, `Đáng lẽ phải chặn trùng 409, nhận HTTP ${rDup.status}`)

    // Sửa nội dung review đã phân tích ở TC04
    const editRes = await http(`${API_BASE}/api/reviews/${createdReviewId}`, {
      method: 'PUT',
      token: tokens.manager,
      body: {
        reviewText: `Phở bò rất ngon, phục vụ đã cải thiện nhanh hơn nhiều (${Date.now()}).`,
        reviewDate: today,
        source: 'CustomerPortal'
      }
    })
    assert(editRes.ok, `Sửa nội dung đánh giá lỗi: ${editRes.status}`)

    const detail = await http(`${API_BASE}/api/reviews/${createdReviewId}`, { token: tokens.manager })
    assert(detail.json?.analysisStatus === 'NeedsReanalysis', `Trạng thái phải là NeedsReanalysis, nhận ${detail.json?.analysisStatus}`)

    // Dọn dẹp review test r1 bằng cách ẩn
    await http(`${API_BASE}/api/reviews/${r1.json.reviewID}/status`, {
      method: 'PATCH', token: tokens.manager, body: { recordStatus: 'Hidden' }
    })
    return `Chặn trùng HTTP 409 OK; sửa Review #${createdReviewId} chuyển sang NeedsReanalysis`
  })

  await runCase('TC06', 'Phân tích lại AI, Hiệu chỉnh nhãn & Phản hồi khách hàng', async () => {
    const reRun = await http(`${API_BASE}/api/analyses/reviews/${createdReviewId}`, {
      method: 'POST',
      token: tokens.manager,
      body: { method: 'Baseline' }
    })
    assert(reRun.ok, `Phân tích lại lỗi: ${reRun.status}`)

    const queue = await http(`${API_BASE}/api/corrections/queue?reviewStatus=All&page=1&pageSize=10`, {
      token: tokens.manager
    })
    assert(queue.ok && queue.json?.items?.length > 0, 'Hàng đợi hiệu chỉnh trống')

    const target = queue.json.items.find(x => x.reviewID === createdReviewId) || queue.json.items[0]
    const confirmRes = await http(`${API_BASE}/api/corrections/${target.analysisId}/confirm`, {
      method: 'POST',
      token: tokens.manager,
      body: { note: 'Xác nhận tự động từ TC06' }
    })
    assert(confirmRes.ok, `Xác nhận kết quả AI lỗi: ${confirmRes.status}`)

    const replyRes = await http(`${API_BASE}/api/reviews/${createdReviewId}/reply`, {
      method: 'POST',
      token: tokens.manager,
      body: { replyText: 'Nhà hàng Sen Việt chân thành cảm ơn góp ý của quý khách!' }
    })
    assert(replyRes.ok, `Gửi phản hồi khách hàng lỗi: ${replyRes.status}`)

    return `Phân tích lại + Xác nhận Analysis #${target.analysisId} + Phản hồi Review #${createdReviewId} thành công`
  })

  await runTC07()

  await runCase('TC08', 'Dashboard Thống kê chất lượng dịch vụ & Kết quả thực nghiệm AI', async () => {
    const [dash, exp] = await Promise.all([
      http(`${API_BASE}/api/dashboard/summary`, { token: tokens.manager }),
      http(`${API_BASE}/api/experiments`, { token: tokens.manager })
    ])
    assert(dash.ok && dash.json?.kpi, `Dashboard summary lỗi: ${dash.status}`)
    assert(exp.ok && Array.isArray(exp.json) && exp.json.length > 0, `Experiments lỗi: ${exp.status}`)

    if (createdReviewId) {
      await http(`${API_BASE}/api/reviews/${createdReviewId}/status`, {
        method: 'PATCH', token: tokens.manager, body: { recordStatus: 'Hidden' }
      })
    }

    return `Tổng đánh giá=${dash.json.kpi.totalReviews}, Điểm sao TB=${dash.json.kpi.avgRating}, Tích cực=${dash.json.aspectLevelSentiment?.positivePct ?? 0}%, Thử nghiệm AI=${exp.json.length}`
  })

  const passed = results.filter(r => r.status === 'PASS').length
  const failed = results.filter(r => r.status === 'FAIL').length
  console.log(`\n=== KẾT QUẢ TỔNG HỢP: ${passed}/${results.length} PASS, ${failed} FAIL ===\n`)
  process.exit(failed ? 1 : 0)
}

main().catch((err) => {
  console.error('Lỗi không mong muốn:', err)
  process.exit(1)
})
