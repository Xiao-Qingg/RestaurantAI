<template>
  <div class="portal-shell">
    <!-- Topbar kính mờ sang trọng -->
    <header class="portal-header">
      <div class="portal-header-inner">
        <div class="portal-brand" @click="goSection('home')">
          <div class="brand-logo" aria-hidden="true">
            <LotusLogo :size="26" />
          </div>
          <div>
            <div class="brand-name font-serif">{{ restaurant?.name || 'Nhà hàng Sen Việt' }}</div>
            <div class="brand-sub">Ẩm thực Việt Nam Truyền Thống • Tinh Hoa Sen Việt</div>
          </div>
        </div>

        <nav class="portal-nav" aria-label="Điều hướng khách hàng">
          <button class="portal-nav-btn" :class="{ active: section === 'home' }" @click="goSection('home')">
            Trang chủ
          </button>
          <button class="portal-nav-btn" :class="{ active: section === 'submit' }" @click="goSection('submit')">
            Gửi đánh giá
          </button>
          <button class="portal-nav-btn" :class="{ active: section === 'list' }" @click="goSection('list')">
            Đánh giá ({{ publicTotal }})
          </button>
          <button v-if="section === 'detail' && reviewDetail" class="portal-nav-btn active" @click="section = 'detail'">
            Chi tiết #{{ reviewDetail.reviewID }}
          </button>
        </nav>

        <div class="portal-auth">
          <router-link v-if="auth.isStaff" to="/dashboard" class="portal-ghost-btn">← Quản trị</router-link>
          <template v-if="auth.isAuthenticated">
            <div class="user-pill">
              <span class="user-avatar-sm">{{ getInitials(auth.user?.fullName) }}</span>
              <span class="user-pill-name">{{ auth.user?.fullName }}</span>
            </div>
            <button class="portal-ghost-btn" @click="onLogout">Đăng xuất</button>
          </template>
          <router-link v-else to="/login" class="portal-cta-btn">Đăng nhập / Đăng ký</router-link>
        </div>
      </div>
    </header>

    <main class="portal-container">
      <!-- ================================================================= -->
      <!-- MÀN HÌNH 1: TRANG CHỦ (Hero có ảnh nền, Dịch vụ, Thực đơn có ảnh) -->
      <!-- ================================================================= -->
      <div v-if="section === 'home' && restaurant">
        <section class="hero-banner">
          <img src="/images/hero-restaurant.jpg?v=3" alt="Không gian Nhà hàng Sen Việt" class="hero-bg-img" />
          <div class="hero-overlay"></div>

          <div class="hero-content">
            <div class="hero-left">
              <div class="hero-kicker">
                {{ restaurant.category || 'Ẩm thực Việt Nam 3 miền' }}
                <span v-if="restaurant.openingHours" class="hero-kicker-sep">·</span>
                <span v-if="restaurant.openingHours">{{ restaurant.openingHours }}</span>
              </div>
              <h1 class="hero-title">{{ restaurant.name }}</h1>
              <p class="hero-desc">{{ restaurant.description }}</p>
              <div class="hero-actions">
                <button class="btn-editorial" @click="goSection('submit')">Gửi đánh giá</button>
                <button class="btn-editorial-link" @click="goSection('list')">Đọc {{ restaurant.summary?.totalReviews ?? 0 }} đánh giá thực tế</button>
              </div>
            </div>

            <div class="hero-rating-note">
              <span class="rating-note-score">{{ restaurant.summary?.avgRating ?? 4.5 }}<small>/5</small></span>
              <span class="rating-note-label">{{ restaurant.summary?.totalReviews ?? 0 }} thực khách đánh giá</span>
            </div>
          </div>
        </section>

        <!-- Dịch vụ nổi bật (editorial numbered columns, no emojis) -->
        <section class="section-block">
          <div class="editorial-section-head">
            <div class="editorial-eyebrow">Trải nghiệm</div>
            <h2 class="section-title">Tinh thần phục vụ tại {{ restaurant.name }}</h2>
          </div>
          <div class="service-grid">
            <div v-for="(sv, idx) in restaurant.services" :key="idx" class="service-card">
              <div class="service-index">{{ String(idx + 1).padStart(2, '0') }}</div>
              <h3 class="service-title">{{ sv.title }}</h3>
              <p class="service-desc">{{ sv.description }}</p>
            </div>
          </div>
        </section>

        <!-- Câu chuyện & Thông tin Nhà hàng (editorial magazine split, no contact info) -->
        <section class="section-block about-section">
          <div class="about-grid">
            <div class="about-story-col">
              <div class="editorial-eyebrow">Câu chuyện · Từ năm {{ restaurant.establishedYear || 2016 }}</div>
              <h2 class="section-title" style="margin-bottom:16px;">Mâm cơm Việt trong nhịp sống hiện đại</h2>
              <p class="about-story-text">{{ restaurant.story || restaurant.description }}</p>

              <div v-if="restaurant.commitments?.length" class="commitment-list">
                <div v-for="(c, idx) in restaurant.commitments" :key="idx" class="commitment-item">
                  <span class="commitment-dash">—</span>
                  <span>{{ c }}</span>
                </div>
              </div>
            </div>

            <div class="about-facts-col">
              <div class="editorial-eyebrow" style="margin-bottom:14px;">Thông tin chung</div>
              <dl class="facts-dl">
                <div v-for="(f, idx) in restaurant.quickFacts || []" :key="idx" class="fact-row">
                  <dt class="fact-label">{{ f.label }}</dt>
                  <dd class="fact-value">{{ f.value }}</dd>
                </div>
              </dl>
            </div>
          </div>

          <div v-if="restaurant.spaces?.length" class="space-grid">
            <div v-for="(sp, idx) in restaurant.spaces" :key="idx" class="space-card">
              <div class="space-top">
                <h3 class="space-title">{{ sp.title }}</h3>
                <span class="space-cap">{{ sp.capacity }}</span>
              </div>
              <p class="space-desc">{{ sp.description }}</p>
            </div>
          </div>
        </section>

        <!-- Thực đơn món ăn từ CSDL với bộ lọc danh mục & tìm kiếm -->
        <section id="menu-section" class="section-block">
          <div class="section-head">
            <div>
              <div class="editorial-eyebrow">Thực đơn</div>
              <h2 class="section-title">Món ngon tại bàn ({{ filteredDishes.length }})</h2>
            </div>
            <input
              v-model="dishSearch"
              class="editorial-search"
              placeholder="Tìm món ăn..."
            />
          </div>

          <div class="menu-cat-bar">
            <button
              class="menu-cat-pill"
              :class="{ active: selectedCategory === '' }"
              @click="selectedCategory = ''"
            >
              Tất cả ({{ restaurant.featuredDishes?.length || 0 }})
            </button>
            <button
              v-for="cat in restaurant.menuCategories || []"
              :key="cat.name"
              class="menu-cat-pill"
              :class="{ active: selectedCategory === cat.name }"
              @click="selectedCategory = cat.name"
            >
              {{ cat.name }} ({{ cat.count }})
            </button>
          </div>

          <div class="dish-grid">
            <article
              v-for="(dish, idx) in pagedDishes"
              :key="dish.menuItemID || idx"
              class="dish-card dish-card-clickable"
              @click="reviewDish(dish)"
            >
              <div class="dish-img-wrap">
                <img :src="withImgVersion(dish.imageUrl || dishImages[idx % dishImages.length])" :alt="dish.name" class="dish-img" loading="lazy" />
              </div>
              <div class="dish-body">
                <div class="dish-meta-line">
                  <span>{{ dish.category }}</span>
                  <span v-if="dish.isSignature" class="dish-sig-text">Món đặc sắc</span>
                </div>
                <div class="dish-top">
                  <h3 class="dish-name">{{ dish.name }}</h3>
                  <span class="dish-price">{{ dish.price }}</span>
                </div>
                <p class="dish-desc">{{ dish.desc }}</p>
                <div class="dish-foot">
                  <button type="button" class="dish-review-btn" @click.stop="reviewDish(dish)">
                    Đánh giá món này →
                  </button>
                </div>
              </div>
            </article>
          </div>

          <PaginationBar
            v-model:page="dishPage"
            v-model:pageSize="dishPageSize"
            :total="filteredDishes.length"
            :page-size-options="[6, 9, 18]"
            item-label="món ăn"
          />
        </section>

        <!-- Lời mời gửi đánh giá tối giản -->
        <section class="cta-strip">
          <div>
            <div class="editorial-eyebrow" style="color:#a8a29e;">Chia sẻ</div>
            <h3>Bạn vừa dùng bữa tại {{ restaurant.name }}?</h3>
            <p>Mỗi lời góp ý về món ăn, phục vụ và không gian giúp chúng tôi hoàn thiện từng bữa cơm.</p>
          </div>
          <button class="btn-editorial" style="background:#f7f6f4;color:#1c1917;border-color:#f7f6f4;" @click="goSection('submit')">Gửi đánh giá</button>
        </section>
      </div>

      <!-- ================================================================= -->
      <!-- MÀN HÌNH 2: GỬI ĐÁNH GIÁ (Bố cục 2 cột đẹp mắt + chấm 1-5 sao)    -->
      <!-- ================================================================= -->
      <div v-if="section === 'submit'" class="submit-layout">
        <div class="submit-side">
          <img src="/images/hero-restaurant.jpg?v=3" alt="Nhà hàng Sen Việt" class="submit-side-img" />
          <div class="submit-side-body">
            <h3>Ý kiến của bạn tạo nên chất lượng</h3>
            <p>
              Mọi góp ý của quý khách về <b>hương vị món ăn, phong cách phục vụ, không gian và mức giá</b>
              đều được đội ngũ quản lý Nhà hàng Sen Việt trân trọng lắng nghe và phản hồi trong thời gian sớm nhất.
            </p>
            <div class="tip-box">
              <div style="font-weight:700;margin-bottom:6px;letter-spacing:0.04em;font-size:12px;text-transform:uppercase;color:#8c6a3e;">Gợi ý nội dung</div>
              <ul>
                <li>Hương vị món ăn, độ tươi ngon &amp; khẩu phần</li>
                <li>Thái độ nhân viên &amp; tốc độ lên món</li>
                <li>Không gian, độ sạch sẽ &amp; mức giá</li>
              </ul>
            </div>
          </div>
        </div>

        <div class="card submit-form-card">
          <h2 style="margin:0 0 6px;font-size:24px;font-family:var(--font-sans);">
            {{ selectedDish ? `Đánh giá món: ${selectedDish.name}` : 'Gửi đánh giá trải nghiệm' }}
          </h2>
          <p class="page-subtitle" style="margin-bottom:16px;">Chấm điểm và chia sẻ cảm nhận chân thực của bạn tại {{ restaurant?.name }}</p>

          <div v-if="selectedDish" class="selected-dish-banner">
            <img :src="withImgVersion(selectedDish.imageUrl || '/images/dish-pho.jpg')" :alt="selectedDish.name" class="selected-dish-thumb" />
            <div style="flex:1;min-width:0;">
              <div style="font-weight:700;color:var(--ink-900);">{{ selectedDish.name }}</div>
              <div style="font-size:12.5px;color:var(--muted);">{{ selectedDish.category }} • {{ selectedDish.price }}</div>
            </div>
            <button type="button" class="btn btn-sm" @click="clearSelectedDishAndBackToMenu">Bỏ chọn</button>
          </div>

          <div v-if="!auth.isAuthenticated" class="alert alert-info" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;">
            <span>Vui lòng đăng nhập hoặc đăng ký tài khoản khách hàng để gửi đánh giá và theo dõi phản hồi từ nhà hàng.</span>
            <router-link to="/login" class="btn btn-primary btn-sm">Đăng nhập / Đăng ký</router-link>
          </div>

          <form v-else @submit.prevent="submitReview">
            <div v-if="submitError" class="alert alert-error">{{ submitError }}</div>
            <div v-if="submitResult" class="alert alert-success">
              <div><strong>✅ {{ submitResult.message }}</strong></div>
              <div style="margin-top:6px;">
                Điểm đã chấm: <b style="color:#d97706;">{{ '★'.repeat(submitResult.rating) }}{{ '☆'.repeat(5 - submitResult.rating) }}</b>
              </div>
              <div style="margin-top:10px;">
                <button type="button" class="btn btn-sm btn-primary" @click="openDetail(submitResult.reviewID)">
                  Xem chi tiết đánh giá vừa gửi →
                </button>
              </div>
            </div>

            <div class="form-group">
              <label>Món ăn muốn đánh giá (tùy chọn)</label>
              <select
                :value="selectedDish?.menuItemID || ''"
                class="select"
                style="width:100%;"
                @change="onSelectDishById($event.target.value)"
              >
                <option value="">— Đánh giá chung toàn nhà hàng —</option>
                <option v-for="d in restaurant?.featuredDishes || []" :key="d.menuItemID" :value="d.menuItemID">
                  {{ d.name }} ({{ d.category }} — {{ d.price }})
                </option>
              </select>
            </div>

            <div class="form-group">
              <label>1. Chấm điểm trải nghiệm</label>
              <div class="star-picker">
                <button
                  v-for="star in 5"
                  :key="star"
                  type="button"
                  @click="rating = star"
                  class="star-btn"
                  :class="{ active: star <= rating }"
                >
                  ★
                </button>
                <span class="star-label">{{ ratingLabels[rating] }} ({{ rating }}/5)</span>
              </div>
            </div>

            <div class="form-group">
              <label>2. Chèn nhanh gợi ý (tùy chọn)</label>
              <div class="chip-row">
                <button v-for="chip in quickChips" :key="chip" type="button" class="chip-btn" @click="appendChip(chip)">
                  + {{ chip }}
                </button>
              </div>
            </div>

            <div class="form-group">
              <label>3. Nội dung đánh giá chi tiết</label>
              <textarea
                v-model="reviewText"
                class="textarea"
                style="min-height:130px;border-radius:10px;padding:12px;"
                placeholder="Ví dụ: Món phở bò và cơm niêu rất đậm đà, nhân viên phục vụ chu đáo, không gian ấm cúng..."
                required
              ></textarea>
            </div>

            <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;">
              <button type="button" class="btn" @click="goSection('list')">Xem các đánh giá khác</button>
              <button class="btn-gold" style="padding:10px 20px;" :disabled="submitting || !reviewText.trim()">
                {{ submitting ? 'Đang gửi đánh giá...' : 'Gửi đánh giá' }}
              </button>
            </div>
          </form>
        </div>
      </div>

      <!-- ================================================================= -->
      <!-- MÀN HÌNH 3: DANH SÁCH ĐÁNH GIÁ (Công khai & Của tôi)              -->
      <!-- ================================================================= -->
      <div v-if="section === 'list'">
        <div class="section-head" style="margin-bottom:14px;">
          <div>
            <h2 class="section-title">Đánh giá từ thực khách</h2>
            <p class="section-sub">Những chia sẻ chân thực của thực khách và phản hồi chính thức từ Nhà hàng Sen Việt</p>
          </div>
          <button class="btn-editorial" @click="goSection('submit')">Viết đánh giá mới</button>
        </div>

        <div class="tabs">
          <button class="tab-btn" :class="{ active: listTab === 'public' }" @click="listTab = 'public'">
            Đánh giá công khai ({{ publicTotal }})
          </button>
          <button v-if="auth.isAuthenticated" class="tab-btn" :class="{ active: listTab === 'mine' }" @click="openMyReviews">
            Đánh giá tôi đã gửi ({{ myReviews.length }})
          </button>
        </div>

        <div v-if="listTab === 'public'">
          <div class="card" style="padding:12px 14px;">
            <div class="toolbar" style="margin-bottom:0;">
              <input
                v-model="searchPublic"
                class="input"
                style="flex:1;min-width:200px;"
                placeholder="Tìm theo nội dung hoặc tên món ăn..."
                @keyup.enter="applyPublicFilters"
              />
              <select v-model="filterRating" class="select" @change="applyPublicFilters">
                <option value="">Tất cả số sao</option>
                <option value="5">5 sao ★★★★★</option>
                <option value="4">4 sao ★★★★</option>
                <option value="3">3 sao ★★★</option>
                <option value="2">2 sao ★★</option>
                <option value="1">1 sao ★</option>
              </select>
              <select v-model="sortPublic" class="select" @change="applyPublicFilters">
                <option value="newest">Mới nhất</option>
                <option value="lowest">Sao thấp nhất</option>
                <option value="highest">Sao cao nhất</option>
              </select>
              <button class="btn btn-sm" @click="applyPublicFilters">Tìm</button>
            </div>
          </div>

          <div v-if="!publicReviews.length" class="card" style="text-align:center;padding:30px;color:var(--muted);">
            Không tìm thấy đánh giá nào phù hợp với điều kiện lọc hiện tại.
          </div>

          <div class="review-list">
            <article v-for="rv in publicReviews" :key="rv.reviewID" class="review-card">
              <div class="review-card-head">
                <div class="review-author">
                  <div class="avatar-circle">{{ getInitials(rv.authorName) }}</div>
                  <div>
                    <div class="author-name">{{ rv.authorName }}</div>
                    <div class="author-meta">{{ new Date(rv.reviewDate).toLocaleDateString('vi-VN') }}</div>
                  </div>
                </div>
                <div v-if="rv.rating" class="review-stars">
                  {{ '★'.repeat(rv.rating) }}<span class="star-muted">{{ '★'.repeat(5 - rv.rating) }}</span>
                </div>
              </div>

              <p class="review-text">{{ rv.reviewText }}</p>

              <div class="review-card-foot">
                <span style="font-size:12.5px;color:var(--muted);">
                  {{ rv.replyCount ? `Nhà hàng đã phản hồi (${rv.replyCount})` : 'Đánh giá từ thực khách' }}
                </span>
                <button class="btn btn-sm btn-primary" @click="openDetail(rv.reviewID)">
                  Xem chi tiết {{ rv.replyCount ? `(${rv.replyCount} phản hồi)` : '' }} →
                </button>
              </div>

              <div v-if="rv.latestReply" class="reply-preview">
                <strong>✓ Phản hồi từ {{ rv.latestReply.repliedByName }}:</strong> {{ rv.latestReply.replyText }}
              </div>
            </article>
          </div>

          <PaginationBar
            v-model:page="publicPage"
            v-model:pageSize="publicPageSize"
            :total="publicTotal"
            :page-size-options="[10, 20, 30]"
            item-label="đánh giá"
            @change="loadPublicReviews"
          />
        </div>

        <div v-if="listTab === 'mine'">
          <div v-if="!myReviews.length" class="card" style="text-align:center;padding:34px;color:var(--muted);">
            <div>Bạn chưa gửi đánh giá nào. Hãy chia sẻ trải nghiệm đầu tiên của bạn.</div>
            <button class="btn-editorial" style="margin-top:14px;" @click="goSection('submit')">Gửi đánh giá</button>
          </div>
          <div class="review-list">
            <article v-for="rv in pagedMyReviews" :key="rv.reviewID" class="review-card">
              <div class="review-card-head">
                <div>
                  <span v-if="rv.rating" class="review-stars" style="margin-right:8px;">{{ '★'.repeat(rv.rating) }}</span>
                  <span class="badge" :class="rv.replyCount > 0 ? 'badge-pos' : 'badge-neu'">
                    {{ rv.replyCount > 0 ? 'Nhà hàng đã phản hồi' : 'Đã tiếp nhận' }}
                  </span>
                </div>
                <small style="color:var(--muted);">{{ new Date(rv.createdAt).toLocaleString('vi-VN') }}</small>
              </div>
              <p class="review-text">{{ rv.reviewText }}</p>
              <div class="review-card-foot">
                <span style="font-size:12.5px;color:var(--muted);">Đánh giá #{{ rv.reviewID }}</span>
                <button class="btn btn-sm btn-primary" @click="openDetail(rv.reviewID)">
                  Xem chi tiết &amp; phản hồi ({{ rv.replyCount }}) →
                </button>
              </div>
            </article>
          </div>

          <PaginationBar
            v-model:page="myPage"
            v-model:pageSize="myPageSize"
            :total="myReviews.length"
            :page-size-options="[6, 12, 20]"
            item-label="đánh giá"
          />
        </div>
      </div>

      <!-- ================================================================= -->
      <!-- MÀN HÌNH 4: CHI TIẾT ĐÁNH GIÁ & PHẢN HỒI TỪ NHÀ HÀNG              -->
      <!-- ================================================================= -->
      <div v-if="section === 'detail' && reviewDetail" style="max-width:840px;margin:0 auto;">
        <div style="margin-bottom:14px;">
          <button class="btn btn-sm" @click="goSection('list')">← Quay lại danh sách đánh giá</button>
        </div>

        <div class="card detail-card">
          <div class="review-card-head" style="margin-bottom:14px;">
            <div class="review-author">
              <div class="avatar-circle lg">{{ getInitials(reviewDetail.authorName) }}</div>
              <div>
                <h2 style="margin:0;font-size:19px;">{{ reviewDetail.authorName }}</h2>
                <div class="author-meta">
                  Đánh giá #{{ reviewDetail.reviewID }} • {{ new Date(reviewDetail.reviewDate).toLocaleDateString('vi-VN') }}
                </div>
              </div>
            </div>
            <div style="text-align:right;">
              <div v-if="reviewDetail.rating" class="review-stars" style="font-size:22px;">
                {{ '★'.repeat(reviewDetail.rating) }}<span class="star-muted">{{ '★'.repeat(5 - reviewDetail.rating) }}</span>
              </div>
              <span class="badge" :class="reviewDetail.replies?.length ? 'badge-pos' : 'badge-neu'" style="margin-top:4px;">
                {{ reviewDetail.replies?.length ? 'Nhà hàng đã phản hồi' : 'Đã tiếp nhận' }}
              </span>
            </div>
          </div>

          <div class="detail-quote">“{{ reviewDetail.reviewText }}”</div>

          <div style="border-top:1px solid var(--border);padding-top:18px;">
            <h3 class="card-title">Phản hồi từ {{ reviewDetail.restaurantName }}</h3>
            <div v-if="!reviewDetail.replies?.length" class="alert alert-info" style="margin-bottom:0;">
              Nhà hàng đã tiếp nhận đánh giá và sẽ gửi phản hồi tới quý khách trong thời gian sớm nhất.
            </div>
            <div v-for="rp in reviewDetail.replies" :key="rp.replyID" class="reply-box">
              <div class="reply-box-head">
                <span class="reply-badge">✓ Đại diện nhà hàng</span>
                <strong>{{ rp.repliedByName }}</strong>
                <small style="margin-left:auto;color:var(--muted);">{{ new Date(rp.createdAt).toLocaleString('vi-VN') }}</small>
              </div>
              <div class="reply-box-text">{{ rp.replyText }}</div>
            </div>
          </div>
        </div>
      </div>
    </main>

    <footer class="portal-footer">
      <div class="footer-brand font-serif">{{ restaurant?.name || 'Nhà hàng Sen Việt' }}</div>
      <div class="footer-meta">
        <span v-if="restaurant?.category">{{ restaurant.category }}</span>
        <span v-if="restaurant?.openingHours"> · {{ restaurant.openingHours }}</span>
      </div>
      <div class="footer-note">Cảm ơn quý khách đã ghé thăm và chia sẻ cảm nhận.</div>
    </footer>
  </div>
