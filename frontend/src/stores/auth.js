import { defineStore } from 'pinia'
import api from '../services/api'

export const useAuthStore = defineStore('auth', {
  state: () => ({
    token: localStorage.getItem('token') || '',
    user: JSON.parse(localStorage.getItem('user') || 'null')
  }),
  getters: {
    isAuthenticated: (state) => Boolean(state.token && state.user),
    isAdmin: (state) => state.user?.roleCode === 'Admin',
    isManager: (state) => state.user?.roleCode === 'Manager',
    isCustomer: (state) => state.user?.roleCode === 'Customer',
    isStaff: (state) => state.user?.roleCode === 'Admin' || state.user?.roleCode === 'Manager',
    permissions: (state) => state.user?.permissions || []
  },
  actions: {
    hasPermission(code) {
      if (this.isAdmin) return true
      return this.permissions.includes(code)
    },
    async login(username, password) {
      const { data } = await api.post('/auth/login', { username, password })
      this.token = data.token
      this.user = data.user
      localStorage.setItem('token', data.token)
      localStorage.setItem('user', JSON.stringify(data.user))
      return data
    },
    async register(payload) {
      const { data } = await api.post('/auth/register', payload)
      this.token = data.token
      this.user = data.user
      localStorage.setItem('token', data.token)
      localStorage.setItem('user', JSON.stringify(data.user))
      return data
    },
    async refreshMe() {
      if (!this.token) return
      const { data } = await api.get('/auth/me')
      this.user = data
      localStorage.setItem('user', JSON.stringify(data))
    },
    async logout() {
      try {
        if (this.token) await api.post('/auth/logout')
      } catch {}
      this.token = ''
      this.user = null
      localStorage.removeItem('token')
      localStorage.removeItem('user')
    }
  }
})
