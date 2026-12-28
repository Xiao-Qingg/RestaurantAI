<template>
  <div>
    <div class="page-header">
      <div>
        <h2>Quản lý nhân viên</h2>
        <p class="page-subtitle">Hồ sơ nhân sự, bộ phận, ca làm việc và trạng thái làm việc tại Nhà hàng Sen Việt.</p>
      </div>
      <button class="btn btn-primary" @click="openCreate">+ Thêm nhân viên</button>
    </div>

    <div v-if="bannerMsg" class="alert" :class="bannerType === 'error' ? 'alert-error' : 'alert-success'">
      {{ bannerMsg }}
    </div>

    <!-- 4 Exact Reztro KPI cards (Solid icon box on LEFT) -->
    <div class="grid-4" style="margin-bottom:20px;">
      <div class="kpi-card" style="display:flex;align-items:center;gap:14px;">
        <div style="width:46px;height:46px;border-radius:12px;background:var(--primary);color:#fff;display:flex;align-items:center;justify-content:center;flex-shrink:0;box-shadow:0 4px 12px rgba(31,74,60,0.2);" aria-hidden="true">
          <AppIcon name="users" :size="20" />
        </div>
        <div>
          <div class="kpi-label">Tổng nhân viên</div>
          <div class="kpi-value" style="margin-top:2px;">{{ summary.total }}</div>
          <div class="kpi-sub" style="margin-top:2px;">Toàn bộ hồ sơ đã lưu</div>
        </div>
      </div>
      <div class="kpi-card" style="display:flex;align-items:center;gap:14px;">
        <div style="width:46px;height:46px;border-radius:12px;background:var(--primary);color:#fff;display:flex;align-items:center;justify-content:center;flex-shrink:0;box-shadow:0 4px 12px rgba(31,74,60,0.2);" aria-hidden="true">
          <AppIcon name="check" :size="20" />
        </div>
        <div>
          <div class="kpi-label">Đang làm việc</div>
          <div class="kpi-value" style="margin-top:2px;">{{ summary.active }}</div>
          <div class="kpi-sub" style="margin-top:2px;">Sẵn sàng xếp ca</div>
        </div>
      </div>
      <div class="kpi-card" style="display:flex;align-items:center;gap:14px;">
        <div style="width:46px;height:46px;border-radius:12px;background:var(--amber-soft);color:var(--amber);border:1px solid var(--amber-border);display:flex;align-items:center;justify-content:center;flex-shrink:0;" aria-hidden="true">
          <AppIcon name="dashboard" :size="20" />
        </div>
        <div>
          <div class="kpi-label">Nghỉ phép</div>
          <div class="kpi-value" style="margin-top:2px;">{{ summary.onLeave }}</div>
          <div class="kpi-sub" style="margin-top:2px;">Tạm nghỉ có phép</div>
        </div>
      </div>
      <div class="kpi-card" style="display:flex;align-items:center;gap:14px;">
        <div style="width:46px;height:46px;border-radius:12px;background:#1e1e1e;color:#fff;display:flex;align-items:center;justify-content:center;flex-shrink:0;" aria-hidden="true">
          <AppIcon name="user" :size="20" />
        </div>
        <div>
          <div class="kpi-label">Đã nghỉ việc</div>
          <div class="kpi-value" style="margin-top:2px;">{{ summary.inactive }}</div>
          <div class="kpi-sub" style="margin-top:2px;">Lưu trữ hồ sơ cũ</div>
        </div>
      </div>
    </div>

    <div class="card">
      <div class="toolbar">
        <input
          v-model="filters.q"
          class="input"
          style="min-width:240px;flex:1;"
          placeholder="Tìm theo mã NV, họ tên, chức vụ, SĐT..."
          @keyup.enter="onFilterChange"
        />
        <select v-model="filters.department" class="select" @change="onFilterChange">
          <option value="">Tất cả bộ phận</option>
          <option v-for="d in departmentOptions" :key="d" :value="d">{{ d }}</option>
        </select>
        <select v-model="filters.shift" class="select" @change="onFilterChange">
          <option value="">Tất cả ca làm</option>
          <option v-for="s in shiftOptions" :key="s" :value="s">{{ s }}</option>
        </select>
        <select v-model="filters.status" class="select" @change="onFilterChange">
          <option value="">Tất cả trạng thái</option>
          <option value="Active">Đang làm việc</option>
          <option value="OnLeave">Nghỉ phép</option>
          <option value="Inactive">Đã nghỉ việc</option>
        </select>
        <button class="btn" @click="onFilterChange">Lọc</button>
        <button v-if="hasActiveFilter" class="btn" @click="resetFilters">Xóa lọc</button>
      </div>

      <div v-if="loading" style="padding:28px;text-align:center;color:var(--muted);">
        Đang tải danh sách nhân viên...
      </div>

      <div v-else-if="!items.length" style="padding:32px;text-align:center;color:var(--muted);">
        Không tìm thấy hồ sơ nhân viên nào phù hợp.
      </div>

      <div v-else class="table-wrap">
        <table>
          <thead>
            <tr>
              <th style="width:82px;">Mã NV</th>
              <th>Họ và tên</th>
              <th>Bộ phận / Chức vụ</th>
              <th>Ca làm / Ngày vào</th>
              <th>Liên hệ</th>
              <th style="width:124px;">Trạng thái</th>
              <th style="text-align:right;width:124px;">Thao tác</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="emp in items" :key="emp.employeeID">
              <td style="font-weight:700;color:var(--primary);white-space:nowrap;">{{ emp.employeeCode }}</td>
              <td>
                <div style="font-weight:600;color:var(--text);">{{ emp.fullName }}</div>
                <div v-if="emp.notes" style="font-size:12px;color:var(--muted);margin-top:2px;max-width:200px;">
                  {{ emp.notes }}
                </div>
              </td>
              <td>
                <div style="font-weight:600;">{{ emp.position }}</div>
                <div style="font-size:12px;color:var(--muted);">{{ emp.department }}</div>
              </td>
              <td style="font-size:12.5px;">
                <div>{{ emp.shift }}</div>
                <div style="font-size:11.5px;color:var(--muted);">Vào: {{ formatDate(emp.hireDate) }}</div>
              </td>
              <td style="font-size:12.5px;overflow-wrap:anywhere;">
                <div v-if="emp.phone">{{ emp.phone }}</div>
                <div v-if="emp.email" style="font-size:11.5px;color:var(--muted);">{{ emp.email }}</div>
                <span v-if="!emp.phone && !emp.email" style="color:var(--muted);">—</span>
              </td>
              <td>
                <span class="badge" :class="statusBadgeClass(emp.employmentStatus)">
                  {{ statusLabel(emp.employmentStatus) }}
                </span>
              </td>
              <td style="text-align:right;white-space:nowrap;">
                <button class="btn btn-sm" style="margin-right:6px;" @click="openEdit(emp)">Sửa</button>
                <button class="btn btn-sm btn-danger" @click="confirmDelete(emp)">Xóa</button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <PaginationBar
        v-if="total > 0"
        :page="page"
        :page-size="pageSize"
        :total="total"
        @update:page="onPageChange"
        @update:page-size="onPageSizeChange"
      />
    </div>

    <!-- Modal Thêm / Sửa nhân viên -->
    <div v-if="showModal" class="modal-backdrop" @click.self="closeModal">
      <div class="modal-box">
        <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:16px;">
          <h3 style="margin:0;font-size:18px;font-weight:700;color:var(--text);">
            {{ editingId ? 'Cập nhật hồ sơ nhân viên' : 'Thêm nhân viên mới' }}
          </h3>
          <button class="btn btn-sm" @click="closeModal">Đóng</button>
        </div>

        <div v-if="modalError" class="alert alert-error">{{ modalError }}</div>

        <form @submit.prevent="saveEmployee">
          <div class="grid-2">
            <div class="form-group">
              <label>Mã nhân viên *</label>
              <input v-model="form.employeeCode" class="input" style="width:100%;" placeholder="VD: NV-011" required />
            </div>
            <div class="form-group">
              <label>Họ và tên *</label>
              <input v-model="form.fullName" class="input" style="width:100%;" placeholder="VD: Nguyễn Thị Lan Anh" required />
            </div>
          </div>

          <div class="grid-2">
            <div class="form-group">
              <label>Bộ phận *</label>
              <select v-model="form.department" class="select" style="width:100%;" required>
                <option v-for="d in departmentOptions" :key="d" :value="d">{{ d }}</option>
              </select>
            </div>
            <div class="form-group">
              <label>Chức vụ *</label>
              <input v-model="form.position" class="input" style="width:100%;" list="position-list" placeholder="VD: Phục vụ, Bếp trưởng..." required />
              <datalist id="position-list">
                <option value="Bếp trưởng" />
                <option value="Đầu bếp chính" />
                <option value="Phụ bếp" />
                <option value="Quản lý ca" />
                <option value="Thu ngân" />
                <option value="Lễ tân" />
                <option value="Phục vụ" />
                <option value="Tạp vụ" />
              </datalist>
            </div>
          </div>

          <div class="grid-2">
            <div class="form-group">
              <label>Ca làm việc *</label>
              <select v-model="form.shift" class="select" style="width:100%;" required>
                <option v-for="s in shiftOptions" :key="s" :value="s">{{ s }}</option>
              </select>
            </div>
            <div class="form-group">
              <label>Trạng thái *</label>
              <select v-model="form.employmentStatus" class="select" style="width:100%;" required>
                <option value="Active">Đang làm việc</option>
                <option value="OnLeave">Nghỉ phép</option>
                <option value="Inactive">Đã nghỉ việc</option>
              </select>
            </div>
          </div>

          <div class="grid-2">
            <div class="form-group">
              <label>Số điện thoại</label>
              <input v-model="form.phone" class="input" style="width:100%;" placeholder="VD: 0901234567" />
            </div>
            <div class="form-group">
              <label>Email</label>
              <input v-model="form.email" type="email" class="input" style="width:100%;" placeholder="VD: nhanvien@senviet.vn" />
            </div>
          </div>

          <div class="form-group">
            <label>Ngày vào làm</label>
            <input v-model="form.hireDate" type="date" class="input" style="width:100%;max-width:260px;" />
          </div>

          <div class="form-group">
            <label>Ghi chú</label>
            <textarea v-model="form.notes" class="textarea" placeholder="Kinh nghiệm, lưu ý phân ca, lý do nghỉ phép..." />
          </div>

          <div style="display:flex;justify-content:flex-end;gap:10px;margin-top:18px;">
            <button type="button" class="btn" @click="closeModal">Hủy</button>
            <button type="submit" class="btn btn-primary" :disabled="saving">
              {{ saving ? 'Đang lưu...' : (editingId ? 'Lưu thay đổi' : 'Thêm nhân viên') }}
            </button>
          </div>
        </form>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import api from '../services/api'
