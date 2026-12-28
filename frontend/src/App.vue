<template>
  <div v-if="showShell" class="layout">
    <div v-if="mobileNavOpen" class="sidebar-backdrop" aria-hidden="true" @click="mobileNavOpen = false" />

    <aside class="sidebar" :class="{ open: mobileNavOpen }" aria-label="Thanh điều hướng bên">
      <div class="sidebar-brand">
        <div class="sidebar-logo" aria-hidden="true">
          <LotusLogo :size="24" />
        </div>
        <div style="min-width:0;">
          <h1>Nhà hàng Sen Việt</h1>
          <p>{{ roleBannerTitle }}</p>
        </div>
      </div>

      <nav class="sidebar-nav" aria-label="Điều hướng chính" @click="onNavClick">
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
          <div class="sidebar-avatar" aria-hidden="true">{{ getInitials(auth.user?.fullName) }}</div>
          <div style="min-width:0;">
            <div style="font-weight:700;color:var(--text-strong);white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">
              {{ auth.user?.fullName }}
            </div>
            <div style="color:var(--muted);font-size:11.5px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">
              {{ auth.user?.roleName }} • {{ auth.user?.username }}
            </div>
          </div>
        </div>
        <button class="sidebar-logout-btn" style="display:flex;align-items:center;justify-content:center;gap:6px;" @click="onLogout">
          <AppIcon name="logout" :size="14" /> Đăng xuất
        </button>
      </div>
    </aside>

    <div class="layout-main">
      <header class="topbar">
        <div class="topbar-left">
          <button
            class="mobile-menu-btn"
            type="button"
            aria-label="Mở menu điều hướng"
            @click="mobileNavOpen = !mobileNavOpen"
          >
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round">
              <line x1="3" y1="6" x2="21" y2="6" />
              <line x1="3" y1="12" x2="21" y2="12" />
              <line x1="3" y1="18" x2="21" y2="18" />
            </svg>
          </button>
          <div class="topbar-title-group">
            <span class="topbar-breadcrumb">{{ roleBannerTitle }}</span>
            <span class="topbar-sep">/</span>
            <span class="topbar-page-title">{{ currentPageTitle }}</span>
          </div>
        </div>

        <div class="topbar-right">
          <span class="topbar-role-pill">
            <span class="topbar-role-dot" aria-hidden="true"></span>
            {{ auth.user?.roleName || auth.user?.roleCode }}
          </span>
          <router-link to="/" class="topbar-portal-link" title="Mở Cổng Khách hàng">
            <AppIcon name="globe" :size="15" />
            <span>Trang chủ</span>
          </router-link>
        </div>
      </header>

      <main class="main-content">
        <router-view v-slot="{ Component }">
          <Transition name="page-fade" mode="out-in">
            <component :is="Component" />
          </Transition>
        </router-view>
      </main>
    </div>
  </div>
  <router-view v-else v-slot="{ Component }">
    <Transition name="page-fade" mode="out-in">
      <component :is="Component" />
    </Transition>
  </router-view>
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from './stores/auth'
import AppIcon from './components/AppIcon.vue'
import LotusLogo from './components/LotusLogo.vue'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

const mobileNavOpen = ref(false)

const showShell = computed(() =>
  auth.isAuthenticated &&
  ['Admin', 'Manager'].includes(auth.user?.roleCode) &&
  !route.meta.standalone
)

const roleBannerTitle = computed(() => {
  return auth.isAdmin ? 'Quản trị Hệ thống' : 'Quản lý Nhà hàng'
})

const ROUTE_TITLES = {
  dashboard: 'Dashboard & Báo cáo',
  restaurants: 'Nhà hàng & Thực đơn',
  employees: 'Quản lý nhân viên',
  reviews: 'Đánh giá & Import CSV',
  corrections: 'Kiểm duyệt & Hiệu chỉnh AI',
  experiments: 'Thử nghiệm mô hình',
  users: 'Tài khoản & Phân quyền',
  config: 'Cấu hình AI & Nhật ký',
  profile: 'Thông tin cá nhân'
}

const currentPageTitle = computed(() => ROUTE_TITLES[route.name] || 'Tổng quan')

watch(() => route.fullPath, () => {
  mobileNavOpen.value = false
})

function onNavClick(e) {
  if (e.target.closest('a')) {
    mobileNavOpen.value = false
  }
}

function getInitials(name) {
  if (!name) return 'SV'
  const parts = name.trim().split(/\s+/)
  return parts.length >= 2 ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase() : name.slice(0, 2).toUpperCase()
}

async function onLogout() {
  await auth.logout()
  router.push('/')
}
</script>
