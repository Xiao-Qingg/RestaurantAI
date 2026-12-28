<template>
  <div>
    <div class="page-header">
      <div>
        <h2>Kiểm tra &amp; Hiệu chỉnh kết quả AI</h2>
        <p class="page-subtitle">Đối chiếu dự đoán gốc AI với Nhãn hiệu lực — hỗ trợ thêm, sửa, gỡ nhãn và xác nhận hàng loạt</p>
      </div>
    </div>

    <div v-if="notice" class="alert alert-success">{{ notice }}</div>
    <div v-if="errorMsg" class="alert alert-error">{{ errorMsg }}</div>

    <div class="card">
      <div class="toolbar">
        <select v-model="filters.reviewStatus" class="select" @change="applyFilters">
          <option value="PendingReview">Chờ duyệt (PendingReview)</option>
          <option value="Confirmed">Đã xác nhận (Confirmed)</option>
          <option value="Corrected">Đã hiệu chỉnh (Corrected)</option>
          <option value="All">Tất cả trạng thái</option>
        </select>
        <select v-model="filters.method" class="select" @change="applyFilters">
          <option value="">Tất cả phương pháp</option>
          <option value="Baseline">Baseline</option>
          <option value="LLM">LLM</option>
        </select>
        <button class="btn" @click="loadQueue">Làm mới</button>
        <button
          class="btn btn-success"
          style="margin-left:auto;"
          :disabled="!selectedAnalysisIds.length"
          @click="bulkConfirm"
        >
          ✅ Xác nhận hàng loạt ({{ selectedAnalysisIds.length }})
        </button>
      </div>

      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th style="width:32px;"><input type="checkbox" :checked="allSelected" @change="toggleAll" /></th>
              <th>Nội dung đánh giá</th>
              <th style="width:88px;">Phương pháp</th>
              <th style="width:108px;">Trạng thái duyệt</th>
              <th style="width:200px;">Nhãn hiệu lực hiện tại</th>
              <th style="width:118px;text-align:right;">Thao tác</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="item in queue" :key="item.analysisId">
              <td><input type="checkbox" :value="item.analysisId" v-model="selectedAnalysisIds" /></td>
              <td>{{ item.reviewText }}</td>
              <td><span class="badge badge-info">{{ item.method }}</span></td>
              <td>
                <span class="badge" :class="item.reviewStatus === 'PendingReview' ? 'badge-warn' : 'badge-pos'">
                  {{ formatReviewStatus(item.reviewStatus) }}
                </span>
              </td>
              <td>
                <div style="display:flex;flex-wrap:wrap;gap:4px;">
                  <span v-for="lbl in item.effectiveLabels" :key="lbl.effectiveLabelID" class="badge" :class="sentBadge(lbl.sentimentCode)" style="white-space:normal;line-height:1.25;">
                    {{ lbl.aspectName }}: {{ lbl.sentimentCode }}
                    <small v-if="lbl.originType !== 'AIOriginal'">({{ lbl.originType === 'ManagerAdded' ? '+' : 'sửa' }})</small>
                  </span>
                  <span v-if="!item.effectiveLabels.length" style="color:var(--muted);">Không có nhãn</span>
                </div>
              </td>
              <td style="text-align:right;">
                <button class="btn btn-sm btn-primary" style="white-space:normal;line-height:1.25;" @click="openEditor(item.analysisId)">Duyệt /<br />Hiệu chỉnh</button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <PaginationBar
        v-model:page="page"
        v-model:pageSize="pageSize"
        :total="totalQueue"
        :page-size-options="[10, 15, 30, 50]"
        item-label="kết quả AI"
        @change="loadQueue"
      />
    </div>

    <!-- Modal Hiệu chỉnh chi tiết -->
    <div v-if="active" class="modal-backdrop" @click.self="active = null">
      <div class="modal-box" style="max-width:900px;">
        <div style="display:flex;justify-content:space-between;align-items:center;">
          <h3 style="margin:0;">Hiệu chỉnh kết quả AI #{{ active.analysisID }} ({{ active.method }})</h3>
          <div style="display:flex;gap:8px;">
            <button class="btn btn-success btn-sm" @click="confirmSingle">✅ Xác nhận kết quả</button>
            <button class="btn btn-sm" @click="active = null">Đóng</button>
          </div>
        </div>

        <div v-if="modalError" class="alert alert-error" style="margin-top:10px;margin-bottom:0;">{{ modalError }}</div>

        <p style="background:var(--bg-elevated);padding:14px 16px;border-radius:var(--r-md);border:1px solid var(--line);margin:10px 0 14px;color:var(--ink-900);">
          <strong>{{ active.restaurantName }}:</strong> {{ active.reviewText }}
        </p>

        <!-- So sánh các lần chạy AI của đánh giá này (REVAI02) -->
        <div v-if="active.allAnalyses && active.allAnalyses.length > 1" class="card" style="margin-bottom:14px;padding:12px 14px;background:#faf8f4;">
          <h4 class="card-title" style="margin:0 0 8px;">So sánh các lần chạy AI (Baseline vs LLM — {{ active.allAnalyses.length }} lần chạy)</h4>
          <div class="table-wrap">
            <table>
              <thead>
                <tr><th>Lần chạy</th><th>Phương pháp / Model</th><th>Trạng thái</th><th>Dự đoán AI</th><th>Thao tác</th></tr>
              </thead>
              <tbody>
                <tr v-for="run in active.allAnalyses" :key="run.analysisID">
                  <td>
                    <code>#{{ run.analysisID }}</code>
                    <span v-if="run.isOfficial" class="badge badge-pos" style="margin-left:4px;">Chính thức</span>
                    <span v-if="run.isOutdated" class="badge badge-warn" style="margin-left:4px;">Outdated</span>
                  </td>
                  <td><b>{{ run.method }}</b> <small style="color:var(--muted);">({{ run.modelVersion }})</small></td>
                  <td>{{ run.status }} <small style="color:var(--muted);">({{ run.latencyMs ?? 0 }} ms)</small></td>
                  <td>
                    <span v-for="(it, idx) in run.items" :key="idx" class="badge" :class="sentBadge(it.sentimentCode)" style="margin:2px;">
                      {{ it.aspectName }}: {{ it.sentimentCode }}
                    </span>
                    <span v-if="!run.items.length" style="color:var(--muted);">Không có nhãn</span>
                  </td>
                  <td>
                    <button
                      v-if="!run.isOfficial && !run.isOutdated && (run.status === 'Completed' || run.status === 'CompletedEmpty')"
                      class="btn btn-sm"
                      @click="switchOfficialRun(run.analysisID)"
                    >
                      Chọn làm chính thức
                    </button>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <div class="grid-2">
          <!-- Cột trái: Dự đoán gốc AI (không bao giờ bị ghi đè) -->
          <div class="card" style="margin-bottom:0;">
            <h4 class="card-title">1. Dự đoán gốc của AI (Bất biến)</h4>
            <p v-if="!active.aiOriginalItems.length" style="color:var(--muted);">AI không phát hiện khía cạnh nào.</p>
            <div v-for="it in active.aiOriginalItems" :key="it.analysisItemID" style="padding:8px;border:1px solid var(--border);border-radius:7px;margin-bottom:8px;">
              <span class="badge" :class="sentBadge(it.sentimentCode)">{{ it.aspectName }} — {{ it.sentimentCode }}</span>
              <small v-if="it.confidence" style="margin-left:6px;color:var(--muted);">Tin cậy: {{ Math.round(it.confidence * 100) }}%</small>
              <div style="font-size:12px;color:var(--muted);margin-top:4px;">{{ it.evidenceText }}</div>
            </div>
          </div>

          <!-- Cột phải: Nhãn hiệu lực (Thêm / Sửa / Gỡ) -->
          <div class="card" style="margin-bottom:0;">
            <h4 class="card-title">2. Nhãn hiệu lực (Dùng cho Thống kê)</h4>
            <div v-for="lbl in active.effectiveLabels.filter(e => !e.isRemoved)" :key="lbl.effectiveLabelID" style="display:flex;gap:6px;align-items:center;margin-bottom:8px;flex-wrap:wrap;">
              <select v-model="lbl.aspectID" class="select" style="flex:1;">
                <option v-for="a in aspects" :key="a.aspectID" :value="a.aspectID">{{ a.aspectName }}</option>
              </select>
              <select v-model="lbl.sentimentCode" class="select">
                <option value="Positive">Positive</option>
                <option value="Neutral">Neutral</option>
                <option value="Negative">Negative</option>
              </select>
              <button class="btn btn-sm btn-primary" @click="modifyLabel(lbl)">Lưu</button>
              <button class="btn btn-sm btn-danger" @click="removeLabel(lbl.effectiveLabelID)">Gỡ</button>
            </div>

            <div style="border-top:1px dashed var(--border);padding-top:10px;margin-top:10px;">
              <div style="font-weight:600;font-size:12.5px;margin-bottom:6px;">+ Thêm nhãn khía cạnh mới (AI bỏ sót):</div>
              <div style="display:flex;gap:6px;flex-wrap:wrap;">
                <select v-model="newLabel.aspectID" class="select" style="flex:1;">
                  <option v-for="a in aspects" :key="a.aspectID" :value="a.aspectID">{{ a.aspectName }}</option>
                </select>
                <select v-model="newLabel.sentimentCode" class="select">
                  <option value="Positive">Positive</option>
                  <option value="Neutral">Neutral</option>
                  <option value="Negative">Negative</option>
                </select>
                <button class="btn btn-sm btn-success" @click="addLabel">+ Thêm</button>
              </div>
            </div>
          </div>
        </div>

        <!-- Lịch sử hiệu chỉnh -->
        <div class="card" style="margin-top:14px;margin-bottom:0;">
          <h4 class="card-title">Lịch sử duyệt &amp; hiệu chỉnh (Audit Trail)</h4>
          <div v-if="!active.history.length" style="color:var(--muted);font-size:13px;">Chưa có thao tác hiệu chỉnh nào.</div>
          <table v-else>
            <thead>
              <tr><th>Thời gian</th><th>Người thực hiện</th><th>Hành động</th><th>Trước → Sau</th><th>Ghi chú</th></tr>
            </thead>
            <tbody>
              <tr v-for="h in active.history" :key="h.correctionID">
                <td>{{ new Date(h.correctedAt).toLocaleString('vi-VN') }}</td>
                <td>{{ h.correctedByName }}</td>
                <td><span class="badge badge-info">{{ formatActionType(h.actionType) }}</span></td>
                <td>
                  <span v-if="h.originalAspectName">{{ h.originalAspectName }} ({{ h.originalSentimentCode }})</span>
                  <span v-if="h.originalAspectName && h.newAspectName"> → </span>
                  <span v-if="h.newAspectName"><b>{{ h.newAspectName }} ({{ h.newSentimentCode }})</b></span>
                </td>
                <td>{{ h.note || '—' }}</td>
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
import PaginationBar from '../components/PaginationBar.vue'

