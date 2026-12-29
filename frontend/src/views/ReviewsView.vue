<template>
  <div>
    <div class="page-header">
      <div>
        <h2>{{ isAiMode ? 'Phân tích AI (ABSA)' : 'Quản lý Đánh giá' }}</h2>
        <p class="page-subtitle">
          {{ isAiMode
            ? 'Chạy mô hình Baseline / LLM đơn lẻ hoặc hàng loạt, tách câu và chọn kết quả chính thức'
            : 'Thêm mới, import CSV chống trùng, chỉnh sửa, ẩn/khôi phục và phản hồi đánh giá của khách hàng' }}
        </p>
      </div>
      <div v-if="!isAiMode" style="display:flex;gap:8px;">
        <button class="btn" @click="showImport = true">Import CSV</button>
        <button class="btn btn-primary" @click="openCreate">+ Thêm đánh giá</button>
      </div>
      <div v-else style="display:flex;gap:8px;">
        <router-link to="/reviews" class="btn">← Quản lý Đánh giá</router-link>
        <router-link to="/corrections" class="btn btn-primary">Kiểm duyệt nhãn →</router-link>
      </div>
    </div>

    <div v-if="notice" class="alert alert-success">{{ notice }}</div>
    <div v-if="errorMsg" class="alert alert-error">{{ errorMsg }}</div>

    <div class="card">
      <div class="toolbar">
        <input v-model="filters.search" class="input" placeholder="Tìm theo nội dung..." style="min-width:200px;" @keyup.enter="applyFilters" />
        <select v-if="!isAiMode" v-model="filters.dataOrigin" class="select" @change="applyFilters">
          <option value="">Tất cả loại dữ liệu</option>
          <option value="Operational">Operational (Vận hành)</option>
          <option value="ResearchDataset">ResearchDataset (Nghiên cứu)</option>
        </select>
        <select v-if="isAiMode" v-model="filters.analysisStatus" class="select" @change="applyFilters">
          <option value="">Trạng thái phân tích</option>
          <option value="NotAnalyzed">Chưa phân tích</option>
          <option value="Analyzed">Đã phân tích</option>
          <option value="AnalyzedEmpty">Kết quả rỗng (No Aspect)</option>
          <option value="NeedsReanalysis">Cần phân tích lại (đã sửa)</option>
          <option value="Failed">Lỗi phân tích</option>
        </select>
        <select v-if="isAiMode" v-model="filters.aspectCode" class="select" @change="applyFilters">
          <option value="">Lọc theo khía cạnh</option>
          <option v-for="a in aspects" :key="a.aspectID" :value="a.aspectCode">{{ a.aspectName }}</option>
        </select>
        <select v-if="isAiMode" v-model="filters.sentiment" class="select" @change="applyFilters">
          <option value="">Lọc theo cảm xúc</option>
          <option value="Positive">Positive</option>
          <option value="Neutral">Neutral</option>
          <option value="Negative">Negative</option>
        </select>
        <label v-if="!isAiMode" style="display:inline-flex;align-items:center;gap:5px;font-size:13px;cursor:pointer;">
          <input type="checkbox" v-model="filters.onlyUnreplied" @change="applyFilters" /> Chưa phản hồi
        </label>
        <label style="display:inline-flex;align-items:center;gap:5px;font-size:13px;cursor:pointer;">
          <input type="checkbox" v-model="filters.includeHidden" @change="applyFilters" /> Hiện đã ẩn
        </label>
        <button class="btn" @click="applyFilters">Lọc</button>
      </div>

      <div v-if="isAiMode" class="toolbar" style="padding-top:8px;border-top:1px solid var(--border);">
        <span style="font-weight:600;">Đã chọn: {{ selectedIds.length }} đánh giá</span>
        <select v-model="batchMethod" class="select">
          <option value="Baseline">Phương pháp: Baseline (TF-IDF + LR)</option>
          <option value="LLM">Phương pháp: LLM / API</option>
        </select>
        <button class="btn btn-primary btn-sm" :disabled="!selectedIds.length || analyzing" @click="runBatchAnalyze">
          {{ analyzing ? 'Đang phân tích...' : 'Phân tích AI hàng loạt' }}
        </button>
      </div>

      <div class="table-wrap">
        <table class="reviews-table">
          <thead>
            <tr>
              <th v-if="isAiMode" style="width:32px;"><input type="checkbox" :checked="allSelected" @change="toggleAll" /></th>
              <th v-if="!isAiMode" style="width:110px;">Nguồn</th>
              <th>Nội dung đánh giá</th>
              <th style="width:110px;">Ngày</th>
              <th v-if="!isAiMode" style="width:130px;">Phản hồi / Trạng thái</th>
              <th v-if="isAiMode" style="width:135px;">Trạng thái AI</th>
              <th v-if="isAiMode" style="width:220px;">Nhãn hiệu lực</th>
              <th style="text-align:right;width:128px;">Thao tác</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="r in reviews" :key="r.reviewID">
              <td v-if="isAiMode"><input type="checkbox" :value="r.reviewID" v-model="selectedIds" /></td>
              <td v-if="!isAiMode">
                <span class="badge badge-info">{{ formatDataOrigin(r.dataOrigin) }}</span>
                <div><small style="color:var(--muted);">{{ r.source }}</small></div>
              </td>
              <td>
                <div>
                  <span v-if="r.rating" style="color:var(--amber);font-weight:700;margin-right:6px;">{{ r.rating }}★</span>
                  {{ r.reviewText }}
                </div>
                <small v-if="r.contentVersion > 1" style="color:var(--warning);margin-right:8px;">Đã sửa nội dung (v{{ r.contentVersion }})</small>
                <small v-if="r.replyCount > 0 && isAiMode" style="color:var(--success);font-weight:600;">Đã phản hồi ({{ r.replyCount }})</small>
              </td>
              <td style="white-space:nowrap;font-size:12.5px;">{{ formatDate(r.reviewDate) }}</td>
              <td v-if="!isAiMode">
                <div>
                  <span v-if="r.replyCount > 0" class="badge badge-pos">Đã phản hồi ({{ r.replyCount }})</span>
                  <span v-else class="badge badge-warn">Chưa phản hồi</span>
                </div>
                <div v-if="r.recordStatus === 'Hidden'" style="margin-top:4px;"><span class="badge badge-neg">Đã ẩn</span></div>
              </td>
              <td v-if="isAiMode">
                <div><span class="badge" :class="analysisBadge(r.analysisStatus)">{{ formatAnalysisStatus(r.analysisStatus) }}</span></div>
                <div style="margin-top:4px;"><span class="badge badge-neu">{{ formatReviewStatus(r.reviewStatus) }}</span></div>
                <small v-if="r.officialMethod" style="color:var(--muted);">Chính thức: {{ r.officialMethod }}</small>
              </td>
              <td v-if="isAiMode">
                <div v-if="!r.effectiveLabels.length" style="color:var(--muted);font-size:12.5px;">—</div>
                <div v-else style="display:flex;flex-wrap:wrap;gap:4px;">
                  <span v-for="lbl in r.effectiveLabels" :key="lbl.effectiveLabelID" class="badge" :class="sentBadge(lbl.sentimentCode)" style="white-space:normal;line-height:1.25;">
                    {{ lbl.aspectName }}: {{ lbl.sentimentCode }}
                  </span>
                </div>
              </td>
              <td style="text-align:right;">
                <div style="display:flex;flex-direction:column;gap:4px;align-items:flex-end;">
                  <button v-if="isAiMode" class="btn btn-sm btn-primary" style="width:100%;max-width:116px;" @click="openDetail(r.reviewID)">Phân tích AI</button>
                  <template v-else>
                    <button class="btn btn-sm btn-primary" style="width:100%;max-width:116px;" @click="openDetail(r.reviewID)">Xem / Phản hồi</button>
                    <div style="display:flex;gap:4px;">
                      <button class="btn btn-sm" @click="openEdit(r)">Sửa</button>
                      <button class="btn btn-sm" @click="toggleHide(r)">
                        {{ r.recordStatus === 'Hidden' ? 'Khôi phục' : 'Ẩn' }}
                      </button>
                    </div>
                  </template>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <PaginationBar
        v-model:page="page"
        v-model:pageSize="pageSize"
        :total="totalReviews"
        :page-size-options="[10, 15, 30, 50]"
        item-label="đánh giá"
        @change="loadReviews"
      />
    </div>

    <!-- Modal Thêm / Sửa đánh giá -->
    <div v-if="showForm" class="modal-backdrop" @click.self="showForm = false">
      <div class="modal-box" style="max-width:560px;">
        <h3 style="margin-top:0;">{{ editingReview ? 'Sửa nội dung đánh giá' : 'Thêm đánh giá mới' }}</h3>
        <div v-if="editingReview && editingReview.officialAnalysisID" class="alert alert-warn">
          Lưu ý: Nếu thay đổi nội dung đánh giá sau khi đã phân tích, hệ thống sẽ đánh dấu bản phân tích cũ là <b>Outdated</b> và chuyển trạng thái sang <b>NeedsReanalysis</b>.
        </div>
        <div class="form-group">
          <label>Nội dung đánh giá</label>
          <textarea v-model="form.reviewText" class="textarea" placeholder="Nhập nội dung đánh giá khách hàng..."></textarea>
        </div>
        <div class="grid-2">
          <div class="form-group">
            <label>Ngày đánh giá</label>
            <input v-model="form.reviewDate" type="date" class="input" style="width:100%;" />
          </div>
          <div class="form-group">
            <label>Nguồn</label>
            <input v-model="form.source" class="input" style="width:100%;" placeholder="Manual / GoogleMaps / Foody" />
          </div>
        </div>
        <div v-if="!editingReview" class="grid-2">
          <div class="form-group">
            <label>Loại dữ liệu</label>
            <select v-model="form.dataOrigin" class="select" style="width:100%;">
              <option value="Operational">Operational (Vận hành)</option>
              <option value="ResearchDataset">ResearchDataset (Nghiên cứu)</option>
            </select>
          </div>
          <div class="form-group">
            <label>Mã định danh ngoài (ExternalReviewKey - tùy chọn)</label>
            <input v-model="form.externalReviewKey" class="input" style="width:100%;" placeholder="Dùng chống trùng khi import" />
          </div>
        </div>
        <div style="display:flex;justify-content:flex-end;gap:8px;margin-top:12px;">
          <button class="btn" @click="showForm = false">Hủy</button>
          <button class="btn btn-primary" @click="saveReview">Lưu</button>
        </div>
      </div>
    </div>

    <!-- Modal Import CSV (2 bước: Kiểm tra Preview -> Xác nhận nhập, REV05) -->
    <div v-if="showImport" class="modal-backdrop" @click.self="closeImportModal">
      <div class="modal-box" style="max-width:740px;">
        <h3 style="margin-top:0;">Import đánh giá hàng loạt từ CSV (2 bước)</h3>
        <p style="color:var(--muted);font-size:13px;">
          File CSV cần có cột <code>review_text</code> (hoặc <code>text</code>), tùy chọn <code>review_date</code>, <code>source</code>, <code>external_review_key</code>.
          Hệ thống sẽ kiểm tra hợp lệ, dòng rỗng và chống trùng lặp trước khi xác nhận lưu.
        </p>
        <div class="grid-2">
          <div class="form-group">
            <label>Loại dữ liệu (SourceType)</label>
            <select v-model="importForm.dataOrigin" class="select" style="width:100%;">
              <option value="Operational">Operational (Vận hành)</option>
              <option value="ResearchDataset">ResearchDataset (Nghiên cứu VN-MSASar)</option>
            </select>
          </div>
          <div class="form-group">
            <label>Chọn file CSV</label>
            <input type="file" accept=".csv" @change="onImportFileChange" />
          </div>
        </div>

        <div v-if="importPreview" style="margin-bottom:12px;">
          <div class="alert alert-info" style="margin-bottom:10px;">
            <strong>Kết quả kiểm tra trước (Preview — {{ importPreview.fileName }}):</strong><br />
            Tổng dòng: <b>{{ importPreview.totalRows }}</b> |
            <span style="color:var(--success);">Hợp lệ: <b>{{ importPreview.validRows }}</b></span> |
            <span style="color:var(--warning);">Trùng lặp: <b>{{ importPreview.duplicateRows }}</b></span> |
            <span style="color:var(--danger);">Không hợp lệ: <b>{{ importPreview.invalidRows }}</b></span>
          </div>
          <div v-if="importPreview.previewRows?.length" class="table-wrap" style="max-height:220px;overflow-y:auto;">
            <table>
              <thead>
                <tr><th>Dòng</th><th>Nội dung</th><th>Ngày</th><th>Trạng thái</th><th>Ghi chú</th></tr>
              </thead>
              <tbody>
                <tr v-for="row in importPreview.previewRows" :key="row.rowNumber">
                  <td>#{{ row.rowNumber }}</td>
                  <td>{{ row.reviewText ? (row.reviewText.length > 70 ? row.reviewText.slice(0, 70) + '...' : row.reviewText) : '—' }}</td>
                  <td style="white-space:nowrap;">{{ row.reviewDate || '—' }}</td>
                  <td>
                    <span class="badge" :class="row.status === 'Valid' ? 'badge-pos' : row.status === 'Duplicate' ? 'badge-warn' : 'badge-neg'">
                      {{ row.status }}
                    </span>
                  </td>
                  <td style="font-size:12px;color:var(--muted);">{{ row.reason }}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <div v-if="importResult" class="alert alert-success">
          <strong>Đã lưu vào CSDL:</strong>
          Tổng dòng: <b>{{ importResult.totalRows }}</b> |
          Thành công: <b>{{ importResult.successRows }}</b> |
          Trùng lặp: <b>{{ importResult.duplicateRows }}</b> |
          Lỗi: <b>{{ importResult.failedRows }}</b>
        </div>

        <div style="display:flex;justify-content:flex-end;gap:8px;margin-top:10px;">
          <button class="btn" @click="closeImportModal">Đóng</button>
          <button class="btn" :disabled="!importFile || previewing" @click="previewImport">
            {{ previewing ? 'Đang kiểm tra...' : '1. Kiểm tra file CSV' }}
          </button>
          <button
            class="btn btn-primary"
            :disabled="!importPreview || importPreview.validRows === 0 || importing"
            @click="doImport"
          >
            {{ importing ? 'Đang nhập...' : `2. Xác nhận nhập (${importPreview?.validRows ?? 0} dòng hợp lệ)` }}
          </button>
        </div>
      </div>
    </div>

    <!-- Modal Chi tiết đánh giá & Lịch sử phân tích AI -->
    <div v-if="detail" class="modal-backdrop" @click.self="detail = null">
      <div class="modal-box">
        <div style="display:flex;justify-content:space-between;align-items:center;">
          <h3 style="margin:0;">{{ isAiMode ? `Phân tích AI — Đánh giá #${detail.reviewID}` : `Chi tiết & Phản hồi — Đánh giá #${detail.reviewID}` }}</h3>
          <button class="btn btn-sm" @click="detail = null">Đóng</button>
        </div>
        <p style="margin:8px 0;font-size:14.5px;background:var(--bg-elevated);padding:14px 16px;border-radius:var(--r-md);border:1px solid var(--line);color:var(--ink-900);">
          {{ detail.reviewText }}
        </p>
        <div style="display:flex;gap:8px;flex-wrap:wrap;margin-bottom:14px;align-items:center;">
          <span class="badge badge-info">{{ detail.restaurantName }}</span>
          <span v-if="isAiMode" class="badge" :class="analysisBadge(detail.analysisStatus)">{{ formatAnalysisStatus(detail.analysisStatus) }}</span>
          <span v-if="isAiMode" class="badge badge-neu">{{ formatReviewStatus(detail.reviewStatus) }}</span>
          <span v-if="isAiMode" style="margin-left:auto;display:flex;gap:6px;">
            <button class="btn btn-sm btn-primary" :disabled="analyzing" @click="analyzeSingle('Baseline')">Chạy Baseline</button>
            <button class="btn btn-sm btn-primary" :disabled="analyzing" @click="analyzeSingle('LLM')">Chạy LLM</button>
            <button class="btn btn-sm btn-success" :disabled="analyzing" @click="analyzeSingle('Both')">Chạy cả 2 (So sánh)</button>
          </span>
          <router-link v-else to="/ai-analysis" class="btn btn-sm" style="margin-left:auto;" @click="detail = null">
            Mở trong Phân tích AI →
          </router-link>
        </div>

        <div v-if="isAiMode && !detail.analyses.length" class="alert alert-info">Chưa có lần phân tích AI nào cho đánh giá này.</div>

        <!-- Khung Phản hồi chính thức từ nhà hàng (chế độ Quản lý Đánh giá) -->
        <div v-if="!isAiMode" class="card" style="padding:14px 16px;margin-bottom:12px;background:var(--success-soft);border-color:var(--success-border);">
          <h4 class="card-title" style="margin:0 0 8px;">Phản hồi từ nhà hàng tới khách hàng</h4>
          <div v-for="rp in detail.replies || []" :key="rp.replyID" style="padding:8px 10px;background:#fff;border:1px solid var(--success-border);border-radius:8px;margin-bottom:8px;font-size:13px;">
            <div style="display:flex;justify-content:space-between;">
              <strong>{{ rp.repliedByName }}</strong>
              <small style="color:var(--muted);">{{ new Date(rp.createdAt).toLocaleString('vi-VN') }}</small>
            </div>
            <div style="margin-top:4px;">{{ rp.replyText }}</div>
          </div>
          <div style="display:flex;gap:8px;">
            <input v-model="replyText" class="input" style="flex:1;" placeholder="Nhập phản hồi chính thức của nhà hàng gửi khách hàng..." @keyup.enter="sendReply" />
            <button class="btn btn-success btn-sm" :disabled="!replyText.trim()" @click="sendReply">Gửi phản hồi</button>
          </div>
        </div>

        <template v-if="isAiMode">
        <div v-for="a in detail.analyses" :key="a.analysisID" class="card" style="padding:12px 14px;margin-bottom:10px;">
          <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:6px;">
            <div>
              <strong>#{{ a.analysisID }} — {{ a.method }}</strong>
              <small style="color:var(--muted);margin-left:6px;">({{ a.modelVersion }})</small>
              <span v-if="a.isOfficial" class="badge badge-pos" style="margin-left:6px;">KẾT QUẢ CHÍNH THỨC</span>
              <span v-if="a.isOutdated" class="badge badge-warn" style="margin-left:6px;">LỖI THỜI (Outdated)</span>
              <span class="badge badge-neu" style="margin-left:6px;">{{ a.status }}</span>
            </div>
            <button
              v-if="!a.isOfficial && (a.status === 'Completed' || a.status === 'CompletedEmpty')"
              class="btn btn-sm"
              @click="setOfficial(a.analysisID)"
            >
              Đặt làm kết quả chính thức
            </button>
          </div>

          <div style="font-size:12.5px;color:var(--muted);margin:6px 0;">
            Số câu đã tách: <b>{{ a.sentenceCount }}</b> | Thời gian suy luận: <b>{{ a.latencyMs ?? 0 }} ms</b>
            <span v-if="a.errorMessage" style="color:var(--danger);"> | Lỗi: {{ a.errorMessage }}</span>
          </div>

          <div v-if="parseSentences(a.sentencesJson).length" style="font-size:12.5px;margin-bottom:8px;">
            <strong>Câu đã tách:</strong>
            <ol style="margin:4px 0 0 18px;padding:0;">
              <li v-for="(s, idx) in parseSentences(a.sentencesJson)" :key="idx">{{ s }}</li>
            </ol>
          </div>

          <div v-if="a.status === 'CompletedEmpty'" class="alert alert-warn" style="margin-bottom:0;">
            Không phát hiện khía cạnh dịch vụ nào thuộc taxonomy (Kết quả rỗng hợp lệ).
          </div>
          <div v-else style="display:flex;flex-wrap:wrap;gap:6px;">
            <span v-for="it in a.aiItems" :key="it.analysisItemID" class="badge" :class="sentBadge(it.sentimentCode)">
              [Câu {{ it.sentenceIndex + 1 }}] {{ it.aspectName }}: {{ it.sentimentCode }}
              <span v-if="it.confidence">({{ Math.round(it.confidence * 100) }}%)</span>
            </span>
          </div>
        </div>
        </template>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import api from '../services/api'
