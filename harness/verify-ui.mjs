import fs from 'node:fs'
import path from 'node:path'
import { execSync } from 'node:child_process'

const rootDir = path.resolve(process.cwd(), '..')
const srcDir = path.resolve(process.cwd(), 'src')
const publicImgDir = path.resolve(process.cwd(), 'public', 'images')
const indexHtmlPath = path.resolve(process.cwd(), 'index.html')
const reportPath = path.resolve(rootDir, 'harness', 'reports', 'latest-verification.json')

function walkFiles(dir, exts = ['.vue', '.js', '.css']) {
  const out = []
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name)
    if (entry.isDirectory()) out.push(...walkFiles(full, exts))
    else if (exts.includes(path.extname(entry.name))) out.push(full)
  }
  return out
}

const files = walkFiles(srcDir)
const fileContents = new Map(files.map(f => [f, fs.readFileSync(f, 'utf8')]))
const indexHtml = fs.readFileSync(indexHtmlPath, 'utf8')
const styleCss = fileContents.get(path.join(srcDir, 'style.css')) || ''
const appVue = fileContents.get(path.join(srcDir, 'App.vue')) || ''
const dashboardVue = fileContents.get(path.join(srcDir, 'views', 'DashboardView.vue')) || ''
const portalVue = fileContents.get(path.join(srcDir, 'views', 'CustomerPortalView.vue')) || ''

const results = []
function check(id, round, title, passed, detail) {
  results.push({ id, round, title, status: passed ? 'PASS' : 'FAIL', detail })
}

// UI-01: Zero mojibake
const mojibakeRegex = /(?:Ã[\x80-\xBF]|áº|á»|Ä\x90|Ä\x91)/
const mojibakeHits = []
for (const [f, content] of fileContents) {
  if (mojibakeRegex.test(content)) mojibakeHits.push(path.relative(srcDir, f))
}
check('UI-01', 'ROUND-1', 'Không có lỗi mã hóa tiếng Việt (Mojibake)', mojibakeHits.length === 0,
  mojibakeHits.length ? `Phát hiện ở: ${mojibakeHits.join(', ')}` : 'Tất cả file UTF-8 sạch.')

// UI-02: No banned AI slop colors
const bannedColors = ['#2563eb', '#7c3aed', '#8b5cf6']
const colorHits = []
for (const [f, content] of fileContents) {
  for (const c of bannedColors) {
    if (content.toLowerCase().includes(c)) colorHits.push(`${path.relative(srcDir, f)} (${c})`)
  }
}
check('UI-02', 'ROUND-1', 'Không dùng màu lạc tông / AI slop', colorHits.length === 0,
  colorHits.length ? `Còn màu cấm: ${colorHits.join(', ')}` : '100% tuân thủ Luxury Palette.')

// UI-03: Typography pairing + tabular-nums
const hasPlayfair = indexHtml.includes('Playfair+Display') && (styleCss.includes('Playfair Display') || portalVue.includes('Playfair Display'))
const hasBeVietnam = indexHtml.includes('Be+Vietnam+Pro') && styleCss.includes('Be Vietnam Pro')
const hasTabular = styleCss.includes('tabular-nums')
check('UI-03', 'ROUND-1', 'Typography pairing (Playfair Display + Be Vietnam Pro + tabular-nums)',
  hasPlayfair && hasBeVietnam && hasTabular,
  `Playfair=${hasPlayfair}, BeVietnam=${hasBeVietnam}, tabular-nums=${hasTabular}`)

// UI-04: No emoji in main navigation (Sidebar & Portal Topbar)
const navEmojiRegex = /[\u{1F300}-\u{1FAFF}\u{2600}-\u{27BF}]/u
const appNavBlock = (appVue.match(/<nav[\s\S]*?<\/nav>/) || [''])[0]
const portalNavBlock = (portalVue.match(/<nav[\s\S]*?<\/nav>/) || [''])[0]
const appHasEmoji = navEmojiRegex.test(appNavBlock)
const portalHasEmoji = navEmojiRegex.test(portalNavBlock)
const usesSvgIcons = appVue.includes('AppIcon') && portalVue.includes('AppIcon')
check('UI-04', 'ROUND-1', 'Điều hướng dùng SVG icon chuẩn (không emoji slop)',
  !appHasEmoji && !portalHasEmoji && usesSvgIcons,
  `appNavEmoji=${appHasEmoji}, portalNavEmoji=${portalHasEmoji}, usesAppIcon=${usesSvgIcons}`)