</template>

<script setup>
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import api from '../services/api'
import { useAuthStore } from '../stores/auth'
import LotusLogo from '../components/LotusLogo.vue'
import PaginationBar from '../components/PaginationBar.vue'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

const IMG_VERSION = '20261228'
function withImgVersion(url) {
  if (!url) return ''
  return url.includes('?') ? url : `${url}?v=${IMG_VERSION}`
}

const dishImages = [
  '/images/dish-pho.jpg',
  '/images/dish-goicuon.jpg',
  '/images/dish-comnieu.jpg',
  '/images/dish-lau.jpg',
  '/images/dish-chagio.jpg',
  '/images/dish-chesen.jpg'
]

const quickChips = [
  'Món ăn rất ngon và đậm đà',
  'Nhân viên phục vụ nhiệt tình',
  'Không gian ấm cúng, sạch sẽ',
  'Giá cả hợp lý',
  'Lên món hơi chậm vào giờ cao điểm'
]

const section = ref('home')
const listTab = ref('public')
const restaurant = ref(null)
const publicReviews = ref([])
const publicTotal = ref(0)
const myReviews = ref([])
const reviewDetail = ref(null)

const selectedCategory = ref('')
const dishSearch = ref('')
const dishPage = ref(1)
const dishPageSize = ref(9)

