<template>
  <div>
    <div class="page-header">
      <div>
        <h2>Quản lý Tài khoản &amp; Phân quyền</h2>
        <p class="page-subtitle">Quản lý tài khoản Admin, Manager, Khách hàng và xem ma trận phân quyền hệ thống</p>
      </div>
      <button class="btn btn-primary" @click="openCreate">+ Thêm tài khoản</button>
    </div>

    <div v-if="notice" class="alert alert-success">{{ notice }}</div>
    <div v-if="errorMsg" class="alert alert-error">{{ errorMsg }}</div>

    <div class="tabs">
      <button class="tab-btn" :class="{ active: tab === 'users' }" @click="tab = 'users'">Danh sách người dùng</button>
      <button class="tab-btn" :class="{ active: tab === 'matrix' }" @click="tab = 'matrix'">Bảng phân quyền (Roles × Permissions)</button>
    </div>

    <div v-if="tab === 'users'" class="card">
      <div class="toolbar">
        <input v-model="searchKw" class="input" placeholder="Tìm theo username, họ tên hoặc email..." style="min-width:240px;" />
        <select v-model="roleFilter" class="select">
          <option value="">Tất cả vai trò ({{ users.length }})</option>
          <option value="Admin">Quản trị viên (Admin)</option>
          <option value="Manager">Quản lý nhà hàng (Manager)</option>
          <option value="Customer">Khách hàng (Customer)</option>
        </select>
        <span style="margin-left:auto;font-size:13px;color:var(--muted);">Hiển thị <b>{{ filteredUsers.length }}</b> tài khoản</span>
      </div>

      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Tài khoản</th>
              <th>Họ tên &amp; Email</th>
              <th>Vai trò</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="u in pagedUsers" :key="u.userID">
              <td><code>{{ u.username }}</code></td>
              <td><strong>{{ u.fullName }}</strong><br /><small style="color:var(--muted);">{{ u.email }}</small></td>
              <td><span class="badge" :class="roleBadge(u.roleCode)">{{ u.roleName }}</span></td>
              <td><span class="badge" :class="u.isActive ? 'badge-pos' : 'badge-neg'">{{ u.isActive ? 'Hoạt động' : 'Đã khóa' }}</span></td>
              <td style="white-space:nowrap;">
                <button class="btn btn-sm" @click="openEdit(u)">Sửa</button>
                <button class="btn btn-sm" style="margin-left:4px;" @click="toggleLock(u)">{{ u.isActive ? 'Khóa' : 'Mở khóa' }}</button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <PaginationBar
        v-model:page="userPage"
        v-model:pageSize="userPageSize"
        :total="filteredUsers.length"
        :page-size-options="[10, 20, 50]"
        item-label="tài khoản"
      />
    </div>

    <div v-if="tab === 'matrix' && matrix" class="card">
      <h3 class="card-title">Ma trận phân quyền hệ thống</h3>
      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th style="width:110px;">Phân hệ</th>
              <th style="width:165px;">Mã quyền</th>
              <th>Mô tả chức năng</th>
              <th v-for="r in matrix.roles" :key="r.roleID" style="text-align:center;width:112px;">
                {{ r.roleName }}<br /><small style="font-weight:500;text-transform:none;">({{ r.roleCode }})</small>
              </th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="p in pagedPermissions" :key="p.permissionID">
              <td><strong>{{ p.moduleName }}</strong></td>
              <td style="overflow-wrap:anywhere;"><code>{{ p.permissionCode }}</code></td>
              <td>{{ p.permissionName }}<br /><small style="color:var(--muted);">{{ p.description }}</small></td>
              <td v-for="r in matrix.roles" :key="r.roleID" style="text-align:center;">
                <span v-if="r.permissionIds.includes(p.permissionID)" class="badge badge-pos">Có quyền</span>
                <span v-else style="color:var(--muted);">—</span>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <PaginationBar
        v-model:page="permPage"
        v-model:pageSize="permPageSize"
        :total="matrix.permissions.length"
        :page-size-options="[10, 20, 50]"
        item-label="quyền"
      />
    </div>

    <!-- Modal Thêm / Sửa người dùng -->
    <div v-if="showModal" class="modal-backdrop" @click.self="showModal = false">
      <div class="modal-box" style="max-width:560px;">
        <h3 style="margin-top:0;">{{ editingId ? 'Cập nhật tài khoản' : 'Thêm tài khoản mới' }}</h3>
        <div class="grid-2">
          <div class="form-group">
            <label>Username</label>
            <input v-model="form.username" class="input" style="width:100%;" :disabled="Boolean(editingId)" />
          </div>
          <div class="form-group">
            <label>{{ editingId ? 'Mật khẩu mới (để trống nếu giữ nguyên)' : 'Mật khẩu' }}</label>
            <input v-model="form.password" type="password" class="input" style="width:100%;" />
          </div>
        </div>
        <div class="grid-2">
          <div class="form-group"><label>Họ tên</label><input v-model="form.fullName" class="input" style="width:100%;" /></div>
          <div class="form-group"><label>Email</label><input v-model="form.email" class="input" style="width:100%;" /></div>
        </div>
        <div class="form-group">
          <label>Vai trò</label>
          <select v-model="form.roleID" class="select" style="width:100%;">
            <option v-for="r in matrix?.roles || []" :key="r.roleID" :value="r.roleID">{{ r.roleName }} ({{ r.roleCode }})</option>
          </select>
        </div>
        <div style="display:flex;justify-content:flex-end;gap:8px;margin-top:12px;">
          <button class="btn" @click="showModal = false">Hủy</button>
          <button class="btn btn-primary" @click="save">Lưu</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed, onMounted, reactive, ref, watch } from 'vue'
