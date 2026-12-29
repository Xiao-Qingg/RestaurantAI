<template>
  <div>
    <div class="page-header">
      <div>
        <h2>Thông tin Nhà hàng &amp; Thực đơn</h2>
        <p class="page-subtitle">Quản lý hồ sơ nhà hàng Sen Việt và danh sách thực đơn món ăn hiển thị trên Cổng Khách hàng</p>
      </div>
      <button v-if="activeTab === 'menu' && canManageMenu" class="btn btn-primary" @click="openCreateDish">+ Thêm món ăn</button>
    </div>

    <div v-if="notice" class="alert alert-success">{{ notice }}</div>
    <div v-if="errorMsg" class="alert alert-error">{{ errorMsg }}</div>

    <!-- Banner nhận diện nhà hàng -->
    <div v-if="profile" class="admin-hero-mini">
      <img src="/images/hero-restaurant.jpg?v=3" alt="Không gian Nhà hàng Sen Việt" />
      <div class="admin-hero-mini-overlay"></div>
      <div class="admin-hero-mini-body">
        <div>
          <span class="badge badge-warn" style="margin-bottom:6px;">{{ profile.category || 'Ẩm thực Việt Nam' }}</span>
          <h3 class="font-serif" style="margin:0;font-size:26px;font-weight:700;">{{ profile.name }}</h3>
        </div>
        <router-link to="/" class="btn btn-primary btn-sm">Xem Trang chủ →</router-link>
      </div>
    </div>

    <div class="tabs">
      <button class="tab-btn" :class="{ active: activeTab === 'profile' }" @click="activeTab = 'profile'">Hồ sơ nhà hàng</button>
      <button class="tab-btn" :class="{ active: activeTab === 'menu' }" @click="activeTab = 'menu'">Thực đơn món ăn ({{ menuItems.length }})</button>
    </div>

    <!-- TAB 1: HỒ SƠ NHÀ HÀNG -->
    <div v-if="activeTab === 'profile' && profile">
      <div class="grid-4" style="margin-bottom:16px;">
        <div class="kpi-card">
          <div class="kpi-label">Mã nhà hàng</div>
          <div class="kpi-value" style="font-size:20px;"><code>{{ profile.code }}</code></div>
          <div class="kpi-sub">Trạng thái: <span class="badge badge-pos">Đang hoạt động</span></div>
        </div>
        <div class="kpi-card">
          <div class="kpi-label">Món ăn trên thực đơn</div>
          <div class="kpi-value">{{ menuItems.length }}</div>
          <div class="kpi-sub">Đang phục vụ: {{ menuItems.filter(m => m.isAvailable).length }} món</div>
        </div>
        <div class="kpi-card">
          <div class="kpi-label">Tổng số đánh giá</div>
          <div class="kpi-value">{{ profile.stats?.totalReviews ?? 0 }}</div>
          <div class="kpi-sub">Đã phân tích AI: {{ profile.stats?.analyzedReviews ?? 0 }}</div>
        </div>
        <div class="kpi-card">
          <div class="kpi-label">Đang chờ duyệt</div>
          <div class="kpi-value" style="color:var(--warning);">{{ profile.stats?.pendingReviews ?? 0 }}</div>
          <div class="kpi-sub">Cần Manager kiểm tra</div>
        </div>
      </div>

      <div class="grid-2">
        <div class="card">
          <h3 class="card-title">Hồ sơ chi tiết nhà hàng</h3>
          <div class="grid-2">
            <div class="form-group"><label>Mã nhà hàng</label><input v-model="form.code" class="input" style="width:100%;" :disabled="!canEditProfile" /></div>
            <div class="form-group"><label>Loại hình ẩm thực</label><input v-model="form.category" class="input" style="width:100%;" :disabled="!canEditProfile" /></div>
          </div>
          <div class="form-group"><label>Tên nhà hàng</label><input v-model="form.name" class="input" style="width:100%;" :disabled="!canEditProfile" /></div>
          <div class="form-group"><label>Giờ hoạt động</label><input v-model="form.openingHours" class="input" style="width:100%;" :disabled="!canEditProfile" /></div>
          <div class="form-group"><label>Mô tả giới thiệu</label><textarea v-model="form.description" class="textarea" :disabled="!canEditProfile"></textarea></div>
          <button v-if="canEditProfile" class="btn btn-primary" @click="saveProfile">Lưu thông tin nhà hàng</button>
          <div style="margin-top:16px;padding-top:14px;border-top:1px dashed var(--border);font-size:13px;color:var(--ink-700);display:grid;gap:6px;">
            <div><strong>Năm thành lập:</strong> 2016</div>
            <div><strong>Sức chứa &amp; Không gian:</strong> 120 khách (Sảnh chính 80 khách • 3 phòng VIP riêng 10–20 khách)</div>
            <div><strong>Mức giá tham khảo:</strong> 75.000đ – 380.000đ / món</div>
            <div><strong>Phù hợp cho:</strong> Gia đình, tiếp khách, sinh nhật &amp; đoàn du lịch</div>
            <div><strong>Tiện ích:</strong> Điều hòa trung tâm, wifi tốc độ cao, ghế trẻ em, khu vực đỗ xe rộng rãi</div>
          </div>
        </div>

        <div class="card">
          <h3 class="card-title">Đánh giá gần đây nhất</h3>
          <div class="table-wrap">
            <table>
              <thead>
                <tr><th>Nội dung</th><th>Nguồn</th><th>Trạng thái</th></tr>
              </thead>
              <tbody>
                <tr v-for="rv in profile.recentReviews" :key="rv.reviewID">
                  <td>{{ rv.reviewText.length > 90 ? rv.reviewText.slice(0, 90) + '...' : rv.reviewText }}</td>
                  <td><span class="badge badge-info">{{ rv.source }}</span></td>
                  <td><span class="badge badge-neu">{{ formatAnalysisStatus(rv.analysisStatus) }}</span></td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </div>

    <!-- TAB 2: QUẢN LÝ THỰC ĐƠN MÓN ĂN -->
    <div v-if="activeTab === 'menu'" class="card">
      <div class="toolbar">
        <input v-model="menuSearch" class="input" placeholder="Tìm theo tên hoặc mã món..." style="min-width:220px;" />
        <select v-model="menuCatFilter" class="select">
          <option value="">Tất cả danh mục</option>
          <option v-for="c in categoryOptions" :key="c" :value="c">{{ c }}</option>
        </select>
        <span style="margin-left:auto;color:var(--muted);font-size:13px;">
          Hiển thị <b>{{ filteredMenu.length }}</b> / {{ menuItems.length }} món
        </span>
      </div>

      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Ảnh</th>
              <th>Mã &amp; Tên món</th>
              <th>Danh mục</th>
              <th style="text-align:right;">Giá bán</th>
              <th style="text-align:center;">Đặc sắc</th>
              <th style="text-align:center;">Trạng thái</th>
              <th v-if="canManageMenu" style="text-align:right;">Thao tác</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="m in pagedMenu" :key="m.menuItemID">
              <td style="width:68px;">
                <img :src="withImgVersion(m.imageUrl || '/images/dish-pho.jpg')" :alt="m.name" style="width:56px;height:42px;object-fit:cover;border-radius:8px;border:1px solid var(--border);" />
              </td>
              <td>
                <strong>{{ m.name }}</strong> <code style="margin-left:4px;font-size:11.5px;">{{ m.code }}</code>
                <div style="font-size:12px;color:var(--muted);margin-top:2px;">{{ m.description }}</div>
              </td>
              <td><span class="badge badge-info">{{ m.category }}</span></td>
              <td style="text-align:right;font-weight:700;white-space:nowrap;">{{ formatPrice(m.price) }}</td>
              <td style="text-align:center;">
                <span v-if="m.isSignature" class="badge badge-warn">★ Đặc sắc</span>
                <span v-else style="color:var(--muted);">—</span>
              </td>
              <td style="text-align:center;">
                <span class="badge" :class="m.isAvailable ? 'badge-pos' : 'badge-neg'">
                  {{ m.isAvailable ? 'Đang phục vụ' : 'Tạm hết' }}
                </span>
              </td>
              <td v-if="canManageMenu" style="white-space:nowrap;text-align:right;">
                <button class="btn btn-sm" @click="openEditDish(m)">Sửa</button>
                <button class="btn btn-sm" style="margin-left:4px;" @click="toggleDish(m)">
                  {{ m.isAvailable ? 'Tạm hết' : 'Mở bán' }}
                </button>
                <button class="btn btn-sm btn-danger" style="margin-left:4px;" @click="deleteDish(m)">Xóa</button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <PaginationBar
        v-model:page="menuPage"
        v-model:pageSize="menuPageSize"
        :total="filteredMenu.length"
        :page-size-options="[10, 20, 40]"
        item-label="món ăn"
      />
    </div>

    <!-- Modal Thêm / Sửa món ăn -->
    <div v-if="showDishModal" class="modal-backdrop" @click.self="showDishModal = false">
      <div class="modal-box" style="max-width:580px;">
        <h3 style="margin-top:0;">{{ editingDishId ? 'Cập nhật món ăn' : 'Thêm món ăn mới' }}</h3>
        <div class="grid-2">
          <div class="form-group"><label>Mã món</label><input v-model="dishForm.code" class="input" style="width:100%;" placeholder="VD: MC-06" /></div>
          <div class="form-group">
            <label>Danh mục</label>
            <select v-model="dishForm.category" class="select" style="width:100%;">
              <option v-for="c in categoryOptions" :key="c" :value="c">{{ c }}</option>
            </select>
          </div>
        </div>
        <div class="form-group"><label>Tên món ăn</label><input v-model="dishForm.name" class="input" style="width:100%;" /></div>
        <div class="grid-2">
          <div class="form-group"><label>Giá bán (VNĐ)</label><input v-model.number="dishForm.price" type="number" step="5000" class="input" style="width:100%;" /></div>
          <div class="form-group">
            <label>Chọn ảnh có sẵn</label>
            <select v-model="dishForm.imageUrl" class="select" style="width:100%;">
              <option v-if="dishForm.imageUrl && !imageOptions.some(x => x.url === dishForm.imageUrl)" :value="dishForm.imageUrl">
                Ảnh đã tải lên / tùy chỉnh
              </option>
              <option v-for="img in imageOptions" :key="img.url" :value="img.url">{{ img.label }}</option>
            </select>
          </div>
        </div>
        <div class="form-group">
          <label>Hoặc tải ảnh món ăn từ máy (JPG, PNG, WEBP — tối đa 5MB)</label>
          <div style="display:flex;align-items:center;gap:14px;flex-wrap:wrap;padding:10px 12px;border:1px dashed var(--line-strong);border-radius:var(--r-sm);background:var(--bg-elevated);">
            <img
              v-if="dishForm.imageUrl"
              :src="withImgVersion(dishForm.imageUrl)"
              alt="Xem trước ảnh món ăn"
              style="width:72px;height:56px;object-fit:cover;border-radius:8px;border:1px solid var(--line);"
            />
            <div style="flex:1;min-width:180px;">
              <input
                ref="dishImageInput"
                type="file"
                accept=".jpg,.jpeg,.png,.webp,image/jpeg,image/png,image/webp"
                style="display:none;"
                @change="onUploadDishImage"
              />
              <button type="button" class="btn btn-sm" :disabled="uploadingImage" @click="dishImageInput?.click()">
                {{ uploadingImage ? 'Đang tải ảnh lên...' : 'Tải ảnh từ máy tính' }}
              </button>
              <div v-if="uploadError" style="color:var(--danger);font-size:12px;margin-top:4px;">{{ uploadError }}</div>
              <div v-else-if="dishForm.imageUrl" style="color:var(--muted);font-size:11.5px;margin-top:4px;overflow-wrap:anywhere;">
                {{ dishForm.imageUrl }}
              </div>
            </div>
          </div>
        </div>
        <div class="form-group"><label>Mô tả món ăn</label><textarea v-model="dishForm.description" class="textarea"></textarea></div>
        <div style="display:flex;gap:18px;margin-bottom:14px;">
          <label style="display:flex;align-items:center;gap:6px;font-weight:500;">
            <input type="checkbox" v-model="dishForm.isSignature" /> Đánh dấu món đặc sắc (Signature)
          </label>
          <label style="display:flex;align-items:center;gap:6px;font-weight:500;">
            <input type="checkbox" v-model="dishForm.isAvailable" /> Đang phục vụ
          </label>
        </div>
        <div style="display:flex;justify-content:flex-end;gap:8px;">
          <button class="btn" @click="showDishModal = false">Hủy</button>
          <button class="btn btn-primary" @click="saveDish">Lưu món ăn</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed, onMounted, reactive, ref, watch } from 'vue'