const publicPage = ref(1)
const publicPageSize = ref(10)
const myPage = ref(1)
const myPageSize = ref(6)

const filteredDishes = computed(() => {
  const list = restaurant.value?.featuredDishes || []
  const kw = dishSearch.value.trim().toLowerCase()
  return list.filter(d => {
    const matchCat = !selectedCategory.value || d.category === selectedCategory.value
    const matchKw = !kw || d.name.toLowerCase().includes(kw) || (d.desc || '').toLowerCase().includes(kw)
    return matchCat && matchKw
  })
})

const pagedDishes = computed(() => {
  const start = (dishPage.value - 1) * dishPageSize.value
  return filteredDishes.value.slice(start, start + dishPageSize.value)
})

const pagedMyReviews = computed(() => {
  const start = (myPage.value - 1) * myPageSize.value
  return myReviews.value.slice(start, start + myPageSize.value)
})

watch([selectedCategory, dishSearch], () => {
  dishPage.value = 1
})

const filterRating = ref('')
const searchPublic = ref('')
const sortPublic = ref('newest')

const rating = ref(5)
const ratingLabels = { 1: 'Rất tệ', 2: 'Chưa hài lòng', 3: 'Bình thường', 4: 'Hài lòng', 5: 'Rất tuyệt vời' }
const selectedDish = ref(null)
const reviewText = ref('')
const submitting = ref(false)
const submitError = ref('')
const submitResult = ref(null)

