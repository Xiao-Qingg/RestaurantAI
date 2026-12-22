<template>
  <div>
    <div class="page-header">
      <div>
        <h2>Cấu hình Hệ thống &amp; Nhật ký</h2>
        <p class="page-subtitle">Taxonomy khía cạnh, trạng thái kết nối AI/API (chỉ đọc) và nhật ký hoạt động</p>
      </div>
    </div>

    <div v-if="notice" class="alert alert-success">{{ notice }}</div>

    <!-- Trạng thái AI / API (Module 8 rút gọn: chỉ hiển thị trạng thái, không nhập API key trên UI) -->
    <div class="card">
      <div style="display:flex;justify-content:space-between;align-items:center;">
        <h3 class="card-title" style="margin:0;">Trạng thái AI Service &amp; Cấu hình LLM API (Read-only)</h3>
        <button class="btn btn-sm" @click="loadAiStatus">Kiểm tra kết nối</button>
      </div>
      <p style="font-size:12.5px;color:var(--muted);margin:6px 0 12px;">
        Khóa API được quản lý an toàn qua biến môi trường của AI Service (<code>ai-service/.env</code>). Giao diện chỉ hiển thị trạng thái kết nối.
      </p>
      <div v-if="aiStatus" class="grid-4">
        <div class="kpi-card">
          <div class="kpi-label">Kết nối AI Service</div>
          <div style="margin-top:6px;">
            <span class="badge" :class="aiStatus.serviceReachable ? 'badge-pos' : 'badge-neg'">
              {{ aiStatus.serviceReachable ? 'Đang kết nối (Online)' : 'Mất kết nối (Offline)' }}
            </span>
          </div>
          <div class="kpi-sub">{{ aiStatus.errorMessage || 'FastAPI Service sẵn sàng' }}</div>
        </div>
        <div class="kpi-card">
          <div class="kpi-label">Mô hình Baseline</div>
          <div style="margin-top:6px;">
            <span class="badge" :class="aiStatus.baselineReady ? 'badge-pos' : 'badge-warn'">
              {{ aiStatus.baselineReady ? 'Sẵn sàng' : 'Chưa tải' }}
            </span>
          </div>
          <div class="kpi-sub">TF-IDF + Logistic Regression • {{ aiStatus.baselineVersion || '—' }}</div>
        </div>
        <div class="kpi-card">
          <div class="kpi-label">Nhà cung cấp LLM</div>
          <div style="margin-top:6px;font-weight:700;text-transform:capitalize;">
            {{ aiStatus.llmProvider || '—' }} <span style="font-weight:500;color:var(--muted);text-transform:none;">/ {{ aiStatus.llmModel || '—' }}</span>
          </div>
          <div class="kpi-sub">Prompt: {{ aiStatus.promptVersion || '—' }}</div>
        </div>
        <div class="kpi-card">
          <div class="kpi-label">Trạng thái API Key</div>
          <div style="margin-top:6px;">
            <span class="badge" :class="aiStatus.llmApiKeyConfigured ? 'badge-pos' : 'badge-warn'">
              {{ aiStatus.llmApiKeyConfigured ? 'Đã cấu hình (Configured)' : 'Chưa cấu hình Key' }}
            </span>
          </div>
          <div class="kpi-sub">{{ aiStatus.allowMockFallback ? 'Cho phép Mock Fallback khi test' : 'Chỉ gọi API thực tế' }}</div>
        </div>
      </div>
    </div>

    <div class="tabs">
      <button class="tab-btn" :class="{ active: tab === 'taxonomy' }" @click="tab = 'taxonomy'">Taxonomy Khía cạnh &amp; Mặc định</button>
      <button v-if="auth.hasPermission('logs.view')" class="tab-btn" :class="{ active: tab === 'logs' }" @click="openLogs">Nhật ký hoạt động</button>
    </div>

    <div v-if="tab === 'taxonomy'">
      <div class="card">
        <h3 class="card-title">Thiết lập vận hành cơ bản</h3>
        <div style="display:flex;gap:14px;flex-wrap:wrap;align-items:center;">
          <div v-for="s in settings" :key="s.settingKey" style="display:flex;gap:8px;align-items:center;">
            <label style="font-weight:600;">{{ s.settingKey }}:</label>
            <select v-if="s.settingKey === 'DefaultAnalysisMethod'" v-model="s.settingValue" class="select" :disabled="!auth.hasPermission('config.manage')">
              <option value="Baseline">Baseline</option>
              <option value="LLM">LLM</option>
            </select>
            <input v-else v-model="s.settingValue" class="input" style="width:90px;" :disabled="!auth.hasPermission('config.manage')" />
            <button v-if="auth.hasPermission('config.manage')" class="btn btn-sm btn-primary" @click="saveSetting(s)">Lưu</button>
          </div>
        </div>
        <p style="font-size:12.5px;color:var(--muted);margin:10px 0 0;">
          Nhãn cảm xúc được cố định chuẩn hóa ở tầng hệ thống: <b>Negative</b> (&lt; 0), <b>Neutral</b> (= 0), <b>Positive</b> (&gt; 0).
        </p>
      </div>

      <div class="card">
        <h3 class="card-title">Danh mục Taxonomy Khía cạnh</h3>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Mã</th>
                <th>Tên hiển thị</th>
                <th>Mô tả</th>
                <th>Trạng thái</th>
                <th v-if="auth.hasPermission('config.manage')">Thao tác</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="a in aspects" :key="a.aspectID">
                <td><code>{{ a.aspectCode }}</code></td>
                <td><input v-model="a.aspectName" class="input" :disabled="!auth.hasPermission('config.manage')" /></td>
                <td><input v-model="a.description" class="input" style="width:100%;" :disabled="!auth.hasPermission('config.manage')" /></td>
                <td>
                  <label style="display:flex;align-items:center;gap:6px;">
                    <input type="checkbox" v-model="a.isActive" :disabled="!auth.hasPermission('config.manage')" />
                    {{ a.isActive ? 'Đang bật' : 'Đã tắt' }}
                  </label>
                </td>
                <td v-if="auth.hasPermission('config.manage')">
                  <button class="btn btn-sm btn-primary" @click="saveAspect(a)">Lưu</button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>

    <div v-if="tab === 'logs'" class="card">
      <h3 class="card-title">Nhật ký hoạt động hệ thống (100 thao tác gần nhất)</h3>
      <div class="table-wrap">
        <table>
          <thead>
            <tr><th>Thời gian</th><th>Người dùng</th><th>Hành động</th><th>Đối tượng</th><th>Chi tiết</th></tr>
          </thead>
          <tbody>
            <tr v-for="l in pagedLogs" :key="l.logID">
              <td style="white-space:nowrap;">{{ new Date(l.createdAt).toLocaleString('vi-VN') }}</td>
              <td>{{ l.fullName }} (<code>{{ l.username }}</code>)</td>
              <td><span class="badge badge-info">{{ l.action }}</span></td>
              <td>{{ l.entityType }} {{ l.entityID ? '#' + l.entityID : '' }}</td>
              <td>{{ l.details || '—' }}</td>
            </tr>
          </tbody>
        </table>
      </div>

      <PaginationBar
        v-model:page="logPage"
        v-model:pageSize="logPageSize"
        :total="logs.length"
        :page-size-options="[15, 30, 50]"
        item-label="bản ghi nhật ký"
      />
    </div>
  </div>