import api from '../services/api'
import { useAuthStore } from '../stores/auth'
import PaginationBar from '../components/PaginationBar.vue'

const auth = useAuthStore()
const canEditProfile = computed(() => auth.hasPermission('restaurants.manage') || auth.hasPermission('reviews.manage'))
const canManageMenu = computed(() => auth.hasPermission('restaurants.manage') || auth.hasPermission('reviews.manage'))

const activeTab = ref('menu')
const profile = ref(null)
const menuItems = ref([])
const menuSearch = ref('')
const menuCatFilter = ref('')
const menuPage = ref(1)
const menuPageSize = ref(10)
const notice = ref('')
const errorMsg = ref('')

const categoryOptions = ['Khai vị', 'Món chính & Phở', 'Lẩu & Hải sản', 'Món rau & Ăn kèm', 'Tráng miệng', 'Đồ uống & Trà']
const IMG_VERSION = '20261228'
function withImgVersion(url) {
  if (!url) return ''
  return url.includes('?') ? url : `${url}?v=${IMG_VERSION}`
}

const imageOptions = [
  { url: '/images/dish-pho.jpg', label: 'Phở Bò Đặc Biệt' },
  { url: '/images/dish-buncha.jpg', label: 'Bún Chả Hà Nội' },
  { url: '/images/dish-bunbohue.jpg', label: 'Bún Bò Huế' },
  { url: '/images/dish-comnieu.jpg', label: 'Cơm Niêu / Cơm Tấm' },
  { url: '/images/dish-ganuong.jpg', label: 'Gà Nướng / Bò Lúc Lắc' },
  { url: '/images/dish-goicuon.jpg', label: 'Gỏi Cuốn Tôm Thịt' },
  { url: '/images/dish-chagio.jpg', label: 'Chả Giò / Bánh Xèo' },
  { url: '/images/dish-goingosen.jpg', label: 'Gỏi Ngó Sen / Món Xào' },
  { url: '/images/dish-lau.jpg', label: 'Lẩu Hải Sản / Canh Chua' },
  { url: '/images/dish-tomnuong.jpg', label: 'Tôm Sú / Hải Sản Nướng' },
  { url: '/images/dish-chesen.jpg', label: 'Chè Sen / Tráng Miệng' },
  { url: '/images/dish-trasen.jpg', label: 'Trà Sen / Đồ Uống' }
]