function reviewDish(dish) {
  selectedDish.value = dish
  submitResult.value = null
  submitError.value = ''
  goSection('submit')
}

async function clearSelectedDishAndBackToMenu() {
  selectedDish.value = null
  section.value = 'home'
  if (route.params.id) router.replace('/')
  await nextTick()
  const el = document.getElementById('menu-section')
  if (el) el.scrollIntoView({ behavior: 'smooth', block: 'start' })
}

function onSelectDishById(id) {
  if (!id) {
    selectedDish.value = null
    return
  }
  const list = restaurant.value?.featuredDishes || []
  selectedDish.value = list.find(d => String(d.menuItemID) === String(id)) || null
}

function getInitials(name) {
  if (!name) return 'KH'
  const parts = name.trim().split(/\s+/)
  return parts.length >= 2 ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase() : name.slice(0, 2).toUpperCase()
}

function appendChip(chip) {
  reviewText.value = reviewText.value ? `${reviewText.value.trim()}. ${chip}.` : `${chip}.`
}

function goSection(sec) {
  section.value = sec
  if (sec !== 'detail') reviewDetail.value = null
  window.scrollTo({ top: 0, behavior: 'smooth' })
  if (route.params.id) router.replace('/')
}

async function applyPublicFilters() {
  publicPage.value = 1
  await loadPublicReviews()
}

