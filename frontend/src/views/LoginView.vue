<template>
  <div class="rz-auth-page">
    <img src="/images/hero-restaurant.jpg?v=3" alt="Không gian ẩm thực Nhà hàng Sen Việt" class="rz-auth-bg" />
    <div class="rz-auth-scrim" aria-hidden="true" />

    <div class="rz-auth-card">
      <div class="rz-auth-brand">
        <div class="rz-auth-logo" aria-hidden="true">
          <LotusLogo :size="28" />
        </div>
        <h1 class="rz-auth-title">Nhà hàng Sen Việt</h1>
        <p class="rz-auth-sub">Hệ thống Quản lý &amp; Cổng Khách hàng</p>
      </div>

      <div class="rz-auth-tabs" role="tablist">
        <button
          type="button"
          role="tab"
          :aria-selected="mode === 'login'"
          class="rz-auth-tab"
          :class="{ active: mode === 'login' }"
          @click="mode = 'login'; error = ''"
        >
          Đăng nhập
        </button>
        <button
          type="button"
          role="tab"
          :aria-selected="mode === 'register'"
          class="rz-auth-tab"
          :class="{ active: mode === 'register' }"
          @click="mode = 'register'; error = ''"
        >
          Đăng ký khách
        </button>
      </div>

      <div v-if="error" class="alert alert-error" style="margin-bottom:14px;">{{ error }}</div>

      <form v-if="mode === 'login'" @submit.prevent="handleLogin">
        <div class="form-group">
          <label for="login-username">Tên đăng nhập</label>
          <input
            id="login-username"
            v-model="username"
            class="input"
            style="width:100%;"
            placeholder="Nhập tên đăng nhập"
            autocomplete="username"
            required
          />
        </div>
        <div class="form-group">
          <label for="login-password">Mật khẩu</label>
          <input
            id="login-password"
            v-model="password"
            type="password"
            class="input"
            style="width:100%;"
            placeholder="Nhập mật khẩu"
            autocomplete="current-password"
            required
          />
        </div>
        <button type="submit" class="btn btn-primary rz-auth-submit" :disabled="loading">
          {{ loading ? 'Đang đăng nhập...' : 'Đăng nhập' }}
        </button>
      </form>

      <form v-else @submit.prevent="handleRegister">
        <div class="form-group">
          <label for="reg-fullname">Họ và tên</label>
          <input id="reg-fullname" v-model="reg.fullName" class="input" style="width:100%;" placeholder="Nguyễn Văn A" required />
        </div>
        <div class="form-group">
          <label for="reg-email">Email</label>
          <input id="reg-email" v-model="reg.email" type="email" class="input" style="width:100%;" placeholder="email@example.com" required />
        </div>
        <div class="form-group">
          <label for="reg-username">Tên đăng nhập</label>
          <input id="reg-username" v-model="reg.username" class="input" style="width:100%;" placeholder="Tên đăng nhập của bạn" required />
        </div>
        <div class="form-group">
          <label for="reg-password">Mật khẩu (tối thiểu 6 ký tự)</label>
          <input id="reg-password" v-model="reg.password" type="password" class="input" style="width:100%;" placeholder="Tối thiểu 6 ký tự" required />
        </div>
        <button type="submit" class="btn btn-primary rz-auth-submit" :disabled="loading">
          {{ loading ? 'Đang đăng ký...' : 'Tạo tài khoản Khách hàng' }}
        </button>
      </form>

      <div class="rz-auth-footer">
        <router-link to="/" class="rz-auth-back">← Quay lại Trang chủ</router-link>
      </div>
    </div>
  </div>
</template>

<script setup>
import { reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import LotusLogo from '../components/LotusLogo.vue'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const mode = ref('login')
const username = ref('')
const password = ref('')
const reg = reactive({ fullName: '', email: '', username: '', password: '' })
const loading = ref(false)
const error = ref('')

function getAfterLoginPath(roleCode) {
  const redirect = typeof route.query.redirect === 'string' ? route.query.redirect : ''
  if (redirect && redirect.startsWith('/') && !redirect.startsWith('//')) {
    return redirect
  }
  return roleCode === 'Customer' ? '/' : '/dashboard'
}

async function handleLogin() {
  loading.value = true
  error.value = ''
  try {
    const data = await auth.login(username.value, password.value)
    router.push(getAfterLoginPath(data.user?.roleCode))
  } catch (err) {
    error.value = err.response?.data?.message || 'Đăng nhập thất bại. Vui lòng kiểm tra lại.'
  } finally {
    loading.value = false
  }
}

async function handleRegister() {
  loading.value = true
  error.value = ''
  try {
    await auth.register(reg)
    router.push(getAfterLoginPath('Customer'))
  } catch (err) {
    error.value = err.response?.data?.message || 'Đăng ký thất bại.'
  } finally {
    loading.value = false
  }
}
</script>

<style scoped>
.rz-auth-page {
  position: relative;
  min-height: 100vh;
  width: 100%;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 24px;
  overflow: hidden;
  background: var(--ink-900);
}

.rz-auth-bg {
  position: fixed;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
  transform: scale(1.02);
  filter: brightness(0.84) saturate(1.06);
}

.rz-auth-scrim {
  position: fixed;
  inset: 0;
  background: radial-gradient(circle at center, rgba(27, 22, 17, 0.25) 0%, rgba(27, 22, 17, 0.56) 100%);
  backdrop-filter: blur(2px);
}

.rz-auth-card {
  position: relative;
  z-index: 2;
  width: 100%;
  max-width: 430px;
  background: rgba(255, 255, 255, 0.96);
  backdrop-filter: blur(18px);
  border: 1px solid rgba(255, 255, 255, 0.72);
  border-radius: 24px;
  padding: 34px 32px 26px;
  box-shadow: 0 28px 70px rgba(27, 22, 17, 0.34);
}

.rz-auth-brand {
  text-align: center;
  margin-bottom: 22px;
}

.rz-auth-logo {
  width: 54px;
  height: 54px;
  margin: 0 auto 12px;
  border-radius: 16px;
  background: var(--primary-soft);
  border: 1px solid var(--primary-border);
  color: var(--primary);
  display: flex;
  align-items: center;
  justify-content: center;
}

.rz-auth-title {
  margin: 0;
  font-size: 23px;
  font-weight: 800;
  color: var(--ink-900);
  letter-spacing: -0.025em;
}

.rz-auth-sub {
  margin: 5px 0 0;
  font-size: 13px;
  color: var(--ink-500);
}

.rz-auth-tabs {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 6px;
  padding: 5px;
  background: var(--surface-muted);
  border: 1px solid var(--line);
  border-radius: 12px;
  margin-bottom: 20px;
}

.rz-auth-tab {
  min-height: 38px;
  border: none;
  border-radius: 9px;
  background: transparent;
  color: var(--ink-500);
  font-family: inherit;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.16s ease;
}

.rz-auth-tab.active {
  background: var(--surface);
  color: var(--ink-900);
  box-shadow: 0 2px 6px rgba(27, 22, 17, 0.08);
}

.rz-auth-submit {
  width: 100%;
  min-height: 44px;
  margin-top: 6px;
  font-size: 14px;
  font-weight: 700;
  border-radius: 12px;
}

.rz-auth-footer {
  margin-top: 20px;
  padding-top: 16px;
  border-top: 1px solid var(--line);
  text-align: center;
}

.rz-auth-back {
  font-size: 13px;
  font-weight: 600;
  color: var(--ink-500);
  transition: color 0.15s ease;
}

.rz-auth-back:hover {
  color: var(--primary);
}
</style>
