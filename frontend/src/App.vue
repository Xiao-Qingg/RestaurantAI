<template>
  <div v-if="auth.isAuthenticated && ['Admin', 'Manager'].includes(auth.user?.roleCode) && !route.meta.standalone" class="layout">
    <aside class="sidebar">
      <div class="sidebar-brand">
        <div class="sidebar-logo" aria-hidden="true">
          <LotusLogo :size="24" />
        </div>
        <div>
          <h1 class="font-serif">Nhà hàng Sen Việt</h1>
          <p>{{ roleBannerTitle }}</p>
        </div>
      </div>

      <nav class="sidebar-nav" aria-label="Điều hướng chính">
        <!-- Menu dành riêng cho Quản trị viên (Admin) -->
        <template v-if="auth.isAdmin">
          <div class="nav-section-label">Quản trị Hệ thống</div>
          <router-link to="/dashboard" class="nav-item"><AppIcon name="dashboard" /> Dashboard hệ thống</router-link>
          <router-link to="/users" class="nav-item"><AppIcon name="users" /> Tài khoản &amp; Phân quyền</router-link>
          <router-link to="/employees" class="nav-item"><AppIcon name="user" /> Quản lý nhân viên</router-link>
          <router-link to="/config" class="nav-item"><AppIcon name="settings" /> Cấu hình AI &amp; Nhật ký</router-link>
          <router-link to="/experiments" class="nav-item"><AppIcon name="flask" /> Quản lý thử nghiệm</router-link>
          <router-link to="/profile" class="nav-item"><AppIcon name="user" /> Thông tin cá nhân</router-link>
        </template>

        <!-- Menu dành riêng cho Quản lý nhà hàng (Manager) -->
        <template v-else>
          <div class="nav-section-label">Quản lý Nhà hàng</div>
          <router-link to="/dashboard" class="nav-item"><AppIcon name="dashboard" /> Dashboard &amp; Báo cáo</router-link>
          <router-link to="/restaurants" class="nav-item"><AppIcon name="store" /> Nhà hàng &amp; Thực đơn</router-link>
          <router-link to="/employees" class="nav-item"><AppIcon name="users" /> Quản lý nhân viên</router-link>

          <div class="nav-section-label">Đánh giá &amp; Phân tích AI</div>
          <router-link to="/reviews" class="nav-item"><AppIcon name="message" /> Đánh giá &amp; Import CSV</router-link>
          <router-link to="/corrections" class="nav-item"><AppIcon name="check" /> Kiểm duyệt &amp; Hiệu chỉnh AI</router-link>
          <router-link to="/experiments" class="nav-item"><AppIcon name="flask" /> Thử nghiệm mô hình</router-link>

          <div class="nav-section-label">Cá nhân</div>
          <router-link to="/profile" class="nav-item"><AppIcon name="user" /> Thông tin cá nhân</router-link>
        </template>

        <router-link to="/" class="nav-item nav-item-portal">
          <AppIcon name="globe" /> Mở Cổng Khách hàng
        </router-link>
      </nav>

      <div class="sidebar-footer">
        <div class="sidebar-user-box">
          <div class="sidebar-avatar">{{ getInitials(auth.user?.fullName) }}</div>
          <div style="min-width:0;">
            <div style="font-weight:700;color:#0f172a;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">
              {{ auth.user?.fullName }}
            </div>
            <div style="color:#64748b;font-size:11.5px;">{{ auth.user?.roleName }} • {{ auth.user?.username }}</div>
          </div>
        </div>
        <button class="sidebar-logout-btn" style="display:flex;align-items:center;justify-content:center;gap:6px;" @click="onLogout">
          <AppIcon name="logout" :size="14" /> Đăng xuất
        </button>
      </div>
    </aside>

    <main class="main-content">
      <router-view v-slot="{ Component }">
        <Transition name="page-fade" mode="out-in">
          <component :is="Component" />
        </Transition>
      </router-view>
    </main>
  </div>
  <router-view v-else v-slot="{ Component }">
    <Transition name="page-fade" mode="out-in">
      <component :is="Component" />
    </Transition>
  </router-view>
</template>

<script setup>
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from './stores/auth'
import AppIcon from './components/AppIcon.vue'
import LotusLogo from './components/LotusLogo.vue'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

const roleBannerTitle = computed(() => {
  return auth.isAdmin ? 'Quản trị Hệ thống' : 'Quản lý Nhà hàng'
})

function getInitials(name) {
  if (!name) return 'AD'
  const parts = name.trim().split(/\s+/)
  return parts.length >= 2 ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase() : name.slice(0, 2).toUpperCase()
}

async function onLogout() {
  await auth.logout()
  router.push('/')
}
</script>