const form = reactive({ code: '', name: '', category: '', openingHours: '', description: '' })
const showDishModal = ref(false)
const editingDishId = ref(null)
const dishImageInput = ref(null)
const uploadingImage = ref(false)
const uploadError = ref('')
const dishForm = reactive({
  code: '',
  name: '',
  category: 'Món chính & Phở',
  price: 95000,
  description: '',
  imageUrl: '/images/dish-pho.jpg',
  isSignature: false,
  isAvailable: true,
  displayOrder: 20
})

const filteredMenu = computed(() => {
  const kw = menuSearch.value.trim().toLowerCase()
  return menuItems.value.filter(m => {
    const matchCat = !menuCatFilter.value || m.category === menuCatFilter.value
    const matchKw = !kw || m.name.toLowerCase().includes(kw) || m.code.toLowerCase().includes(kw)
    return matchCat && matchKw
  })
})

const pagedMenu = computed(() => {
  const start = (menuPage.value - 1) * menuPageSize.value
  return filteredMenu.value.slice(start, start + menuPageSize.value)
})

watch([menuSearch, menuCatFilter], () => {
  menuPage.value = 1
})

function formatPrice(val) {
  return Number(val || 0).toLocaleString('vi-VN') + 'đ'
}

function formatAnalysisStatus(st) {
  const map = {
    NotAnalyzed: 'Chưa phân tích',
    Analyzing: 'Đang phân tích',
    Analyzed: 'Đã phân tích',
    AnalyzedEmpty: 'Không có khía cạnh',
    NeedsReanalysis: 'Cần phân tích lại',
    Failed: 'Lỗi phân tích'
  }
  return map[st] || st
}