// UI-05: Reduced motion support
const hasReducedMotion = styleCss.includes('prefers-reduced-motion')
check('UI-05', 'ROUND-2', 'Hỗ trợ prefers-reduced-motion (A11y)', hasReducedMotion,
  hasReducedMotion ? 'Đã khai báo media query prefers-reduced-motion.' : 'Thiếu prefers-reduced-motion trong style.css.')

// UI-09: Smooth page transitions & reveal animations
const hasTransition = appVue.includes('<Transition') && styleCss.includes('@keyframes fadeUpIn')
check('UI-09', 'ROUND-2', 'Page transition và keyframe animations mượt', hasTransition,
  hasTransition ? 'Đã có <Transition> và @keyframes fadeUpIn.' : 'Thiếu Page Transition hoặc keyframe fadeUpIn.')

// UI-06: Dashboard widget symmetry & overflow guard
const hasSymmetry = dashboardVue.includes('align-items: stretch') &&
  dashboardVue.includes('height: 100%') &&
  dashboardVue.includes('min-width: 0') &&
  dashboardVue.includes('overflow: hidden')
check('UI-06', 'ROUND-3', 'Widget Dashboard chia đều & không tràn khung', hasSymmetry,
  hasSymmetry ? 'Đạt đủ align-items: stretch, height: 100%, min-width: 0, overflow: hidden.' : 'Thiếu CSS guard trên DashboardView.vue.')

// UI-07: Single-line action button in Dashboard table
const hasNowrapBtn = dashboardVue.includes('white-space:nowrap') && dashboardVue.includes('Xem đánh giá')
check('UI-07', 'ROUND-3', 'Nút Xem đánh giá gọn 1 dòng (white-space: nowrap)', hasNowrapBtn,
  hasNowrapBtn ? 'Đã khóa 1 dòng.' : 'Thiếu white-space: nowrap.')

// UI-08: Dashboard date filter count <= 1
const dateInputs = (dashboardVue.match(/type="date"/g) || []).length
check('UI-08', 'ROUND-3', 'Bộ lọc Dashboard không dư thừa ô chọn ngày (<= 1)', dateInputs <= 1,
  `Số lượng input[type=date]: ${dateInputs}`)

// UI-10: All 13 illustration assets exist (1 hero + 12 dish photos)
const requiredImgs = [
  'hero-restaurant.jpg', 'dish-pho.jpg', 'dish-goicuon.jpg',
  'dish-comnieu.jpg', 'dish-lau.jpg', 'dish-chagio.jpg', 'dish-chesen.jpg',
  'dish-buncha.jpg', 'dish-bunbohue.jpg', 'dish-goingosen.jpg',
  'dish-ganuong.jpg', 'dish-tomnuong.jpg', 'dish-trasen.jpg'
]
const missingImgs = requiredImgs.filter(img => !fs.existsSync(path.join(publicImgDir, img)))
check('UI-10', 'ROUND-4', 'Đủ 13 ảnh minh họa trong public/images (1 hero + 12 món ăn)', missingImgs.length === 0,
  missingImgs.length ? `Thiếu: ${missingImgs.join(', ')}` : 'Đủ 13/13 ảnh minh họa.')

// UI-11: Production build passes
let buildOk = false
let buildMsg = ''
try {
  execSync('npm run build', { stdio: 'pipe', cwd: process.cwd() })
  buildOk = true
  buildMsg = 'vite build thành công (0 lỗi).'
} catch (err) {
  buildOk = false
  buildMsg = (err.stderr || err.stdout || err.message).toString().slice(0, 400)
}
check('UI-11', 'ROUND-4', 'Production build (vite build) thành công', buildOk, buildMsg)

// Save report
fs.mkdirSync(path.dirname(reportPath), { recursive: true })
const passedCount = results.filter(r => r.status === 'PASS').length
const summary = {
  timestamp: new Date().toISOString(),
  total: results.length,
  passed: passedCount,
  failed: results.length - passedCount,
  allPassed: passedCount === results.length,
  results
}
fs.writeFileSync(reportPath, JSON.stringify(summary, null, 2), 'utf8')

console.log('\n================ UI HARNESS VERIFICATION REPORT ================')
for (const r of results) {
  const icon = r.status === 'PASS' ? '[PASS]' : '[FAIL]'
  console.log(`${icon} ${r.id} (${r.round}) - ${r.title}\n       -> ${r.detail}`)
}
console.log('----------------------------------------------------------------')
console.log(`SUMMARY: ${passedCount}/${results.length} PASS | Report: ${reportPath}`)
console.log('================================================================\n')

if (!summary.allPassed) process.exit(1)
