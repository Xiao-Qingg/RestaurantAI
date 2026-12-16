<template>
  <div>
    <div class="page-header">
      <div>
        <h2>Dashboard Thống kê &amp; Báo cáo</h2>
        <p class="page-subtitle">Tổng quan chất lượng dịch vụ theo khía cạnh, cảm xúc và xu hướng thời gian</p>
      </div>
      <button class="btn btn-primary" @click="exportCsv">⬇️ Xuất báo cáo CSV</button>
    </div>

    <div class="card">
      <div class="toolbar">
        <select v-model="filters.dataOrigin" class="select" @change="loadData">
          <option value="">Tất cả nguồn dữ liệu</option>
          <option value="Operational">Vận hành (Operational)</option>
          <option value="ResearchDataset">Nghiên cứu (ResearchDataset)</option>
        </select>
        <select v-model="filters.method" class="select" @change="loadData">
          <option value="">Tất cả phương pháp AI</option>
          <option value="Baseline">Baseline (TF-IDF + LR)</option>
          <option value="LLM">LLM / API</option>
        </select>
        <select v-model="filters.dataMode" class="select" @change="loadData">
          <option value="Effective">Nhãn hiệu lực (ưu tiên đã hiệu chỉnh)</option>
          <option value="ApprovedOnly">Chỉ bản đã duyệt / hiệu chỉnh</option>
          <option value="RawAI">Dự đoán gốc của AI (Raw AI)</option>
        </select>
        <input v-model="filters.fromDate" type="date" class="input" title="Lọc từ ngày" @change="loadData" />
        <button class="btn" @click="loadData">Làm mới</button>
      </div>
      <div class="alert alert-info" style="margin-bottom:0;">
        <strong>Định nghĩa chỉ số tỷ lệ cảm xúc (Module 6):</strong>
        {{ data?.metricDefinition }}
      </div>
    </div>

    <!-- 4 KPI Đánh giá & Chất lượng dịch vụ (DASH01 - DASH02) -->
    <div v-if="data" class="dash-kpi-grid">
      <div class="kpi-card dash-kpi" style="border-top-color:#121821;">
        <div class="kpi-label">Tổng số đánh giá &amp; Điểm sao TB</div>
        <div class="kpi-value" style="display:flex;align-items:baseline;gap:10px;">
          <span>{{ data.kpi.totalReviews }}</span>
          <span v-if="data.kpi.avgRating" style="font-size:18px;color:#c59d5f;font-weight:700;">{{ data.kpi.avgRating }}★</span>
        </div>
        <div class="kpi-sub">Đã phân tích: <b>{{ data.kpi.analyzedReviews }}</b> • Có chấm sao: <b>{{ data.kpi.ratedReviews }}</b></div>
      </div>
      <div class="kpi-card dash-kpi" style="border-top-color:#c59d5f;">
        <div class="kpi-label">Chờ kiểm duyệt / Cần phân tích lại</div>
        <div class="kpi-value" style="color:#a87f3d;">{{ data.kpi.pendingReviewCount }}</div>
        <div class="kpi-sub">Cần phân tích lại (đã sửa): <b>{{ data.kpi.needsReanalysisCount }}</b></div>
      </div>
      <div class="kpi-card dash-kpi" style="border-top-color:#1f6f5b;">
        <div class="kpi-label">Tỷ lệ Tích cực (cặp Khía cạnh–Cảm xúc)</div>
        <div class="kpi-value" style="color:#1f6f5b;">{{ data.aspectLevelSentiment.positivePct }}%</div>
        <div class="kpi-sub">{{ data.aspectLevelSentiment.positive }} / {{ data.aspectLevelSentiment.totalPairs }} cặp nhãn hiệu lực</div>
      </div>
      <div class="kpi-card dash-kpi" style="border-top-color:#9f2b3a;">
        <div class="kpi-label">Tỷ lệ Tiêu cực (cặp Khía cạnh–Cảm xúc)</div>
        <div class="kpi-value" style="color:#9f2b3a;">{{ data.aspectLevelSentiment.negativePct }}%</div>
        <div class="kpi-sub">{{ data.aspectLevelSentiment.negative }} tiêu cực • {{ data.aspectLevelSentiment.neutral }} trung tính ({{ data.aspectLevelSentiment.neutralPct }}%)</div>
      </div>
    </div>

    <!-- Hàng 1: 2 Widget biểu đồ chia đều 50/50, cao bằng nhau -->
    <div v-if="data" class="dash-widget-grid">
      <div class="card dash-widget">
        <h3 class="card-title">Phân bố cảm xúc (Tỷ lệ cặp Khía cạnh–Cảm xúc)</h3>
        <div class="dash-chart-area">
          <EChartBox :option="sentimentPieOption" height="270px" />
        </div>
        <div class="dash-rollup-bar">
          <span class="rollup-pill">Tổng Review: <b>{{ data.reviewLevelSentiment.analyzedReviews }}</b></span>
          <span class="rollup-pill pos">Tích cực: <b>{{ data.reviewLevelSentiment.positive }}</b></span>
          <span class="rollup-pill neu">Trung tính: <b>{{ data.reviewLevelSentiment.neutral }}</b></span>
          <span class="rollup-pill neg">Tiêu cực: <b>{{ data.reviewLevelSentiment.negative }}</b></span>
          <span class="rollup-pill">Hỗn hợp: <b>{{ data.reviewLevelSentiment.mixed }}</b></span>
          <span class="rollup-pill">Rỗng: <b>{{ data.reviewLevelSentiment.noAspect }}</b></span>
        </div>
      </div>

      <div class="card dash-widget">
        <h3 class="card-title">Cảm xúc theo từng Khía cạnh dịch vụ</h3>
        <div class="dash-chart-area">
          <EChartBox :option="aspectBarOption" height="315px" />
        </div>
      </div>
    </div>

    <!-- Hàng 2: 2 Widget chia đều 50/50, cao bằng nhau, bảng gọn không tràn -->
    <div v-if="data" class="dash-widget-grid">
      <div class="card dash-widget">
        <h3 class="card-title">Xu hướng cảm xúc theo thời gian</h3>
        <div class="dash-chart-area">
          <EChartBox :option="trendLineOption" height="290px" />
        </div>
      </div>

      <div class="card dash-widget">
        <h3 class="card-title">Khía cạnh tiêu cực nổi bật (Cần ưu tiên cải thiện)</h3>
        <div class="dash-table-wrap">
          <table class="compact-table">
            <thead>
              <tr>
                <th>Khía cạnh</th>
                <th style="text-align:center;">Tiêu cực</th>
                <th style="text-align:center;">Tỷ lệ</th>
                <th style="text-align:center;">Tổng</th>
                <th style="text-align:right;">Thao tác</th>
              </tr>
            </thead>
            <tbody>
              <tr v-if="!data.topNegativeAspects.length">
                <td colspan="5" style="text-align:center;color:var(--muted);padding:24px 8px;">Chưa có phản hồi tiêu cực trong bộ lọc hiện tại.</td>
              </tr>
              <tr v-for="a in data.topNegativeAspects" :key="a.aspectID">
                <td>
                  <div class="aspect-cell-name">{{ a.aspectName }}</div>
                  <small style="color:var(--muted);">{{ a.aspectCode }}</small>
                </td>
                <td style="text-align:center;"><span class="badge badge-neg">{{ a.negative }}</span></td>
                <td style="text-align:center;font-weight:600;color:#9f2b3a;">{{ a.negativePct }}%</td>
                <td style="text-align:center;">{{ a.totalMentions }}</td>
                <td style="white-space:nowrap;text-align:right;">
                  <router-link :to="{ path: '/reviews', query: { sentiment: 'Negative' } }" class="btn btn-sm" style="display:inline-block;white-space:nowrap;">Xem đánh giá</router-link>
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