const queue = ref([])
const totalQueue = ref(0)
const page = ref(1)
const pageSize = ref(15)
const aspects = ref([])
const selectedAnalysisIds = ref([])
const active = ref(null)
const notice = ref('')
const errorMsg = ref('')
const modalError = ref('')

const filters = reactive({ reviewStatus: 'PendingReview', method: '' })
const newLabel = reactive({ aspectID: '', sentimentCode: 'Positive' })

const allSelected = computed(() => queue.value.length > 0 && selectedAnalysisIds.value.length === queue.value.length)

function toggleAll(e) {
  selectedAnalysisIds.value = e.target.checked ? queue.value.map(i => i.analysisId) : []
}

function sentBadge(s) {
  if (s === 'Positive') return 'badge-pos'
  if (s === 'Negative') return 'badge-neg'
  return 'badge-neu'
}

function formatReviewStatus(st) {
  const map = { PendingReview: 'Chờ duyệt', Confirmed: 'Đã xác nhận', Corrected: 'Đã hiệu chỉnh', NotApplicable: 'Chưa áp dụng' }
  return map[st] || st
}

function formatActionType(act) {
  const map = { Confirm: 'Xác nhận', BulkConfirm: 'Xác nhận hàng loạt', AddLabel: 'Thêm nhãn', ModifyLabel: 'Sửa nhãn', RemoveLabel: 'Gỡ nhãn' }
  return map[act] || act
}