import PaginationBar from '../components/PaginationBar.vue'

const route = useRoute()
const isAiMode = computed(() => route.meta.mode === 'ai')
const restaurants = ref([])
const aspects = ref([])
const reviews = ref([])
const totalReviews = ref(0)
const page = ref(1)
const pageSize = ref(15)
const selectedIds = ref([])
const batchMethod = ref('Baseline')
const analyzing = ref(false)
const notice = ref('')
const errorMsg = ref('')

const filters = reactive({
  search: '',
  restaurantId: '',
  dataOrigin: '',
  analysisStatus: '',
  aspectCode: route.query.aspectCode || '',
  sentiment: route.query.sentiment || '',
  onlyUnreplied: route.query.onlyUnreplied === 'true',
  includeHidden: false
})

const showForm = ref(false)
const editingReview = ref(null)
const form = reactive({
  restaurantID: '',
  reviewText: '',
  reviewDate: new Date().toISOString().slice(0, 10),
  dataOrigin: 'Operational',
  source: 'Manual',
  externalReviewKey: ''
})

const showImport = ref(false)
const importFile = ref(null)
const importPreview = ref(null)
const importResult = ref(null)
const previewing = ref(false)
const importing = ref(false)
const importForm = reactive({ restaurantId: '', dataOrigin: 'Operational' })