async function loadAll() {
  const [pRes, mRes] = await Promise.all([api.get('/restaurants/profile'), api.get('/menu')])
  profile.value = pRes.data
  menuItems.value = mRes.data
  Object.assign(form, {
    code: pRes.data.code || '',
    name: pRes.data.name || '',
    category: pRes.data.category || '',
    openingHours: pRes.data.openingHours || '',
    description: pRes.data.description || ''
  })
}

async function onUploadDishImage(event) {
  const file = event.target.files?.[0]
  if (!file) return
  uploadError.value = ''
  if (file.size > 5 * 1024 * 1024) {
    uploadError.value = 'Dung lượng ảnh tối đa là 5 MB.'
    event.target.value = ''
    return
  }
  const fd = new FormData()
  fd.append('file', file)
  uploadingImage.value = true
  try {
    const { data } = await api.post('/menu/upload-image', fd, {
      headers: { 'Content-Type': 'multipart/form-data' }
    })
    dishForm.imageUrl = data.imageUrl
  } catch (err) {
    uploadError.value = err.response?.data?.message || 'Không thể tải ảnh lên.'
  } finally {
    uploadingImage.value = false
    event.target.value = ''
  }
}

async function saveProfile() {
  notice.value = ''
  errorMsg.value = ''
  try {
    const { data } = await api.put('/restaurants/profile', form)
    notice.value = data.message
    await loadAll()
  } catch (err) {
    errorMsg.value = err.response?.data?.message || 'Không thể cập nhật thông tin nhà hàng.'
  }
}