import PaginationBar from '../components/PaginationBar.vue'
import AppIcon from '../components/AppIcon.vue'

const departmentOptions = ['Bếp', 'Phục vụ', 'Thu ngân & Lễ tân', 'Quản lý']
const shiftOptions = [
  'Ca sáng (08:00 – 15:00)',
  'Ca chiều (15:00 – 22:30)',
  'Toàn thời gian'
]

const loading = ref(false)
const saving = ref(false)
const items = ref([])
const total = ref(0)
const page = ref(1)
const pageSize = ref(10)
const summary = reactive({ total: 0, active: 0, onLeave: 0, inactive: 0 })

const filters = reactive({
  q: '',
  department: '',
  shift: '',
  status: ''
})

const hasActiveFilter = computed(() =>
  Boolean(filters.q || filters.department || filters.shift || filters.status)
)

const bannerMsg = ref('')
const bannerType = ref('success')

const showModal = ref(false)
const editingId = ref(null)
const modalError = ref('')

const emptyForm = () => ({
  employeeCode: '',
  fullName: '',
  department: 'Phục vụ',
  position: '',
  shift: 'Ca sáng (08:00 – 15:00)',
  phone: '',
  email: '',
  hireDate: '',
  employmentStatus: 'Active',
  notes: ''
})

