<template>
  <div class="login-page">
    <div class="login-shell">
      <!-- Cột trái: Ảnh không gian Nhà hàng Sen Việt -->
      <div class="login-visual">
        <img src="/images/hero-restaurant.jpg" alt="Nhà hàng Sen Việt" class="login-bg-img" />
        <div class="login-visual-overlay"></div>
        <div class="login-visual-content">
          <div class="login-brand">
            <div class="login-logo font-serif" style="font-weight:800;font-size:16px;letter-spacing:0.5px;">SV</div>
            <div>
              <div style="font-weight:800;font-size:18px;">Nhà hàng Sen Việt</div>
              <div style="font-size:12px;color:#fde68a;">RestaurantAI • ABSA System</div>
            </div>
          </div>
          <h2>Quản lý Nhà hàng tích hợp AI phân tích chất lượng dịch vụ</h2>
          <p>
            Lắng nghe mọi trải nghiệm thực khách qua mô hình AI phân tích khía cạnh &amp; cảm xúc (Baseline ML &amp; LLM),
            hỗ trợ kiểm duyệt minh bạch và thống kê trực quan.
          </p>
          <router-link to="/portal" class="login-portal-btn">
            🌐 Khám phá Cổng Khách hàng (không cần đăng nhập) →
          </router-link>
        </div>
      </div>

      <!-- Cột phải: Form Đăng nhập / Đăng ký -->
      <div class="login-form-wrap">
        <div class="tabs" style="margin-bottom:16px;">
          <button class="tab-btn" :class="{ active: mode === 'login' }" @click="mode = 'login'; error = ''">Đăng nhập</button>
          <button class="tab-btn" :class="{ active: mode === 'register' }" @click="mode = 'register'; error = ''">Đăng ký Khách hàng</button>
        </div>

        <div v-if="error" class="alert alert-error">{{ error }}</div>

        <form v-if="mode === 'login'" @submit.prevent="handleLogin">
          <div class="form-group">
            <label>Tên đăng nhập / Email</label>
            <input v-model="username" class="input" style="width:100%;" placeholder="admin, manager1 hoặc lethaovy" required />
          </div>
          <div class="form-group">
            <label>Mật khẩu</label>
            <input v-model="password" type="password" class="input" style="width:100%;" placeholder="Nhập mật khẩu" required />
          </div>
          <button class="btn btn-primary" style="width:100%;margin-top:8px;padding:10px;" :disabled="loading">
            {{ loading ? 'Đang đăng nhập...' : 'Đăng nhập hệ thống' }}
          </button>
        </form>

        <form v-else @submit.prevent="handleRegister">
          <div class="form-group">
            <label>Họ tên</label>
            <input v-model="reg.fullName" class="input" style="width:100%;" placeholder="Nguyễn Văn A" required />
          </div>
          <div class="form-group">
            <label>Email</label>
            <input v-model="reg.email" type="email" class="input" style="width:100%;" placeholder="email@example.com" required />
          </div>
          <div class="form-group">
            <label>Tên đăng nhập</label>
            <input v-model="reg.username" class="input" style="width:100%;" placeholder="khachhang01" required />
          </div>
          <div class="form-group">
            <label>Mật khẩu (tối thiểu 6 ký tự)</label>
            <input v-model="reg.password" type="password" class="input" style="width:100%;" required />
          </div>
          <button class="btn btn-primary" style="width:100%;margin-top:8px;padding:10px;" :disabled="loading">
            {{ loading ? 'Đang đăng ký...' : 'Tạo tài khoản Khách hàng' }}
          </button>
        </form>

        <div class="alert alert-info" style="margin-top:18px;margin-bottom:0;font-size:12.5px;">
          <strong>Tài khoản demo nhanh (3 vai trò):</strong><br />
          • Admin: <code>admin</code> / <code>Admin@123</code><br />
          • Manager: <code>manager1</code> / <code>Manager@123</code><br />
          • Khách hàng: <code>lethaovy</code>, <code>nguyenminhduc</code>, <code>tranhaianh</code> / <code>Customer@123</code>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'

const router = useRouter()
const auth = useAuthStore()
const mode = ref('login')
const username = ref('admin')
const password = ref('Admin@123')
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
  min-height: 100vh;
  background: linear-gradient(135deg, #f8fafc 0%, #fffbeb 55%, #f0f9ff 100%);
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 20px;
}

.login-shell {
  width: 100%;
  max-width: 920px;
  background: #fff;
  border: 1px solid #e2e8f0;
  border-radius: 20px;
  overflow: hidden;
  display: grid;
  grid-template-columns: 1.15fr 1fr;
  box-shadow: 0 20px 50px rgba(15, 23, 42, 0.08);
}

@media (max-width: 780px) {
  .login-shell { grid-template-columns: 1fr; }
  .login-visual { min-height: 240px; }
}

.login-visual {
  position: relative;
  min-height: 500px;
  display: flex;
  align-items: flex-end;
  color: #fff;
}

.login-bg-img {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.login-visual-overlay {
  position: absolute;
  inset: 0;
  background: linear-gradient(180deg, rgba(15, 23, 42, 0.25) 0%, rgba(15, 23, 42, 0.72) 100%);
}

.login-visual-content {
  position: relative;
  z-index: 2;
  padding: 28px;
}

.login-brand {
  display: flex;
  align-items: center;
  gap: 10px;
  margin-bottom: 16px;
}

.login-logo {
  width: 42px;
  height: 42px;
  border-radius: 12px;
  background: linear-gradient(135deg, #f59e0b, #d97706);
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 22px;
}

.login-visual-content h2 {
  margin: 0 0 10px;
  font-size: 23px;
  line-height: 1.25;
}

.login-visual-content p {
  margin: 0 0 18px;
  font-size: 13.5px;
  color: #cbd5e1;
  line-height: 1.6;
}

.login-portal-btn {
  display: inline-block;
  padding: 9px 15px;
  border-radius: 10px;
  background: rgba(255, 255, 255, 0.14);
  border: 1px solid rgba(255, 255, 255, 0.28);
  color: #fef3c7;
  font-size: 13px;
  font-weight: 600;
}

.login-portal-btn:hover {
  background: rgba(255, 255, 255, 0.22);
}

.login-form-wrap {
  padding: 32px 30px;
  display: flex;
  flex-direction: column;
  justify-content: center;
}
</style>