function openCreateDish() {
  editingDishId.value = null
  uploadError.value = ''
  Object.assign(dishForm, {
    code: `MN-${menuItems.value.length + 1}`,
    name: '',
    category: 'Món chính & Phở',
    price: 95000,
    description: '',
    imageUrl: '/images/dish-pho.jpg',
    isSignature: false,
    isAvailable: true,
    displayOrder: menuItems.value.length + 1
  })
  showDishModal.value = true
}

function openEditDish(m) {
  editingDishId.value = m.menuItemID
  uploadError.value = ''
  Object.assign(dishForm, {
    code: m.code,
    name: m.name,
    category: m.category,
    price: m.price,
    description: m.description || '',
    imageUrl: m.imageUrl || '/images/dish-pho.jpg',
    isSignature: m.isSignature,
    isAvailable: m.isAvailable,
    displayOrder: m.displayOrder
  })
  showDishModal.value = true
}

async function saveDish() {
  notice.value = ''
  errorMsg.value = ''
  try {
    if (editingDishId.value) {
      const { data } = await api.put(`/menu/${editingDishId.value}`, dishForm)
      notice.value = data.message
    } else {
      const { data } = await api.post('/menu', dishForm)
      notice.value = data.message
    }
    showDishModal.value = false
    await loadAll()
  } catch (err) {
    errorMsg.value = err.response?.data?.message || 'Không thể lưu món ăn.'
  }
}

async function toggleDish(m) {
  const { data } = await api.patch(`/menu/${m.menuItemID}/availability`, { isAvailable: !m.isAvailable })
  notice.value = data.message
  await loadAll()
}

async function deleteDish(m) {
  if (!confirm(`Bạn có chắc muốn xóa món "${m.name}" (${m.code}) khỏi thực đơn?`)) return
  notice.value = ''
  errorMsg.value = ''
  try {
    const { data } = await api.delete(`/menu/${m.menuItemID}`)
    notice.value = data.message
    await loadAll()
  } catch (err) {
    errorMsg.value = err.response?.data?.message || 'Không thể xóa món ăn (có thể món đã gắn với dữ liệu liên quan).'
  }
}

onMounted(loadAll)
</script>