import api from '../services/api'
import PaginationBar from '../components/PaginationBar.vue'

const tab = ref('users')
const users = ref([])
const searchKw = ref('')
const roleFilter = ref('')
const userPage = ref(1)
const userPageSize = ref(10)
const matrix = ref(null)
const permPage = ref(1)
const permPageSize = ref(10)

const filteredUsers = computed(() => {
  const kw = searchKw.value.trim().toLowerCase()
  return users.value.filter(u => {
    const matchRole = !roleFilter.value || u.roleCode === roleFilter.value
    const matchKw = !kw || u.username.toLowerCase().includes(kw) || u.fullName.toLowerCase().includes(kw) || u.email.toLowerCase().includes(kw)
    return matchRole && matchKw
  })
})

watch([searchKw, roleFilter], () => {
  userPage.value = 1
})

const pagedUsers = computed(() => {
  const start = (userPage.value - 1) * userPageSize.value
  return filteredUsers.value.slice(start, start + userPageSize.value)
})

function roleBadge(code) {
  if (code === 'Admin') return 'badge-info'
  if (code === 'Manager') return 'badge-warn'
  return 'badge-pos'
}

const pagedPermissions = computed(() => {
  const list = matrix.value?.permissions || []
  const start = (permPage.value - 1) * permPageSize.value
  return list.slice(start, start + permPageSize.value)
})
const notice = ref('')
const errorMsg = ref('')
const showModal = ref(false)
const editingId = ref(null)

const form = reactive({
  username: '',
  password: '',
  fullName: '',
  email: '',
  roleID: 2
})

async function loadAll() {
  const [uRes, mRes] = await Promise.all([
    api.get('/users'),
    api.get('/users/permissions-matrix')
  ])
  users.value = uRes.data
  matrix.value = mRes.data
}

function openCreate() {
  editingId.value = null
  const mgrRole = matrix.value?.roles?.find(r => r.roleCode === 'Manager')
  Object.assign(form, { username: '', password: '', fullName: '', email: '', roleID: mgrRole?.roleID || 2 })
  showModal.value = true
}

function openEdit(u) {
  editingId.value = u.userID
  Object.assign(form, {
    username: u.username,
    password: '',
    fullName: u.fullName,
    email: u.email,
    roleID: u.roleID
  })
  showModal.value = true
}

async function save() {
  errorMsg.value = ''
  notice.value = ''
  try {
    if (editingId.value) {
      await api.put(`/users/${editingId.value}`, {
        fullName: form.fullName,
        email: form.email,
        roleID: Number(form.roleID),
        newPassword: form.password || null
      })
      notice.value = 'Đã cập nhật tài khoản.'
    } else {
      await api.post('/users', {
        username: form.username,
        password: form.password,
        fullName: form.fullName,
        email: form.email,
        roleID: Number(form.roleID)
      })
      notice.value = 'Đã tạo tài khoản mới.'
    }
    showModal.value = false
    await loadAll()
  } catch (err) {
    errorMsg.value = err.response?.data?.message || 'Không thể lưu tài khoản.'
  }
}

async function toggleLock(u) {
  await api.patch(`/users/${u.userID}/status`, { isActive: !u.isActive })
  await loadAll()
}

onMounted(loadAll)
</script>
