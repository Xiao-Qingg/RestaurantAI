<template>
  <div class="dash-page">
    <div class="page-header" style="align-items:center;">
      <div>
        <h2>Dashboard Thống kê &amp; Báo cáo</h2>
        <p class="page-subtitle">Tổng quan chất lượng dịch vụ theo khía cạnh, cảm xúc và xu hướng thời gian</p>
      </div>
      <button class="btn btn-primary" style="display:inline-flex;align-items:center;gap:7px;" @click="exportCsv">
        <AppIcon name="download" :size="15" />
        Xuất báo cáo CSV
      </button>
    </div>

    <!-- Thanh lọc gọn nhẹ -->
    <div class="filter-strip">
      <div class="filter-controls">
        <div class="quick-range">
          <button type="button" class="range-pill" :class="{ active: quickRange === 'all' }" @click="setQuickRange('all')">Tất cả</button>
          <button type="button" class="range-pill" :class="{ active: quickRange === '7' }" @click="setQuickRange('7')">7 ngày</button>
          <button type="button" class="range-pill" :class="{ active: quickRange === '30' }" @click="setQuickRange('30')">30 ngày</button>
        </div>
        <select v-model="filters.dataOrigin" class="select filter-select" @change="loadData">
          <option value="">Tất cả nguồn dữ liệu</option>
          <option value="Operational">Vận hành</option>
          <option value="ResearchDataset">Nghiên cứu</option>
        </select>
        <select v-model="filters.method" class="select filter-select" @change="loadData">
          <option value="">Tất cả phương pháp AI</option>
          <option value="Baseline">Baseline</option>
          <option value="LLM">LLM / API</option>
        </select>
        <select v-model="filters.dataMode" class="select filter-select" @change="loadData">
          <option value="Effective">Nhãn hiệu lực</option>
          <option value="ApprovedOnly">Chỉ bản đã duyệt</option>
          <option value="RawAI">Dự đoán gốc AI</option>
        </select>
        <input v-model="filters.fromDate" type="date" class="input filter-select" title="Từ ngày" @change="quickRange = 'custom'; loadData()" />
        <input v-model="filters.toDate" type="date" class="input filter-select" title="Đến ngày" @change="quickRange = 'custom'; loadData()" />
      </div>
      <button v-if="hasActiveFilters" class="btn btn-sm" @click="resetFilters">Đặt lại</button>
    </div>

    <!-- 4 KPI tinh gọn -->
    <div v-if="data" class="dash-kpi-grid">
      <div class="clean-kpi">
        <div class="clean-kpi-head">
          <span class="kpi-dot" style="background:#2e614e;"></span>
          <span class="clean-kpi-label">Tổng đánh giá</span>
        </div>
        <div class="clean-kpi-val" style="color:#292524;">
          <span>{{ data.kpi.totalReviews }}</span>
          <span v-if="data.kpi.avgRating" class="clean-kpi-star">{{ data.kpi.avgRating }} ★</span>
        </div>
        <div class="clean-kpi-sub">
          Phản hồi <b>{{ data.kpi.responseRatePct ?? 0 }}%</b> • {{ data.kpi.unrepliedCount ?? 0 }} chưa trả lời
        </div>
      </div>

      <div class="clean-kpi">
        <div class="clean-kpi-head">
          <span class="kpi-dot" style="background:#b08344;"></span>
          <span class="clean-kpi-label">Chờ kiểm duyệt</span>
        </div>
        <div class="clean-kpi-val" style="color:#9c7238;">{{ data.kpi.pendingReviewCount }}</div>
        <div class="clean-kpi-sub">{{ data.kpi.needsReanalysisCount }} đánh giá cần phân tích lại</div>
      </div>

      <div class="clean-kpi">
        <div class="clean-kpi-head">
          <span class="kpi-dot" style="background:#3b7a62;"></span>
          <span class="clean-kpi-label">Tỷ lệ Tích cực</span>
        </div>
        <div class="clean-kpi-val" style="color:#2e614e;">{{ data.aspectLevelSentiment.positivePct }}%</div>
        <div class="clean-kpi-sub">{{ data.aspectLevelSentiment.positive }} / {{ data.aspectLevelSentiment.totalPairs }} cặp nhãn</div>
      </div>

      <div class="clean-kpi">
        <div class="clean-kpi-head">
          <span class="kpi-dot" style="background:#b85a4e;"></span>
          <span class="clean-kpi-label">Tỷ lệ Tiêu cực</span>
        </div>
        <div class="clean-kpi-val" style="color:#a6463b;">{{ data.aspectLevelSentiment.negativePct }}%</div>
        <div class="clean-kpi-sub">{{ data.aspectLevelSentiment.negative }} tiêu cực • {{ data.aspectLevelSentiment.neutral }} trung tính</div>
      </div>
    </div>

    <!-- Hàng 1: 2 biểu đồ cân đối -->
    <div v-if="data" class="dash-widget-grid">
      <div class="card dash-widget">
        <div class="widget-head">
          <h3 class="card-title" style="margin:0;">Phân bố cảm xúc</h3>
          <span class="widget-meta">{{ data.aspectLevelSentiment.totalPairs }} cặp nhãn</span>
        </div>
        <div class="dash-chart-area">
          <EChartBox :option="sentimentPieOption" height="275px" />
        </div>
        <div class="clean-summary-foot">
          <span><b>{{ data.reviewLevelSentiment.analyzedReviews }}</b> đánh giá:</span>
          <span><b style="color:#2e614e;">{{ data.reviewLevelSentiment.positive }}</b> tích cực</span>
          <span>•</span>
          <span><b style="color:#9c7238;">{{ data.reviewLevelSentiment.neutral }}</b> trung tính</span>
          <span>•</span>
          <span><b style="color:#a6463b;">{{ data.reviewLevelSentiment.negative }}</b> tiêu cực</span>
          <span>•</span>
          <span><b>{{ data.reviewLevelSentiment.mixed }}</b> hỗn hợp</span>
        </div>
      </div>

      <div class="card dash-widget">
        <div class="widget-head">
          <h3 class="card-title" style="margin:0;">Cảm xúc theo Khía cạnh</h3>
          <span class="widget-meta">{{ data.aspectStats?.length || 0 }} khía cạnh</span>
        </div>
        <div class="dash-chart-area">
          <EChartBox :option="aspectBarOption" height="315px" />
        </div>
      </div>
    </div>

    <!-- Hàng 2: Xu hướng & Khía cạnh cần cải thiện -->
    <div v-if="data" class="dash-widget-grid">
      <div class="card dash-widget">
        <div class="widget-head">
          <h3 class="card-title" style="margin:0;">Xu hướng theo thời gian</h3>
          <span class="widget-meta">{{ data.trends?.length || 0 }} mốc ngày</span>
        </div>
        <div class="dash-chart-area">
          <EChartBox :option="trendLineOption" height="285px" />
        </div>
      </div>

      <div class="card dash-widget">
        <div class="widget-head">
          <h3 class="card-title" style="margin:0;">Khía cạnh cần ưu tiên cải thiện</h3>
          <span class="widget-meta">Theo tỷ lệ tiêu cực</span>
        </div>
        <div class="dash-table-wrap">
          <table class="clean-table">
            <thead>
              <tr>
                <th>Khía cạnh</th>
                <th style="width:130px;">Mức độ tiêu cực</th>
                <th style="text-align:right;">Lượt</th>
                <th style="text-align:right;"></th>
              </tr>
            </thead>
            <tbody>
              <tr v-if="!data.topNegativeAspects.length">
                <td colspan="4" style="text-align:center;color:var(--muted);padding:32px 8px;">
                  Chưa có phản hồi tiêu cực trong bộ lọc hiện tại.
                </td>
              </tr>
              <tr v-for="a in data.topNegativeAspects" :key="a.aspectID">
                <td style="font-weight:600;color:#121821;">{{ a.aspectName }}</td>
                <td>
                  <div class="neg-meter">
                    <div class="neg-track">
                      <div class="neg-fill" :style="{ width: Math.min(100, a.negativePct) + '%' }"></div>
                    </div>
                    <span class="neg-pct">{{ a.negativePct }}%</span>
                  </div>
                </td>
                <td style="text-align:right;color:var(--muted);white-space:nowrap;">
                  <b style="color:#a6463b;">{{ a.negative }}</b> / {{ a.totalMentions }}
                </td>
                <td style="text-align:right;white-space:nowrap;">
                  <router-link
                    :to="{ path: '/reviews', query: { aspectCode: a.aspectCode, sentiment: 'Negative' } }"
                    class="clean-link-btn"
                  >
                    Xem →
                  </router-link>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import api from '../services/api'
