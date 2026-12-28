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

    <!-- 4 Luxury KPI Cards (Deep Jade Emerald icon box on LEFT) -->
    <div v-if="data" class="reztro-kpi-grid">
      <div class="reztro-kpi">
        <div class="reztro-kpi-icon-left" style="background:var(--primary);color:#fff;" aria-hidden="true">
          <AppIcon name="message" :size="21" />
        </div>
        <div class="reztro-kpi-body">
          <div class="reztro-kpi-label">Tổng đánh giá</div>
          <div class="reztro-kpi-val">
            <span>{{ data.kpi.totalReviews }}</span>
            <span v-if="data.kpi.avgRating" class="reztro-kpi-chip reztro-chip-peach">{{ data.kpi.avgRating }} ★</span>
          </div>
          <div class="reztro-kpi-sub">Phản hồi <b>{{ data.kpi.responseRatePct ?? 0 }}%</b> • {{ data.kpi.unrepliedCount ?? 0 }} chưa trả lời</div>
        </div>
      </div>

      <div class="reztro-kpi">
        <div class="reztro-kpi-icon-left" style="background:var(--primary);color:#fff;" aria-hidden="true">
          <AppIcon name="check" :size="21" />
        </div>
        <div class="reztro-kpi-body">
          <div class="reztro-kpi-label">Chờ kiểm duyệt</div>
          <div class="reztro-kpi-val">{{ data.kpi.pendingReviewCount }}</div>
          <div class="reztro-kpi-sub">{{ data.kpi.needsReanalysisCount }} cần phân tích lại</div>
        </div>
      </div>

      <div class="reztro-kpi">
        <div class="reztro-kpi-icon-left" style="background:var(--primary);color:#fff;" aria-hidden="true">
          <AppIcon name="dashboard" :size="21" />
        </div>
        <div class="reztro-kpi-body">
          <div class="reztro-kpi-label">Tỷ lệ tích cực</div>
          <div class="reztro-kpi-val">{{ data.aspectLevelSentiment.positivePct }}%</div>
          <div class="reztro-kpi-sub">{{ data.aspectLevelSentiment.positive }} / {{ data.aspectLevelSentiment.totalPairs }} cặp nhãn</div>
        </div>
      </div>

      <div class="reztro-kpi">
        <div class="reztro-kpi-icon-left" style="background:#1e1e1e;color:#fff;" aria-hidden="true">
          <AppIcon name="flask" :size="21" />
        </div>
        <div class="reztro-kpi-body">
          <div class="reztro-kpi-label">Tỷ lệ tiêu cực</div>
          <div class="reztro-kpi-val">{{ data.aspectLevelSentiment.negativePct }}%</div>
          <div class="reztro-kpi-sub">{{ data.aspectLevelSentiment.negative }} tiêu cực • {{ data.aspectLevelSentiment.neutral }} trung tính</div>
        </div>
      </div>
    </div>

    <!-- Hàng 1 (Reztro Asymmetric Bento 1.65fr / 1fr): Xu hướng + Phân bố cảm xúc -->
    <div v-if="data" class="reztro-bento-main">
      <div class="card dash-widget">
        <div class="widget-head">
          <div>
            <h3 class="card-title" style="margin:0;">Xu hướng cảm xúc theo thời gian</h3>
            <p class="widget-sub">Theo dõi biến động đánh giá khách hàng theo ngày</p>
          </div>
          <span class="widget-meta">{{ data.trends?.length || 0 }} mốc ngày</span>
        </div>
        <div class="dash-chart-area">
          <EChartBox :option="trendLineOption" height="305px" />
        </div>
      </div>

      <div class="card dash-widget">
        <div class="widget-head">
          <div>
            <h3 class="card-title" style="margin:0;">Phân bố cảm xúc</h3>
            <p class="widget-sub">Tổng hợp từ {{ data.aspectLevelSentiment.totalPairs }} cặp nhãn hiệu lực</p>
          </div>
          <span class="widget-meta">{{ data.reviewLevelSentiment.analyzedReviews }} đánh giá</span>
        </div>
        <div class="dash-chart-area">
          <EChartBox :option="sentimentPieOption" height="235px" />
        </div>
        <div class="reztro-donut-stats">
          <div class="reztro-stat-row">
            <span class="reztro-stat-label"><i style="background:#1f4a3c;"></i> Tích cực</span>
            <b>{{ data.reviewLevelSentiment.positive }} đánh giá</b>
          </div>
          <div class="reztro-stat-row">
            <span class="reztro-stat-label"><i style="background:#b69050;"></i> Trung tính</span>
            <b>{{ data.reviewLevelSentiment.neutral }} đánh giá</b>
          </div>
          <div class="reztro-stat-row">
            <span class="reztro-stat-label"><i style="background:#7e2c2b;"></i> Tiêu cực</span>
            <b>{{ data.reviewLevelSentiment.negative }} đánh giá</b>
          </div>
        </div>
      </div>
    </div>

    <!-- Hàng 2 (Reztro Asymmetric Bento 1.25fr / 1fr): Khía cạnh + Ưu tiên cải thiện -->
    <div v-if="data" class="reztro-bento-bottom">
      <div class="card dash-widget">
        <div class="widget-head">
          <div>
            <h3 class="card-title" style="margin:0;">Cảm xúc theo Khía cạnh</h3>
            <p class="widget-sub">So sánh tỷ trọng tích cực, trung tính và tiêu cực</p>
          </div>
          <span class="widget-meta">{{ data.aspectStats?.length || 0 }} khía cạnh</span>
        </div>
        <div class="dash-chart-area">
          <EChartBox :option="aspectBarOption" height="315px" />
        </div>
      </div>

      <div class="card dash-widget">
        <div class="widget-head">
          <div>
            <h3 class="card-title" style="margin:0;">Khía cạnh cần ưu tiên cải thiện</h3>
            <p class="widget-sub">Xếp hạng theo tỷ lệ phản hồi tiêu cực</p>
          </div>
          <span class="widget-meta">Ưu tiên</span>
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
                <td style="font-weight:600;color:var(--text-strong);">{{ a.aspectName }}</td>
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