const detail = ref(null)
const replyText = ref('')

const allSelected = computed(() => reviews.value.length > 0 && selectedIds.value.length === reviews.value.length)

function toggleAll(e) {
  selectedIds.value = e.target.checked ? reviews.value.map(r => r.reviewID) : []
}

function formatDate(d) {
  return d ? new Date(d).toLocaleDateString('vi-VN') : ''
}

function sentBadge(s) {
  if (s === 'Positive') return 'badge-pos'
  if (s === 'Negative') return 'badge-neg'
  return 'badge-neu'
}

function analysisBadge(st) {
  if (st === 'Analyzed') return 'badge-pos'
  if (st === 'NeedsReanalysis' || st === 'AnalyzedEmpty') return 'badge-warn'
  if (st === 'Failed') return 'badge-neg'
  return 'badge-neu'
}

function formatDataOrigin(origin) {
  return origin === 'ResearchDataset' ? 'Nghiên cứu' : 'Vận hành'
}

function formatAnalysisStatus(st) {
  const map = {
    NotAnalyzed: 'Chưa phân tích',
    Analyzing: 'Đang phân tích',
    Analyzed: 'Đã phân tích',
    AnalyzedEmpty: 'Không có khía cạnh',
    NeedsReanalysis: 'Cần phân tích lại',
    Failed: 'Lỗi phân tích'
  }
  return map[st] || st
}