import EChartBox from '../components/EChartBox.vue'
import AppIcon from '../components/AppIcon.vue'

const CHART_COLORS = ['#3b7a62', '#c09352', '#b85a4e']

const data = ref(null)
const quickRange = ref('all')
const filters = reactive({
  dataOrigin: '',
  method: '',
  dataMode: 'Effective',
  fromDate: '',
  toDate: ''
})

const hasActiveFilters = computed(() =>
  Boolean(filters.dataOrigin || filters.method || filters.fromDate || filters.toDate || filters.dataMode !== 'Effective')
)

async function setQuickRange(mode) {
  quickRange.value = mode
  if (mode === 'all') {
    filters.fromDate = ''
    filters.toDate = ''
  } else {
    const days = Number(mode)
    const end = new Date()
    const start = new Date()
    start.setDate(end.getDate() - days)
    filters.fromDate = start.toISOString().slice(0, 10)
    filters.toDate = end.toISOString().slice(0, 10)
  }
  await loadData()
}

async function resetFilters() {
  quickRange.value = 'all'
  filters.dataOrigin = ''
  filters.method = ''
  filters.dataMode = 'Effective'
  filters.fromDate = ''
  filters.toDate = ''
  await loadData()
}

async function loadData() {
  const params = { dataMode: filters.dataMode }
  if (filters.dataOrigin) params.dataOrigin = filters.dataOrigin
  if (filters.method) params.method = filters.method
  if (filters.fromDate) params.fromDate = filters.fromDate
  if (filters.toDate) params.toDate = filters.toDate
  const res = await api.get('/dashboard/summary', { params })
  data.value = res.data
}

