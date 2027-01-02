<template>
  <div class="portal-shell">
    <!-- Header sticky -->
    <header class="portal-header">
      <div class="portal-header-inner">
        <router-link to="/" class="portal-brand" aria-label="Về trang chủ Nhà hàng Sen Việt" @click="goSection('home')">
          <div class="brand-logo" aria-hidden="true">
            <LotusLogo :size="24" />
          </div>
          <div class="brand-text">
            <div class="brand-name">{{ restaurant?.name || 'Nhà hàng Sen Việt' }}</div>
            <div class="brand-sub">Ẩm thực Việt Nam 3 miền</div>
          </div>
        </router-link>

        <nav class="portal-nav" aria-label="Điều hướng cổng khách hàng">
          <button
            type="button"
            class="portal-nav-btn"
            :class="{ active: section === 'home' }"
            :aria-current="section === 'home' ? 'page' : undefined"
            @click="goSection('home')"
          >
            Trang chủ
          </button>
          <button
            type="button"
            class="portal-nav-btn"
            :class="{ active: section === 'menu' }"
            :aria-current="section === 'menu' ? 'page' : undefined"
            @click="goSection('menu')"
          >
            Thực đơn
          </button>
          <button
            type="button"
            class="portal-nav-btn"
            :class="{ active: section === 'submit' }"
            :aria-current="section === 'submit' ? 'page' : undefined"
            @click="goSection('submit')"
          >
            Gửi đánh giá
          </button>
          <button
            type="button"
            class="portal-nav-btn"
            :class="{ active: section === 'list' || section === 'detail' }"
            :aria-current="section === 'list' || section === 'detail' ? 'page' : undefined"
            @click="goSection('list')"
          >
            Đánh giá ({{ totalPublicReviews }})
          </button>
        </nav>

        <div class="portal-auth-area">
          <router-link v-if="auth.isStaff" to="/dashboard" class="portal-cta-btn">
            {{ auth.isAdmin ? '← Về quản trị' : '← Về quản lý' }}
          </router-link>
          <template v-if="auth.isAuthenticated">
            <span class="portal-user-pill">{{ auth.user?.fullName }}</span>
            <button type="button" class="portal-ghost-btn" @click="onLogout">Đăng xuất</button>
          </template>
          <router-link
            v-else
            :to="loginLinkTarget"
            class="portal-cta-btn"
          >
            Đăng nhập
          </router-link>
        </div>
      </div>
    </header>

    <main class="portal-main">
      <!-- ==================== TRANG CHỦ ==================== -->
      <section v-if="section === 'home'" aria-label="Giới thiệu Nhà hàng Sen Việt">
        <!-- Loading skeleton -->
        <div v-if="loadingRestaurant" class="skeleton-hero" aria-live="polite" aria-busy="true">
          <div class="skeleton-box" style="height:380px;border-radius:14px;"></div>
          <div class="skeleton-grid-3" style="margin-top:24px;">
            <div class="skeleton-box" style="height:220px;"></div>
            <div class="skeleton-box" style="height:220px;"></div>
            <div class="skeleton-box" style="height:220px;"></div>
          </div>
        </div>

        <!-- Error state -->
        <div v-else-if="restaurantError" class="portal-error-card" role="alert">
          <h2>Không thể tải thông tin nhà hàng</h2>
          <p>{{ restaurantError }}</p>
          <button type="button" class="btn-portal-primary" @click="loadRestaurant">Thử lại</button>
        </div>

        <template v-else-if="restaurant">
          <!-- Hero Carousel (5 ảnh tự động chuyển mượt) -->
          <div
            class="hero-editorial"
            @mouseenter="pauseHeroTimer"
            @mouseleave="startHeroTimer"
          >
            <div
              class="hero-track"
              :style="{ transform: `translate3d(-${currentHeroIndex * 100}%, 0, 0)` }"
            >
              <div
                v-for="(slide, idx) in heroSlides"
                :key="slide.src"
                class="hero-slide"
                :aria-hidden="idx !== currentHeroIndex"
              >
                <img
                  :src="withImgVersion(slide.src)"
                  :alt="slide.alt"
                  class="hero-slide-img"
                />
              </div>
            </div>
            <div class="hero-overlay" aria-hidden="true"></div>
            <button
              type="button"
              class="hero-nav-btn hero-nav-prev"
              aria-label="Ảnh banner trước"
              @click="prevHeroSlide"
            >
              ‹
            </button>
            <button
              type="button"
              class="hero-nav-btn hero-nav-next"
              aria-label="Ảnh banner tiếp theo"
              @click="nextHeroSlide"
            >
              ›
            </button>
            <div class="hero-inner">
              <div class="hero-copy">
                <h1 class="hero-title">{{ restaurant.name }}</h1>
                <p class="hero-meta">
                  {{ restaurant.category || 'Ẩm thực Việt Nam 3 miền' }} • {{ restaurant.openingHours || '09:00 – 22:30' }}
                </p>
                <div class="hero-actions">
                  <button type="button" class="btn-portal-primary" @click="jumpToMenu">
                    Xem thực đơn
                  </button>
                  <button type="button" class="hero-link-btn" @click="goSection('submit')">
                    Gửi đánh giá
                  </button>
                </div>
              </div>
              <button
                v-if="restaurant.summary?.avgRating != null"
                type="button"
                class="hero-rating-note"
                title="Xem đánh giá từ thực khách"
                @click="goSection('list')"
              >
                <span class="rating-note-score">
                  {{ restaurant.summary.avgRating }}<small>/5 ★</small>
                </span>
                <span class="rating-note-label">Đánh giá chung nhà hàng</span>
                <span class="rating-note-count">{{ totalPublicReviews }} lượt • Món ăn, phục vụ &amp; không gian</span>
              </button>
            </div>
            <div class="hero-dots" role="tablist" aria-label="Chọn ảnh banner">
              <button
                v-for="(slide, idx) in heroSlides"
                :key="slide.src"
                type="button"
                role="tab"
                class="hero-dot"
                :class="{ active: idx === currentHeroIndex }"
                :aria-selected="idx === currentHeroIndex"
                :aria-label="`Ảnh ${idx + 1}: ${slide.alt}`"
                @click="goHeroSlide(idx)"
              />
            </div>
          </div>

          <!-- Món Bestseller gợi ý nổi bật -->
          <section v-if="bestsellerDishes.length" class="bestseller-section" aria-label="Món Bestseller nên thử">
            <div class="bestseller-header" style="display:flex;justify-content:space-between;align-items:flex-end;gap:12px;flex-wrap:wrap;">
              <div>
                <h2 class="section-title">Món Bestseller nên thử</h2>
                <p class="section-sub">Tự động đề xuất từ những món nhận nhiều đánh giá tích cực nhất của thực khách.</p>
              </div>
              <button type="button" class="btn-portal-outline btn-compact" @click="goSection('menu')">
                Xem toàn bộ thực đơn ({{ allDishes.length }}) →
              </button>
            </div>
            <div class="bestseller-grid">
              <article v-for="(dish, idx) in bestsellerDishes" :key="'bs-' + dish.menuItemID" class="bestseller-card">
                <div class="bestseller-img-wrap">
                  <img
                    v-if="dish.imageUrl && !failedDishIds[dish.menuItemID]"
                    :src="withImgVersion(dish.imageUrl)"
                    :alt="dish.name"
                    class="bestseller-img"
                    loading="lazy"
                    @error="markDishImageFailed(dish.menuItemID)"
                  />
                  <span class="bestseller-badge">Bestseller #{{ idx + 1 }}</span>
                </div>
                <div class="bestseller-body">
                  <div class="dish-title-row">
                    <h3 class="dish-name">{{ dish.name }}</h3>
                    <span class="dish-price">{{ formatPrice(dish.price) }}</span>
                  </div>
                  <div class="dish-rating-row">
                    <template v-if="dish.reviewCount > 0 && dish.avgRating != null">
                      <span class="dish-rating-stars">{{ '★'.repeat(clampStars(dish.avgRating)) }}<span class="star-muted">{{ '★'.repeat(5 - clampStars(dish.avgRating)) }}</span></span>
                      <span class="dish-rating-score">{{ dish.avgRating.toFixed(1) }}</span>
                      <span class="dish-rating-count">({{ dish.reviewCount }} đánh giá)</span>
                    </template>
                    <span v-else class="dish-rating-empty">Chưa có đánh giá</span>
                  </div>
                  <p class="dish-desc">{{ dish.description }}</p>
                  <div class="dish-actions-row">
                    <button type="button" class="dish-review-btn" @click="startReviewDish(dish)">
                      Đánh giá món này →
                    </button>
                    <button type="button" class="dish-see-reviews-btn" @click="viewDishReviews(dish)">
                      Xem đánh giá
                    </button>
                  </div>
                </div>
              </article>
            </div>
          </section>

          <!-- Điểm nổi bật -->
          <section class="services-section" aria-label="Giá trị phục vụ">
            <div class="services-grid">
              <div v-for="(s, idx) in restaurant.services" :key="idx" class="service-col">
                <div class="service-title">{{ s.title }}</div>
                <p class="service-desc">{{ s.description }}</p>
              </div>
            </div>
          </section>

          <!-- Câu chuyện & Thông tin -->
          <section v-if="restaurant.story" class="story-section">
            <div class="story-grid">
              <div class="story-left">
                <h2 class="section-title">Về Nhà hàng Sen Việt</h2>
                <p class="story-text">{{ restaurant.story }}</p>
                <div v-if="restaurant.commitments?.length" class="commitment-list">
                  <div v-for="(c, idx) in restaurant.commitments" :key="typeof c === 'string' ? idx : c.title" class="commitment-item">
                    <template v-if="typeof c === 'string'">
                      <span>{{ c }}</span>
                    </template>
                    <template v-else>
                      <strong>{{ c.title }}</strong>
                      <span v-if="c.detail">{{ c.detail }}</span>
                    </template>
                  </div>
                </div>
              </div>
              <div v-if="restaurant.quickFacts?.length" class="story-right">
                <h3 class="facts-heading">Thông tin chung</h3>
                <dl class="facts-list">
                  <div v-for="f in restaurant.quickFacts" :key="f.label" class="fact-row">
                    <dt>{{ f.label }}</dt>
                    <dd>{{ f.value }}</dd>
                  </div>
                </dl>
              </div>
            </div>
          </section>

          <!-- Không gian đón tiếp -->
          <section v-if="restaurant.spaces?.length" class="spaces-section">
            <h2 class="section-title">Không gian đón tiếp</h2>
            <div class="spaces-grid">
              <div v-for="(sp, idx) in restaurant.spaces" :key="sp.title || sp.name || idx" class="space-card">
                <div class="space-cap">{{ sp.capacity }}</div>
                <h3 class="space-name">{{ sp.title || sp.name }}</h3>
                <p class="space-desc">{{ sp.description }}</p>
              </div>
            </div>
          </section>

          <!-- CTA cuối trang (không dùng eyebrow/kicker, tương phản cao) -->
          <section class="cta-strip">
            <div>
              <h2 class="cta-title">Trải nghiệm của bạn là ưu tiên hàng đầu</h2>
              <p class="cta-sub">Mỗi lời nhận xét giúp Sen Việt gìn giữ hương vị và chăm chút chất lượng phục vụ tốt hơn.</p>
            </div>
            <button type="button" class="btn-cta-light" @click="goSection('submit')">
              Viết đánh giá ngay
            </button>
          </section>
        </template>
      </section>

      <!-- ==================== THỰC ĐƠN (TAB RIÊNG) ==================== -->
      <section v-else-if="section === 'menu'" aria-label="Thực đơn Nhà hàng Sen Việt">
        <div v-if="loadingRestaurant" class="skeleton-grid-3" aria-busy="true">
          <div v-for="n in 6" :key="n" class="skeleton-box" style="height:280px;border-radius:14px;"></div>
        </div>
        <div v-else-if="restaurantError" class="portal-error-card" role="alert">
          <h2>Không thể tải thực đơn</h2>
          <p>{{ restaurantError }}</p>
          <button type="button" class="btn-portal-primary" @click="loadRestaurant">Thử lại</button>
        </div>
        <section v-else id="menu-section" class="menu-section" style="margin-top:0;">
          <div class="menu-header">
            <div>
              <h1 class="portal-page-title">Thực đơn Nhà hàng Sen Việt ({{ filteredDishes.length }})</h1>
              <p class="portal-page-sub">Chọn món bạn muốn xem đánh giá từ thực khách hoặc chia sẻ cảm nhận cùng nhà hàng.</p>
            </div>
            <div class="menu-search-wrap">
              <label for="dish-search-input" class="sr-only">Tìm món ăn</label>
              <input
                id="dish-search-input"
                v-model="dishSearchInput"
                type="search"
                class="portal-search-input"
                placeholder="Tìm món ăn..."
                @input="onDishSearchInput"
              />
              <button
                v-if="hasMenuFilter"
                type="button"
                class="portal-link-reset"
                @click="resetMenuFilters"
              >
                Xóa lọc
              </button>
            </div>
          </div>

          <div class="menu-cat-bar" role="tablist" aria-label="Danh mục món ăn">
            <button
              type="button"
              role="tab"
              :aria-selected="selectedCategory === ''"
              class="menu-cat-pill"
              :class="{ active: selectedCategory === '' }"
              @click="selectCategory('')"
            >
              Tất cả ({{ allDishes.length }})
            </button>
            <button
              v-for="cat in menuCategories"
              :key="cat.name"
              type="button"
              role="tab"
              :aria-selected="selectedCategory === cat.name"
              class="menu-cat-pill"
              :class="{ active: selectedCategory === cat.name }"
              @click="selectCategory(cat.name)"
            >
              {{ cat.name }} ({{ cat.count }})
            </button>
          </div>

          <div v-if="!filteredDishes.length" class="portal-empty-card">
            <p>Không tìm thấy món ăn phù hợp với điều kiện tìm kiếm hiện tại.</p>
            <button type="button" class="btn-portal-outline" @click="resetMenuFilters">Xem tất cả món</button>
          </div>

          <div v-else class="dish-grid">
            <article v-for="dish in pagedDishes" :key="dish.menuItemID" class="dish-card">
              <div class="dish-img-wrap">
                <img
                  v-if="dish.imageUrl && !failedDishIds[dish.menuItemID]"
                  :src="withImgVersion(dish.imageUrl)"
                  :alt="dish.name"
                  class="dish-img"
                  loading="lazy"
                  @error="markDishImageFailed(dish.menuItemID)"
                />
                <div v-else class="dish-img-placeholder" aria-label="Chưa có ảnh minh họa">
                  <LotusLogo :size="30" />
                  <span>{{ dish.category }}</span>
                </div>
              </div>
              <div class="dish-body">
                <div class="dish-meta-row">
                  <span class="dish-cat">{{ dish.category }}</span>
                  <span v-if="dish.isSignature" class="dish-sig">Món đặc sắc</span>
                </div>
                <div class="dish-title-row">
                  <h3 class="dish-name">{{ dish.name }}</h3>
                  <span class="dish-price">{{ formatPrice(dish.price) }}</span>
                </div>
                <div class="dish-rating-row">
                  <template v-if="dish.reviewCount > 0 && dish.avgRating != null">
                    <span class="dish-rating-stars">{{ '★'.repeat(clampStars(dish.avgRating)) }}<span class="star-muted">{{ '★'.repeat(5 - clampStars(dish.avgRating)) }}</span></span>
                    <span class="dish-rating-score">{{ dish.avgRating.toFixed(1) }}</span>
                    <span class="dish-rating-count">({{ dish.reviewCount }} đánh giá)</span>
                  </template>
                  <span v-else class="dish-rating-empty">Chưa có đánh giá</span>
                </div>
                <p class="dish-desc">{{ dish.description }}</p>
                <div class="dish-actions-row">
                  <button
                    type="button"
                    class="dish-review-btn"
                    @click="startReviewDish(dish)"
                  >
                    Đánh giá món này →
                  </button>
                  <button
                    type="button"
                    class="dish-see-reviews-btn"
                    @click="viewDishReviews(dish)"
                  >
                    Xem đánh giá
                  </button>
                </div>
              </div>
            </article>
          </div>

          <PaginationBar
            v-if="filteredDishes.length > 0"
            :page="dishPage"
            :page-size="dishPageSize"
            :total="filteredDishes.length"
            :page-size-options="[6, 9, 18]"
            label="món"
            @update:page="dishPage = $event"
            @update:page-size="(sz) => { dishPageSize = sz; dishPage = 1 }"
          />
        </section>
      </section>

      <!-- ==================== GỬI ĐÁNH GIÁ ==================== -->
      <section v-else-if="section === 'submit'" class="submit-layout" aria-label="Gửi đánh giá">
        <!-- Cột form đặt trước để trên mobile hiện ngay đầu màn hình -->
        <div class="portal-card submit-form-card">
          <h1 class="portal-page-title">
            {{ selectedDish ? `Đánh giá món: ${selectedDish.name}` : 'Gửi đánh giá trải nghiệm' }}
          </h1>
          <p class="portal-page-sub">
            Chia sẻ cảm nhận trung thực về hương vị, phục vụ, giá cả và không gian của Nhà hàng Sen Việt.
          </p>

          <!-- Banner món đang chọn -->
          <div v-if="selectedDish" class="selected-dish-banner">
            <img
              v-if="selectedDish.imageUrl && !failedDishIds[selectedDish.menuItemID]"
              :src="withImgVersion(selectedDish.imageUrl)"
              :alt="selectedDish.name"
              class="selected-dish-thumb"
              @error="markDishImageFailed(selectedDish.menuItemID)"
            />
            <div v-else class="selected-dish-thumb placeholder-thumb" aria-hidden="true">
              <LotusLogo :size="20" />
            </div>
            <div style="flex:1;min-width:0;">
              <div class="selected-dish-name">{{ selectedDish.name }}</div>
              <div class="selected-dish-meta">{{ selectedDish.category }} • {{ formatPrice(selectedDish.price) }}</div>
            </div>
            <button type="button" class="btn-portal-outline btn-compact" @click="clearSelectedDishInPlace">
              Bỏ chọn
            </button>
          </div>

          <!-- Auth gate khi chưa đăng nhập -->
          <div v-if="!auth.isAuthenticated" class="portal-banner portal-banner-info">
            <p>Vui lòng đăng nhập hoặc đăng ký tài khoản khách hàng để gửi đánh giá và theo dõi phản hồi từ nhà hàng.</p>
            <router-link :to="loginLinkTarget" class="btn-portal-primary">
              Đăng nhập / Đăng ký
            </router-link>
          </div>

          <!-- Xác nhận gửi thành công + Đánh giá của người khác về cùng món/chủ đề -->
          <div v-if="submitResult" class="portal-banner portal-banner-success" role="status" aria-live="polite">
            <div class="banner-head">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <polyline points="20 6 9 17 4 12" />
              </svg>
              <strong>Cảm ơn bạn đã gửi đánh giá!</strong>
            </div>
            <p>
              Đánh giá đã được ghi nhận công khai ({{ submitResult.rating }}/5 sao). Nhà hàng sẽ đọc và phản hồi sớm nhất có thể.
            </p>
            <div class="banner-actions">
              <button type="button" class="btn-portal-outline btn-compact" @click="openDetail(submitResult.reviewID)">
                Xem chi tiết đánh giá
              </button>
              <button type="button" class="btn-portal-primary btn-compact" @click="resetSubmitResult">
                Viết thêm đánh giá
              </button>
            </div>
          </div>

          <div v-if="submitResult" class="related-reviews-box">
            <h3 class="related-reviews-title">
              Đánh giá của thực khách khác về "{{ submitResult.targetLabel }}"
            </h3>
            <div v-if="loadingRelated" class="related-reviews-empty">Đang tải đánh giá liên quan...</div>
            <div v-else-if="!relatedReviews.length" class="related-reviews-empty">
              Bạn là người đầu tiên chia sẻ cảm nhận về "{{ submitResult.targetLabel }}".
            </div>
            <div v-else class="related-reviews-list">
              <article v-for="rv in relatedReviews" :key="'rel-' + rv.reviewID" class="related-review-item">
                <div class="related-review-head">
                  <span v-if="rv.rating" class="review-stars">
                    {{ '★'.repeat(clampStars(rv.rating)) }}<span class="star-muted">{{ '★'.repeat(5 - clampStars(rv.rating)) }}</span>
                  </span>
                  <span class="review-date">{{ formatDate(rv.reviewDate) }}</span>
                </div>
                <p class="related-review-text">{{ rv.reviewText }}</p>
                <div v-if="rv.latestReply" class="related-review-reply">
                  <strong>{{ rv.latestReply.repliedByName }}:</strong> {{ rv.latestReply.replyText }}
                </div>
              </article>
            </div>
          </div>

          <div v-if="submitError" class="portal-banner portal-banner-error" role="alert">
            {{ submitError }}
          </div>

          <!-- Form -->
          <form v-if="auth.isAuthenticated" novalidate @submit.prevent="submitReview">
            <!-- Tabs chọn khía cạnh đánh giá -->
            <div class="form-group">
              <span class="field-label">Bạn muốn đánh giá về vấn đề nào?</span>
              <div class="topic-tabs" role="tablist" aria-label="Chủ đề đánh giá">
                <button
                  v-for="t in reviewTopics"
                  :key="t.key"
                  type="button"
                  role="tab"
                  class="topic-tab-btn"
                  :class="{ active: reviewTopic === t.key }"
                  :aria-selected="reviewTopic === t.key"
                  @click="selectReviewTopic(t.key)"
                >
                  {{ t.label }}
                </button>
              </div>
            </div>

            <div v-if="reviewTopic === 'food'" class="form-group">
              <label for="review-dish-select">Món ăn muốn đánh giá (tùy chọn)</label>
              <select
                id="review-dish-select"
                :value="selectedDish?.menuItemID ?? ''"
                class="select portal-full"
                @change="onSelectDishById($event.target.value)"
              >
                <option value="">— Đánh giá chung về món ăn —</option>
                <optgroup v-for="group in dishesByCategory" :key="group.name" :label="group.name">
                  <option v-for="d in group.items" :key="d.menuItemID" :value="d.menuItemID">
                    {{ d.name }} ({{ formatPrice(d.price) }})
                  </option>
                </optgroup>
              </select>
              <div class="field-hint">
                <button type="button" class="inline-text-btn" @click="jumpToMenu">← Chọn món trực tiếp từ thực đơn</button>
              </div>
            </div>

            <div class="form-group">
              <span class="field-label" id="rating-label">Mức độ hài lòng (1–5 sao) *</span>
              <div class="star-picker" role="radiogroup" aria-labelledby="rating-label">
                <button
                  v-for="s in 5"
                  :key="s"
                  type="button"
                  role="radio"
                  :aria-checked="rating === s"
                  :aria-label="`${s} sao — ${ratingLabels[s]}`"
                  class="star-btn"
                  :class="{ on: s <= rating }"
                  @click="rating = s; submitError = ''"
                >
                  ★
                </button>
                <span class="star-label-text">
                  {{ rating > 0 ? `${rating}/5 — ${ratingLabels[rating]}` : 'Chưa chọn số sao' }}
                </span>
              </div>
            </div>

            <div class="form-group">
              <span class="field-label">Gợi ý nhanh cho "{{ activeTopicObj.label }}" (nhấn để thêm hoặc gỡ)</span>
              <div class="quick-chips">
                <button
                  v-for="chip in activeTopicObj.chips"
                  :key="chip"
                  type="button"
                  class="chip-btn"
                  :class="{ active: isChipIncluded(chip) }"
                  @click="toggleChip(chip)"
                >
                  {{ chip }}
                </button>
              </div>
            </div>

            <div class="form-group">
              <label for="review-textarea">Nội dung nhận xét *</label>
              <textarea
                id="review-textarea"
                v-model="reviewText"
                class="textarea portal-full"
                rows="5"
                maxlength="1000"
                :placeholder="activeTopicObj.placeholder"
                required
                @input="onDraftInput"
              ></textarea>
              <div class="textarea-meta">
                <span v-if="reviewTopic === 'food' && selectedDish" class="dish-tag-note">
                  Món ăn được gắn thẻ riêng: <strong>{{ selectedDish.name }}</strong>
                </span>
                <span v-else class="field-hint">Tối thiểu 10 ký tự để nhà hàng hiểu rõ góp ý của bạn.</span>
                <span class="char-counter">{{ reviewText.length }}/1000</span>
              </div>
            </div>

            <div class="form-actions-row">
              <button
                type="submit"
                class="btn-portal-primary submit-main-btn"
                :disabled="submitting"
              >
                {{ submitting ? 'Đang gửi...' : 'Gửi đánh giá' }}
              </button>
              <button type="button" class="btn-portal-outline" @click="goSection('list')">
                Xem danh sách đánh giá
              </button>
            </div>
          </form>
        </div>

        <!-- Cột hướng dẫn -->
        <aside class="submit-side">
          <div class="portal-card submit-side-card">
            <img
              :src="withImgVersion('/images/dish-comnieu.jpg')"
              alt="Cơm hấp lá sen đặc trưng tại Nhà hàng Sen Việt"
              class="submit-side-img"
            />
            <div class="submit-side-body">
              <h2>Ý kiến của bạn tạo nên chất lượng</h2>
              <p>Gợi ý nhỏ để nhận xét hữu ích hơn:</p>
              <ul>
                <li>Nêu cụ thể món ăn bạn đã thưởng thức và hương vị cảm nhận được.</li>
                <li>Chia sẻ trải nghiệm về tốc độ phục vụ, thái độ nhân viên và không gian.</li>
                <li>Đánh giá sẽ hiển thị công khai sau khi gửi và nhà hàng luôn sẵn sàng lắng nghe phản hồi.</li>
              </ul>
            </div>
          </div>
        </aside>
      </section>

      <!-- ==================== DANH SÁCH ĐÁNH GIÁ ==================== -->
      <section v-else-if="section === 'list'" aria-label="Danh sách đánh giá">
        <div class="list-top-row">
          <div>
            <h1 class="portal-page-title">Đánh giá từ thực khách</h1>
            <p class="portal-page-sub">Tổng hợp nhận xét thực tế và phản hồi chính thức từ Nhà hàng Sen Việt.</p>
          </div>
          <button type="button" class="btn-portal-primary" @click="goSection('submit')">
            Viết đánh giá mới
          </button>
        </div>

        <!-- Chỉ hiển thị tab chuyển khi đã đăng nhập (ẩn sub-tab đơn lẻ khi chưa login) -->
        <div v-if="auth.isAuthenticated" class="portal-subtabs" role="tablist">
          <button
            type="button"
            role="tab"
            :aria-selected="listTab === 'public'"
            class="portal-subtab"
            :class="{ active: listTab === 'public' }"
            @click="listTab = 'public'"
          >
            Đánh giá công khai ({{ totalPublicReviews }})
          </button>
          <button
            type="button"
            role="tab"
            :aria-selected="listTab === 'mine'"
            class="portal-subtab"
            :class="{ active: listTab === 'mine' }"
            @click="listTab = 'mine'"
          >
            Đánh giá tôi đã gửi ({{ myReviews.length }})
          </button>
        </div>

        <!-- Công khai -->
        <template v-if="listTab === 'public' || !auth.isAuthenticated">
          <div class="topic-tabs public-topic-tabs" role="tablist" aria-label="Lọc đánh giá theo chủ đề">
            <button
              type="button"
              role="tab"
              class="topic-tab-btn"
              :class="{ active: publicTopicFilter === '' }"
              :aria-selected="publicTopicFilter === ''"
              @click="selectPublicTopic('')"
            >
              Tất cả
            </button>
            <button
              v-for="t in reviewTopics"
              :key="'pub-topic-' + t.key"
              type="button"
              role="tab"
              class="topic-tab-btn"
              :class="{ active: publicTopicFilter === t.key }"
              :aria-selected="publicTopicFilter === t.key"
              @click="selectPublicTopic(t.key)"
            >
              {{ t.label }}
            </button>
          </div>

          <div class="review-toolbar">
            <label for="review-search-input" class="sr-only">Tìm trong nội dung đánh giá</label>
            <input
              id="review-search-input"
              v-model="searchPublic"
              type="search"
              class="input toolbar-search"
              placeholder="Tìm trong nội dung đánh giá..."
              @input="onPublicSearchInput"
              @keyup.enter="publicPage = 1; loadPublicReviews()"
            />
            <select
              v-if="publicTopicFilter === 'food'"
              :value="selectedReviewDishId"
              class="select"
              aria-label="Lọc đánh giá theo món ăn"
              @change="onFilterReviewDishById($event.target.value)"
            >
              <option value="">Tất cả món ăn</option>
              <optgroup v-for="group in dishesByCategory" :key="'flt-' + group.name" :label="group.name">
                <option v-for="d in group.items" :key="'flt-d-' + d.menuItemID" :value="d.menuItemID">
                  {{ d.name }}
                </option>
              </optgroup>
            </select>
            <label for="review-rating-filter" class="sr-only">Lọc theo số sao</label>
            <select
              id="review-rating-filter"
              v-model="filterRating"
              class="select"
              @change="publicPage = 1; loadPublicReviews()"
            >
              <option value="">Tất cả số sao</option>
              <option v-for="s in [5, 4, 3, 2, 1]" :key="s" :value="s">{{ s }} sao</option>
            </select>
            <label for="review-sort-select" class="sr-only">Sắp xếp đánh giá</label>
            <select
              id="review-sort-select"
              v-model="sortPublic"
              class="select"
              @change="publicPage = 1; loadPublicReviews()"
            >
              <option value="newest">Mới nhất trước</option>
              <option value="oldest">Cũ nhất trước</option>
              <option value="highest">Sao cao nhất</option>
              <option value="lowest">Sao thấp nhất</option>
            </select>
            <button
              v-if="hasReviewFilter"
              type="button"
              class="btn-portal-outline btn-compact"
              @click="resetReviewFilters"
            >
              Xóa bộ lọc
            </button>
          </div>

          <div v-if="loadingPublic" class="skeleton-stack" aria-busy="true">
            <div v-for="n in 3" :key="n" class="skeleton-box" style="height:124px;border-radius:14px;"></div>
          </div>

          <div v-else-if="publicError" class="portal-error-card" role="alert">
            <p>{{ publicError }}</p>
            <button type="button" class="btn-portal-primary" @click="loadPublicReviews">Thử lại</button>
          </div>

          <div v-else-if="!publicReviews.length" class="portal-empty-card">
            <p>Không tìm thấy đánh giá nào phù hợp với điều kiện lọc hiện tại.</p>
            <button v-if="hasReviewFilter" type="button" class="btn-portal-outline" @click="resetReviewFilters">
              Xóa bộ lọc
            </button>
          </div>

          <div v-else class="review-stack">
            <article v-for="rv in publicReviews" :key="rv.reviewID" class="review-card">
              <div class="review-card-head">
                <div class="review-author-line">
                  <span class="review-author">{{ rv.authorName || 'Thực khách ẩn danh' }}</span>
                  <span class="review-date">{{ formatDate(rv.reviewDate) }}</span>
                </div>
                <span v-if="rv.rating" class="stars-display" :aria-label="`${clampStars(rv.rating)} trên 5 sao`">
                  <span class="stars-on">{{ '★'.repeat(clampStars(rv.rating)) }}</span>
                  <span class="stars-off">{{ '★'.repeat(5 - clampStars(rv.rating)) }}</span>
                  <span class="stars-num">{{ clampStars(rv.rating) }}/5</span>
                </span>
              </div>

              <p class="review-card-text">{{ rv.reviewText }}</p>

              <div v-if="rv.latestReply" class="reply-preview-box">
                <div class="reply-preview-head">
                  <span class="reply-label">Đại diện nhà hàng phản hồi</span>
                  <span class="review-date">{{ formatDate(rv.latestReply.repliedAt) }}</span>
                </div>
                <p>{{ rv.latestReply.replyText }}</p>
              </div>

              <div class="review-card-foot">
                <span class="status-chip" :class="rv.replyCount > 0 ? 'status-replied' : 'status-waiting'">
                  {{ rv.replyCount > 0 ? `Đã phản hồi (${rv.replyCount})` : 'Đang chờ phản hồi' }}
                </span>
                <button type="button" class="inline-action-link" @click="openDetail(rv.reviewID)">
                  Xem chi tiết →
                </button>
              </div>
            </article>
          </div>

          <PaginationBar
            v-if="publicTotal > 0"
            :page="publicPage"
            :page-size="publicPageSize"
            :total="publicTotal"
            label="đánh giá"
            @update:page="publicPage = $event; loadPublicReviews()"
            @update:page-size="(sz) => { publicPageSize = sz; publicPage = 1; loadPublicReviews() }"
          />
        </template>

        <!-- Đánh giá của tôi -->
        <template v-else>
          <div v-if="loadingMine" class="skeleton-stack" aria-busy="true">
            <div v-for="n in 2" :key="n" class="skeleton-box" style="height:124px;border-radius:14px;"></div>
          </div>

          <div v-else-if="mineError" class="portal-error-card" role="alert">
            <p>{{ mineError }}</p>
            <button type="button" class="btn-portal-primary" @click="loadMyReviews">Thử lại</button>
          </div>

          <div v-else-if="!myReviews.length" class="portal-empty-card">
            <p>Bạn chưa gửi đánh giá nào.</p>
            <button type="button" class="btn-portal-primary" @click="goSection('submit')">Gửi đánh giá đầu tiên</button>
          </div>

          <div v-else class="review-stack">
            <article v-for="rv in pagedMyReviews" :key="rv.reviewID" class="review-card">
              <div class="review-card-head">
                <span class="review-date">Đã gửi ngày {{ formatDate(rv.reviewDate) }}</span>
                <span v-if="rv.rating" class="stars-display" :aria-label="`${clampStars(rv.rating)} trên 5 sao`">
                  <span class="stars-on">{{ '★'.repeat(clampStars(rv.rating)) }}</span>
                  <span class="stars-off">{{ '★'.repeat(5 - clampStars(rv.rating)) }}</span>
                  <span class="stars-num">{{ clampStars(rv.rating) }}/5</span>
                </span>
              </div>
              <p class="review-card-text">{{ rv.reviewText }}</p>

              <div v-if="rv.latestReply" class="reply-preview-box">
                <div class="reply-preview-head">
                  <span class="reply-label">Đại diện nhà hàng phản hồi</span>
                  <span class="review-date">{{ formatDate(rv.latestReply.repliedAt) }}</span>
                </div>
                <p>{{ rv.latestReply.replyText }}</p>
              </div>

              <div class="review-card-foot">
                <span class="status-chip" :class="rv.replyCount > 0 ? 'status-replied' : 'status-waiting'">
                  {{ rv.replyCount > 0 ? `Đã phản hồi (${rv.replyCount})` : 'Đang chờ phản hồi' }}
                </span>
                <button type="button" class="inline-action-link" @click="openDetail(rv.reviewID)">
                  Xem chi tiết &amp; phản hồi →
                </button>
              </div>
            </article>
          </div>

          <PaginationBar
            v-if="myReviews.length > 0"
            :page="myPage"
            :page-size="myPageSize"
            :total="myReviews.length"
            label="đánh giá"
            @update:page="myPage = $event"
            @update:page-size="(sz) => { myPageSize = sz; myPage = 1 }"
          />
        </template>
      </section>

      <!-- ==================== CHI TIẾT ĐÁNH GIÁ ==================== -->
      <section v-else-if="section === 'detail'" class="detail-wrap" aria-label="Chi tiết đánh giá">
        <button type="button" class="btn-portal-outline btn-compact" style="margin-bottom:16px;" @click="goSection('list')">
          ← Quay lại danh sách đánh giá
        </button>

        <div v-if="loadingDetail" class="skeleton-box" style="height:240px;border-radius:14px;"></div>

        <div v-else-if="detailError" class="portal-error-card" role="alert">
          <h2>Không tìm thấy đánh giá</h2>
          <p>{{ detailError }}</p>
          <button type="button" class="btn-portal-primary" @click="goSection('list')">Về danh sách đánh giá</button>
        </div>

        <template v-else-if="reviewDetail">
          <article class="portal-card detail-main-card">
            <div class="review-card-head">
              <div>
                <h1 class="detail-title">{{ reviewDetail.authorName || 'Đánh giá của thực khách' }}</h1>
                <div class="review-date">Đăng ngày {{ formatDate(reviewDetail.reviewDate) }}</div>
              </div>
              <span v-if="reviewDetail.rating" class="stars-display detail-stars" :aria-label="`${clampStars(reviewDetail.rating)} trên 5 sao`">
                <span class="stars-on">{{ '★'.repeat(clampStars(reviewDetail.rating)) }}</span>
                <span class="stars-off">{{ '★'.repeat(5 - clampStars(reviewDetail.rating)) }}</span>
                <span class="stars-num">{{ clampStars(reviewDetail.rating) }}/5</span>
              </span>
            </div>
            <blockquote class="detail-quote">“{{ reviewDetail.reviewText }}”</blockquote>
          </article>

          <div class="portal-card">
            <h2 class="replies-heading">Phản hồi từ Nhà hàng Sen Việt ({{ reviewDetail.replies?.length || 0 }})</h2>
            <div v-if="!reviewDetail.replies?.length" class="portal-banner portal-banner-info">
              Đánh giá này hiện chưa có phản hồi từ nhà hàng. Chúng tôi sẽ xem xét và trả lời trong thời gian sớm nhất.
            </div>
            <div v-else class="reply-list">
              <div v-for="rp in reviewDetail.replies" :key="rp.replyID" class="reply-box">
                <div class="reply-preview-head">
                  <strong>{{ rp.repliedByName || 'Đại diện Nhà hàng Sen Việt' }}</strong>
                  <span class="review-date">{{ formatDate(rp.repliedAt) }}</span>
                </div>
                <p>{{ rp.replyText }}</p>
              </div>
            </div>
          </div>
        </template>
      </section>
    </main>

    <footer class="portal-footer">
      <div class="footer-brand">{{ restaurant?.name || 'Nhà hàng Sen Việt' }}</div>
      <div class="footer-meta">
        <span>{{ restaurant?.category || 'Ẩm thực Việt Nam 3 miền' }}</span>
        <span>•</span>
        <span>{{ restaurant?.openingHours || '09:00 – 22:30 (Thứ 2 – Chủ Nhật)' }}</span>
      </div>
    </footer>

    <CustomerChatbot
      v-if="!auth.isStaff"
      @select-dish="startReviewDish"
    />
  </div>
