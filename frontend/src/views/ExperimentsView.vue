<template>
  <div>
    <div class="page-header">
      <div>
        <h2>Mô hình &amp; Thử nghiệm AI (Baseline vs LLM)</h2>
        <p class="page-subtitle">Theo dõi kết quả đánh giá định lượng, so sánh hai phương pháp, ma trận nhầm lẫn và phân tích lỗi từng mẫu</p>
      </div>
    </div>

    <div v-if="notice" class="alert alert-success">{{ notice }}</div>
    <div v-if="errorMsg" class="alert alert-error">{{ errorMsg }}</div>

    <div class="alert alert-info">
      <strong>Quy trình thử nghiệm (Module 8):</strong> Huấn luyện và đánh giá chạy qua script CLI độc lập
      (<code>ai-service/scripts/train_baseline.py</code> &amp; <code>run_experiment.py</code>);
      kết quả metric và <b>dự đoán chi tiết từng mẫu (ExperimentPredictions)</b> được lưu vào CSDL để đối chiếu tại đây.
    </div>

    <!-- KHỐI 1: SO SÁNH 2 THỬ NGHIỆM -->
    <div class="card">
      <div class="compare-bar">
        <select v-model="leftId" class="select compare-select" @change="runCompare">
          <option v-for="e in experiments" :key="e.experimentID" :value="e.experimentID">
            [{{ e.method }}] {{ e.name }} ({{ e.predictionCount }} mẫu)
          </option>
        </select>
        <span class="compare-vs">VS</span>
        <select v-model="rightId" class="select compare-select" @change="runCompare">
          <option v-for="e in experiments" :key="e.experimentID" :value="e.experimentID">
            [{{ e.method }}] {{ e.name }} ({{ e.predictionCount }} mẫu)
          </option>
        </select>
        <button class="btn btn-primary" :disabled="!leftId || !rightId" @click="runCompare">So sánh</button>
      </div>

      <div v-if="comparison" class="grid-2" style="margin-top:16px;align-items:start;">
        <div>
          <EChartBox :option="compareChartOption" height="300px" />
        </div>
        <div class="table-wrap">
          <table class="compact-table">
            <thead>
              <tr>
                <th>Chỉ số đánh giá</th>
                <th style="text-align:right;">
                  <div>{{ comparison.left.method }}</div>
                  <small class="th-sub">{{ shortModel(comparison.left.modelVersion) }}</small>
                </th>
                <th style="text-align:right;">
                  <div>{{ comparison.right.method }}</div>
                  <small class="th-sub">{{ shortModel(comparison.right.modelVersion) }}</small>
                </th>
              </tr>
            </thead>
            <tbody>
              <tr>
                <td>Aspect Micro-F1</td>
                <td class="num-cell"><b>{{ fmtMetric(parseMetrics(comparison.left.metricsJson).aspect?.microF1) }}</b></td>
                <td class="num-cell"><b>{{ fmtMetric(parseMetrics(comparison.right.metricsJson).aspect?.microF1) }}</b></td>
              </tr>
              <tr>
                <td>Aspect Macro-F1</td>
                <td class="num-cell">{{ fmtMetric(parseMetrics(comparison.left.metricsJson).aspect?.macroF1) }}</td>
                <td class="num-cell">{{ fmtMetric(parseMetrics(comparison.right.metricsJson).aspect?.macroF1) }}</td>
              </tr>
              <tr>
                <td>Aspect Exact Match</td>
                <td class="num-cell">{{ fmtMetric(parseMetrics(comparison.left.metricsJson).aspect?.exactMatch) }}</td>
                <td class="num-cell">{{ fmtMetric(parseMetrics(comparison.right.metricsJson).aspect?.exactMatch) }}</td>
              </tr>
              <tr>
                <td>Sentiment Accuracy</td>
                <td class="num-cell"><b>{{ fmtMetric(parseMetrics(comparison.left.metricsJson).sentiment?.accuracy) }}</b></td>
                <td class="num-cell"><b>{{ fmtMetric(parseMetrics(comparison.right.metricsJson).sentiment?.accuracy) }}</b></td>
              </tr>
              <tr>
                <td>Sentiment Macro-F1</td>
                <td class="num-cell">{{ fmtMetric(parseMetrics(comparison.left.metricsJson).sentiment?.macroF1) }}</td>
                <td class="num-cell">{{ fmtMetric(parseMetrics(comparison.right.metricsJson).sentiment?.macroF1) }}</td>
              </tr>
              <tr>
                <td>Thời gian suy luận TB</td>
                <td class="num-cell">{{ comparison.left.avgLatencyMs }} ms</td>
                <td class="num-cell">{{ comparison.right.avgLatencyMs }} ms</td>
              </tr>
              <tr>
                <td>Tỷ lệ lỗi API</td>
                <td class="num-cell">{{ fmtPct(comparison.left.errorRate) }}</td>
                <td class="num-cell">{{ fmtPct(comparison.right.errorRate) }}</td>
              </tr>
              <tr>
                <td>Chi phí API ước tính</td>
                <td class="num-cell">${{ comparison.left.totalApiCost ?? 0 }}</td>
                <td class="num-cell">${{ comparison.right.totalApiCost ?? 0 }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Ma trận nhầm lẫn cảm xúc (Confusion Matrix 3x3 — Module 8.2) -->
      <div
        v-if="comparison && (comparison.left.confusionMatrix?.totalMatchedPairs || comparison.right.confusionMatrix?.totalMatchedPairs)"
        class="grid-2"
        style="margin-top:16px;padding-top:14px;border-top:1px solid var(--border);"
      >
        <div v-for="side in [comparison.left, comparison.right]" :key="side.experimentID">
          <h4 class="card-title" style="margin-bottom:8px;">
            Confusion Matrix — {{ side.method }}
            <small style="color:var(--muted);font-weight:500;">({{ side.confusionMatrix?.totalMatchedPairs || 0 }} cặp khớp khía cạnh)</small>
          </h4>
          <div class="table-wrap">
            <table class="compact-table">
              <thead>
                <tr>
                  <th>Thực tế \ Dự đoán</th>
                  <th v-for="lbl in side.confusionMatrix?.labels || []" :key="lbl" style="text-align:center;">{{ lbl }}</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="(lbl, rIdx) in side.confusionMatrix?.labels || []" :key="lbl">
                  <td><strong>{{ lbl }}</strong></td>
                  <td
                    v-for="(val, cIdx) in side.confusionMatrix.matrix[rIdx]"
                    :key="cIdx"
                    class="cm-cell"
                    :class="rIdx === cIdx ? 'cm-diag' : (val > 0 ? 'cm-err' : 'cm-zero')"
                  >
                    {{ val }}
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </div>

    <!-- KHỐI 2: DANH SÁCH THỬ NGHIỆM ĐÃ LƯU (6 cột gọn vừa khung) -->
    <div class="card">
      <h3 class="card-title">Danh sách thử nghiệm đã lưu ({{ experiments.length }})</h3>
      <div class="table-wrap">
        <table class="compact-table">
          <thead>
            <tr>
              <th style="width:32%;">Thử nghiệm &amp; Tập dữ liệu</th>
              <th style="width:18%;">Model / Prompt</th>
              <th style="text-align:right;">Aspect F1</th>
              <th style="text-align:right;">Sent. Acc</th>
              <th style="text-align:right;">Hiệu năng &amp; Mẫu</th>
              <th style="text-align:right;">Thao tác</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="e in pagedExperiments" :key="e.experimentID">
              <td>
                <div style="display:flex;align-items:center;gap:6px;flex-wrap:wrap;">
                  <span class="badge" :class="e.method === 'LLM' ? 'badge-info' : 'badge-neu'">{{ e.method }}</span>
                  <strong>{{ e.name }}</strong>
                </div>
                <div style="font-size:12px;color:var(--muted);margin-top:3px;">
                  {{ e.datasetVersion }} • split: <code>{{ e.splitName }}</code>
                </div>
              </td>
              <td>
                <code style="font-size:11.5px;word-break:break-word;">{{ e.modelVersion }}</code>
                <div v-if="e.promptVersion" style="font-size:11.5px;color:var(--muted);margin-top:2px;">
                  Prompt: {{ e.promptVersion }}
                </div>
              </td>
              <td class="num-cell">
                <div><b>{{ fmtMetric(parseMetrics(e.metricsJson).aspect?.microF1) }}</b></div>
                <small style="color:var(--muted);">Exact: {{ fmtMetric(parseMetrics(e.metricsJson).aspect?.exactMatch) }}</small>
              </td>
              <td class="num-cell">
                <div><b>{{ fmtMetric(parseMetrics(e.metricsJson).sentiment?.accuracy) }}</b></div>
                <small style="color:var(--muted);">F1: {{ fmtMetric(parseMetrics(e.metricsJson).sentiment?.macroF1) }}</small>
              </td>
              <td class="num-cell">
                <div><b>{{ e.avgLatencyMs }} ms</b></div>
                <small style="color:var(--muted);">{{ e.predictionCount }} mẫu • lỗi {{ fmtPct(e.errorRate) }}</small>
              </td>
              <td style="text-align:right;white-space:nowrap;">
                <button class="btn btn-sm btn-primary" @click="openPredictions(e.experimentID)">Xem dự đoán</button>
                <button
                  v-if="canManage"
                  class="btn btn-sm btn-danger"
                  style="margin-left:4px;"
                  @click="deleteExperiment(e)"
                >
                  Xóa
                </button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <PaginationBar
        v-model:page="expPage"
        v-model:pageSize="expPageSize"
        :total="experiments.length"
        :page-size-options="[10, 20, 50]"
        item-label="thử nghiệm"
      />
    </div>

    <!-- Modal xem dự đoán từng mẫu & phân tích lỗi -->
    <div v-if="detail" class="modal-backdrop" @click.self="detail = null">
      <div class="modal-box" style="max-width:980px;">
        <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap;margin-bottom:10px;">
          <h3 style="margin:0;">Dự đoán mẫu — {{ detail.name }}</h3>
          <div style="display:flex;gap:10px;align-items:center;">
            <label style="font-size:13px;cursor:pointer;">
              <input type="checkbox" v-model="onlyErrors" @change="openPredictions(detail.experimentID)" /> Chỉ hiện mẫu dự đoán sai
            </label>
            <button class="btn btn-sm" @click="detail = null">Đóng</button>
          </div>
        </div>

        <div v-if="detail.confusionMatrix?.totalMatchedPairs" style="margin-bottom:14px;">
          <div style="font-weight:700;font-size:13px;margin-bottom:6px;">
            Ma trận nhầm lẫn cảm xúc (Confusion Matrix — {{ detail.confusionMatrix.totalMatchedPairs }} cặp khớp khía cạnh):
          </div>
          <div class="table-wrap">
            <table class="compact-table">
              <thead>
                <tr>
                  <th>Thực tế \ Dự đoán</th>
                  <th v-for="lbl in detail.confusionMatrix.labels" :key="lbl" style="text-align:center;">{{ lbl }}</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="(lbl, rIdx) in detail.confusionMatrix.labels" :key="lbl">
                  <td><strong>{{ lbl }}</strong></td>
                  <td
                    v-for="(val, cIdx) in detail.confusionMatrix.matrix[rIdx]"
                    :key="cIdx"
                    class="cm-cell"
                    :class="rIdx === cIdx ? 'cm-diag' : (val > 0 ? 'cm-err' : 'cm-zero')"
                  >
                    {{ val }}
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <div class="table-wrap">
          <table class="compact-table">
            <thead>
              <tr>
                <th>Mẫu</th>
                <th>Nội dung đánh giá</th>
                <th>Nhãn thật (Ground Truth)</th>
                <th>Dự đoán (Predicted)</th>
                <th>Khớp</th>
                <th style="text-align:right;">Latency</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="p in pagedPredictions" :key="p.predictionID">
                <td><code>{{ p.sampleKey }}</code></td>
                <td>{{ p.reviewText }}</td>
                <td>
                  <span v-for="(x, i) in parseLabels(p.trueLabelsJson)" :key="i" class="badge badge-neu" style="margin:2px;">{{ x.aspect }}: {{ x.sentiment }}</span>
                  <span v-if="!parseLabels(p.trueLabelsJson).length" style="color:var(--muted);">[]</span>
                </td>
                <td>
                  <span v-for="(x, i) in parseLabels(p.predictedLabelsJson)" :key="i" class="badge badge-info" style="margin:2px;">{{ x.aspect }}: {{ x.sentiment }}</span>
                  <span v-if="!parseLabels(p.predictedLabelsJson).length" style="color:var(--muted);">[]</span>
                </td>
                <td>
                  <span class="badge" :class="p.isFullExactMatch ? 'badge-pos' : 'badge-neg'">
                    {{ p.isFullExactMatch ? 'Exact' : 'Sai lệch' }}
                  </span>
                </td>
                <td class="num-cell">{{ p.latencyMs ?? 0 }} ms</td>
              </tr>
            </tbody>
          </table>
        </div>

        <PaginationBar
          v-model:page="predPage"
          v-model:pageSize="predPageSize"
          :total="detail.predictions?.length || 0"
          :page-size-options="[15, 30, 50]"
          item-label="mẫu dự đoán"
        />
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed, onMounted, ref } from 'vue'
import api from '../services/api'
import { useAuthStore } from '../stores/auth'
import EChartBox from '../components/EChartBox.vue'
import PaginationBar from '../components/PaginationBar.vue'