</template>

<script setup>
import { computed, onMounted, ref } from 'vue'
import api from '../services/api'
import { useAuthStore } from '../stores/auth'
import PaginationBar from '../components/PaginationBar.vue'

const auth = useAuthStore()
const tab = ref('taxonomy')
const aiStatus = ref(null)
const aspects = ref([])
const settings = ref([])
const logs = ref([])
const logPage = ref(1)
const logPageSize = ref(15)
const notice = ref('')

const pagedLogs = computed(() => {
  const start = (logPage.value - 1) * logPageSize.value
  return logs.value.slice(start, start + logPageSize.value)
})

async function loadAiStatus() {
  const { data } = await api.get('/config/ai-status')
  aiStatus.value = data
}

async function loadConfig() {
  const [aRes, sRes] = await Promise.all([api.get('/config/aspects'), api.get('/config/settings')])
  aspects.value = aRes.data
  settings.value = sRes.data
}

async function saveAspect(a) {
  await api.put(`/config/aspects/${a.aspectID}`, {
    aspectName: a.aspectName,
    description: a.description,
    displayOrder: a.displayOrder,
    isActive: a.isActive
  })
  notice.value = `Đã cập nhật khía cạnh ${a.aspectCode}.`
}

async function saveSetting(s) {
  await api.put(`/config/settings/${s.settingKey}`, { settingValue: s.settingValue })
  notice.value = `Đã lưu cấu hình ${s.settingKey}.`
}

async function openLogs() {
  tab.value = 'logs'
  logPage.value = 1
  const { data } = await api.get('/config/logs')
  logs.value = data
}

onMounted(async () => {
  await Promise.all([loadAiStatus(), loadConfig()])
})
</script>
