import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '../stores/auth'

import LoginView from '../views/LoginView.vue'
import CustomerPortalView from '../views/CustomerPortalView.vue'
import DashboardView from '../views/DashboardView.vue'
import ReviewsView from '../views/ReviewsView.vue'
import CorrectionsView from '../views/CorrectionsView.vue'
import RestaurantsView from '../views/RestaurantsView.vue'
import ExperimentsView from '../views/ExperimentsView.vue'
import UsersView from '../views/UsersView.vue'
import ConfigView from '../views/ConfigView.vue'
import ProfileView from '../views/ProfileView.vue'

const routes = [
  { path: '/login', name: 'login', component: LoginView, meta: { public: true, standalone: true } },
  { path: '/portal', name: 'portal', component: CustomerPortalView, meta: { public: true, standalone: true } },
  { path: '/portal/reviews/:id', name: 'portal-review-detail', component: CustomerPortalView, meta: { public: true, standalone: true } },
  {
    path: '/',
    redirect: () => {
      const auth = useAuthStore()
      return auth.isAuthenticated && !auth.isCustomer ? '/dashboard' : '/portal'
    }
  },
  { path: '/dashboard', name: 'dashboard', component: DashboardView, meta: { staffOnly: true, permission: 'dashboard.view' } },
  { path: '/reviews', name: 'reviews', component: ReviewsView, meta: { staffOnly: true, permission: 'reviews.view', roles: ['Manager'] } },
  { path: '/corrections', name: 'corrections', component: CorrectionsView, meta: { staffOnly: true, permission: 'corrections.review', roles: ['Manager'] } },
  { path: '/restaurants', name: 'restaurants', component: RestaurantsView, meta: { staffOnly: true, roles: ['Manager'] } },
  { path: '/experiments', name: 'experiments', component: ExperimentsView, meta: { staffOnly: true, permission: 'experiments.view' } },
  { path: '/users', name: 'users', component: UsersView, meta: { staffOnly: true, permission: 'users.manage', roles: ['Admin'] } },
  { path: '/config', name: 'config', component: ConfigView, meta: { staffOnly: true, permission: 'config.manage', roles: ['Admin'] } },
  { path: '/profile', name: 'profile', component: ProfileView, meta: { staffOnly: true } }
]

const router = createRouter({
  history: createWebHistory(),
  routes
})

router.beforeEach((to) => {
  const auth = useAuthStore()
  if (!to.meta.public && !auth.isAuthenticated) {
    return { name: 'login' }
  }
  if (to.name === 'login' && auth.isAuthenticated) {
    return auth.isCustomer ? { name: 'portal' } : { name: 'dashboard' }
  }
  if (to.meta.staffOnly && auth.isCustomer) {
    return { name: 'portal' }
  }
  if (to.meta.roles && !to.meta.roles.includes(auth.user?.roleCode)) {
    return { name: 'dashboard' }
  }
  if (to.meta.permission && !auth.hasPermission(to.meta.permission)) {
    return { name: 'dashboard' }
  }
})

export default router