const form = reactive(emptyForm())

function showBanner(msg, type = 'success') {
  bannerMsg.value = msg
  bannerType.value = type
  setTimeout(() => {
    if (bannerMsg.value === msg) bannerMsg.value = ''
  }, 4000)
}

function formatDate(val) {
  if (!val) return '—'
  const d = new Date(val)
  if (Number.isNaN(d.getTime())) return '—'
  return d.toLocaleDateString('vi-VN')
}

function statusLabel(status) {
  if (status === 'Active') return 'Đang làm việc'
  if (status === 'OnLeave') return 'Nghỉ phép'
  if (status === 'Inactive') return 'Đã nghỉ việc'
  return status || '—'
}

function statusBadgeClass(status) {
  if (status === 'Active') return 'badge-pos'
  if (status === 'OnLeave') return 'badge-warn'
  return 'badge-neg'
}

async function loadEmployees() {
  loading.value = true
  try {
    const params = {
      page: page.value,
      pageSize: pageSize.value
    }
    if (filters.q.trim()) params.q = filters.q.trim()
    if (filters.department) params.department = filters.department
    if (filters.shift) params.shift = filters.shift
    if (filters.status) params.status = filters.status

    const { data } = await api.get('/employees', { params })
    items.value = data.items || []
    total.value = data.total ?? 0
    if (data.summary) {
      summary.total = data.summary.total ?? 0
      summary.active = data.summary.active ?? 0
      summary.onLeave = data.summary.onLeave ?? 0
      summary.inactive = data.summary.inactive ?? 0
    }
  } catch (err) {
    showBanner(err.response?.data?.message || 'Không thể tải danh sách nhân viên.', 'error')
  } finally {
    loading.value = false
  }
}

