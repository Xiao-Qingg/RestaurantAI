<template>
  <div class="login-page">
    <img src="/images/hero-restaurant.jpg" alt="Không gian Nhà hàng Sen Việt" class="login-bg-img" />
    <div class="login-overlay"></div>

    <div class="login-card">
      <div class="login-brand">
        <div class="login-logo">
          <LotusLogo :size="28" />
        </div>
        <div>
          <h1 class="login-brand-name font-serif">Nhà hàng Sen Việt</h1>
          <div class="login-brand-sub">Ẩm thực Việt Nam 3 miền</div>
        </div>
      </div>

      <div class="login-tabs" role="tablist">
        <button
          type="button"
          class="login-tab"
          :class="{ active: mode === 'login' }"
          @click="mode = 'login'; error = ''"
        >
          Đăng nhập
        </button>
        <button
          type="button"
          class="login-tab"
          :class="{ active: mode === 'register' }"
          @click="mode = 'register'; error = ''"
        >
          Đăng ký Khách hàng
        </button>
      </div>

      <div v-if="error" class="alert alert-error" style="margin-bottom:14px;">{{ error }}</div>

      <form v-if="mode === 'login'" @submit.prevent="handleLogin">
        <div class="form-group">
          <label for="login-username">Tên đăng nhập hoặc Email</label>
          <input
            id="login-username"
            v-model="username"
            class="input login-input"
            placeholder="Nhập tên đăng nhập hoặc email"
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
            class="input login-input"
            placeholder="Nhập mật khẩu"
            autocomplete="current-password"
            required
          />
        </div>
        <button class="login-submit-btn" :disabled="loading">
          {{ loading ? 'Đang đăng nhập...' : 'Đăng nhập' }}
        </button>
      </form>

      <form v-else @submit.prevent="handleRegister">
        <div class="form-group">
          <label for="reg-fullname">Họ và tên</label>
          <input
            id="reg-fullname"
            v-model="reg.fullName"
            class="input login-input"
            placeholder="Nguyễn Văn A"
            required
          />
        </div>
        <div class="form-group">
          <label for="reg-email">Email</label>
          <input
            id="reg-email"
            v-model="reg.email"
            type="email"
            class="input login-input"
            placeholder="email@example.com"
            required
          />
        </div>
        <div class="form-group">
          <label for="reg-username">Tên đăng nhập</label>
          <input
            id="reg-username"
            v-model="reg.username"
            class="input login-input"
            placeholder="Tên đăng nhập của bạn"
            required
          />
        </div>
        <div class="form-group">
          <label for="reg-password">Mật khẩu (tối thiểu 6 ký tự)</label>
          <input
            id="reg-password"
            v-model="reg.password"
            type="password"
            class="input login-input"
            placeholder="Tối thiểu 6 ký tự"
            required
          />
        </div>
        <button class="login-submit-btn" :disabled="loading">
          {{ loading ? 'Đang đăng ký...' : 'Tạo tài khoản Khách hàng' }}
        </button>
      </form>

      <div class="login-footer">
        <router-link to="/portal" class="login-back-link">
          ← Quay lại Cổng Khách hàng
        </router-link>
      </div>
    </div>
  </div>
</template>

<script setup>
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import LotusLogo from '../components/LotusLogo.vue'

const router = useRouter()
const auth = useAuthStore()
const mode = ref('login')
const username = ref('')
const password = ref('')
const reg = reactive({ fullName: '', email: '', username: '', password: '' })
const loading = ref(false)
const error = ref('')

async function handleLogin() {
  loading.value = true
  error.value = ''
  try {
    const data = await auth.login(username.value, password.value)
    router.push(data.user?.roleCode === 'Customer' ? '/portal' : '/dashboard')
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
    router.push('/portal')
  } catch (err) {
    error.value = err.response?.data?.message || 'Đăng ký thất bại.'
  } finally {
    loading.value = false
  }
}
</script>

<style scoped>
.login-page {
  position: relative;
  min-height: 100vh;
  width: 100%;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 24px;
  overflow: hidden;
  background: #1c1917;
}

.login-bg-img {
  position: fixed;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
  filter: brightness(0.88);
  z-index: 0;
}

.login-overlay {
  position: fixed;
  inset: 0;
  background: linear-gradient(
    180deg,
    rgba(20, 17, 15, 0.45) 0%,
    rgba(20, 17, 15, 0.62) 100%
  );
  backdrop-filter: blur(2px);
  z-index: 1;
}

.login-card {
  position: relative;
  z-index: 2;
  width: 100%;
  max-width: 430px;
  background: rgba(249, 247, 243, 0.94);
  backdrop-filter: blur(14px);
  border: 1px solid rgba(255, 255, 255, 0.5);
  border-radius: 6px;
  padding: 36px 34px 28px;
  box-shadow: 0 24px 64px rgba(0, 0, 0, 0.32);
}

.login-brand {
  display: flex;
  align-items: center;
  gap: 13px;
  margin-bottom: 24px;
}

.login-logo {
  width: 46px;
  height: 46px;
  border-radius: 50%;
  background: #f3efe7;
  color: #1e3a2f;
  border: 1px solid #1e3a2f;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

.login-brand-name {
  margin: 0;
  font-size: 21px;
  font-weight: 700;
  color: #1c1917;
  line-height: 1.15;
}

.login-brand-sub {
  margin-top: 2px;
  font-size: 11px;
  text-transform: uppercase;
  letter-spacing: 0.1em;
  color: #57534e;
}

.login-tabs {
  display: flex;
  gap: 20px;
  border-bottom: 1px solid #d6d0c4;
  margin-bottom: 20px;
}

.login-tab {
  background: transparent;
  border: none;
  border-bottom: 2px solid transparent;
  padding: 8px 0 10px;
  margin-bottom: -1px;
  font-size: 13.5px;
  font-weight: 500;
  color: #78716c;
  cursor: pointer;
  transition: color 0.15s, border-color 0.15s;
}

.login-tab:hover {
  color: #1c1917;
}

.login-tab.active {
  color: #1e3a2f;
  font-weight: 600;
  border-bottom-color: #1e3a2f;
}

.login-input {
  width: 100%;
  background: #ffffff;
  border: 1px solid #d6d0c4;
  border-radius: 3px;
  padding: 10px 12px;
  font-size: 14px;
  color: #1c1917;
}

.login-input:focus {
  border-color: #1e3a2f;
  outline: none;
}

.login-submit-btn {
  width: 100%;
  margin-top: 10px;
  padding: 11px 16px;
  background: #1e3a2f;
  color: #f9f7f3;
  border: 1px solid #1e3a2f;
  border-radius: 3px;
  font-size: 14px;
  font-weight: 600;
  letter-spacing: 0.02em;
  cursor: pointer;
  transition: background 0.15s;
}

.login-submit-btn:hover:not(:disabled) {
  background: #162b22;
}

.login-submit-btn:disabled {
  opacity: 0.65;
  cursor: not-allowed;
}

.login-footer {
  margin-top: 22px;
  padding-top: 16px;
  border-top: 1px solid #e5e0d8;
  text-align: center;
}

.login-back-link {
  font-size: 13px;
  color: #57534e;
  text-decoration: none;
  transition: color 0.15s;
}

.login-back-link:hover {
  color: #1e3a2f;
  text-decoration: underline;
  text-underline-offset: 3px;
}

@media (max-width: 480px) {
  .login-card {
    padding: 28px 22px 22px;
  }
}
</style>