async function loadAspects() {
  const { data } = await api.get('/config/aspects', { params: { onlyActive: true } })
  aspects.value = data
  if (data.length) newLabel.aspectID = data[0].aspectID
}

async function applyFilters() {
  page.value = 1
  await loadQueue()
}

async function loadQueue() {
  const params = { reviewStatus: filters.reviewStatus, page: page.value, pageSize: pageSize.value }
  if (filters.method) params.method = filters.method
  const { data } = await api.get('/corrections/queue', { params })
  queue.value = data.items
  totalQueue.value = data.total ?? data.items.length
  selectedAnalysisIds.value = []
}

async function switchOfficialRun(analysisId) {
  modalError.value = ''
  errorMsg.value = ''
  try {
    const { data } = await api.post(`/analyses/${analysisId}/set-official`)
    notice.value = data.message
    await openEditor(analysisId)
    await loadQueue()
  } catch (err) {
    modalError.value = err.response?.data?.message || 'Không thể đổi bản phân tích chính thức.'
  }
}

async function openEditor(analysisId) {
  modalError.value = ''
  const { data } = await api.get(`/corrections/${analysisId}`)
  active.value = data
}

async function confirmSingle() {
  modalError.value = ''
  try {
    await api.post(`/corrections/${active.value.analysisID}/confirm`, { note: 'Xác nhận trên giao diện duyệt' })
    notice.value = 'Đã xác nhận kết quả.'
    await openEditor(active.value.analysisID)
    await loadQueue()
  } catch (err) {
    modalError.value = err.response?.data?.message || 'Không thể xác nhận kết quả.'
  }
}