// Bảng màu Fine-Dining Luxury:
// Positive: Deep Forest Emerald (#1f6f5b) | Neutral: Champagne Gold (#c59d5f) | Negative: Burgundy Wine (#9f2b3a)
const CHART_COLORS = ['#1f6f5b', '#c59d5f', '#9f2b3a']

function formatPrice(val) {
  return Number(val || 0).toLocaleString('vi-VN') + 'đ'
}

const data = ref(null)
const filters = reactive({
  dataOrigin: '',
  method: '',
  dataMode: 'Effective',
  fromDate: ''
})

async function loadData() {
  const params = { dataMode: filters.dataMode }
  if (filters.dataOrigin) params.dataOrigin = filters.dataOrigin
  if (filters.method) params.method = filters.method
  if (filters.fromDate) params.fromDate = filters.fromDate
  const res = await api.get('/dashboard/summary', { params })
  data.value = res.data
}

async function exportCsv() {
  const params = { dataMode: filters.dataMode }
  if (filters.dataOrigin) params.dataOrigin = filters.dataOrigin
  if (filters.method) params.method = filters.method
  if (filters.fromDate) params.fromDate = filters.fromDate
  const res = await api.get('/dashboard/export-csv', { params, responseType: 'blob' })
  const url = URL.createObjectURL(res.data)
  const a = document.createElement('a')
  a.href = url
  a.download = 'restaurant_reviews_report.csv'
  a.click()
  URL.revokeObjectURL(url)
}