function formatReviewStatus(st) {
  const map = {
    PendingReview: 'Chờ duyệt',
    Confirmed: 'Đã xác nhận',
    Corrected: 'Đã hiệu chỉnh',
    NotApplicable: 'Chưa áp dụng'
  }
  return map[st] || st
}

function parseSentences(jsonStr) {
  try { return JSON.parse(jsonStr || '[]') } catch { return [] }
}

async function loadRestaurants() {
  const { data } = await api.get('/restaurants')
  restaurants.value = data
  if (data.length && !form.restaurantID) {
    form.restaurantID = data[0].restaurantID
    importForm.restaurantId = data[0].restaurantID
  }
}

async function loadAspects() {
  const { data } = await api.get('/config/aspects')
  aspects.value = data
}

async function applyFilters() {
  page.value = 1
  await loadReviews()
}

async function loadReviews() {
  const params = { page: page.value, pageSize: pageSize.value }
  if (filters.search) params.search = filters.search
  if (filters.restaurantId) params.restaurantId = filters.restaurantId
  if (filters.dataOrigin) params.dataOrigin = filters.dataOrigin
  if (filters.analysisStatus) params.analysisStatus = filters.analysisStatus
  if (filters.aspectCode) params.aspectCode = filters.aspectCode
  if (filters.sentiment) params.sentiment = filters.sentiment
  if (filters.onlyUnreplied) params.onlyUnreplied = true
  if (filters.includeHidden) params.includeHidden = true
  const { data } = await api.get('/reviews', { params })
  reviews.value = data.items
  totalReviews.value = data.total ?? data.items.length
  selectedIds.value = []
}