async function bulkConfirm() {
  errorMsg.value = ''
  try {
    const { data } = await api.post('/corrections/bulk-confirm', {
      analysisIds: selectedAnalysisIds.value,
      note: 'Xác nhận hàng loạt'
    })
    notice.value = data.message
    await loadQueue()
  } catch (err) {
    errorMsg.value = err.response?.data?.message || 'Không thể xác nhận hàng loạt.'
  }
}

async function addLabel() {
  modalError.value = ''
  try {
    await api.post(`/corrections/${active.value.analysisID}/labels`, {
      aspectID: Number(newLabel.aspectID),
      sentimentCode: newLabel.sentimentCode,
      note: 'Thêm nhãn AI bỏ sót'
    })
    notice.value = 'Đã thêm nhãn hiệu lực mới.'
    await openEditor(active.value.analysisID)
    await loadQueue()
  } catch (err) {
    modalError.value = err.response?.data?.message || 'Không thể thêm nhãn hiệu lực.'
  }
}

async function modifyLabel(lbl) {
  modalError.value = ''
  try {
    await api.put(`/corrections/labels/${lbl.effectiveLabelID}`, {
      aspectID: Number(lbl.aspectID),
      sentimentCode: lbl.sentimentCode,
      note: 'Hiệu chỉnh khía cạnh/cảm xúc'
    })
    notice.value = 'Đã cập nhật nhãn hiệu lực.'
    await openEditor(active.value.analysisID)
    await loadQueue()
  } catch (err) {
    modalError.value = err.response?.data?.message || 'Không thể cập nhật nhãn hiệu lực.'
    await openEditor(active.value.analysisID)
  }
}

async function removeLabel(id) {
  modalError.value = ''
  try {
    await api.delete(`/corrections/labels/${id}`, { data: { note: 'Gỡ nhãn AI dự đoán thừa' } })
    notice.value = 'Đã gỡ nhãn khỏi tập nhãn hiệu lực (dự đoán gốc vẫn được bảo toàn).'
    await openEditor(active.value.analysisID)
    await loadQueue()
  } catch (err) {
    modalError.value = err.response?.data?.message || 'Không thể gỡ nhãn hiệu lực.'
  }
}

onMounted(async () => {
  await loadAspects()
  await loadQueue()
})
</script>