const CHART_COLORS = ['#1f4a3c', '#b69050', '#7e2c2b']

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
  background: var(--primary);
  color: #ffffff;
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
  background: var(--crimson-soft);
  overflow: hidden;
}

.neg-fill {
  height: 100%;
  border-radius: 999px;
  background: var(--crimson);
}

.neg-pct {
  font-size: 12.5px;
  font-weight: 700;
  color: var(--crimson);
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
  color: #1a150b;
}

/* Reztro-inspired Restaurant Dashboard Layout */
.reztro-kpi-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 16px;
}

.reztro-kpi {
  background: var(--surface);
  border: 1px solid var(--border);
  border-radius: 16px;
  padding: 18px 20px;
  display: flex;
  align-items: center;
  gap: 15px;
  box-shadow: var(--shadow-sm);
  transition: transform 0.18s ease, box-shadow 0.18s ease, border-color 0.18s ease;
}

.reztro-kpi-icon-left {
  width: 48px;
  height: 48px;
  border-radius: 13px;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
  box-shadow: 0 4px 12px rgba(31, 74, 60, 0.2);
}

.reztro-kpi-body {
  min-width: 0;
  flex: 1;
}

.reztro-kpi-sub {
  font-size: 11.5px;
  color: var(--muted);
  margin-top: 4px;
}

.reztro-chip-peach {
  background: var(--amber-soft);
  color: var(--amber);
  border: 1px solid var(--amber-border);
}

.reztro-kpi:hover {
  transform: translateY(-2px);
  box-shadow: var(--shadow-md);
  border-color: var(--border-strong);
}

.reztro-kpi-top {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: 12px;
}

.reztro-kpi-label {
  font-size: 12.5px;
  font-weight: 600;
  color: var(--muted);
  margin-bottom: 6px;
}

.reztro-kpi-val {
  font-size: 30px;
  font-weight: 800;
  line-height: 1.1;
  color: var(--text-strong);
  letter-spacing: -0.025em;
  font-variant-numeric: tabular-nums;
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}

.reztro-kpi-chip {
  font-size: 12.5px;
  font-weight: 700;
  padding: 3px 8px;
  border-radius: 999px;
}

.reztro-chip-gold {
  background: #faf3e4;
  color: #8f6322;
  border: 1px solid #e8d4ac;
}

.reztro-kpi-icon {
  width: 44px;
  height: 44px;
  border-radius: 12px;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

.reztro-kpi-foot {
  font-size: 12px;
  color: var(--muted);
  padding-top: 10px;
  border-top: 1px solid #f2ede6;
}

.reztro-bento-main {
  display: grid;
  grid-template-columns: minmax(0, 1.65fr) minmax(0, 1fr);
  gap: 16px;
}

.reztro-bento-bottom {
  display: grid;
  grid-template-columns: minmax(0, 1.25fr) minmax(0, 1fr);
  gap: 16px;
}

.widget-sub {
  margin: 3px 0 0;
  font-size: 12px;
  color: var(--muted);
}

.reztro-donut-stats {
  display: flex;
  flex-direction: column;
  gap: 8px;
  margin-top: 10px;
  padding-top: 12px;
  border-top: 1px solid #f2ede6;
}

.reztro-stat-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  font-size: 13px;
  color: var(--text);
}

.reztro-stat-label {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  color: var(--muted);
  font-weight: 500;
}

.reztro-stat-label i {
  width: 9px;
  height: 9px;
  border-radius: 50%;
  display: inline-block;
}

@media (max-width: 1180px) {
  .reztro-kpi-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
  .reztro-bento-main,
  .reztro-bento-bottom {
    grid-template-columns: 1fr;
  }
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
  .reztro-kpi-grid,
  .dash-kpi-grid {
    grid-template-columns: 1fr;
  }
}
</style>