async function exportCsv() {
  const params = { dataMode: filters.dataMode }
  if (filters.dataOrigin) params.dataOrigin = filters.dataOrigin
  if (filters.method) params.method = filters.method
  if (filters.fromDate) params.fromDate = filters.fromDate
  if (filters.toDate) params.toDate = filters.toDate
  const res = await api.get('/dashboard/export-csv', { params, responseType: 'blob' })
  const url = URL.createObjectURL(res.data)
  const a = document.createElement('a')
  a.href = url
  a.download = 'restaurant_reviews_report.csv'
  a.click()
  URL.revokeObjectURL(url)
}

const sentimentPieOption = computed(() => {
  const s = data.value?.aspectLevelSentiment || { positive: 0, neutral: 0, negative: 0, totalPairs: 0 }
  return {
    tooltip: { trigger: 'item', formatter: '{b}: {c} ({d}%)' },
    legend: { bottom: 2, icon: 'circle', itemWidth: 9, itemHeight: 9, textStyle: { color: '#575047', fontSize: 12 } },
    color: CHART_COLORS,
    graphic: [
      {
        type: 'group',
        left: 'center',
        top: '36%',
        children: [
          {
            type: 'text',
            left: 'center',
            top: 0,
            style: { text: String(s.totalPairs ?? 0), fill: '#121821', font: '800 24px "Be Vietnam Pro", sans-serif', textAlign: 'center' }
          },
          {
            type: 'text',
            left: 'center',
            top: 28,
            style: { text: 'cặp nhãn', fill: '#6b655d', font: '500 11.5px "Be Vietnam Pro", sans-serif', textAlign: 'center' }
          }
        ]
      }
    ],
    series: [{
      type: 'pie',
      radius: ['54%', '78%'],
      center: ['50%', '43%'],
      itemStyle: { borderRadius: 5, borderColor: '#fff', borderWidth: 2.5 },
      label: { show: true, formatter: '{d}%', fontSize: 12, fontWeight: 600, color: '#334155' },
      data: [
        { value: s.positive, name: 'Tích cực' },
        { value: s.neutral, name: 'Trung tính' },
        { value: s.negative, name: 'Tiêu cực' }
      ]
    }]
  }
})

