import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '../stores/auth'

import LoginView from '../views/LoginView.vue'
import CustomerPortalView from '../views/CustomerPortalView.vue'
import DashboardView from '../views/DashboardView.vue'
import ReviewsView from '../views/ReviewsView.vue'
import CorrectionsView from '../views/CorrectionsView.vue'
import RestaurantsView from '../views/RestaurantsView.vue'
import EmployeesView from '../views/EmployeesView.vue'
import ExperimentsView from '../views/ExperimentsView.vue'
import UsersView from '../views/UsersView.vue'
import ConfigView from '../views/ConfigView.vue'
import ProfileView from '../views/ProfileView.vue'

const routes = [
  { path: '/', name: 'home', component: CustomerPortalView, meta: { public: true, standalone: true } },
  { path: '/danh-gia/:id', name: 'review-detail', component: CustomerPortalView, meta: { public: true, standalone: true } },
  { path: '/login', name: 'login', component: LoginView, meta: { public: true, standalone: true } },
  { path: '/dashboard', name: 'dashboard', component: DashboardView, meta: { staffOnly: true, permission: 'dashboard.view' } },
  { path: '/reviews', name: 'reviews', component: ReviewsView, meta: { staffOnly: true, permission: 'reviews.view', roles: ['Admin', 'Manager'], mode: 'reviews' } },
  { path: '/ai-analysis', name: 'ai-analysis', component: ReviewsView, meta: { staffOnly: true, permission: 'reviews.view', roles: ['Admin', 'Manager'], mode: 'ai' } },
  { path: '/corrections', name: 'corrections', component: CorrectionsView, meta: { staffOnly: true, permission: 'corrections.review', roles: ['Manager'] } },
  { path: '/restaurants', name: 'restaurants', component: RestaurantsView, meta: { staffOnly: true, roles: ['Admin', 'Manager'] } },
  { path: '/employees', name: 'employees', component: EmployeesView, meta: { staffOnly: true, roles: ['Admin', 'Manager'] } },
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
    return auth.isCustomer ? { name: 'home' } : { name: 'dashboard' }
  }
  if (to.meta.staffOnly && auth.isCustomer) {
    return { name: 'home' }
  }
  if (to.meta.roles && !to.meta.roles.includes(auth.user?.roleCode)) {
    return { name: 'dashboard' }
  }
  if (to.meta.permission && !auth.hasPermission(to.meta.permission)) {
    return { name: 'dashboard' }
  }
})

export default router