</template>

<script setup>
import { computed, nextTick, onMounted, onUnmounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import api from '../services/api'
import PaginationBar from '../components/PaginationBar.vue'
import LotusLogo from '../components/LotusLogo.vue'
import CustomerChatbot from '../components/CustomerChatbot.vue'

const IMG_VERSION = '20261228'
const PENDING_DISH_KEY = 'senviet_pending_dish'
const DRAFT_STORAGE_KEY = 'senviet_review_draft'

const heroSlides = [
  { src: '/images/hero-restaurant.jpg', alt: 'Không gian mâm cơm truyền thống tại Nhà hàng Sen Việt' },
  { src: '/images/dish-ganuong.jpg', alt: 'Gà nướng mật ong lá chanh đặc sắc tại Sen Việt' },
  { src: '/images/dish-laurieucua.jpg', alt: 'Lẩu riêu cua bắp bò nóng hổi cho bữa ăn gia đình' },
  { src: '/images/dish-comnieu.jpg', alt: 'Cơm niêu cá kho tộ đậm đà hương vị truyền thống' },
  { src: '/images/dish-goicuon.jpg', alt: 'Gỏi cuốn tôm thịt tươi mát mỗi ngày' }
]
const currentHeroIndex = ref(0)
let heroTimer = null

function nextHeroSlide() {
  currentHeroIndex.value = (currentHeroIndex.value + 1) % heroSlides.length
}

function prevHeroSlide() {
  currentHeroIndex.value = (currentHeroIndex.value - 1 + heroSlides.length) % heroSlides.length
}

function goHeroSlide(idx) {
  currentHeroIndex.value = idx
  startHeroTimer()
}

function pauseHeroTimer() {
  if (heroTimer) {
    clearInterval(heroTimer)
    heroTimer = null
  }
}

function startHeroTimer() {
  pauseHeroTimer()
  heroTimer = setInterval(nextHeroSlide, 1800)
}

function withImgVersion(url) {
  if (!url) return ''
  return url.includes('?') ? url : `${url}?v=${IMG_VERSION}`
}

function clampStars(value) {
  const n = Math.round(Number(value) || 0)
  return Math.max(0, Math.min(5, n))
}

function formatDate(val) {
  if (!val) return ''
  const d = new Date(val)
  if (Number.isNaN(d.getTime())) return ''
  const datePart = d.toLocaleDateString('vi-VN')
  const timePart = d.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit', hour12: false })
  return `${datePart} • ${timePart}`
}

function formatPrice(p) {
  return Number(p || 0).toLocaleString('vi-VN') + '₫'
}

const ratingLabels = {
  1: 'Rất tệ',
  2: 'Chưa hài lòng',
  3: 'Bình thường',
  4: 'Hài lòng',
  5: 'Rất tuyệt vời'
}

const reviewTopics = [
  {
    key: 'food',
    label: 'Món ăn',
    searchKey: 'món',
    placeholder: 'Ví dụ: Phở bò nước dùng thanh, thịt mềm, gia vị vừa miệng và trình bày đẹp mắt...',
    chips: [
      'Hương vị đậm đà, vừa miệng',
      'Nguyên liệu tươi ngon, nóng hổi',
      'Khẩu phần đầy đặn',
      'Món ăn hơi nguội hoặc mặn'
    ]
  },
  {
    key: 'service',
    label: 'Dịch vụ',
    searchKey: 'phục vụ',
    placeholder: 'Ví dụ: Nhân viên lễ phép, tư vấn nhiệt tình, tốc độ lên món nhanh...',
    chips: [
      'Nhân viên phục vụ chu đáo, thân thiện',
      'Lên món nhanh, đúng order',
      'Tư vấn món ăn nhiệt tình',
      'Chờ món hơi lâu vào giờ cao điểm'
    ]
  },
  {
    key: 'hygiene',
    label: 'Vệ sinh',
    searchKey: 'sạch',
    placeholder: 'Ví dụ: Bàn ghế, chén đũa sạch sẽ, khu vực ăn uống và nhà vệ sinh gọn gàng...',
    chips: [
      'Bàn ghế và chén đũa rất sạch sẽ',
      'Không gian gọn gàng, thoáng khí',
      'Nhà vệ sinh sạch, không có mùi',
      'Cần dọn bàn nhanh hơn sau khách cũ'
    ]
  },
  {
    key: 'ambience',
    label: 'Không gian',
    searchKey: 'không gian',
    placeholder: 'Ví dụ: Ánh sáng ấm cúng, ngồi thoải mái, có chỗ đỗ xe thuận tiện...',
    chips: [
      'Không gian ấm cúng, ánh sáng dễ chịu',
      'Yên tĩnh, phù hợp gia đình & tiếp khách',
      'Bãi đỗ xe rộng rãi, thuận tiện',
      'Giờ cao điểm hơi ồn hoặc đông'
    ]
  },
  {
    key: 'price',
    label: 'Giá cả',
    searchKey: 'giá',
    placeholder: 'Ví dụ: Mức giá hợp lý so với chất lượng món và dịch vụ, hóa đơn minh bạch...',
    chips: [
      'Giá cả hợp lý với chất lượng',
      'Hóa đơn rõ ràng, minh bạch',
      'Xứng đáng để quay lại',
      'Một số món giá hơi cao so với khẩu phần'
    ]
  }
]

const reviewTopic = ref('food')
const relatedReviews = ref([])
const loadingRelated = ref(false)
const activeTopicObj = computed(() => reviewTopics.find(t => t.key === reviewTopic.value) || reviewTopics[0])

function selectReviewTopic(key) {
  reviewTopic.value = key
  submitError.value = ''
  if (key !== 'food' && selectedDish.value) {
    selectedDish.value = null
    persistPendingDish(null)
  }
}

async function loadRelatedReviews(searchKeyword, excludeId) {
  loadingRelated.value = true
  relatedReviews.value = []
  try {
    const params = { page: 1, pageSize: 6, sort: 'newest' }
    if (searchKeyword) params.search = searchKeyword
    const { data } = await api.get('/public/reviews', { params })
    relatedReviews.value = (data.items || []).filter(rv => rv.reviewID !== excludeId).slice(0, 4)
  } catch {
    relatedReviews.value = []
  } finally {
    loadingRelated.value = false
  }
}

const quickChips = [
  'Hương vị đậm đà, vừa miệng',
  'Nhân viên phục vụ chu đáo',
  'Giá cả hợp lý với chất lượng',
  'Lên món hơi chậm vào giờ cao điểm',
  'Cần cải thiện thêm không gian / bàn ngồi'
]

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

const section = ref('home')
const activeMenuJump = ref(false)
const listTab = ref('public')

const restaurant = ref(null)
const loadingRestaurant = ref(false)
const restaurantError = ref('')

const failedDishIds = reactive({})
function markDishImageFailed(id) {
  failedDishIds[id] = true
}

const publicReviews = ref([])
const publicTotal = ref(0)
const totalPublicReviews = ref(0)
const loadingPublic = ref(false)
const publicError = ref('')
const publicPage = ref(1)
const publicPageSize = ref(10)
const searchPublic = ref('')
const filterRating = ref('')
const sortPublic = ref('newest')

const myReviews = ref([])
const loadingMine = ref(false)
const mineError = ref('')
const myPage = ref(1)
const myPageSize = ref(10)

const reviewDetail = ref(null)
const loadingDetail = ref(false)
const detailError = ref('')

const selectedCategory = ref('')
const dishSearchInput = ref('')
const dishSearch = ref('')
const dishPage = ref(1)
const dishPageSize = ref(9)

const rating = ref(0)
const reviewText = ref('')
const selectedDish = ref(null)
const submitting = ref(false)
const submitError = ref('')
const submitResult = ref(null)

let dishSearchTimer = null
let publicSearchTimer = null

const hasMenuFilter = computed(() => Boolean(selectedCategory.value || dishSearchInput.value.trim()))
const publicTopicFilter = ref('')
const selectedReviewDishId = ref('')
const hasReviewFilter = computed(() => Boolean(searchPublic.value.trim() || filterRating.value || publicTopicFilter.value || sortPublic.value !== 'newest'))

function selectPublicTopic(key) {
  publicTopicFilter.value = key
  if (key !== 'food' && selectedReviewDishId.value) {
    selectedReviewDishId.value = ''
    searchPublic.value = ''
  }
  publicPage.value = 1
  loadPublicReviews()
}

function viewDishReviews(dish) {
  if (!dish) return
  publicTopicFilter.value = 'food'
  selectedReviewDishId.value = String(dish.menuItemID)
  searchPublic.value = dish.name
  filterRating.value = ''
  sortPublic.value = 'newest'
  publicPage.value = 1
  listTab.value = 'public'
  activeMenuJump.value = false
  section.value = 'list'
  if (route.query.tab !== 'danh-gia') {
    router.push({ path: '/', query: { tab: 'danh-gia' } })
  }
  loadPublicReviews()
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

function onFilterReviewDishById(id) {
  selectedReviewDishId.value = id ? String(id) : ''
  const dish = allDishes.value.find(d => String(d.menuItemID) === String(id))
  searchPublic.value = dish ? dish.name : ''
  publicPage.value = 1
  loadPublicReviews()
}

const loginLinkTarget = computed(() => {
  if (section.value === 'submit') {
    return { path: '/login', query: { redirect: '/?tab=gui-danh-gia' } }
  }
  return { path: '/login' }
})

const allDishes = ref([])
const bestsellerDishes = computed(() => {
  const positiveRated = allDishes.value
    .filter(d => (d.positiveCount ?? 0) > 0 || ((d.reviewCount ?? 0) > 0 && (d.avgRating ?? 0) >= 4))
    .sort((a, b) =>
      (b.positiveCount ?? 0) - (a.positiveCount ?? 0) ||
      (b.avgRating ?? 0) - (a.avgRating ?? 0) ||
      (b.reviewCount ?? 0) - (a.reviewCount ?? 0)
    )

  if (positiveRated.length >= 3) return positiveRated.slice(0, 3)

  const pickedIds = new Set(positiveRated.map(d => d.menuItemID))
  const otherRated = allDishes.value
    .filter(d => !pickedIds.has(d.menuItemID) && (d.reviewCount ?? 0) > 0)
    .sort((a, b) => (b.avgRating ?? 0) - (a.avgRating ?? 0) || (b.reviewCount ?? 0) - (a.reviewCount ?? 0))

  const merged = [...positiveRated, ...otherRated]
  if (merged.length >= 3) return merged.slice(0, 3)

  const mergedIds = new Set(merged.map(d => d.menuItemID))
  const fallbackSig = allDishes.value.filter(d => !mergedIds.has(d.menuItemID) && d.isSignature)
  return [...merged, ...fallbackSig].slice(0, 3)
})
const menuLoading = ref(false)

const menuCategories = computed(() => {
  const map = new Map()
  for (const d of allDishes.value) {
    map.set(d.category, (map.get(d.category) || 0) + 1)
  }
  return Array.from(map.entries()).map(([name, count]) => ({ name, count }))
})

const dishesByCategory = computed(() => {
  const map = new Map()
  for (const d of allDishes.value) {
    if (!map.has(d.category)) map.set(d.category, [])
    map.get(d.category).push(d)
  }
  return Array.from(map.entries()).map(([name, items]) => ({ name, items }))
})

const filteredDishes = computed(() => {
  const q = dishSearch.value.trim().toLowerCase()
  return allDishes.value.filter((d) => {
    if (selectedCategory.value && d.category !== selectedCategory.value) return false
    if (!q) return true
    return d.name.toLowerCase().includes(q) || (d.description || '').toLowerCase().includes(q)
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

function onDishSearchInput() {
  clearTimeout(dishSearchTimer)
  dishSearchTimer = setTimeout(() => {
    dishSearch.value = dishSearchInput.value
    dishPage.value = 1
  }, 220)
}

function selectCategory(cat) {
  selectedCategory.value = cat
  dishPage.value = 1
}

function resetMenuFilters() {
  selectedCategory.value = ''
  dishSearchInput.value = ''
  dishSearch.value = ''
  dishPage.value = 1
}

function onPublicSearchInput() {
  clearTimeout(publicSearchTimer)
  publicSearchTimer = setTimeout(() => {
    publicPage.value = 1
    loadPublicReviews()
  }, 300)
}

function resetReviewFilters() {
  searchPublic.value = ''
  filterRating.value = ''
  publicTopicFilter.value = ''
  selectedReviewDishId.value = ''
  sortPublic.value = 'newest'
  publicPage.value = 1
  loadPublicReviews()
}

function persistPendingDish(dish) {
  try {
    if (dish) sessionStorage.setItem(PENDING_DISH_KEY, JSON.stringify(dish))
    else sessionStorage.removeItem(PENDING_DISH_KEY)
  } catch {}
}

function restorePendingDish() {
  try {
    const raw = sessionStorage.getItem(PENDING_DISH_KEY)
    if (raw) {
      const parsed = JSON.parse(raw)
      if (parsed?.menuItemID) selectedDish.value = parsed
    }
  } catch {}
}

function onDraftInput() {
  submitError.value = ''
  if (submitResult.value) submitResult.value = null
  try {
    if (reviewText.value.trim()) sessionStorage.setItem(DRAFT_STORAGE_KEY, reviewText.value)
    else sessionStorage.removeItem(DRAFT_STORAGE_KEY)
  } catch {}
}

function isChipIncluded(chip) {
  return reviewText.value.includes(chip)
}

function toggleChip(chip) {
  if (isChipIncluded(chip)) {
    reviewText.value = reviewText.value
      .replace(chip + '.', '')
      .replace(chip, '')
      .replace(/\s{2,}/g, ' ')
      .trim()
    onDraftInput()
    return
  }
  const base = reviewText.value.trim().replace(/[.!?,\s]+$/, '')
  reviewText.value = base ? `${base}. ${chip}.` : `${chip}.`
  onDraftInput()
}

function syncUrlForSection(sec) {
  if (sec === 'home') {
    if (route.path !== '/' || Object.keys(route.query).length) {
      router.push({ path: '/' })
    }
  } else if (sec === 'menu') {
    router.push({ path: '/', query: { tab: 'thuc-don' } })
  } else if (sec === 'submit') {
    router.push({ path: '/', query: { tab: 'gui-danh-gia' } })
  } else if (sec === 'list') {
    router.push({ path: '/', query: { tab: 'danh-gia' } })
  }
}

function goSection(sec, syncUrl = true) {
  activeMenuJump.value = false
  if (sec !== 'submit') {
    submitResult.value = null
    submitError.value = ''
  }
  section.value = sec
  if (syncUrl) syncUrlForSection(sec)
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

function jumpToMenu() {
  goSection('menu')
}

function startReviewDish(dish) {
  reviewTopic.value = 'food'
  selectedDish.value = dish
  persistPendingDish(dish)
  submitResult.value = null
  submitError.value = ''
  section.value = 'submit'
  activeMenuJump.value = false
  router.push({ path: '/', query: { tab: 'gui-danh-gia' } })
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

function clearSelectedDishInPlace() {
  selectedDish.value = null
  persistPendingDish(null)
}

function onSelectDishById(idStr) {
  if (!idStr) {
    clearSelectedDishInPlace()
    return
  }
  const found = allDishes.value.find((d) => String(d.menuItemID) === String(idStr)) || null
  selectedDish.value = found
  persistPendingDish(found)
}

function resetSubmitResult() {
  submitResult.value = null
  relatedReviews.value = []
  submitError.value = ''
  rating.value = 0
  reviewText.value = ''
  try { sessionStorage.removeItem(DRAFT_STORAGE_KEY) } catch {}
}

async function loadRestaurant() {
  loadingRestaurant.value = true
  restaurantError.value = ''
  try {
    const [restRes, menuRes] = await Promise.all([
      api.get('/public/restaurant'),
      api.get('/public/menu')
    ])
    restaurant.value = restRes.data
    allDishes.value = menuRes.data?.items || restRes.data?.featuredDishes || []
    const totalFromSummary = restRes.data?.summary?.totalReviews ?? restRes.data?.summary?.reviewCount
    if (totalFromSummary != null && totalPublicReviews.value === 0) {
      totalPublicReviews.value = totalFromSummary
    }
  } catch (err) {
    restaurantError.value = err.response?.data?.message || 'Vui lòng kiểm tra kết nối và thử lại.'
  } finally {
    loadingRestaurant.value = false
  }
}

async function loadPublicReviews() {
  loadingPublic.value = true
  publicError.value = ''
  try {
    const params = {
      page: publicPage.value,
      pageSize: publicPageSize.value,
      sort: sortPublic.value
    }
    if (searchPublic.value.trim()) params.search = searchPublic.value.trim()
    if (filterRating.value) params.rating = filterRating.value
    if (publicTopicFilter.value) params.topic = publicTopicFilter.value

    const { data } = await api.get('/public/reviews', { params })
    publicReviews.value = data.items || []
    publicTotal.value = data.total ?? 0
    if (!hasReviewFilter.value) {
      totalPublicReviews.value = data.total ?? totalPublicReviews.value
    }
  } catch (err) {
    publicError.value = err.response?.data?.message || 'Không thể tải danh sách đánh giá.'
  } finally {
    loadingPublic.value = false
  }
}

async function loadMyReviews() {
  if (!auth.isAuthenticated) {
    myReviews.value = []
    return
  }
  loadingMine.value = true
  mineError.value = ''
  try {
    const { data } = await api.get('/customer/my-reviews')
    myReviews.value = Array.isArray(data) ? data : (data.items || [])
  } catch (err) {
    mineError.value = err.response?.data?.message || 'Không thể tải đánh giá của bạn.'
  } finally {
    loadingMine.value = false
  }
}

async function openDetail(id) {
  if (!id) return
  activeMenuJump.value = false
  section.value = 'detail'
  if (String(route.params.id || '') !== String(id)) {
    router.push(`/danh-gia/${id}`)
  }
  loadingDetail.value = true
  detailError.value = ''
  reviewDetail.value = null
  try {
    const { data } = await api.get(`/public/reviews/${id}`)
    reviewDetail.value = data
  } catch (err) {
    detailError.value = err.response?.data?.message || 'Đánh giá không tồn tại hoặc đã bị gỡ.'
  } finally {
    loadingDetail.value = false
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }
}

async function submitReview() {
  submitError.value = ''
  if (rating.value < 1 || rating.value > 5) {
    submitError.value = 'Vui lòng chọn số sao từ 1 đến 5 trước khi gửi.'
    return
  }
  const cleanText = reviewText.value.trim()
  if (cleanText.length < 10) {
    submitError.value = 'Vui lòng nhập nội dung nhận xét tối thiểu 10 ký tự.'
    return
  }

  submitting.value = true
  const topicObj = activeTopicObj.value
  const dishJustReviewed = reviewTopic.value === 'food' ? selectedDish.value : null
  const targetLabel = dishJustReviewed ? dishJustReviewed.name : topicObj.label
  const searchKey = dishJustReviewed ? dishJustReviewed.name : topicObj.searchKey

  try {
    let finalReviewText = cleanText
    if (dishJustReviewed && !cleanText.toLowerCase().includes(dishJustReviewed.name.toLowerCase())) {
      finalReviewText = `[Món: ${dishJustReviewed.name}] ${cleanText}`
    } else if (!dishJustReviewed && !cleanText.toLowerCase().includes(topicObj.label.toLowerCase())) {
      finalReviewText = `[Chủ đề: ${topicObj.label}] ${cleanText}`
    }
    const payload = {
      rating: rating.value,
      reviewText: finalReviewText
    }
    const { data } = await api.post('/customer/reviews', payload)
    submitResult.value = {
      reviewID: data.reviewID,
      rating: rating.value,
      targetLabel
    }
    rating.value = 0
    reviewText.value = ''
    selectedDish.value = null
    persistPendingDish(null)
    try { sessionStorage.removeItem(DRAFT_STORAGE_KEY) } catch {}
    await Promise.all([
      loadRestaurant(),
      loadPublicReviews(),
      loadMyReviews(),
      loadRelatedReviews(searchKey, data.reviewID)
    ])
  } catch (err) {
    submitError.value = err.response?.data?.message || 'Không thể gửi đánh giá. Vui lòng thử lại.'
  } finally {
    submitting.value = false
  }
}

async function onLogout() {
  try {
    await auth.logout()
  } finally {
    myReviews.value = []
    reviewDetail.value = null
    selectedDish.value = null
    submitResult.value = null
    submitError.value = ''
    listTab.value = 'public'
    section.value = 'home'
    activeMenuJump.value = false
    persistPendingDish(null)
    if (route.path !== '/' || Object.keys(route.query).length) {
      router.replace('/')
    }
  }
}

function applyRouteState() {
  if (route.params.id) {
    openDetail(route.params.id)
    return
  }
  const tab = route.query.tab
  if (tab === 'thuc-don') {
    section.value = 'menu'
  } else if (tab === 'gui-danh-gia') {
    section.value = 'submit'
    restorePendingDish()
  } else if (tab === 'danh-gia') {
    section.value = 'list'
  } else {
    section.value = 'home'
  }
}

watch(() => [route.params.id, route.query.tab], () => {
  applyRouteState()
})

onMounted(async () => {
  try {
    const draft = sessionStorage.getItem(DRAFT_STORAGE_KEY)
    if (draft) reviewText.value = draft
  } catch {}
  restorePendingDish()
  applyRouteState()
  startHeroTimer()
  await Promise.all([loadRestaurant(), loadPublicReviews(), loadMyReviews()])
})

onUnmounted(() => {
  pauseHeroTimer()
})
</script>

<style scoped>
/* Nhà hàng Sen Việt — Cổng Khách hàng (WCAG AA Deepened Terracotta + Decoupled Semantics) */
.portal-shell {
  --p-accent: #1f4a3c;
  --p-accent-hover: #17382d;
  --p-accent-soft: #edf4f1;
  --p-accent-border: #c5dad2;
  --p-bg: #f6f3ee;
  --p-surface: #ffffff;
  --p-border: #e7e0d6;
  --p-ink: #1f1916;
  --p-muted: #6b6159;

  min-height: 100vh;
  background: var(--p-bg);
  color: var(--p-ink);
  display: flex;
  flex-direction: column;
}

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  padding: 0;
  margin: -1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
  white-space: nowrap;
  border: 0;
}

/* Header */
.portal-header {
  position: sticky;
  top: 0;
  z-index: 40;
  background: rgba(255, 255, 255, 0.96);
  backdrop-filter: blur(10px);
  border-bottom: 1px solid var(--p-border);
}

.portal-header-inner {
  max-width: 1180px;
  margin: 0 auto;
  padding: 12px 24px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}

.portal-brand {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-shrink: 0;
}

.brand-logo {
  width: 38px;
  height: 38px;
  border-radius: 10px;
  background: var(--p-accent-soft);
  border: 1px solid var(--p-accent-border);
  color: var(--p-accent);
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

.brand-name {
  font-size: 16px;
  font-weight: 800;
  letter-spacing: -0.02em;
  color: var(--p-ink);
  line-height: 1.2;
}

.brand-sub {
  font-size: 11.5px;
  color: var(--p-muted);
  font-weight: 500;
}

.portal-nav {
  display: flex;
  align-items: center;
  gap: 6px;
  flex-wrap: nowrap;
}

.portal-nav-btn {
  min-height: 40px;
  padding: 8px 12px;
  background: none;
  border: none;
  border-bottom: 2px solid transparent;
  font-family: inherit;
  font-size: 13.5px;
  font-weight: 600;
  color: var(--p-muted);
  cursor: pointer;
  white-space: nowrap;
  transition: color 0.15s ease, border-color 0.15s ease;
}

.portal-nav-btn:hover {
  color: var(--p-ink);
}

.portal-nav-btn.active {
  color: var(--p-accent);
  border-bottom-color: var(--p-accent);
}

.portal-auth-area {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-shrink: 0;
}

.portal-user-pill {
  font-size: 12.5px;
  font-weight: 600;
  color: var(--p-ink);
  padding: 6px 10px;
  background: #f2eee8;
  border-radius: 999px;
  max-width: 150px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.portal-ghost-btn {
  min-height: 40px;
  padding: 8px 12px;
  border-radius: 8px;
  border: 1px solid #d4cdc2;
  background: #ffffff;
  color: var(--p-ink);
  font-family: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  white-space: nowrap;
  transition: background 0.15s ease, border-color 0.15s ease;
}

.portal-ghost-btn:hover {
  background: #f4efe8;
  border-color: #bfb5a6;
}

.portal-cta-btn {
  min-height: 40px;
  padding: 8px 16px;
  border-radius: 8px;
  background: var(--p-accent);
  color: #ffffff;
  font-size: 13px;
  font-weight: 700;
  display: inline-flex;
  align-items: center;
  white-space: nowrap;
  transition: background 0.15s ease;
}

.portal-cta-btn:hover {
  background: var(--p-accent-hover);
}

/* Main */
.portal-main {
  max-width: 1180px;
  width: 100%;
  margin: 0 auto;
  padding: 28px 24px 64px;
  flex: 1;
}

/* Shared Portal Buttons */
.btn-portal-primary {
  min-height: 44px;
  padding: 10px 20px;
  border-radius: 10px;
  border: 1px solid var(--p-accent);
  background: var(--p-accent);
  color: #ffffff;
  font-family: inherit;
  font-size: 14px;
  font-weight: 700;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  white-space: nowrap;
  transition: background 0.15s ease, border-color 0.15s ease;
}

.btn-portal-primary:hover:not(:disabled) {
  background: var(--p-accent-hover);
  border-color: var(--p-accent-hover);
}

.btn-portal-primary:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

.btn-portal-outline {
  min-height: 44px;
  padding: 9px 16px;
  border-radius: 10px;
  border: 1px solid #d4cdc2;
  background: #ffffff;
  color: var(--p-ink);
  font-family: inherit;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  white-space: nowrap;
  transition: background 0.15s ease, border-color 0.15s ease;
}

.btn-portal-outline:hover {
  background: #f4efe8;
  border-color: #bfb5a6;
}

.btn-compact {
  min-height: 36px;
  padding: 6px 12px;
  font-size: 12.5px;
}

.btn-cta-light {
  min-height: 44px;
  padding: 11px 22px;
  border-radius: 10px;
  border: 1px solid #ffffff;
  background: #ffffff;
  color: #1e1e1e;
  font-family: inherit;
  font-size: 14px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
  transition: background 0.15s ease, transform 0.15s ease;
}

.btn-cta-light:hover {
  background: #f7f2ec;
  transform: translateY(-1px);
}

/* Cards & Banners */
.portal-card {
  background: var(--p-surface);
  border: 1px solid var(--p-border);
  border-radius: 14px;
  padding: 24px;
  box-shadow: 0 2px 10px rgba(27, 22, 17, 0.035);
}

.portal-page-title {
  margin: 0;
  font-size: 26px;
  font-weight: 800;
  color: var(--p-ink);
  letter-spacing: -0.025em;
  line-height: 1.25;
}

.portal-page-sub {
  margin: 6px 0 18px;
  font-size: 14px;
  color: var(--p-muted);
}

.portal-banner {
  border-radius: 12px;
  padding: 16px 18px;
  margin-bottom: 18px;
  font-size: 13.5px;
  line-height: 1.55;
}

.portal-banner p {
  margin: 6px 0 12px;
}

.portal-banner p:last-child {
  margin-bottom: 0;
}

.portal-banner-info {
  background: var(--info-soft);
  border: 1px solid var(--info-border);
  color: var(--info);
}

.portal-banner-success {
  background: var(--success-soft);
  border: 1px solid var(--success-border);
  color: var(--success);
}

.portal-banner-error {
  background: var(--danger-soft);
  border: 1px solid var(--danger-border);
  color: var(--danger);
}

.banner-head {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 14.5px;
}

.banner-actions {
  display: flex;
  gap: 10px;
  flex-wrap: wrap;
}

.portal-empty-card,
.portal-error-card {
  background: var(--p-surface);
  border: 1px solid var(--p-border);
  border-radius: 14px;
  padding: 36px 24px;
  text-align: center;
  color: var(--p-muted);
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 12px;
}

.portal-error-card h2 {
  margin: 0;
  color: var(--p-ink);
  font-size: 18px;
}

.portal-error-card p,
.portal-empty-card p {
  margin: 0;
  max-width: 52ch;
}

/* Skeletons */
@keyframes pulse {
  0%, 100% { opacity: 0.55; }
  50% { opacity: 1; }
}

.skeleton-box {
  background: #eae5dc;
  border-radius: 12px;
  animation: pulse 1.4s ease-in-out infinite;
}

.skeleton-grid-3 {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 18px;
}

.skeleton-stack {
  display: flex;
  flex-direction: column;
  gap: 14px;
}

/* Hero */
.bestseller-section {
  margin-bottom: 40px;
}

.bestseller-header {
  margin-bottom: 18px;
}

.bestseller-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 20px;
}

.bestseller-card {
  background: var(--p-surface);
  border: 1px solid #e4d2b0;
  border-radius: 14px;
  overflow: hidden;
  display: flex;
  flex-direction: column;
  box-shadow: 0 6px 20px rgba(31, 25, 22, 0.06);
  transition: transform 0.2s ease, box-shadow 0.2s ease;
}

.bestseller-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 10px 26px rgba(31, 25, 22, 0.1);
}

.bestseller-img-wrap {
  position: relative;
  aspect-ratio: 16 / 10;
  overflow: hidden;
  background: #efeae1;
}

.bestseller-img {
  width: 100%;
  height: 100%;
  object-fit: cover;
  display: block;
}

.bestseller-badge {
  position: absolute;
  top: 12px;
  left: 12px;
  padding: 5px 10px;
  border-radius: 999px;
  background: #9a7332;
  color: #ffffff;
  font-size: 11.5px;
  font-weight: 700;
  letter-spacing: 0.02em;
  box-shadow: 0 4px 12px rgba(31, 25, 22, 0.22);
}

.bestseller-body {
  padding: 16px;
  display: flex;
  flex-direction: column;
  gap: 8px;
  flex: 1;
}

@media (max-width: 900px) {
  .bestseller-grid {
    grid-template-columns: 1fr;
  }
}

.hero-editorial {
  position: relative;
  border-radius: 16px;
  overflow: hidden;
  min-height: 430px;
  display: flex;
  align-items: flex-end;
  margin-bottom: 44px;
  border: 1px solid var(--p-border);
}

.hero-bg-img {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.hero-track {
  position: absolute;
  inset: 0;
  display: flex;
  width: 100%;
  height: 100%;
  transition: transform 0.55s cubic-bezier(0.25, 0.8, 0.25, 1);
  will-change: transform;
}

.hero-slide {
  flex: 0 0 100%;
  width: 100%;
  height: 100%;
}

.hero-slide-img {
  width: 100%;
  height: 100%;
  object-fit: cover;
  display: block;
}

.hero-nav-btn {
  position: absolute;
  top: 50%;
  transform: translateY(-50%);
  z-index: 3;
  width: 38px;
  height: 38px;
  border-radius: 999px;
  border: 1px solid rgba(255, 255, 255, 0.28);
  background: rgba(20, 16, 13, 0.36);
  color: #ffffff;
  font-size: 24px;
  line-height: 1;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  opacity: 0;
  transition: opacity 0.2s ease, background-color 0.2s ease;
  backdrop-filter: blur(4px);
}

.hero-editorial:hover .hero-nav-btn,
.hero-nav-btn:focus-visible {
  opacity: 1;
}

.hero-nav-btn:hover {
  background: rgba(31, 74, 60, 0.8);
}

.hero-nav-prev { left: 16px; }
.hero-nav-next { right: 16px; }

.hero-dots {
  position: absolute;
  left: 50%;
  bottom: 14px;
  transform: translateX(-50%);
  z-index: 3;
  display: flex;
  align-items: center;
  gap: 8px;
}

.hero-dot {
  width: 8px;
  height: 8px;
  padding: 0;
  border: 0;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.45);
  cursor: pointer;
  transition: width 0.25s ease, background-color 0.25s ease;
}

.hero-dot.active {
  width: 24px;
  background: #ffffff;
}

@media (prefers-reduced-motion: reduce) {
  .hero-slide-img {
    transition: opacity 0.2s ease;
    transform: none;
  }
}

.hero-overlay {
  position: absolute;
  inset: 0;
  background: linear-gradient(90deg, rgba(20, 17, 14, 0.88) 0%, rgba(20, 17, 14, 0.62) 55%, rgba(20, 17, 14, 0.3) 100%);
}

.hero-inner {
  position: relative;
  z-index: 2;
  width: 100%;
  padding: 44px 40px;
  display: flex;
  justify-content: space-between;
  align-items: flex-end;
  gap: 28px;
  flex-wrap: wrap;
}

.hero-copy {
  max-width: 610px;
  color: #ffffff;
}

.hero-meta {
  margin: 0 0 10px;
  font-size: 13px;
  font-weight: 600;
  color: #f3e8d8;
}

.hero-title {
  margin: 0 0 14px;
  font-size: clamp(32px, 4.5vw, 48px);
  font-weight: 800;
  letter-spacing: -0.03em;
  line-height: 1.1;
  color: #ffffff;
}

.hero-desc {
  margin: 0 0 24px;
  font-size: 15.5px;
  line-height: 1.65;
  color: #f5f2ed;
  max-width: 58ch;
}

.hero-actions {
  display: flex;
  align-items: center;
  gap: 14px;
  flex-wrap: wrap;
}

.hero-link-btn {
  min-height: 44px;
  padding: 10px 18px;
  border-radius: 10px;
  border: 1px solid rgba(255, 255, 255, 0.72);
  background: rgba(255, 255, 255, 0.12);
  color: #ffffff;
  font-family: inherit;
  font-size: 14px;
  font-weight: 600;
  cursor: pointer;
  transition: background 0.15s ease;
}

.hero-link-btn:hover {
  background: rgba(255, 255, 255, 0.24);
}

.hero-rating-note {
  background: rgba(20, 17, 14, 0.72);
  backdrop-filter: blur(8px);
  border: 1px solid rgba(255, 255, 255, 0.22);
  border-radius: 14px;
  padding: 16px 20px;
  color: #ffffff;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  text-align: center;
  gap: 5px;
  font-family: inherit;
  cursor: pointer;
  min-width: 210px;
  transition: background-color 0.16s ease, border-color 0.16s ease;
}

.hero-rating-note:hover {
  background: rgba(20, 17, 14, 0.84);
  border-color: rgba(255, 255, 255, 0.36);
}

.rating-note-score {
  font-size: 34px;
  font-weight: 800;
  line-height: 1.05;
  font-variant-numeric: tabular-nums;
}

.rating-note-score small {
  font-size: 18px;
  font-weight: 600;
  opacity: 0.92;
}

.rating-note-label {
  font-size: 13px;
  font-weight: 600;
  color: rgba(255, 255, 255, 0.95);
  margin: 0;
}

.rating-note-count {
  font-size: 11.5px;
  color: #f3d7b8;
  font-weight: 500;
  line-height: 1.3;
}

/* Sections */
.section-title {
  margin: 0;
  font-size: clamp(22px, 2.8vw, 28px);
  font-weight: 800;
  color: var(--p-ink);
  letter-spacing: -0.02em;
}

.section-sub {
  margin: 6px 0 0;
  font-size: 14px;
  color: var(--p-muted);
}

/* Menu Section */
.menu-section {
  scroll-margin-top: 84px;
  margin-bottom: 52px;
}

.menu-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-end;
  gap: 16px;
  margin-bottom: 18px;
  flex-wrap: wrap;
}

.menu-search-wrap {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
}

.portal-search-input {
  min-height: 42px;
  min-width: 240px;
  padding: 8px 14px;
  border: 1px solid #d4cdc2;
  border-radius: 10px;
  background: #ffffff;
  color: var(--p-ink);
  font-family: inherit;
  font-size: 13.5px;
}

.portal-search-input:focus-visible {
  outline: 2px solid var(--p-accent);
  outline-offset: 1px;
  border-color: var(--p-accent);
}

.portal-link-reset {
  min-height: 40px;
  padding: 6px 12px;
  border-radius: 8px;
  border: 1px solid #d4cdc2;
  background: #ffffff;
  color: var(--p-accent);
  font-family: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.menu-cat-bar {
  display: flex;
  gap: 8px;
  flex-wrap: wrap;
  margin-bottom: 22px;
  padding-bottom: 12px;
  border-bottom: 1px solid var(--p-border);
}

.menu-cat-pill {
  min-height: 40px;
  padding: 7px 14px;
  border-radius: 999px;
  border: 1px solid var(--p-border);
  background: #ffffff;
  color: var(--p-muted);
  font-family: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: all 0.15s ease;
}

.menu-cat-pill:hover {
  border-color: var(--p-accent-border);
  color: var(--p-ink);
}

.menu-cat-pill.active {
  background: var(--p-accent);
  border-color: var(--p-accent);
  color: #ffffff;
}

.dish-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 20px;
  margin-bottom: 24px;
}

.dish-card {
  background: var(--p-surface);
  border: 1px solid var(--p-border);
  border-radius: 14px;
  overflow: hidden;
  display: flex;
  flex-direction: column;
  transition: transform 0.18s ease, box-shadow 0.18s ease, border-color 0.18s ease;
}

.dish-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 10px 26px rgba(27, 22, 17, 0.08);
  border-color: #d6cec2;
}

.dish-img-wrap {
  aspect-ratio: 4 / 3;
  background: #f0ece5;
  overflow: hidden;
}

.dish-img {
  width: 100%;
  height: 100%;
  object-fit: cover;
  display: block;
}

.dish-img-placeholder {
  width: 100%;
  height: 100%;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 8px;
  color: var(--p-muted);
  font-size: 12.5px;
  font-weight: 600;
}

.dish-body {
  padding: 16px 18px 18px;
  display: flex;
  flex-direction: column;
  flex: 1;
}

.dish-meta-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 8px;
  margin-bottom: 6px;
}

.dish-cat {
  font-size: 11.5px;
  font-weight: 600;
  color: var(--p-muted);
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

.dish-sig {
  font-size: 11px;
  font-weight: 700;
  color: var(--warning);
  background: var(--warning-soft);
  border: 1px solid var(--warning-border);
  padding: 2px 8px;
  border-radius: 999px;
}

.dish-title-row {
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  gap: 10px;
  margin-bottom: 8px;
}

.dish-name {
  margin: 0;
  font-size: 16px;
  font-weight: 700;
  color: var(--p-ink);
  line-height: 1.3;
}

.dish-price {
  font-size: 15px;
  font-weight: 800;
  color: var(--p-accent);
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.dish-desc {
  margin: 0 0 14px;
  font-size: 13.5px;
  color: var(--p-muted);
  line-height: 1.5;
  flex: 1;
}

.dish-rating-row {
  display: flex;
  align-items: center;
  gap: 5px;
  font-size: 12.5px;
  line-height: 1.2;
}

.dish-rating-stars {
  color: #9a7332;
  letter-spacing: 0.04em;
  font-size: 13px;
}

.dish-rating-score {
  font-weight: 700;
  color: var(--p-ink);
  font-variant-numeric: tabular-nums;
}

.dish-rating-count {
  color: var(--p-muted);
  font-size: 12px;
}

.dish-rating-empty {
  color: var(--p-muted);
  font-size: 12px;
}

.dish-actions-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  margin-top: auto;
  flex-wrap: wrap;
}

.dish-see-reviews-btn {
  padding: 0;
  border: 0;
  background: transparent;
  color: var(--p-muted);
  font-family: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: color 0.15s ease;
}

.dish-see-reviews-btn:hover {
  color: var(--p-accent);
  text-decoration: underline;
}

.dish-review-btn {
  align-self: flex-start;
  min-height: 36px;
  padding: 6px 12px;
  border-radius: 8px;
  border: 1px solid var(--p-accent-border);
  background: var(--p-accent-soft);
  color: var(--p-accent);
  font-family: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
  transition: background 0.15s ease, color 0.15s ease;
}

.dish-review-btn:hover {
  background: var(--p-accent);
  color: #ffffff;
}

/* Services */
.services-section {
  padding: 36px 0;
  border-top: 1px solid var(--p-border);
  border-bottom: 1px solid var(--p-border);
  margin-bottom: 48px;
}

.services-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 24px;
}

.service-title {
  font-size: 15.5px;
  font-weight: 700;
  color: var(--p-ink);
  margin-bottom: 8px;
}

.service-desc {
  margin: 0;
  font-size: 13.5px;
  color: var(--p-muted);
  line-height: 1.6;
}

/* Story & Facts */
.story-section {
  margin-bottom: 48px;
}

.story-grid {
  display: grid;
  grid-template-columns: minmax(0, 1.45fr) minmax(0, 1fr);
  gap: 32px;
  align-items: start;
}

.story-text {
  margin: 14px 0 20px;
  font-size: 15px;
  line-height: 1.7;
  color: var(--p-ink);
  max-width: 68ch;
}

.commitment-list {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.commitment-item {
  background: #ffffff;
  border: 1px solid var(--p-border);
  border-radius: 12px;
  padding: 14px 16px;
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.commitment-item strong {
  font-size: 14px;
  color: var(--p-ink);
}

.commitment-item span {
  font-size: 14px;
  color: var(--p-ink);
  line-height: 1.5;
}

.story-right {
  background: #ffffff;
  border: 1px solid var(--p-border);
  border-radius: 14px;
  padding: 22px 24px;
}

.facts-heading {
  margin: 0 0 14px;
  font-size: 16px;
  font-weight: 700;
  color: var(--p-ink);
}

.facts-list {
  margin: 0;
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.fact-row {
  display: flex;
  justify-content: space-between;
  gap: 14px;
  padding-bottom: 10px;
  border-bottom: 1px solid #f0ebe3;
  font-size: 13.5px;
}

.fact-row:last-child {
  border-bottom: none;
  padding-bottom: 0;
}

.fact-row dt {
  color: var(--p-muted);
  font-weight: 500;
  flex-shrink: 0;
}

.fact-row dd {
  margin: 0;
  color: var(--p-ink);
  font-weight: 600;
  text-align: right;
}

/* Spaces */
.spaces-section {
  margin-bottom: 48px;
}

.spaces-grid {
  margin-top: 18px;
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 18px;
}

.space-card {
  background: #ffffff;
  border: 1px solid var(--p-border);
  border-radius: 14px;
  padding: 20px 22px;
}

.space-cap {
  font-size: 12px;
  font-weight: 700;
  color: var(--p-accent);
  margin-bottom: 6px;
}

.space-name {
  margin: 0 0 8px;
  font-size: 16.5px;
  font-weight: 700;
  color: var(--p-ink);
}

.space-desc {
  margin: 0;
  font-size: 13.5px;
  color: var(--p-muted);
  line-height: 1.55;
}

/* CTA Strip (High contrast — dark charcoal bg, white text) */
.cta-strip {
  background: #1e1e1e;
  color: #ffffff;
  border-radius: 16px;
  padding: 32px 36px;
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 24px;
  flex-wrap: wrap;
}

.cta-title {
  margin: 0 0 6px;
  font-size: 22px;
  font-weight: 800;
  color: #ffffff;
}

.cta-sub {
  margin: 0;
  font-size: 14px;
  color: #e5e0d8;
  max-width: 58ch;
}

.public-topic-tabs {
  margin-bottom: 14px;
}

.topic-tabs {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.topic-tab-btn {
  padding: 8px 14px;
  border-radius: 999px;
  border: 1px solid #d5cbc0;
  background: #ffffff;
  color: var(--p-ink);
  font-family: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 0.15s ease, border-color 0.15s ease, color 0.15s ease;
}

.topic-tab-btn:hover {
  border-color: var(--p-accent);
  background: var(--p-accent-soft);
  color: var(--p-accent);
}

.topic-tab-btn.active {
  background: var(--p-accent);
  border-color: var(--p-accent);
  color: #ffffff;
}

.related-reviews-box {
  margin: 14px 0 18px;
  padding: 16px;
  border-radius: 12px;
  border: 1px solid var(--p-border);
  background: #fbf9f5;
}

.related-reviews-title {
  margin: 0 0 10px;
  font-size: 14.5px;
  font-weight: 700;
  color: var(--p-ink);
}

.related-reviews-empty {
  font-size: 13px;
  color: var(--p-muted);
}

.related-reviews-list {
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.related-review-item {
  background: #ffffff;
  border: 1px solid var(--p-border);
  border-radius: 10px;
  padding: 12px;
}

.related-review-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 8px;
  margin-bottom: 4px;
}

.related-review-text {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.5;
  color: var(--p-ink);
}

.related-review-reply {
  margin-top: 8px;
  padding: 8px 10px;
  border-radius: 8px;
  background: #edf4f1;
  border: 1px solid #c5dad2;
  font-size: 12.5px;
  color: #1f4a3c;
}

/* Submit View */
.submit-layout {
  display: grid;
  grid-template-columns: minmax(0, 1.4fr) minmax(0, 1fr);
  gap: 24px;
  align-items: start;
}

.selected-dish-banner {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 12px 14px;
  border-radius: 12px;
  background: var(--p-accent-soft);
  border: 1px solid var(--p-accent-border);
  margin-bottom: 18px;
  flex-wrap: wrap;
}

.selected-dish-thumb {
  width: 56px;
  height: 44px;
  border-radius: 8px;
  object-fit: cover;
  flex-shrink: 0;
}

.placeholder-thumb {
  background: #f2ede5;
  display: flex;
  align-items: center;
  justify-content: center;
}

.selected-dish-name {
  font-size: 14.5px;
  font-weight: 700;
  color: var(--p-ink);
}

.selected-dish-meta {
  font-size: 12.5px;
  color: var(--p-muted);
}

.portal-full {
  width: 100%;
}

.field-label {
  display: block;
  font-size: 13px;
  font-weight: 600;
  color: var(--p-ink);
  margin-bottom: 6px;
}

.field-hint {
  font-size: 12px;
  color: var(--p-muted);
  margin-top: 6px;
}

.inline-text-btn {
  background: none;
  border: none;
  padding: 4px 0;
  font-family: inherit;
  font-size: 12.5px;
  font-weight: 600;
  color: var(--p-accent);
  cursor: pointer;
}

.inline-text-btn:hover {
  text-decoration: underline;
}

.star-picker {
  display: flex;
  align-items: center;
  gap: 4px;
  flex-wrap: wrap;
}

.star-btn {
  width: 44px;
  height: 44px;
  border-radius: 10px;
  border: 1px solid var(--p-border);
  background: #ffffff;
  color: #a69d91;
  font-size: 24px;
  line-height: 1;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  transition: color 0.12s ease, background 0.12s ease, border-color 0.12s ease;
}

.star-btn:hover,
.star-btn.on {
  color: #c78816;
  background: #fff6e5;
  border-color: #ecd39c;
}

.star-label-text {
  margin-left: 8px;
  font-size: 13.5px;
  font-weight: 600;
  color: var(--p-muted);
}

.quick-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.chip-btn {
  min-height: 40px;
  padding: 7px 13px;
  border-radius: 999px;
  border: 1px solid #d4cdc2;
  background: #ffffff;
  color: var(--p-ink);
  font-family: inherit;
  font-size: 13px;
  font-weight: 500;
  cursor: pointer;
  transition: all 0.15s ease;
}

.chip-btn:hover {
  border-color: var(--p-accent);
  color: var(--p-accent);
}

.chip-btn.active {
  background: var(--p-accent-soft);
  border-color: var(--p-accent);
  color: var(--p-accent);
  font-weight: 600;
}

.textarea-meta {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
  margin-top: 6px;
  flex-wrap: wrap;
}

.dish-tag-note {
  font-size: 12px;
  color: var(--p-accent);
}

.char-counter {
  font-size: 12px;
  color: var(--p-muted);
  font-variant-numeric: tabular-nums;
}

.form-actions-row {
  display: flex;
  gap: 12px;
  flex-wrap: wrap;
  margin-top: 18px;
}

.submit-side-card {
  padding: 0;
  overflow: hidden;
}

.submit-side-img {
  width: 100%;
  height: 210px;
  object-fit: cover;
  display: block;
}

.submit-side-body {
  padding: 20px 22px;
}

.submit-side-body h2 {
  margin: 0 0 8px;
  font-size: 18px;
  font-weight: 700;
  color: var(--p-ink);
}

.submit-side-body p {
  margin: 0 0 10px;
  font-size: 13.5px;
  color: var(--p-muted);
}

.submit-side-body ul {
  margin: 0;
  padding-left: 18px;
  font-size: 13.5px;
  color: var(--p-ink);
  line-height: 1.65;
}

/* Reviews List */
.list-top-row {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: 16px;
  margin-bottom: 18px;
  flex-wrap: wrap;
}

.portal-subtabs {
  display: flex;
  gap: 6px;
  border-bottom: 1px solid var(--p-border);
  margin-bottom: 18px;
}

.portal-subtab {
  min-height: 44px;
  padding: 10px 16px;
  background: none;
  border: none;
  border-bottom: 2px solid transparent;
  font-family: inherit;
  font-size: 14px;
  font-weight: 600;
  color: var(--p-muted);
  cursor: pointer;
}

.portal-subtab.active {
  color: var(--p-accent);
  border-bottom-color: var(--p-accent);
}

.review-toolbar {
  display: flex;
  gap: 10px;
  flex-wrap: wrap;
  align-items: center;
  margin-bottom: 18px;
}

.toolbar-search {
  flex: 1;
  min-width: 220px;
}

.review-stack {
  display: flex;
  flex-direction: column;
  gap: 14px;
  margin-bottom: 20px;
}

.review-card {
  background: var(--p-surface);
  border: 1px solid var(--p-border);
  border-radius: 14px;
  padding: 20px 22px;
}

.review-card-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
  margin-bottom: 10px;
  flex-wrap: wrap;
}

.review-author-line {
  display: flex;
  align-items: baseline;
  gap: 10px;
  flex-wrap: wrap;
}

.review-author {
  font-size: 15px;
  font-weight: 700;
  color: var(--p-ink);
}

.review-date {
  font-size: 12.5px;
  color: var(--p-muted);
}

.stars-display {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  font-size: 15px;
  white-space: nowrap;
}

.stars-on {
  color: #c78816;
}

.stars-off {
  color: #a69d91;
}

.stars-num {
  font-size: 12.5px;
  font-weight: 700;
  color: var(--p-muted);
  margin-left: 2px;
}

.review-card-text {
  margin: 0 0 12px;
  font-size: 14.5px;
  line-height: 1.6;
  color: var(--p-ink);
}

.reply-preview-box,
.reply-box {
  background: var(--bg-elevated);
  border: 1px solid var(--p-border);
  border-radius: 10px;
  padding: 12px 14px;
  margin-bottom: 12px;
}

.reply-preview-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
  margin-bottom: 4px;
  flex-wrap: wrap;
}

.reply-label {
  font-size: 12px;
  font-weight: 700;
  color: var(--success);
}

.reply-preview-box p,
.reply-box p {
  margin: 0;
  font-size: 13.5px;
  color: var(--p-ink);
  line-height: 1.55;
}

.review-card-foot {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
  padding-top: 10px;
  border-top: 1px solid #f0ebe3;
  flex-wrap: wrap;
}

.status-chip {
  font-size: 12px;
  font-weight: 600;
  padding: 4px 10px;
  border-radius: 999px;
}

.status-replied {
  background: var(--success-soft);
  color: var(--success);
  border: 1px solid var(--success-border);
}

.status-waiting {
  background: var(--info-soft);
  color: var(--info);
  border: 1px solid var(--info-border);
}

.inline-action-link {
  min-height: 36px;
  padding: 6px 10px;
  background: none;
  border: none;
  color: var(--p-accent);
  font-family: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.inline-action-link:hover {
  text-decoration: underline;
}

/* Detail */
.detail-wrap {
  max-width: 860px;
  margin: 0 auto;
}

.detail-main-card {
  margin-bottom: 18px;
}

.detail-title {
  margin: 0 0 4px;
  font-size: 20px;
  font-weight: 700;
  color: var(--p-ink);
}

.detail-stars {
  font-size: 18px;
}

.detail-quote {
  margin: 14px 0 0;
  font-size: 18px;
  line-height: 1.65;
  color: var(--p-ink);
  font-weight: 500;
}

.replies-heading {
  margin: 0 0 14px;
  font-size: 16px;
  font-weight: 700;
  color: var(--p-ink);
}

.reply-list {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

/* Footer */
.portal-footer {
  border-top: 1px solid var(--p-border);
  background: #ffffff;
  padding: 24px;
  text-align: center;
}

.footer-brand {
  font-size: 15px;
  font-weight: 700;
  color: var(--p-ink);
  margin-bottom: 4px;
}

.footer-meta {
  font-size: 13px;
  color: var(--p-muted);
  display: flex;
  justify-content: center;
  gap: 8px;
  flex-wrap: wrap;
}

/* Responsive */
@media (max-width: 1024px) {
  .dish-grid,
  .spaces-grid,
  .skeleton-grid-3 {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
  .services-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
  .story-grid,
  .submit-layout {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 820px) {
  .portal-header {
    position: static;
  }
  .portal-header-inner {
    flex-wrap: wrap;
    padding: 12px 16px;
    gap: 10px;
  }
  .portal-nav {
    order: 3;
    width: 100%;
    flex-wrap: wrap;
    gap: 2px;
    overflow-x: visible;
  }
  .portal-nav-btn {
    padding: 8px 10px;
    font-size: 13px;
  }
  .portal-nav-btn,
  .portal-ghost-btn,
  .portal-cta-btn,
  .menu-cat-pill,
  .dish-review-btn,
  .inline-action-link {
    min-height: 44px;
  }
  .portal-main {
    padding: 18px 16px 48px;
  }
  .hero-inner {
    padding: 28px 20px;
  }
  .cta-strip {
    padding: 24px 20px;
  }
}

@media (max-width: 600px) {
  .dish-grid,
  .spaces-grid,
  .services-grid,
  .skeleton-grid-3 {
    grid-template-columns: 1fr;
  }
  .fact-row {
    flex-direction: column;
    gap: 2px;
  }
  .fact-row dd {
    text-align: left;
  }
  .portal-user-pill {
    display: none;
  }
}
</style>