function openCreate() {
  editingReview.value = null
  form.reviewText = ''
  form.reviewDate = new Date().toISOString().slice(0, 10)
  form.source = 'Manual'
  form.externalReviewKey = ''
  showForm.value = true
}

function openEdit(r) {
  editingReview.value = r
  form.reviewText = r.reviewText
  form.reviewDate = r.reviewDate.slice(0, 10)
  form.source = r.source
  showForm.value = true
}

async function saveReview() {
  errorMsg.value = ''
  notice.value = ''
  try {
    if (editingReview.value) {
      const { data } = await api.put(`/reviews/${editingReview.value.reviewID}`, {
        reviewText: form.reviewText,
        reviewDate: form.reviewDate,
        source: form.source
      })
      notice.value = data.message
    } else {
      const { data } = await api.post('/reviews', {
        restaurantID: Number(form.restaurantID),
        reviewText: form.reviewText,
        reviewDate: form.reviewDate,
        dataOrigin: form.dataOrigin,
        source: form.source,
        externalReviewKey: form.externalReviewKey || null
      })
      notice.value = data.message
    }
    showForm.value = false
    await loadReviews()
  } catch (err) {
    errorMsg.value = err.response?.data?.message || 'Không thể lưu đánh giá.'
  }
}

async function toggleHide(r) {
  const isHidden = r.recordStatus === 'Hidden'
  const msg = isHidden ? 'Khôi phục đánh giá này về trạng thái hoạt động?' : 'Ẩn đánh giá này khỏi danh sách hoạt động?'
  if (!confirm(msg)) return
  const { data } = await api.patch(`/reviews/${r.reviewID}/status`, { recordStatus: isHidden ? 'Active' : 'Hidden' })
  notice.value = data.message
  await loadReviews()
}