const auth = useAuthStore()
const canManage = computed(() => auth.hasPermission('experiments.manage'))

const experiments = ref([])
const expPage = ref(1)
const expPageSize = ref(10)
const leftId = ref('')
const rightId = ref('')
const comparison = ref(null)
const detail = ref(null)
const predPage = ref(1)
const predPageSize = ref(15)
const onlyErrors = ref(false)
const notice = ref('')
const errorMsg = ref('')

const pagedExperiments = computed(() => {
  const start = (expPage.value - 1) * expPageSize.value
  return experiments.value.slice(start, start + expPageSize.value)
})

const pagedPredictions = computed(() => {
  const list = detail.value?.predictions || []
  const start = (predPage.value - 1) * predPageSize.value
  return list.slice(start, start + predPageSize.value)
})

function parseMetrics(str) {
  try { return JSON.parse(str || '{}') } catch { return {} }
}
function parseLabels(str) {
  try { return JSON.parse(str || '[]') } catch { return [] }
}
function fmtMetric(v) {
  return v === undefined || v === null ? '—' : Number(v).toFixed(4)
}
function fmtPct(v) {
  return v === undefined || v === null ? '0%' : `${Math.round(Number(v) * 100)}%`
}
function shortModel(m) {
  if (!m) return ''
  return m.length > 26 ? m.slice(0, 26) + '…' : m
}