function onFilterChange() {
  page.value = 1
  loadEmployees()
}

function resetFilters() {
  filters.q = ''
  filters.department = ''
  filters.shift = ''
  filters.status = ''
  page.value = 1
  loadEmployees()
}

function onPageChange(p) {
  page.value = p
  loadEmployees()
}

function onPageSizeChange(size) {
  pageSize.value = size
  page.value = 1
  loadEmployees()
}

function openCreate() {
  editingId.value = null
  modalError.value = ''
  Object.assign(form, emptyForm())
  const nextNum = summary.total + 1
  form.employeeCode = `NV-${String(nextNum).padStart(3, '0')}`
  showModal.value = true
}

function openEdit(emp) {
  editingId.value = emp.employeeID
  modalError.value = ''
  Object.assign(form, {
    employeeCode: emp.employeeCode || '',
    fullName: emp.fullName || '',
    department: emp.department || 'Phục vụ',
    position: emp.position || '',
    shift: emp.shift || 'Toàn thời gian',
    phone: emp.phone || '',
    email: emp.email || '',
    hireDate: emp.hireDate ? String(emp.hireDate).slice(0, 10) : '',
    employmentStatus: emp.employmentStatus || 'Active',
    notes: emp.notes || ''
  })
  showModal.value = true
}

function closeModal() {
  showModal.value = false
  modalError.value = ''
}

async function saveEmployee() {
  modalError.value = ''
  saving.value = true
  try {
    const payload = {
      employeeCode: form.employeeCode.trim(),
      fullName: form.fullName.trim(),
      department: form.department,
      position: form.position.trim(),
      shift: form.shift,
      phone: form.phone.trim() || null,
      email: form.email.trim() || null,
      hireDate: form.hireDate ? `${form.hireDate}T00:00:00` : null,
      employmentStatus: form.employmentStatus,
      notes: form.notes.trim() || null
    }

    if (editingId.value) {
      await api.put(`/employees/${editingId.value}`, payload)
      showBanner('Đã cập nhật hồ sơ nhân viên.')
    } else {
      await api.post('/employees', payload)
      showBanner('Đã thêm nhân viên mới.')
    }
    closeModal()
    await loadEmployees()
  } catch (err) {
    modalError.value = err.response?.data?.message || 'Không thể lưu hồ sơ nhân viên.'
  } finally {
    saving.value = false
  }
}

async function confirmDelete(emp) {
  if (!window.confirm(`Bạn có chắc muốn xóa hồ sơ nhân viên "${emp.fullName}" (${emp.employeeCode})?`)) {
    return
  }
  try {
    await api.delete(`/employees/${emp.employeeID}`)
    showBanner(`Đã xóa hồ sơ ${emp.employeeCode} - ${emp.fullName}.`)
    await loadEmployees()
  } catch (err) {
    showBanner(err.response?.data?.message || 'Không thể xóa hồ sơ nhân viên.', 'error')
  }
}

onMounted(() => {
  loadEmployees()
})
</script>