const aspectBarOption = computed(() => {
  const stats = [...(data.value?.aspectStats || [])]
    .sort((a, b) => (a.positive + a.neutral + a.negative) - (b.positive + b.neutral + b.negative))
  return {
    tooltip: { trigger: 'axis', axisPointer: { type: 'shadow' } },
    legend: { bottom: 2, icon: 'circle', itemWidth: 9, itemHeight: 9, textStyle: { color: '#575047', fontSize: 12 } },
    grid: { left: 16, right: 16, top: 8, bottom: 34, containLabel: true },
    xAxis: {
      type: 'value',
      splitLine: { lineStyle: { color: '#f1efeb', type: 'dashed' } },
      axisLabel: { color: '#6b655d', fontSize: 11 }
    },
    yAxis: {
      type: 'category',
      data: stats.map(a => a.aspectName),
      axisLine: { show: false },
      axisTick: { show: false },
      axisLabel: { color: '#1c1917', fontSize: 12, fontWeight: 500, padding: [0, 4, 0, 6] }
    },
    color: CHART_COLORS,
    series: [
      { name: 'Tích cực', type: 'bar', stack: 'total', barMaxWidth: 16, data: stats.map(a => a.positive) },
      { name: 'Trung tính', type: 'bar', stack: 'total', barMaxWidth: 16, data: stats.map(a => a.neutral) },
      { name: 'Tiêu cực', type: 'bar', stack: 'total', barMaxWidth: 16, itemStyle: { borderRadius: [0, 4, 4, 0] }, data: stats.map(a => a.negative) }
    ]
  }
})

const trendLineOption = computed(() => {
  const trends = data.value?.trends || []
  return {
    tooltip: { trigger: 'axis' },
    legend: { bottom: 2, icon: 'circle', itemWidth: 9, itemHeight: 9, textStyle: { color: '#575047', fontSize: 12 } },
    grid: { left: 8, right: 14, top: 14, bottom: 34, containLabel: true },
    xAxis: {
      type: 'category',
      boundaryGap: false,
      data: trends.map(t => t.date.slice(5)),
      axisLine: { lineStyle: { color: '#e6e1d8' } },
      axisLabel: { color: '#6b655d', fontSize: 11 }
    },
    yAxis: {
      type: 'value',
      splitLine: { lineStyle: { color: '#f1efeb', type: 'dashed' } },
      axisLabel: { color: '#6b655d', fontSize: 11 }
    },
    color: CHART_COLORS,
    series: [
      { name: 'Tích cực', type: 'line', smooth: true, showSymbol: false, symbolSize: 6, lineStyle: { width: 2.4 }, areaStyle: { opacity: 0.14 }, data: trends.map(t => t.positive) },
      { name: 'Trung tính', type: 'line', smooth: true, showSymbol: false, symbolSize: 6, lineStyle: { width: 2.4 }, areaStyle: { opacity: 0.12 }, data: trends.map(t => t.neutral) },
      { name: 'Tiêu cực', type: 'line', smooth: true, showSymbol: false, symbolSize: 6, lineStyle: { width: 2.4 }, areaStyle: { opacity: 0.14 }, data: trends.map(t => t.negative) }
    ]
  }
})

onMounted(loadData)
</script>

<style scoped>
.dash-page {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.dash-page .page-header {
  margin-bottom: 2px;
}

.filter-strip {
  display: flex;
  justify-content: space-between;
  align-items: center;
  flex-wrap: wrap;
  gap: 10px;
}

.filter-controls {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  align-items: center;
}

.filter-select {
  background: var(--surface);
  border-color: var(--border);
  font-size: 13px;
  padding: 7px 11px;
}

.quick-range {
  display: inline-flex;
  background: #ffffff;
  border: 1px solid var(--border);
  border-radius: 9px;
  padding: 2px;
  gap: 2px;
}

.range-pill {
  border: none;
  background: transparent;
  color: #64748b;
  font-size: 12.5px;
  font-weight: 600;
  font-family: inherit;
  padding: 5px 10px;
  border-radius: 7px;
  cursor: pointer;
  transition: all 0.15s;
}

.range-pill:hover {
  color: #292524;
}

.range-pill.active {
  background: #edf4f0;
  color: #2e614e;
}

.dash-kpi-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 16px;
}