const sentimentPieOption = computed(() => {
  const s = data.value?.aspectLevelSentiment || { positive: 0, neutral: 0, negative: 0 }
  return {
    tooltip: { trigger: 'item', formatter: '{b}: {c} ({d}%)' },
    legend: { bottom: 0, icon: 'circle', itemWidth: 10, itemHeight: 10 },
    color: CHART_COLORS,
    series: [{
      type: 'pie',
      radius: ['48%', '74%'],
      center: ['50%', '45%'],
      itemStyle: { borderRadius: 6, borderColor: '#fff', borderWidth: 3 },
      label: { show: true, formatter: '{d}%', fontWeight: 600 },
      data: [
        { value: s.positive, name: 'Tích cực (Positive)' },
        { value: s.neutral, name: 'Trung tính (Neutral)' },
        { value: s.negative, name: 'Tiêu cực (Negative)' }
      ]
    }]
  }
})

const aspectBarOption = computed(() => {
  const stats = data.value?.aspectStats || []
  return {
    tooltip: { trigger: 'axis', axisPointer: { type: 'shadow' } },
    legend: { bottom: 0, icon: 'circle', itemWidth: 10, itemHeight: 10 },
    grid: { left: 8, right: 12, top: 14, bottom: 44, containLabel: true },
    xAxis: {
      type: 'category',
      data: stats.map(a => a.aspectName),
      axisLabel: { interval: 0, rotate: 20, fontSize: 11, color: '#475569' }
    },
    yAxis: { type: 'value', splitLine: { lineStyle: { color: '#f1f5f9' } } },
    color: CHART_COLORS,
    series: [
      { name: 'Positive', type: 'bar', stack: 'total', barMaxWidth: 28, data: stats.map(a => a.positive) },
      { name: 'Neutral', type: 'bar', stack: 'total', barMaxWidth: 28, data: stats.map(a => a.neutral) },
      { name: 'Negative', type: 'bar', stack: 'total', barMaxWidth: 28, itemStyle: { borderRadius: [4, 4, 0, 0] }, data: stats.map(a => a.negative) }
    ]
  }
})

const trendLineOption = computed(() => {
  const trends = data.value?.trends || []
  return {
    tooltip: { trigger: 'axis' },
    legend: { bottom: 0, icon: 'circle', itemWidth: 10, itemHeight: 10 },
    grid: { left: 8, right: 14, top: 16, bottom: 38, containLabel: true },
    xAxis: { type: 'category', boundaryGap: false, data: trends.map(t => t.date), axisLabel: { color: '#475569', fontSize: 11 } },
    yAxis: { type: 'value', splitLine: { lineStyle: { color: '#f1f5f9' } } },
    color: CHART_COLORS,
    series: [
      { name: 'Positive', type: 'line', smooth: true, symbolSize: 6, lineStyle: { width: 2.5 }, areaStyle: { opacity: 0.14 }, data: trends.map(t => t.positive) },
      { name: 'Neutral', type: 'line', smooth: true, symbolSize: 6, lineStyle: { width: 2.5 }, areaStyle: { opacity: 0.12 }, data: trends.map(t => t.neutral) },
      { name: 'Negative', type: 'line', smooth: true, symbolSize: 6, lineStyle: { width: 2.5 }, areaStyle: { opacity: 0.14 }, data: trends.map(t => t.negative) }
    ]
  }
})

onMounted(loadData)
</script>

<style scoped>
.dash-kpi-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 16px;
  margin-bottom: 18px;
}

.dash-kpi {
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  height: 100%;
  min-width: 0;
}

.dash-widget-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 18px;
  margin-bottom: 18px;
  align-items: stretch;
}

.dash-widget {
  display: flex;
  flex-direction: column;
  height: 100%;
  margin-bottom: 0;
  min-width: 0;
  overflow: hidden;
}

.dash-chart-area {
  flex: 1;
  min-width: 0;
  width: 100%;
}

.dash-rollup-bar {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  margin-top: 10px;
  padding-top: 10px;
  border-top: 1px solid var(--border);
}

.rollup-pill {
  font-size: 11.5px;
  padding: 3px 8px;
  border-radius: 999px;
  background: #f1f5f9;
  color: #334155;
}

.rollup-pill.pos { background: #e6f4ef; color: #165947; }
.rollup-pill.neu { background: #f7efe0; color: #8a6423; }
.rollup-pill.neg { background: #f9e8eb; color: #8c2230; }

.dash-table-wrap {
  flex: 1;
  width: 100%;
  overflow-x: auto;
}

.compact-table th,
.compact-table td {
  padding: 9px 8px;
  vertical-align: middle;
}

.aspect-cell-name {
  font-weight: 700;
  color: #0f172a;
  line-height: 1.3;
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