function onImportFileChange(e) {
  importFile.value = e.target.files[0] || null
  importPreview.value = null
  importResult.value = null
}

function closeImportModal() {
  showImport.value = false
  importPreview.value = null
  importResult.value = null
}

async function previewImport() {
  if (!importFile.value) return
  previewing.value = true
  errorMsg.value = ''
  importResult.value = null
  try {
    const fd = new FormData()
    fd.append('file', importFile.value)
    fd.append('restaurantId', importForm.restaurantId)
    const { data } = await api.post('/reviews/import/preview', fd)
    importPreview.value = data
  } catch (err) {
    errorMsg.value = err.response?.data?.message || 'Lỗi kiểm tra file CSV.'
  } finally {
    previewing.value = false
  }
}

async function doImport() {
  if (!importFile.value) return
  importing.value = true
  errorMsg.value = ''
  try {
    const fd = new FormData()
    fd.append('file', importFile.value)
    fd.append('restaurantId', importForm.restaurantId)
    fd.append('dataOrigin', importForm.dataOrigin)
    const { data } = await api.post('/reviews/import', fd)
    importResult.value = data
    importPreview.value = null
    await loadReviews()
  } catch (err) {
    errorMsg.value = err.response?.data?.message || 'Lỗi import CSV.'
  } finally {
    importing.value = false
  }
}

