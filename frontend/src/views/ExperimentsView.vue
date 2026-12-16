<template>
  <div>
    <div class="page-header">
      <div>
        <h2>Mô hình &amp; Thử nghiệm AI (Baseline vs LLM)</h2>
        <p class="page-subtitle">Theo dõi kết quả đánh giá định lượng, so sánh hai phương pháp và phân tích lỗi trên dự đoán từng mẫu</p>
      </div>
    </div>

    <div class="alert alert-info">
      <strong>Quy trình thử nghiệm (Module 7):</strong> Việc huấn luyện và đánh giá mô hình được tách sang script CLI độc lập
      (<code>ai-service/scripts/train_baseline.py</code> và <code>ai-service/scripts/run_experiment.py</code>) để tránh treo web server;
      kết quả metric và <b>dự đoán chi tiết từng mẫu (ExperimentPredictions)</b> được lưu vào CSDL để đối chiếu tại đây.
    </div>

    <div class="card">
      <div class="toolbar">
        <strong style="margin-right:8px;">So sánh 2 thử nghiệm:</strong>
        <select v-model="leftId" class="select">
          <option v-for="e in experiments" :key="e.experimentID" :value="e.experimentID">[{{ e.method }}] {{ e.name }}</option>
        </select>
        <span>vs</span>
        <select v-model="rightId" class="select">
          <option v-for="e in experiments" :key="e.experimentID" :value="e.experimentID">[{{ e.method }}] {{ e.name }}</option>
        </select>
        <button class="btn btn-primary" :disabled="!leftId || !rightId" @click="runCompare">So sánh</button>
      </div>

      <div v-if="comparison" class="grid-2" style="margin-top:12px;">
        <div>
          <EChartBox :option="compareChartOption" height="270px" />
        </div>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Chỉ số</th>
                <th>{{ comparison.left.method }} ({{ comparison.left.modelVersion }})</th>
                <th>{{ comparison.right.method }} ({{ comparison.right.modelVersion }})</th>
              </tr>
            </thead>
            <tbody>
              <tr><td>Aspect Micro-F1</td><td><b>{{ parseMetrics(comparison.left.metricsJson).aspect?.microF1 }}</b></td><td><b>{{ parseMetrics(comparison.right.metricsJson).aspect?.microF1 }}</b></td></tr>
              <tr><td>Aspect Macro-F1</td><td>{{ parseMetrics(comparison.left.metricsJson).aspect?.macroF1 }}</td><td>{{ parseMetrics(comparison.right.metricsJson).aspect?.macroF1 }}</td></tr>
              <tr><td>Aspect Exact Match</td><td>{{ parseMetrics(comparison.left.metricsJson).aspect?.exactMatch }}</td><td>{{ parseMetrics(comparison.right.metricsJson).aspect?.exactMatch }}</td></tr>
              <tr><td>Sentiment Accuracy</td><td><b>{{ parseMetrics(comparison.left.metricsJson).sentiment?.accuracy }}</b></td><td><b>{{ parseMetrics(comparison.right.metricsJson).sentiment?.accuracy }}</b></td></tr>
              <tr><td>Sentiment Macro-F1</td><td>{{ parseMetrics(comparison.left.metricsJson).sentiment?.macroF1 }}</td><td>{{ parseMetrics(comparison.right.metricsJson).sentiment?.macroF1 }}</td></tr>
              <tr><td>Thời gian suy luận TB (ms)</td><td>{{ comparison.left.avgLatencyMs }} ms</td><td>{{ comparison.right.avgLatencyMs }} ms</td></tr>
              <tr><td>Chi phí API ước tính ($)</td><td>${{ comparison.left.totalApiCost ?? 0 }}</td><td>${{ comparison.right.totalApiCost ?? 0 }}</td></tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Ma trận nhầm lẫn cảm xúc (Confusion Matrix 3x3 — Module 8.2) -->
      <div v-if="comparison && (comparison.left.confusionMatrix?.totalMatchedPairs || comparison.right.confusionMatrix?.totalMatchedPairs)" class="grid-2" style="margin-top:16px;padding-top:14px;border-top:1px solid var(--border);">
        <div v-for="side in [comparison.left, comparison.right]" :key="side.experimentID">
          <h4 class="card-title" style="margin-bottom:8px;">
            Confusion Matrix — {{ side.method }} <small style="color:var(--muted);">({{ side.confusionMatrix?.totalMatchedPairs || 0 }} cặp khớp khía cạnh)</small>
          </h4>
          <div class="table-wrap">
            <table>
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
                    style="text-align:center;font-variant-numeric:tabular-nums;"
                    :style="rIdx === cIdx ? 'background:#eaf5f1;font-weight:800;color:#1f6f5b;' : (val > 0 ? 'background:#fdf2f3;color:#9f2b3a;' : 'color:var(--muted);')"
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

    <div class="card">
      <h3 class="card-title">Danh sách thử nghiệm đã lưu</h3>
      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Tên thử nghiệm</th>
              <th>Phương pháp</th>
              <th>Model / Prompt</th>
              <th>Dataset / Split</th>
              <th>Aspect Micro-F1</th>
              <th>Sentiment Acc</th>
              <th>Latency TB</th>
              <th>Dự đoán đã lưu</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="e in pagedExperiments" :key="e.experimentID">
              <td><strong>{{ e.name }}</strong></td>
              <td><span class="badge" :class="e.method === 'LLM' ? 'badge-info' : 'badge-neu'">{{ e.method }}</span></td>
              <td><code>{{ e.modelVersion }}</code><div v-if="e.promptVersion"><small>{{ e.promptVersion }}</small></div></td>
              <td>{{ e.datasetVersion }} ({{ e.splitName }})</td>
              <td><b>{{ parseMetrics(e.metricsJson).aspect?.microF1 }}</b></td>
              <td><b>{{ parseMetrics(e.metricsJson).sentiment?.accuracy }}</b></td>
              <td>{{ e.avgLatencyMs }} ms</td>
              <td>{{ e.predictionCount }} mẫu</td>
              <td><button class="btn btn-sm btn-primary" @click="openPredictions(e.experimentID)">Xem dự đoán</button></td>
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
      <div class="modal-box" style="max-width:960px;">
        <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:10px;">
          <h3 style="margin:0;">Dự đoán mẫu — {{ detail.name }}</h3>
          <div style="display:flex;gap:8px;align-items:center;">
            <label style="font-size:13px;"><input type="checkbox" v-model="onlyErrors" @change="openPredictions(detail.experimentID)" /> Chỉ hiện mẫu dự đoán sai</label>
            <button class="btn btn-sm" @click="detail = null">Đóng</button>
          </div>
        </div>

        <div v-if="detail.confusionMatrix?.totalMatchedPairs" style="margin-bottom:14px;">
          <div style="font-weight:700;font-size:13px;margin-bottom:6px;">
            Ma trận nhầm lẫn cảm xúc (Confusion Matrix — {{ detail.confusionMatrix.totalMatchedPairs }} cặp khớp khía cạnh):
          </div>
          <div class="table-wrap">
            <table>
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
                    style="text-align:center;font-variant-numeric:tabular-nums;"
                    :style="rIdx === cIdx ? 'background:#eaf5f1;font-weight:800;color:#1f6f5b;' : (val > 0 ? 'background:#fdf2f3;color:#9f2b3a;' : 'color:var(--muted);')"
                  >
                    {{ val }}
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Mẫu</th>
                <th>Nội dung đánh giá</th>
                <th>Nhãn thật (Ground Truth)</th>
                <th>Dự đoán (Predicted)</th>
                <th>Khớp</th>
                <th>Latency</th>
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
                <td>{{ p.latencyMs ?? 0 }} ms</td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Ma trận nhầm lẫn cảm xúc (Confusion Matrix 3x3 — Module 8.2) -->
      <div v-if="comparison && (comparison.left.confusionMatrix?.totalMatchedPairs || comparison.right.confusionMatrix?.totalMatchedPairs)" class="grid-2" style="margin-top:16px;padding-top:14px;border-top:1px solid var(--border);">
        <div v-for="side in [comparison.left, comparison.right]" :key="side.experimentID">
          <h4 class="card-title" style="margin-bottom:8px;">
            Confusion Matrix — {{ side.method }} <small style="color:var(--muted);">({{ side.confusionMatrix?.totalMatchedPairs || 0 }} cặp khớp khía cạnh)</small>
          </h4>
          <div class="table-wrap">
            <table>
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
                    style="text-align:center;font-variant-numeric:tabular-nums;"
                    :style="rIdx === cIdx ? 'background:#eaf5f1;font-weight:800;color:#1f6f5b;' : (val > 0 ? 'background:#fdf2f3;color:#9f2b3a;' : 'color:var(--muted);')"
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
  </div>