async function loadRestaurant() {
  const { data } = await api.get('/public/restaurant')
  restaurant.value = data
}

async function loadPublicReviews() {
  const params = { page: publicPage.value, pageSize: publicPageSize.value, sort: sortPublic.value }
  if (filterRating.value) params.rating = filterRating.value
  if (searchPublic.value.trim()) params.search = searchPublic.value.trim()
  const { data } = await api.get('/public/reviews', { params })
  publicReviews.value = data.items
  publicTotal.value = data.total
}

async function loadMyReviews() {
  if (!auth.isAuthenticated) return
  const { data } = await api.get('/customer/my-reviews')
  myReviews.value = data
}

async function openMyReviews() {
  listTab.value = 'mine'
  await loadMyReviews()
}

async function openDetail(id) {
  const { data } = await api.get(`/public/reviews/${id}`)
  reviewDetail.value = data
  section.value = 'detail'
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

async function submitReview() {
  submitting.value = true
  submitError.value = ''
  submitResult.value = null
  try {
    const rawText = reviewText.value.trim()
    const finalText =
      selectedDish.value && !rawText.toLowerCase().includes(selectedDish.value.name.toLowerCase())
        ? `[Món: ${selectedDish.value.name}] ${rawText}`
        : rawText

    const { data } = await api.post('/customer/reviews', {
      reviewText: finalText,
      rating: rating.value
    })
    submitResult.value = data
    reviewText.value = ''
    rating.value = 5
    selectedDish.value = null
    await Promise.all([loadRestaurant(), loadPublicReviews(), loadMyReviews()])
  } catch (err) {
    submitError.value = err.response?.data?.message || 'Không thể gửi đánh giá.'
  } finally {
    submitting.value = false
  }
}

async function onLogout() {
  await auth.logout()
  myReviews.value = []
  selectedReview.value = null
  selectedDish.value = null
  section.value = 'home'
  if (route.path !== '/') {
    router.push('/')
  }
}

watch(() => route.params.id, async (newId) => {
  if (newId) await openDetail(newId)
})

onMounted(async () => {
  await Promise.all([loadRestaurant(), loadPublicReviews(), loadMyReviews()])
  if (route.params.id) {
    await openDetail(route.params.id)
  }
})
</script>

<style scoped>
/* Editorial Heritage Vietnamese Dining Aesthetic
 * Palette: Warm limestone #F9F7F3, Matte paper #FFFFFF, Charred teak #1C1917,
 *          Lotus-leaf moss #1E3A2F, Aged brass #8C6A3E, Hairline #E5E0D8
 */
.portal-shell {
  min-height: 100vh;
  background: #f7f6f4;
  color: #1c1917;
  display: flex;
  flex-direction: column;
}

/* Override global bright-orange button/tab styles inside Customer Portal */
.portal-shell :deep(.btn-primary) {
  background: #f06e28;
  border: 1px solid #f06e28;
  color: #f7f6f4;
  border-radius: 2px;
  box-shadow: none;
}

.portal-shell :deep(.btn-primary:hover) {
  background: #dc5f1c;
  border-color: #dc5f1c;
}

.portal-shell :deep(.btn) {
  border-radius: 2px;
  box-shadow: none;
}

.portal-shell :deep(.input),
.portal-shell :deep(.select),
.portal-shell :deep(.textarea) {
  border-radius: 2px;
  border-color: #d6d0c4;
  background: #ffffff;
}

.portal-shell :deep(.tab-btn.active) {
  color: #f06e28;
  border-bottom-color: #f06e28;
}

.font-serif {
  font-family: var(--font-sans);
}

/* Header */
.portal-header {
  position: sticky;
  top: 0;
  z-index: 40;
  background: rgba(249, 247, 243, 0.94);
  backdrop-filter: blur(10px);
  border-bottom: 1px solid #e5e0d8;
}

.portal-header-inner {
  max-width: 1180px;
  margin: 0 auto;
  padding: 16px 24px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 20px;
}

.portal-brand {
  display: flex;
  align-items: center;
  gap: 12px;
  cursor: pointer;
}

.brand-logo {
  width: 38px;
  height: 38px;
  border: 1px solid #f06e28;
  background: #f3efe7;
  color: #f06e28;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 50%;
  flex-shrink: 0;
}

.brand-name {
  font-size: 18px;
  font-weight: 700;
  color: #1c1917;
  line-height: 1.15;
}

.brand-sub {
  font-size: 11px;
  color: #78716c;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-top: 2px;
}

.portal-nav {
  display: flex;
  align-items: center;
  gap: 24px;
}

.portal-nav-btn {
  background: transparent;
  border: none;
  border-bottom: 1.5px solid transparent;
  padding: 6px 0;
  font-size: 13.5px;
  font-weight: 500;
  color: #57534e;
  cursor: pointer;
  transition: color 0.15s, border-color 0.15s;
}

.portal-nav-btn:hover {
  color: #1c1917;
}

.portal-nav-btn.active {
  color: #f06e28;
  font-weight: 600;
  border-bottom-color: #f06e28;
}

.portal-auth {
  display: flex;
  align-items: center;
  gap: 10px;
}

.portal-ghost-btn {
  background: transparent;
  border: 1px solid #d6d0c4;
  color: #292524;
  padding: 7px 14px;
  border-radius: 2px;
  font-size: 13px;
  font-weight: 500;
  text-decoration: none;
  cursor: pointer;
  transition: border-color 0.15s, background 0.15s;
}

.portal-ghost-btn:hover {
  border-color: #1c1917;
  background: #f1ede6;
}

.portal-cta-btn {
  background: #f06e28;
  color: #f7f6f4;
  padding: 8px 16px;
  border-radius: 2px;
  font-size: 13px;
  font-weight: 500;
  text-decoration: none;
  letter-spacing: 0.02em;
  transition: background 0.15s;
}

.portal-cta-btn:hover {
  background: #dc5f1c;
}

.user-pill {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 13px;
  color: #292524;
}

.user-avatar-sm {
  width: 28px;
  height: 28px;
  border-radius: 50%;
  background: #e5e0d8;
  color: #1c1917;
  font-size: 11px;
  font-weight: 700;
  display: flex;
  align-items: center;
  justify-content: center;
}

@media (max-width: 900px) {
  .portal-header-inner { flex-wrap: wrap; }
  .portal-nav { order: 3; width: 100%; justify-content: flex-start; gap: 18px; overflow-x: auto; }
}

/* Container */
.portal-container {
  max-width: 1180px;
  width: 100%;
  margin: 0 auto;
  padding: 36px 24px 64px;
  flex: 1;
}

/* Hero — calm editorial full-bleed framed photo */
.hero-banner {
  position: relative;
  min-height: 460px;
  border-radius: 4px;
  overflow: hidden;
  display: flex;
  align-items: flex-end;
  margin-bottom: 64px;
  background: #1c1917;
}

.hero-bg-img {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
  filter: brightness(0.86);
}

.hero-overlay {
  position: absolute;
  inset: 0;
  background: linear-gradient(
    to top,
    rgba(22, 18, 15, 0.82) 0%,
    rgba(22, 18, 15, 0.38) 52%,
    rgba(22, 18, 15, 0.08) 100%
  );
}

.hero-content {
  position: relative;
  z-index: 2;
  width: 100%;
  padding: 44px 48px;
  display: flex;
  justify-content: space-between;
  align-items: flex-end;
  gap: 32px;
}

.hero-left {
  max-width: 640px;
  color: #faf8f4;
}

.hero-kicker {
  font-size: 11.5px;
  font-weight: 500;
  text-transform: uppercase;
  letter-spacing: 0.16em;
  color: #e7decb;
  margin-bottom: 12px;
}

.hero-kicker-sep {
  margin: 0 8px;
  opacity: 0.6;
}

.hero-title {
  font-family: var(--font-sans);
  font-size: clamp(36px, 5vw, 56px);
  font-weight: 600;
  line-height: 1.08;
  margin: 0 0 14px;
  color: #ffffff;
  letter-spacing: -0.01em;
}

.hero-desc {
  margin: 0 0 26px;
  font-size: 15px;
  line-height: 1.65;
  color: rgba(250, 248, 244, 0.88);
  max-width: 560px;
}

.hero-actions {
  display: flex;
  align-items: center;
  gap: 22px;
  flex-wrap: wrap;
}

.btn-editorial {
  background: #f06e28;
  color: #f7f6f4;
  border: 1px solid #f06e28;
  padding: 11px 22px;
  border-radius: 2px;
  font-size: 13.5px;
  font-weight: 500;
  letter-spacing: 0.03em;
  cursor: pointer;
  transition: background 0.16s, border-color 0.16s;
}

.btn-editorial:hover {
  background: #dc5f1c;
  border-color: #dc5f1c;
}

.btn-editorial-link {
  background: transparent;
  color: #faf8f4;
  border: none;
  border-bottom: 1px solid rgba(250, 248, 244, 0.6);
  padding: 4px 0;
  font-size: 13.5px;
  font-weight: 500;
  cursor: pointer;
  transition: border-color 0.15s, opacity 0.15s;
}

.btn-editorial-link:hover {
  border-bottom-color: #ffffff;
  opacity: 0.92;
}

.hero-rating-note {
  text-align: right;
  color: #faf8f4;
  border-left: 1px solid rgba(250, 248, 244, 0.3);
  padding-left: 24px;
  flex-shrink: 0;
}

.rating-note-score {
  display: block;
  font-family: var(--font-sans);
  font-size: 36px;
  font-weight: 600;
  line-height: 1;
}

.rating-note-score small {
  font-size: 16px;
  font-weight: 400;
  opacity: 0.72;
  margin-left: 2px;
}

.rating-note-label {
  display: block;
  font-size: 12px;
  color: rgba(250, 248, 244, 0.78);
  margin-top: 6px;
  letter-spacing: 0.04em;
}

@media (max-width: 780px) {
  .hero-content { flex-direction: column; align-items: flex-start; padding: 30px 24px; }
  .hero-rating-note { border-left: none; border-top: 1px solid rgba(250,248,244,0.28); padding-left: 0; padding-top: 14px; text-align: left; }
}

/* Sections */
.section-block {
  margin-bottom: 68px;
}

.editorial-section-head {
  margin-bottom: 28px;
}

.editorial-eyebrow {
  font-size: 11px;
  font-weight: 600;
  text-transform: uppercase;
  letter-spacing: 0.16em;
  color: #8c6a3e;
  margin-bottom: 8px;
}

.section-head {
  display: flex;
  justify-content: space-between;
  align-items: flex-end;
  gap: 16px;
  flex-wrap: wrap;
  margin-bottom: 20px;
}

.section-title {
  font-family: var(--font-sans);
  font-size: clamp(24px, 3vw, 32px);
  font-weight: 600;
  color: #1c1917;
  margin: 0;
  line-height: 1.2;
}

.section-sub {
  margin: 6px 0 0;
  font-size: 14px;
  color: #78716c;
}

/* Numbered Editorial Service Columns (NO cards/emojis) */
.service-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 28px;
}

