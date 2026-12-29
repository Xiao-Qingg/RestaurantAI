<template>
  <div v-if="showShell" class="rz-shell">
    <div v-if="mobileNavOpen" class="rz-backdrop" aria-hidden="true" @click="mobileNavOpen = false" />

    <aside class="rz-sidebar" :class="{ open: mobileNavOpen }" aria-label="Menu điều hướng">
      <div class="rz-brand">
        <div class="rz-brand-mark" aria-hidden="true">
          <LotusLogo :size="24" />
        </div>
        <div style="min-width:0;">
          <h1 class="rz-brand-title">Sen Việt</h1>
          <p class="rz-brand-sub">{{ roleBannerTitle }}</p>
        </div>
      </div>

      <nav class="rz-nav" aria-label="Điều hướng chính" @click="onNavClick">
        <template v-if="auth.isAdmin">
          <div class="rz-nav-group">Hệ thống</div>
          <router-link to="/dashboard" class="rz-nav-link"><AppIcon name="dashboard" /> Tổng quan</router-link>
          <router-link to="/restaurants" class="rz-nav-link"><AppIcon name="store" /> Nhà hàng &amp; Thực đơn</router-link>
          <router-link to="/reviews" class="rz-nav-link"><AppIcon name="message" /> Quản lý Đánh giá</router-link>
          <router-link to="/ai-analysis" class="rz-nav-link"><AppIcon name="flask" /> Phân tích AI</router-link>
          <router-link to="/users" class="rz-nav-link"><AppIcon name="users" /> Tài khoản &amp; Quyền</router-link>
          <router-link to="/employees" class="rz-nav-link"><AppIcon name="user" /> Nhân viên</router-link>
          <router-link to="/config" class="rz-nav-link"><AppIcon name="settings" /> Cấu hình AI</router-link>
          <router-link to="/experiments" class="rz-nav-link"><AppIcon name="flask" /> Thử nghiệm</router-link>
          <router-link to="/profile" class="rz-nav-link"><AppIcon name="user" /> Cá nhân</router-link>
        </template>

        <template v-else>
          <div class="rz-nav-group">Vận hành</div>
          <router-link to="/dashboard" class="rz-nav-link"><AppIcon name="dashboard" /> Tổng quan</router-link>
          <router-link to="/restaurants" class="rz-nav-link"><AppIcon name="store" /> Nhà hàng &amp; Thực đơn</router-link>
          <router-link to="/employees" class="rz-nav-link"><AppIcon name="users" /> Nhân viên</router-link>
          <router-link to="/reviews" class="rz-nav-link"><AppIcon name="message" /> Quản lý Đánh giá</router-link>

          <div class="rz-nav-group">Chất lượng &amp; AI</div>
          <router-link to="/ai-analysis" class="rz-nav-link"><AppIcon name="flask" /> Phân tích AI</router-link>
          <router-link to="/corrections" class="rz-nav-link"><AppIcon name="check" /> Kiểm duyệt AI</router-link>
          <router-link to="/experiments" class="rz-nav-link"><AppIcon name="flask" /> Thử nghiệm</router-link>

          <div class="rz-nav-group">Tài khoản</div>
          <router-link to="/profile" class="rz-nav-link"><AppIcon name="user" /> Cá nhân</router-link>
        </template>

        <router-link to="/" class="rz-nav-link rz-nav-portal">
          <AppIcon name="globe" /> Trang chủ khách
        </router-link>
      </nav>

      <div class="rz-sidebar-foot">
        <div class="rz-user-card">
          <div class="rz-avatar" aria-hidden="true">{{ getInitials(auth.user?.fullName) }}</div>
          <div style="min-width:0;">
            <div class="rz-user-name">{{ auth.user?.fullName }}</div>
            <div class="rz-user-meta">{{ auth.user?.roleName }} • {{ auth.user?.username }}</div>
          </div>
        </div>
        <button class="rz-logout-btn" @click="onLogout">
          <AppIcon name="logout" :size="14" /> Đăng xuất
        </button>
      </div>
    </aside>

    <div class="rz-main-wrap">
      <header class="rz-topbar">
        <div class="rz-topbar-left">
          <button class="rz-menu-btn" type="button" aria-label="Mở menu" @click="mobileNavOpen = !mobileNavOpen">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round">
              <line x1="3" y1="6" x2="21" y2="6" />
              <line x1="3" y1="12" x2="21" y2="12" />
              <line x1="3" y1="18" x2="21" y2="18" />
            </svg>
          </button>
          <div class="rz-topbar-heading">
            <span class="rz-topbar-kicker">Nhà hàng Sen Việt • {{ roleBannerTitle }}</span>
            <span class="rz-topbar-title">{{ currentPageTitle }}</span>
          </div>
        </div>

        <div class="rz-topbar-right">
          <span class="rz-role-chip">
            <span class="rz-role-dot" aria-hidden="true"></span>
            {{ auth.user?.roleName || auth.user?.roleCode }}
          </span>
          <router-link to="/" class="rz-portal-btn">
            <AppIcon name="globe" :size="15" />
            <span>Xem trang khách</span>
          </router-link>
        </div>
      </header>

      <main class="rz-content">
        <router-view v-slot="{ Component }">
          <Transition name="page-fade" mode="out-in">
            <component :is="Component" :key="route.name" />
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

const roleBannerTitle = computed(() => (auth.isAdmin ? 'Quản trị hệ thống' : 'Quản lý nhà hàng'))

const ROUTE_TITLES = {
  dashboard: 'Tổng quan & Báo cáo',
  restaurants: 'Nhà hàng & Thực đơn',
  employees: 'Quản lý nhân viên',
  reviews: 'Quản lý Đánh giá',
  'ai-analysis': 'Phân tích AI (ABSA)',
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
  if (e.target.closest('a')) mobileNavOpen.value = false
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
