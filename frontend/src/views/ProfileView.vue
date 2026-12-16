<template>
  <div>
    <div class="page-header">
      <div>
        <h2>Thông tin cá nhân &amp; Đổi mật khẩu</h2>
        <p class="page-subtitle">Cập nhật thông tin tài khoản đang đăng nhập</p>
      </div>
    </div>

    <div v-if="notice" class="alert alert-success">{{ notice }}</div>
    <div v-if="errorMsg" class="alert alert-error">{{ errorMsg }}</div>

    <div class="grid-2">
      <div class="card">
        <h3 class="card-title">Thông tin cơ bản</h3>
        <div class="form-group"><label>Username</label><input :value="auth.user?.username" class="input" style="width:100%;" disabled /></div>
        <div class="form-group"><label>Vai trò</label><input :value="auth.user?.roleName" class="input" style="width:100%;" disabled /></div>
        <div class="form-group"><label>Họ tên</label><input v-model="profile.fullName" class="input" style="width:100%;" /></div>
        <div class="form-group"><label>Email</label><input v-model="profile.email" class="input" style="width:100%;" /></div>
        <button class="btn btn-primary" @click="saveProfile">Lưu thông tin</button>
      </div>

      <div class="card">
        <h3 class="card-title">Đổi mật khẩu</h3>
        <div class="form-group"><label>Mật khẩu hiện tại</label><input v-model="pwd.currentPassword" type="password" class="input" style="width:100%;" /></div>
        <div class="form-group"><label>Mật khẩu mới</label><input v-model="pwd.newPassword" type="password" class="input" style="width:100%;" /></div>
        <button class="btn btn-primary" @click="changePassword">Đổi mật khẩu</button>
      </div>
    </div>
  </div>
</template>

<script setup>
import { reactive, ref } from 'vue'
import api from '../services/api'
import { useAuthStore } from '../stores/auth'

const auth = useAuthStore()
const notice = ref('')
const errorMsg = ref('')
const profile = reactive({
  fullName: auth.user?.fullName || '',
  email: auth.user?.email || ''
})
const pwd = reactive({ currentPassword: '', newPassword: '' })

async function saveProfile() {
  notice.value = ''
  errorMsg.value = ''
  try {
    const { data } = await api.put('/auth/profile', profile)
    await auth.refreshMe()
    notice.value = data.message
  } catch (err) {
    errorMsg.value = err.response?.data?.message || 'Cập nhật thất bại.'
  }
}

async function changePassword() {
  notice.value = ''
  errorMsg.value = ''
  try {
    const { data } = await api.post('/auth/change-password', pwd)
    pwd.currentPassword = ''
    pwd.newPassword = ''
    notice.value = data.message
  } catch (err) {
    errorMsg.value = err.response?.data?.message || 'Đổi mật khẩu thất bại.'
  }
}
</script>