@media (max-width: 900px) {
  .service-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
}

@media (max-width: 520px) {
  .service-grid { grid-template-columns: 1fr; }
}

.service-card {
  border-top: 1px solid #d6d0c4;
  padding-top: 18px;
}

.service-index {
  font-family: var(--font-sans);
  font-size: 13px;
  font-style: italic;
  color: #8c6a3e;
  margin-bottom: 10px;
}

.service-title {
  margin: 0 0 8px;
  font-size: 15.5px;
  font-weight: 600;
  color: #1c1917;
}

.service-desc {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.6;
  color: #57534e;
}

/* Story & Facts (Magazine split, hairline rules) */
.about-section {
  padding-top: 48px;
  border-top: 1px solid #e5e0d8;
}

.about-grid {
  display: grid;
  grid-template-columns: 1.25fr 1fr;
  gap: 56px;
  margin-bottom: 44px;
}

@media (max-width: 860px) {
  .about-grid { grid-template-columns: 1fr; gap: 36px; }
}

.about-story-text {
  margin: 0 0 22px;
  font-size: 15.5px;
  line-height: 1.78;
  color: #44403c;
}

.commitment-list {
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.commitment-item {
  display: flex;
  align-items: baseline;
  gap: 10px;
  font-size: 14px;
  color: #292524;
  line-height: 1.55;
}

.commitment-dash {
  color: #8c6a3e;
  font-weight: 600;
  flex-shrink: 0;
}

.facts-dl {
  margin: 0;
}

.fact-row {
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  gap: 16px;
  padding: 13px 0;
  border-bottom: 1px solid #e5e0d8;
}

.fact-row:first-child {
  border-top: 1px solid #e5e0d8;
}

.fact-label {
  font-size: 12.5px;
  text-transform: uppercase;
  letter-spacing: 0.08em;
  color: #78716c;
  flex-shrink: 0;
}

.fact-value {
  margin: 0;
  font-size: 14px;
  font-weight: 500;
  color: #1c1917;
  text-align: right;
}

.space-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 28px;
  padding-top: 32px;
  border-top: 1px solid #e5e0d8;
}