async function load() {
  const { data } = await api.get('/experiments')
  experiments.value = data
  if (data.length >= 2) {
    if (!leftId.value || !data.some(e => e.experimentID === leftId.value)) {
      leftId.value = data.find(e => e.method === 'Baseline')?.experimentID || data[0].experimentID
    }
    if (!rightId.value || !data.some(e => e.experimentID === rightId.value)) {
      rightId.value = data.find(e => e.method === 'LLM')?.experimentID || data[1].experimentID
    }
    await runCompare()
  } else {
    comparison.value = null
  }
}

async function runCompare() {
  if (!leftId.value || !rightId.value) return
  const { data } = await api.get('/experiments/compare', { params: { leftId: leftId.value, rightId: rightId.value } })
  comparison.value = data
}

async function openPredictions(id) {
  const { data } = await api.get(`/experiments/${id}`, { params: { onlyErrors: onlyErrors.value } })
  detail.value = data
  predPage.value = 1
}

async function deleteExperiment(e) {
  if (!confirm(`Xóa bản ghi thử nghiệm "${e.name}" (${e.predictionCount} mẫu dự đoán)?`)) return
  notice.value = ''
  errorMsg.value = ''
  try {
    const { data } = await api.delete(`/experiments/${e.experimentID}`)
    notice.value = data.message || 'Đã xóa thử nghiệm.'
    if (leftId.value === e.experimentID) leftId.value = ''
    if (rightId.value === e.experimentID) rightId.value = ''
    await load()
  } catch (err) {
    errorMsg.value = err.response?.data?.message || 'Không thể xóa thử nghiệm.'
  }
}