</template>

<script setup>
import { computed, onMounted, ref } from 'vue'
import api from '../services/api'
import EChartBox from '../components/EChartBox.vue'
import PaginationBar from '../components/PaginationBar.vue'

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

async function load() {
  const { data } = await api.get('/experiments')
  experiments.value = data
  if (data.length >= 2) {
    leftId.value = data.find(e => e.method === 'Baseline')?.experimentID || data[0].experimentID
    rightId.value = data.find(e => e.method === 'LLM')?.experimentID || data[1].experimentID
    await runCompare()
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

const compareChartOption = computed(() => {
  if (!comparison.value) return {}
  const lm = parseMetrics(comparison.value.left.metricsJson)
  const rm = parseMetrics(comparison.value.right.metricsJson)
  return {
    tooltip: { trigger: 'axis' },
    legend: { bottom: 0 },
    grid: { left: 10, right: 16, top: 14, bottom: 36, containLabel: true },
    xAxis: { type: 'category', data: ['Aspect Micro-F1', 'Aspect Macro-F1', 'Exact Match', 'Sent Accuracy', 'Sent Macro-F1'] },
    yAxis: { type: 'value', max: 1 },
    color: ['#1a2230', '#c59d5f'],
    series: [
      {
        name: comparison.value.left.method,
        type: 'bar',
        data: [lm.aspect?.microF1, lm.aspect?.macroF1, lm.aspect?.exactMatch, lm.sentiment?.accuracy, lm.sentiment?.macroF1]
      },
      {
        name: comparison.value.right.method,
        type: 'bar',
        data: [rm.aspect?.microF1, rm.aspect?.macroF1, rm.aspect?.exactMatch, rm.sentiment?.accuracy, rm.sentiment?.macroF1]
      }
    ]
  }
})

onMounted(load)
</script>