@media (max-width: 820px) {
  .space-grid { grid-template-columns: 1fr; }
}

.space-top {
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  gap: 10px;
  margin-bottom: 6px;
}

.space-title {
  margin: 0;
  font-family: var(--font-sans);
  font-size: 17px;
  font-weight: 600;
  color: #1c1917;
}

.space-cap {
  font-size: 12px;
  color: #8c6a3e;
  font-weight: 500;
  white-space: nowrap;
}

.space-desc {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.6;
  color: #57534e;
}

/* Menu Gallery */
.editorial-search {
  background: transparent;
  border: none;
  border-bottom: 1px solid #a8a29e;
  padding: 8px 2px;
  font-size: 14px;
  color: #1c1917;
  min-width: 220px;
  outline: none;
  border-radius: 0;
}

.editorial-search:focus {
  border-bottom-color: #f06e28;
}

.menu-cat-bar {
  display: flex;
  flex-wrap: wrap;
  gap: 22px;
  border-bottom: 1px solid #e5e0d8;
  margin-bottom: 30px;
  padding-bottom: 0;
}

.menu-cat-pill {
  background: transparent;
  border: none;
  border-bottom: 2px solid transparent;
  padding: 10px 0 12px;
  margin-bottom: -1px;
  font-size: 13.5px;
  font-weight: 500;
  color: #78716c;
  cursor: pointer;
  transition: color 0.15s, border-color 0.15s;
}

.menu-cat-pill:hover {
  color: #1c1917;
}

.menu-cat-pill.active {
  color: #f06e28;
  font-weight: 600;
  border-bottom-color: #f06e28;
}

.dish-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 32px 24px;
  margin-bottom: 24px;
}

@media (max-width: 960px) {
  .dish-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
}

@media (max-width: 580px) {
  .dish-grid { grid-template-columns: 1fr; }
}

.dish-card {
  display: flex;
  flex-direction: column;
  background: transparent;
}

.dish-card-clickable {
  cursor: pointer;
}

.dish-img-wrap {
  aspect-ratio: 4 / 3;
  overflow: hidden;
  border-radius: 2px;
  background: #ece8e1;
  margin-bottom: 14px;
}

.dish-img {
  width: 100%;
  height: 100%;
  object-fit: cover;
  transition: transform 0.4s ease;
}

.dish-card:hover .dish-img {
  transform: scale(1.03);
}

.dish-body {
  display: flex;
  flex-direction: column;
  flex: 1;
}

.dish-meta-line {
  display: flex;
  justify-content: space-between;
  font-size: 11px;
  letter-spacing: 0.1em;
  text-transform: uppercase;
  color: #78716c;
  margin-bottom: 5px;
}

.dish-sig-text {
  color: #8c6a3e;
  font-weight: 600;
}

.dish-top {
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  gap: 12px;
  margin-bottom: 6px;
}

.dish-name {
  margin: 0;
  font-family: var(--font-sans);
  font-size: 18px;
  font-weight: 600;
  color: #1c1917;
  line-height: 1.25;
}