async function openDetail(id) {
  const { data } = await api.get(`/reviews/${id}`)
  detail.value = data
  replyText.value = ''
}

async function sendReply() {
  if (!replyText.value.trim() || !detail.value) return
  const { data } = await api.post(`/reviews/${detail.value.reviewID}/reply`, { replyText: replyText.value })
  notice.value = data.message
  replyText.value = ''
  await openDetail(detail.value.reviewID)
  await loadReviews()
}

async function analyzeSingle(method) {
  analyzing.value = true
  try {
    await api.post(`/analyses/reviews/${detail.value.reviewID}`, { method })
    await openDetail(detail.value.reviewID)
    await loadReviews()
    notice.value = `Đã chạy phân tích AI (${method}) thành công.`
  } catch (err) {
    errorMsg.value = err.response?.data?.message || 'Lỗi khi chạy phân tích AI.'
  } finally {
    analyzing.value = false
  }
}

async function setOfficial(analysisId) {
  const { data } = await api.post(`/analyses/${analysisId}/set-official`)
  notice.value = data.message
  await openDetail(detail.value.reviewID)
  await loadReviews()
}

async function runBatchAnalyze() {
  analyzing.value = true
  errorMsg.value = ''
  try {
    const { data } = await api.post('/analyses/batch', {
      reviewIds: selectedIds.value,
      method: batchMethod.value
    })
    notice.value = `Phân tích hàng loạt (${data.method}): Thành công ${data.completed}, Rỗng ${data.emptyCount}, Lỗi ${data.failed}.`
    await loadReviews()
  } catch (err) {
    errorMsg.value = err.response?.data?.message || 'Lỗi phân tích hàng loạt.'
  } finally {
    analyzing.value = false
  }
}

onMounted(async () => {
  await Promise.all([loadRestaurants(), loadAspects()])
  await loadReviews()
})
</script>