const compareChartOption = computed(() => {
  if (!comparison.value) return {}
  const lm = parseMetrics(comparison.value.left.metricsJson)
  const rm = parseMetrics(comparison.value.right.metricsJson)
  return {
    tooltip: { trigger: 'axis' },
    legend: { bottom: 0 },
    grid: { left: 8, right: 12, top: 18, bottom: 42, containLabel: true },
    xAxis: {
      type: 'category',
      data: ['Aspect\nMicro-F1', 'Aspect\nMacro-F1', 'Exact\nMatch', 'Sent.\nAccuracy', 'Sent.\nMacro-F1'],
      axisLabel: { interval: 0, fontSize: 11.5 }
    },
    yAxis: { type: 'value', max: 1 },
    color: ['#1a2230', '#c59d5f'],
    series: [
      {
        name: `${comparison.value.left.method} (#${comparison.value.left.experimentID})`,
        type: 'bar',
        barMaxWidth: 28,
        data: [lm.aspect?.microF1, lm.aspect?.macroF1, lm.aspect?.exactMatch, lm.sentiment?.accuracy, lm.sentiment?.macroF1]
      },
      {
        name: `${comparison.value.right.method} (#${comparison.value.right.experimentID})`,
        type: 'bar',
        barMaxWidth: 28,
        data: [rm.aspect?.microF1, rm.aspect?.macroF1, rm.aspect?.exactMatch, rm.sentiment?.accuracy, rm.sentiment?.macroF1]
      }
    ]
  }
})

onMounted(load)
</script>

<style scoped>
.compare-bar {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto minmax(0, 1fr) auto;
  gap: 10px;
  align-items: center;
}

@media (max-width: 900px) {
  .compare-bar {
    grid-template-columns: 1fr;
  }
  .compare-vs {
    text-align: center;
  }
}

.compare-select {
  width: 100%;
  min-width: 0;
  text-overflow: ellipsis;
}

.compare-vs {
  font-weight: 800;
  font-size: 12px;
  letter-spacing: 0.08em;
  color: var(--primary);
  padding: 0 4px;
}

.compact-table th,
.compact-table td {
  padding: 9px 10px;
  font-size: 13px;
}

.th-sub {
  display: block;
  font-weight: 500;
  font-size: 11px;
  color: var(--muted);
  text-transform: none;
  margin-top: 2px;
}

.num-cell {
  text-align: right;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.cm-cell {
  text-align: center;
  font-variant-numeric: tabular-nums;
}

.cm-diag {
  background: #eaf5f1;
  font-weight: 800;
  color: #1f6f5b;
}

.cm-err {
  background: #fdf2f3;
  color: #9f2b3a;
}

.cm-zero {
  color: var(--muted);
}
</style>