.clean-kpi {
  background: var(--surface);
  border: 1px solid var(--border);
  border-radius: var(--radius-lg);
  padding: 18px 20px;
  display: flex;
  flex-direction: column;
  gap: 8px;
  box-shadow: var(--shadow-sm);
  transition: box-shadow 0.2s ease, transform 0.2s cubic-bezier(0.22, 1, 0.36, 1), border-color 0.2s ease;
}

.clean-kpi:hover {
  transform: translateY(-2px);
  box-shadow: var(--shadow-md);
  border-color: var(--border-strong);
}

.clean-kpi-head {
  display: flex;
  align-items: center;
  gap: 8px;
}

.kpi-dot {
  width: 9px;
  height: 9px;
  border-radius: 50%;
  flex-shrink: 0;
}

.clean-kpi-label {
  font-size: 12.5px;
  font-weight: 600;
  color: var(--muted);
}

.clean-kpi-val {
  font-size: 30px;
  font-weight: 800;
  line-height: 1.15;
  color: var(--text-strong);
  letter-spacing: -0.025em;
  font-variant-numeric: tabular-nums;
  display: flex;
  align-items: baseline;
  gap: 10px;
}

.clean-kpi-star {
  font-size: 15px;
  font-weight: 700;
  color: var(--accent-gold);
}

.clean-kpi-sub {
  font-size: 12px;
  color: var(--muted);
}

.dash-widget-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
  align-items: stretch;
}

.dash-widget {
  display: flex;
  flex-direction: column;
  height: 100%;
  margin-bottom: 0;
  min-width: 0;
  overflow: hidden;
  box-shadow: none;
}

.widget-head {
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  gap: 8px;
  margin-bottom: 10px;
}

.widget-meta {
  font-size: 12px;
  color: var(--muted);
  font-weight: 500;
}

.dash-chart-area {
  flex: 1;
  min-width: 0;
  width: 100%;
}

.clean-summary-foot {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 6px;
  margin-top: 8px;
  padding-top: 10px;
  border-top: 1px solid #f1efeb;
  font-size: 12px;
  color: var(--muted);
  font-variant-numeric: tabular-nums;
}

.dash-table-wrap {
  flex: 1;
  width: 100%;
  overflow-x: auto;
}

.clean-table th {
  background: transparent;
  border-bottom: 1px solid var(--border);
  padding: 8px 6px;
  font-size: 11.5px;
  color: var(--muted);
}

.clean-table td {
  padding: 11px 6px;
  vertical-align: middle;
  border-bottom: 1px solid #f4f1ec;
}

.clean-table tbody tr:last-child td {
  border-bottom: none;
}

.neg-meter {
  display: flex;
  align-items: center;
  gap: 8px;
}

.neg-track {
  flex: 1;
  height: 6px;
  border-radius: 999px;
  background: #f9efed;
  overflow: hidden;
}

.neg-fill {
  height: 100%;
  border-radius: 999px;
  background: #b85a4e;
}

.neg-pct {
  font-size: 12.5px;
  font-weight: 700;
  color: #a6463b;
  min-width: 42px;
  text-align: right;
  font-variant-numeric: tabular-nums;
}

.clean-link-btn {
  display: inline-block;
  font-size: 12.5px;
  font-weight: 600;
  color: #9a7438;
  padding: 4px 10px;
  border-radius: 7px;
  transition: background-color 0.15s, color 0.15s;
}

.clean-link-btn:hover {
  background: #faf6ee;
  color: #121821;
}

@media (max-width: 1100px) {
  .dash-kpi-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
  .dash-widget-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 600px) {
  .dash-kpi-grid {
    grid-template-columns: 1fr;
  }
}
</style>