.dish-price {
  font-size: 14px;
  font-weight: 600;
  color: #f06e28;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.dish-desc {
  margin: 0 0 12px;
  font-size: 13.5px;
  line-height: 1.58;
  color: #57534e;
  flex: 1;
}

.dish-foot {
  padding-top: 8px;
  border-top: 1px solid #ece8e1;
}

.dish-review-btn {
  background: transparent;
  border: none;
  padding: 0;
  font-size: 12.5px;
  font-weight: 500;
  color: #f06e28;
  cursor: pointer;
  letter-spacing: 0.02em;
}

.dish-review-btn:hover {
  text-decoration: underline;
  text-underline-offset: 4px;
}

/* CTA strip */
.cta-strip {
  background: #f06e28;
  color: #f7f6f4;
  border-radius: 4px;
  padding: 40px 44px;
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 24px;
  flex-wrap: wrap;
}

.cta-strip h3 {
  margin: 0 0 6px;
  font-family: var(--font-sans);
  font-size: 26px;
  font-weight: 600;
  color: #ffffff;
}

.cta-strip p {
  margin: 0;
  font-size: 14px;
  color: rgba(249, 247, 243, 0.8);
}

/* Submit review */
.submit-layout {
  display: grid;
  grid-template-columns: 0.9fr 1.25fr;
  gap: 28px;
  align-items: start;
}

@media (max-width: 860px) {
  .submit-layout { grid-template-columns: 1fr; }
}

.submit-side {
  background: #ffffff;
  border: 1px solid #e5e0d8;
  border-radius: 4px;
  overflow: hidden;
}

.submit-side-img {
  width: 100%;
  height: 220px;
  object-fit: cover;
  display: block;
}

.submit-side-body {
  padding: 24px;
}

.submit-side-body h3 {
  font-family: var(--font-sans);
  margin: 0 0 8px;
  font-size: 21px;
  color: #1c1917;
}

.submit-side-body p {
  margin: 0 0 16px;
  font-size: 13.5px;
  line-height: 1.65;
  color: #57534e;
}

.tip-box {
  border-top: 1px solid #e5e0d8;
  padding-top: 14px;
  font-size: 13px;
  color: #44403c;
}

.tip-box ul {
  margin: 0;
  padding-left: 18px;
  line-height: 1.75;
}

.submit-form-card {
  background: #ffffff;
  border: 1px solid #e5e0d8;
  border-radius: 4px;
  padding: 28px;
  box-shadow: none;
}

.selected-dish-banner {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 10px 12px;
  border: 1px solid #e5e0d8;
  background: #f7f6f4;
  border-radius: 2px;
  margin-bottom: 16px;
}

.selected-dish-thumb {
  width: 56px;
  height: 44px;
  object-fit: cover;
  border-radius: 2px;
}

.star-picker {
  display: flex;
  align-items: center;
  gap: 6px;
}

.star-btn {
  background: transparent;
  border: none;
  font-size: 28px;
  color: #d6d0c4;
  cursor: pointer;
  padding: 0 2px;
  line-height: 1;
}

.star-btn.active {
  color: #8c6a3e;
}

.star-label {
  margin-left: 8px;
  font-size: 13px;
  color: #57534e;
  font-weight: 500;
}

.chip-row {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.chip-btn {
  background: transparent;
  border: 1px solid #d6d0c4;
  color: #44403c;
  padding: 5px 12px;
  border-radius: 2px;
  font-size: 12.5px;
  cursor: pointer;
}

.chip-btn:hover {
  border-color: #f06e28;
  color: #f06e28;
}

/* Reviews list & detail */
.review-list {
  display: flex;
  flex-direction: column;
  gap: 14px;
  margin-top: 14px;
}

.review-card {
  background: #ffffff;
  border: 1px solid #e5e0d8;
  border-radius: 4px;
  padding: 20px 22px;
}

.review-card-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
  margin-bottom: 10px;
}

.review-author {
  display: flex;
  align-items: center;
  gap: 12px;
}

.avatar-circle {
  width: 36px;
  height: 36px;
  border-radius: 50%;
  background: #ece8e1;
  color: #1c1917;
  font-weight: 600;
  font-size: 12.5px;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

.avatar-circle.lg {
  width: 44px;
  height: 44px;
  font-size: 14px;
}

.author-name {
  font-weight: 600;
  font-size: 14px;
  color: #1c1917;
}

.author-meta {
  font-size: 12px;
  color: #78716c;
}

.review-stars {
  color: #8c6a3e;
  font-size: 15px;
  letter-spacing: 1px;
}

.star-muted {
  color: #e5e0d8;
}

.review-text {
  margin: 0 0 12px;
  font-size: 14.5px;
  line-height: 1.65;
  color: #292524;
}

.review-card-foot {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
}

.reply-preview {
  margin-top: 12px;
  padding: 10px 14px;
  border-left: 2px solid #f06e28;
  background: #f5f3ee;
  font-size: 13px;
  color: #292524;
}

.detail-card {
  background: #ffffff;
  border: 1px solid #e5e0d8;
  border-radius: 4px;
  padding: 28px;
  box-shadow: none;
}

.detail-quote {
  font-family: var(--font-sans);
  font-size: 20px;
  line-height: 1.6;
  color: #1c1917;
  padding: 18px 0 22px;
}

.reply-box {
  border-left: 2px solid #f06e28;
  background: #f5f3ee;
  padding: 14px 16px;
  margin-top: 10px;
}

.reply-box-head {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 13px;
  margin-bottom: 6px;
}

.reply-badge {
  font-size: 11px;
  font-weight: 600;
  text-transform: uppercase;
  letter-spacing: 0.08em;
  color: #f06e28;
}

.reply-box-text {
  font-size: 14px;
  color: #292524;
  line-height: 1.6;
}

/* Minimal editorial footer */
.portal-footer {
  background: #f7f6f4;
  border-top: 1px solid #e5e0d8;
  color: #78716c;
  text-align: center;
  padding: 36px 24px;
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.footer-brand {
  font-size: 20px;
  color: #1c1917;
  font-weight: 600;
}

.footer-meta {
  font-size: 12.5px;
  letter-spacing: 0.06em;
  text-transform: uppercase;
  color: #57534e;
}

.footer-note {
  font-size: 13px;
  color: #78716c;
  margin-top: 4px;
}
</style>
