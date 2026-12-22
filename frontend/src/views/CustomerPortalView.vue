<template>
  <div class="portal-shell">
    <!-- Topbar kính mờ sang trọng -->
    <header class="portal-header">
      <div class="portal-header-inner">
        <div class="portal-brand" @click="goSection('home')">
          <div class="brand-logo" aria-hidden="true">SV</div>
          <div>
            <div class="brand-name font-serif">{{ restaurant?.name || 'Nhà hàng Sen Việt' }}</div>
            <div class="brand-sub">Ẩm thực Việt Nam Truyền Thống • Tinh Hoa Sen Việt</div>
          </div>
        </div>

        <nav class="portal-nav" aria-label="Điều hướng khách hàng">
          <button class="portal-nav-btn" :class="{ active: section === 'home' }" @click="goSection('home')">
            <AppIcon name="home" :size="15" /> Trang chủ
          </button>
          <button class="portal-nav-btn" :class="{ active: section === 'submit' }" @click="goSection('submit')">
            <AppIcon name="edit" :size="15" /> Gửi đánh giá
          </button>
          <button class="portal-nav-btn" :class="{ active: section === 'list' }" @click="goSection('list')">
            <AppIcon name="message" :size="15" /> Đánh giá ({{ publicTotal }})
          </button>
          <button v-if="section === 'detail' && reviewDetail" class="portal-nav-btn active" @click="section = 'detail'">
            <AppIcon name="file" :size="15" /> Chi tiết #{{ reviewDetail.reviewID }}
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
          <img src="/images/hero-restaurant.jpg" alt="Không gian Nhà hàng Sen Việt" class="hero-bg-img" />
          <div class="hero-overlay"></div>

          <div class="hero-content">
            <div class="hero-left">
              <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;margin-bottom:8px;">
                <span class="hero-pill" style="margin-bottom:0;">✨ {{ restaurant.category || 'Ẩm thực Việt Nam 3 miền' }}</span>
                <span v-if="restaurant.openingHours" class="hero-pill" style="margin-bottom:0;">🕒 {{ restaurant.openingHours }}</span>
              </div>
              <h1 class="hero-title">{{ restaurant.name }}</h1>
              <p class="hero-desc">{{ restaurant.description }}</p>
              <div class="hero-actions">
                <button class="btn-gold" @click="goSection('submit')">✍️ Viết đánh giá trải nghiệm</button>
                <button class="btn-glass" @click="goSection('list')">💬 Xem {{ restaurant.summary?.totalReviews ?? 0 }} đánh giá thực tế</button>
              </div>
            </div>

            <div class="hero-rating-card">
              <div class="rating-card-label">Đánh giá từ thực khách</div>
              <div class="rating-card-score">
                <span>{{ restaurant.summary?.avgRating ?? 4.5 }}</span>
                <span class="star-gold">★</span>
              </div>
              <div class="rating-card-stars">★★★★★</div>
              <div class="rating-card-sub">Tổng hợp từ {{ restaurant.summary?.totalReviews ?? 0 }} đánh giá thực tế</div>
            </div>
          </div>
        </section>

        <!-- Dịch vụ nổi bật -->
        <section class="section-block">
          <div class="section-head">
            <div>
              <h2 class="section-title">✨ Trải nghiệm &amp; Dịch vụ nổi bật</h2>
              <p class="section-sub">Không gian tinh tế, phục vụ tận tâm và lắng nghe từng góp ý của quý khách</p>
            </div>
          </div>
          <div class="service-grid">
            <div v-for="(sv, idx) in restaurant.services" :key="idx" class="service-card">
              <div class="service-icon">{{ sv.icon }}</div>
              <h3 class="service-title">{{ sv.title }}</h3>
              <p class="service-desc">{{ sv.description }}</p>
            </div>
          </div>
        </section>

        <!-- Câu chuyện & Thông tin Nhà hàng (không chứa thông tin liên hệ) -->
        <section class="section-block">
          <div class="section-head">
            <div>
              <h2 class="section-title">Câu chuyện &amp; Thông tin Nhà hàng</h2>
              <p class="section-sub">Thành lập từ năm {{ restaurant.establishedYear || 2016 }} — giữ trọn hương vị ẩm thực Việt truyền thống</p>
            </div>
          </div>

          <div class="about-grid">
            <div class="about-story-card">
              <div class="about-eyebrow">Giới thiệu {{ restaurant.name }}</div>
              <p class="about-story-text">{{ restaurant.story || restaurant.description }}</p>

              <div v-if="restaurant.commitments?.length" class="commitment-list">
                <div v-for="(c, idx) in restaurant.commitments" :key="idx" class="commitment-item">
                  <span class="commitment-check">✓</span>
                  <span>{{ c }}</span>
                </div>
              </div>
            </div>

            <div class="about-facts-card">
              <div v-for="(f, idx) in restaurant.quickFacts || []" :key="idx" class="fact-row">
                <div class="fact-icon">{{ f.icon }}</div>
                <div>
                  <div class="fact-label">{{ f.label }}</div>
                  <div class="fact-value">{{ f.value }}</div>
                </div>
              </div>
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
              <h2 class="section-title">Thực đơn đặc sắc ({{ filteredDishes.length }} món)</h2>
              <p class="section-sub">Tinh hoa ẩm thực Việt Nam tại {{ restaurant.name }} — cập nhật trực tiếp từ hệ thống nhà hàng</p>
            </div>
            <input
              v-model="dishSearch"
              class="input"
              style="min-width:220px;"
              placeholder="Tìm món ăn (Phở, Bún chả, Lẩu...)"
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
                <img :src="dish.imageUrl || dishImages[idx % dishImages.length]" :alt="dish.name" class="dish-img" loading="lazy" />
                <span class="dish-cat-badge">{{ dish.category }}</span>
                <span v-if="dish.isSignature" class="dish-sig-badge">★ Đặc sắc</span>
              </div>
              <div class="dish-body">
                <div class="dish-top">
                  <h3 class="dish-name">{{ dish.name }}</h3>
                  <span class="dish-price">{{ dish.price }}</span>
                </div>
                <p class="dish-desc">{{ dish.desc }}</p>
                <div class="dish-foot">
                  <button type="button" class="dish-review-btn" @click.stop="reviewDish(dish)">
                    ✍️ Đánh giá món này →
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

        <!-- Banner kêu gọi gửi đánh giá -->
        <section class="cta-strip">
          <div>
            <h3>Bạn vừa dùng bữa tại {{ restaurant.name }}?</h3>
            <p>Hãy chia sẻ cảm nhận về món ăn, phục vụ và không gian để nhà hàng phục vụ bạn tốt hơn mỗi ngày.</p>
          </div>
          <button class="btn-gold" @click="goSection('submit')">✍️ Gửi đánh giá ngay</button>
        </section>
      </div>

      <!-- ================================================================= -->
      <!-- MÀN HÌNH 2: GỬI ĐÁNH GIÁ (Bố cục 2 cột đẹp mắt + chấm 1-5 sao)    -->
      <!-- ================================================================= -->
      <div v-if="section === 'submit'" class="submit-layout">
        <div class="submit-side">
          <img src="/images/hero-restaurant.jpg" alt="Nhà hàng Sen Việt" class="submit-side-img" />
          <div class="submit-side-body">
            <h3>Ý kiến của bạn tạo nên chất lượng</h3>
            <p>
              Mọi góp ý của quý khách về <b>hương vị món ăn, phong cách phục vụ, không gian và mức giá</b>
              đều được đội ngũ quản lý Nhà hàng Sen Việt trân trọng lắng nghe và phản hồi trong thời gian sớm nhất.
            </p>
            <div class="tip-box">
              <div style="font-weight:700;margin-bottom:6px;">💡 Gợi ý viết đánh giá chi tiết:</div>
              <ul>
                <li>Hương vị món ăn, độ tươi ngon &amp; khẩu phần</li>
                <li>Thái độ nhân viên &amp; tốc độ lên món</li>
                <li>Không gian, độ sạch sẽ &amp; mức giá</li>
              </ul>
            </div>
          </div>
        </div>

        <div class="card submit-form-card">
          <h2 style="margin:0 0 6px;font-size:21px;">
            {{ selectedDish ? `✍️ Đánh giá món: ${selectedDish.name}` : '✍️ Gửi đánh giá trải nghiệm' }}
          </h2>
          <p class="page-subtitle" style="margin-bottom:16px;">Chấm điểm và chia sẻ cảm nhận chân thực của bạn tại {{ restaurant?.name }}</p>

          <div v-if="selectedDish" class="selected-dish-banner">
            <img :src="selectedDish.imageUrl || '/images/dish-pho.jpg'" :alt="selectedDish.name" class="selected-dish-thumb" />
            <div style="flex:1;min-width:0;">
              <div style="font-weight:700;color:#121821;">{{ selectedDish.name }}</div>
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
          <button class="btn-gold" @click="goSection('submit')">✍️ Viết đánh giá mới</button>
        </div>

        <div class="tabs">
          <button class="tab-btn" :class="{ active: listTab === 'public' }" @click="listTab = 'public'">
            🌐 Đánh giá công khai ({{ publicTotal }})
          </button>
          <button v-if="auth.isAuthenticated" class="tab-btn" :class="{ active: listTab === 'mine' }" @click="openMyReviews">
            📝 Đánh giá tôi đã gửi ({{ myReviews.length }})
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
            <div style="font-size:32px;margin-bottom:8px;">📝</div>
            <div>Bạn chưa gửi đánh giá nào. Hãy chia sẻ trải nghiệm đầu tiên của bạn!</div>
            <button class="btn-gold" style="margin-top:14px;" @click="goSection('submit')">✍️ Gửi đánh giá ngay</button>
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
            <h3 class="card-title">💬 Phản hồi chính thức từ {{ reviewDetail.restaurantName }}</h3>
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
      <div><strong>{{ restaurant?.name || 'Nhà hàng Sen Việt' }}</strong><span v-if="restaurant?.category"> • {{ restaurant.category }}</span></div>
      <div v-if="restaurant?.openingHours">🕒 Giờ mở cửa: {{ restaurant.openingHours }} • Phục vụ gia đình, tiếp khách &amp; tiệc nhóm</div>
      <div>Trân trọng cảm ơn quý khách đã ghé thăm và đồng hành cùng Nhà hàng Sen Việt</div>
    </footer>
  </div>
</template>

<script setup>
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import api from '../services/api'
import { useAuthStore } from '../stores/auth'
import AppIcon from '../components/AppIcon.vue'
import PaginationBar from '../components/PaginationBar.vue'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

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
  if (route.params.id) router.replace('/portal')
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
  if (route.params.id) router.replace('/portal')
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
  router.push('/login')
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
.portal-shell {
  min-height: 100vh;
  background: #f8fafc;
  display: flex;
  flex-direction: column;
}

.portal-header {
  position: sticky;
  top: 0;
  z-index: 60;
  background: rgba(255, 255, 255, 0.92);
  backdrop-filter: blur(12px);
  border-bottom: 1px solid #e2e8f0;
  color: #0f172a;
}

.portal-header-inner {
  max-width: 1160px;
  margin: 0 auto;
  padding: 12px 20px;
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 14px;
  flex-wrap: wrap;
}

.portal-brand {
  display: flex;
  align-items: center;
  gap: 10px;
  cursor: pointer;
}

.brand-logo {
  width: 38px;
  height: 38px;
  border-radius: 10px;
  background: linear-gradient(135deg, #fbbf24, #d97706);
  color: #ffffff;
  font-family: 'Playfair Display', Georgia, serif;
  font-weight: 700;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 16px;
  letter-spacing: 0.03em;
  box-shadow: 0 4px 12px rgba(245, 158, 11, 0.28);
}

.brand-name {
  font-weight: 700;
  font-size: 16px;
  letter-spacing: -0.01em;
  color: #0f172a;
}

.brand-sub {
  font-size: 11.5px;
  color: #64748b;
}

.portal-nav {
  display: flex;
  gap: 6px;
  flex-wrap: wrap;
}

.portal-nav-btn {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  background: transparent;
  border: 1px solid transparent;
  color: #475569;
  padding: 7px 14px;
  border-radius: 999px;
  font-size: 13.5px;
  font-weight: 500;
  cursor: pointer;
  transition: all 0.18s;
}

.portal-nav-btn:hover {
  background: #f1f5f9;
  color: #0f172a;
}

.portal-nav-btn.active {
  background: linear-gradient(135deg, #fffbeb, #fef3c7);
  color: #92400e;
  border-color: #fde68a;
  font-weight: 700;
}

.portal-auth {
  display: flex;
  align-items: center;
  gap: 8px;
}

.user-pill {
  display: flex;
  align-items: center;
  gap: 7px;
  background: #f1f5f9;
  border: 1px solid #e2e8f0;
  padding: 4px 10px 4px 5px;
  border-radius: 999px;
}

.user-avatar-sm {
  width: 24px;
  height: 24px;
  border-radius: 50%;
  background: #f59e0b;
  color: #ffffff;
  font-size: 11px;
  font-weight: 700;
  display: flex;
  align-items: center;
  justify-content: center;
}

.user-pill-name {
  font-size: 12.5px;
  color: #1e293b;
  font-weight: 600;
}

.portal-ghost-btn {
  padding: 6px 12px;
  border-radius: 8px;
  border: 1px solid #cbd5e1;
  background: #ffffff;
  color: #334155;
  font-size: 12.5px;
  cursor: pointer;
}

.portal-ghost-btn:hover {
  background: #f8fafc;
}

.portal-cta-btn {
  padding: 7px 14px;
  border-radius: 8px;
  background: linear-gradient(135deg, #f59e0b, #d97706);
  color: #ffffff;
  font-weight: 700;
  font-size: 13px;
}

.portal-container {
  max-width: 1160px;
  width: 100%;
  margin: 0 auto;
  padding: 24px 20px 40px;
  flex: 1;
}

/* Hero Banner */
.hero-banner {
  position: relative;
  border-radius: 18px;
  overflow: hidden;
  min-height: 360px;
  display: flex;
  align-items: flex-end;
  margin-bottom: 28px;
  box-shadow: 0 18px 40px rgba(15, 23, 42, 0.18);
}

.hero-bg-img {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.hero-overlay {
  position: absolute;
  inset: 0;
  background: linear-gradient(90deg, rgba(15, 23, 42, 0.65) 0%, rgba(15, 23, 42, 0.38) 55%, rgba(15, 23, 42, 0.18) 100%);
}

.hero-content {
  position: relative;
  z-index: 2;
  width: 100%;
  padding: 34px 36px;
  display: flex;
  justify-content: space-between;
  align-items: flex-end;
  gap: 24px;
  flex-wrap: wrap;
  color: #fff;
}

.hero-left {
  flex: 1;
  min-width: 280px;
  max-width: 660px;
}

.hero-pill {
  display: inline-block;
  background: rgba(245, 158, 11, 0.22);
  border: 1px solid rgba(245, 158, 11, 0.55);
  color: #fde68a;
  padding: 4px 12px;
  border-radius: 999px;
  font-size: 12.5px;
  font-weight: 600;
  margin-bottom: 12px;
}

.hero-title {
  margin: 0 0 10px;
  font-family: 'Playfair Display', Georgia, serif;
  font-size: 40px;
  font-weight: 700;
  line-height: 1.15;
  letter-spacing: -0.01em;
}

.hero-desc {
  margin: 0 0 14px;
  font-size: 15px;
  color: #e2e8f0;
  line-height: 1.6;
}

.hero-meta {
  display: flex;
  gap: 16px;
  flex-wrap: wrap;
  font-size: 13px;
  color: #cbd5e1;
  margin-bottom: 20px;
}

.hero-actions {
  display: flex;
  gap: 10px;
  flex-wrap: wrap;
}

.btn-gold {
  padding: 10px 18px;
  border-radius: 10px;
  border: none;
  background: linear-gradient(135deg, #d4af70, #a87f3d);
  color: #ffffff;
  font-weight: 700;
  font-size: 14px;
  cursor: pointer;
  box-shadow: 0 6px 18px rgba(168, 127, 61, 0.32);
  transition: transform 0.15s, box-shadow 0.15s;
}

.btn-gold:hover:not(:disabled) {
  transform: translateY(-1px);
  box-shadow: 0 8px 22px rgba(168, 127, 61, 0.42);
}

.btn-gold:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

.btn-glass {
  padding: 10px 18px;
  border-radius: 10px;
  border: 1px solid rgba(255, 255, 255, 0.3);
  background: rgba(255, 255, 255, 0.12);
  backdrop-filter: blur(8px);
  color: #fff;
  font-weight: 600;
  font-size: 14px;
  cursor: pointer;
}

.btn-glass:hover {
  background: rgba(255, 255, 255, 0.2);
}

.hero-rating-card {
  background: rgba(15, 23, 42, 0.65);
  backdrop-filter: blur(14px);
  border: 1px solid rgba(255, 255, 255, 0.18);
  border-radius: 16px;
  padding: 20px 24px;
  min-width: 240px;
  text-align: center;
}

.rating-card-label {
  font-size: 12.5px;
  color: #cbd5e1;
}

.rating-card-score {
  font-size: 40px;
  font-weight: 800;
  line-height: 1.1;
  margin: 4px 0;
}

.star-gold {
  color: #fbbf24;
  margin-left: 4px;
}

.rating-card-stars {
  color: #fbbf24;
  letter-spacing: 3px;
  font-size: 15px;
  margin-bottom: 10px;
}

.rating-card-ai {
  font-size: 13px;
  color: #86efac;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
}

.ai-dot {
  width: 8px;
  height: 8px;
  border-radius: 50%;
  background: #4ade80;
}

.rating-card-sub {
  font-size: 12px;
  color: #94a3b8;
  margin-top: 4px;
}

/* Sections */
.section-block {
  margin-bottom: 30px;
}

.section-head {
  display: flex;
  justify-content: space-between;
  align-items: flex-end;
  gap: 12px;
  margin-bottom: 14px;
  flex-wrap: wrap;
}

.section-title {
  margin: 0;
  font-family: 'Playfair Display', Georgia, serif;
  font-size: 23px;
  font-weight: 700;
  color: #121821;
}

.section-sub {
  margin: 3px 0 0;
  font-size: 13.5px;
  color: #64748b;
}

/* Aspect cards */
.aspect-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(175px, 1fr));
  gap: 12px;
}

.aspect-card {
  background: #fff;
  border: 1px solid #e7e5e4;
  border-radius: 12px;
  padding: 14px 16px;
  cursor: pointer;
  transition: transform 0.16s, box-shadow 0.16s;
}

.aspect-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 8px 20px rgba(15, 23, 42, 0.08);
}

.aspect-card-top {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 8px;
}

.aspect-name {
  font-weight: 700;
  font-size: 13.5px;
}

.aspect-pct {
  font-weight: 800;
  color: #1f6f5b;
  font-size: 14px;
}

.progress-track {
  height: 7px;
  border-radius: 999px;
  background: #f1efeb;
  overflow: hidden;
  margin-bottom: 8px;
}

.progress-fill {
  height: 100%;
  border-radius: 999px;
  background: linear-gradient(90deg, #2c8a73, #1f6f5b);
}

.aspect-foot {
  font-size: 12px;
  color: #64748b;
}

/* Service cards */
.service-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 14px;
}

@media (max-width: 960px) {
  .service-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
}

@media (max-width: 560px) {
  .service-grid { grid-template-columns: 1fr; }
}

.service-card {
  background: #fff;
  border: 1px solid #e7e5e4;
  border-radius: 14px;
  padding: 18px;
  transition: transform 0.18s, box-shadow 0.18s;
}

.service-card:hover {
  transform: translateY(-3px);
  box-shadow: 0 10px 24px rgba(15, 23, 42, 0.08);
}

.service-icon {
  width: 46px;
  height: 46px;
  border-radius: 12px;
  background: #fef3c7;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 22px;
  margin-bottom: 12px;
}

.service-title {
  margin: 0 0 6px;
  font-size: 15px;
  font-weight: 700;
}

/* About & Restaurant Info (no contact info) */
.about-grid {
  display: grid;
  grid-template-columns: 1.35fr 1fr;
  gap: 16px;
  margin-bottom: 14px;
}

@media (max-width: 860px) {
  .about-grid { grid-template-columns: 1fr; }
}

.about-story-card,
.about-facts-card {
  background: #fff;
  border: 1px solid #e7e5e4;
  border-radius: 14px;
  padding: 20px;
}

.about-eyebrow {
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.06em;
  color: #b45309;
  margin-bottom: 8px;
}

.about-story-text {
  margin: 0 0 14px;
  font-size: 14.5px;
  line-height: 1.68;
  color: #334155;
}

.commitment-list {
  display: flex;
  flex-direction: column;
  gap: 8px;
  padding-top: 12px;
  border-top: 1px dashed #e2e8f0;
}

.commitment-item {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  font-size: 13.5px;
  color: #1e293b;
}

.commitment-check {
  color: #059669;
  font-weight: 800;
  flex-shrink: 0;
}

.about-facts-card {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.fact-row {
  display: flex;
  align-items: center;
  gap: 12px;
  padding-bottom: 10px;
  border-bottom: 1px solid #f1f5f9;
}

.fact-row:last-child {
  padding-bottom: 0;
  border-bottom: none;
}

.fact-icon {
  width: 38px;
  height: 38px;
  border-radius: 10px;
  background: #fef3c7;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 18px;
  flex-shrink: 0;
}

.fact-label {
  font-size: 12px;
  color: #64748b;
  font-weight: 600;
}

.fact-value {
  font-size: 14px;
  color: #0f172a;
  font-weight: 700;
  margin-top: 1px;
}

.space-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 14px;
}

@media (max-width: 860px) {
  .space-grid { grid-template-columns: 1fr; }
}

.space-card {
  background: #fffbeb;
  border: 1px solid #fde68a;
  border-radius: 14px;
  padding: 16px 18px;
}

.space-top {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 8px;
  margin-bottom: 6px;
}

.space-title {
  margin: 0;
  font-size: 14.5px;
  font-weight: 700;
  color: #78350f;
}

.space-cap {
  font-size: 11.5px;
  font-weight: 700;
  color: #b45309;
  background: #fef3c7;
  padding: 2px 8px;
  border-radius: 999px;
  white-space: nowrap;
}

.space-desc {
  margin: 0;
  font-size: 13px;
  color: #451a03;
  line-height: 1.55;
}

.service-desc {
  margin: 0;
  font-size: 13px;
  color: #64748b;
  line-height: 1.55;
}

/* Dish cards with real photos */
.dish-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 18px;
}

@media (max-width: 960px) {
  .dish-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
}

@media (max-width: 600px) {
  .dish-grid { grid-template-columns: 1fr; }
}

.dish-card {
  background: #fff;
  border: 1px solid #e7e5e4;
  border-radius: 14px;
  overflow: hidden;
  display: flex;
  flex-direction: column;
  transition: transform 0.2s, box-shadow 0.2s;
}

.dish-card-clickable {
  cursor: pointer;
}

.dish-card:hover {
  transform: translateY(-4px);
  box-shadow: 0 12px 26px rgba(18, 24, 33, 0.1);
}

.dish-foot {
  margin-top: 12px;
  padding-top: 10px;
  border-top: 1px solid #f1efeb;
  display: flex;
  justify-content: flex-end;
}

.dish-review-btn {
  background: #faf6ee;
  border: 1px solid #e6d7ba;
  color: #8a6428;
  font-size: 12.5px;
  font-weight: 700;
  padding: 6px 12px;
  border-radius: 8px;
  cursor: pointer;
  transition: background-color 0.16s, color 0.16s, border-color 0.16s;
}

.dish-review-btn:hover {
  background: linear-gradient(135deg, #d4af70, #b08745);
  border-color: #b08745;
  color: #121821;
}

.selected-dish-banner {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 10px 12px;
  margin-bottom: 14px;
  background: #faf6ee;
  border: 1px solid #e6d7ba;
  border-radius: 10px;
}

.selected-dish-thumb {
  width: 56px;
  height: 44px;
  border-radius: 8px;
  object-fit: cover;
  border: 1px solid var(--border);
  flex-shrink: 0;
}

.dish-img-wrap {
  position: relative;
  aspect-ratio: 4 / 3;
  overflow: hidden;
  background: #1e293b;
}

.dish-img {
  width: 100%;
  height: 100%;
  object-fit: cover;
  transition: transform 0.35s ease;
}

.dish-card:hover .dish-img {
  transform: scale(1.06);
}

.dish-cat-badge {
  position: absolute;
  top: 10px;
  left: 10px;
  background: rgba(18, 24, 33, 0.8);
  backdrop-filter: blur(6px);
  color: #f3e5c8;
  padding: 3px 10px;
  border-radius: 999px;
  font-size: 11.5px;
  font-weight: 600;
}

.dish-sig-badge {
  position: absolute;
  top: 10px;
  right: 10px;
  background: linear-gradient(135deg, #d4af70, #a87f3d);
  color: #121821;
  padding: 3px 9px;
  border-radius: 999px;
  font-size: 11px;
  font-weight: 700;
}

.menu-cat-bar {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-bottom: 16px;
}

.menu-cat-pill {
  padding: 7px 14px;
  border-radius: 999px;
  border: 1px solid #e6e1d8;
  background: #fff;
  color: #44403c;
  font-size: 13px;
  font-weight: 600;
  font-family: inherit;
  cursor: pointer;
  transition: all 0.16s;
}

.menu-cat-pill:hover {
  border-color: #c59d5f;
  color: #8a6423;
}

.menu-cat-pill.active {
  background: #121821;
  border-color: #121821;
  color: #f3e5c8;
}

.dish-body {
  padding: 14px 16px 16px;
}

.dish-top {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: 8px;
  margin-bottom: 6px;
}

.dish-name {
  margin: 0;
  font-size: 15.5px;
  font-weight: 700;
  color: #0f172a;
}

.dish-price {
  font-weight: 800;
  color: #9a7438;
  font-size: 14.5px;
  white-space: nowrap;
}

.dish-desc {
  margin: 0;
  font-size: 13px;
  color: #64748b;
  line-height: 1.5;
}

/* CTA strip */
.cta-strip {
  background: linear-gradient(135deg, #0f172a, #1e293b);
  color: #fff;
  border-radius: 16px;
  padding: 24px 28px;
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 18px;
  flex-wrap: wrap;
}

.cta-strip h3 {
  margin: 0 0 4px;
  font-size: 19px;
}

.cta-strip p {
  margin: 0;
  color: #cbd5e1;
  font-size: 13.5px;
}

/* Submit screen */
.submit-layout {
  display: grid;
  grid-template-columns: 360px 1fr;
  gap: 20px;
  align-items: start;
}

@media (max-width: 900px) {
  .submit-layout { grid-template-columns: 1fr; }
}

.submit-side {
  background: #fff;
  border: 1px solid #e7e5e4;
  border-radius: 14px;
  overflow: hidden;
}

.submit-side-img {
  width: 100%;
  height: 180px;
  object-fit: cover;
  display: block;
}

.submit-side-body {
  padding: 18px;
}

.submit-side-body h3 {
  margin: 0 0 8px;
  font-size: 17px;
}

.submit-side-body p {
  margin: 0 0 12px;
  font-size: 13.5px;
  color: #475569;
}

.tip-box {
  background: #fffbeb;
  border: 1px solid #fde68a;
  border-radius: 10px;
  padding: 12px 14px;
  font-size: 12.5px;
  color: #92400e;
}

.tip-box ul {
  margin: 0;
  padding-left: 18px;
}

.submit-form-card {
  border-radius: 14px;
  padding: 24px;
}

.star-picker {
  display: flex;
  align-items: center;
  gap: 4px;
  margin-top: 4px;
}

.star-btn {
  background: none;
  border: none;
  font-size: 34px;
  color: #cbd5e1;
  cursor: pointer;
  padding: 0 2px;
  line-height: 1;
  transition: transform 0.12s, color 0.12s;
}

.star-btn:hover {
  transform: scale(1.15);
}

.star-btn.active {
  color: #f59e0b;
}

.star-label {
  margin-left: 10px;
  font-weight: 700;
  color: #b45309;
  font-size: 14px;
}

.chip-row {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.chip-btn {
  background: #f1f5f9;
  border: 1px solid #e2e8f0;
  border-radius: 999px;
  padding: 5px 11px;
  font-size: 12px;
  color: #334155;
  cursor: pointer;
}

.chip-btn:hover {
  background: #fef3c7;
  border-color: #fcd34d;
  color: #92400e;
}

/* Review cards */
.review-list {
  display: flex;
  flex-direction: column;
  gap: 14px;
}

.review-card {
  background: #fff;
  border: 1px solid #e7e5e4;
  border-radius: 14px;
  padding: 18px 20px;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.03);
}

.review-card-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
  margin-bottom: 10px;
}

.review-author {
  display: flex;
  align-items: center;
  gap: 10px;
}

.avatar-circle {
  width: 38px;
  height: 38px;
  border-radius: 50%;
  background: linear-gradient(135deg, #fef3c7, #fde68a);
  border: 1.5px solid #fcd34d;
  color: #92400e;
  font-weight: 700;
  font-size: 13px;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

.avatar-circle.lg {
  width: 46px;
  height: 46px;
  font-size: 16px;
}

.author-name {
  font-weight: 700;
  font-size: 14.5px;
}

.author-meta {
  font-size: 12px;
  color: #64748b;
}

.review-stars {
  color: #f59e0b;
  font-size: 16px;
  letter-spacing: 1px;
}

.star-muted {
  color: #e2e8f0;
}

.review-text {
  margin: 0 0 12px;
  font-size: 14.5px;
  color: #1e293b;
  line-height: 1.6;
}

.review-card-foot {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
}

.label-row {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.reply-preview {
  margin-top: 12px;
  padding: 10px 14px;
  background: #f0fdf4;
  border-left: 3px solid #16a34a;
  border-radius: 8px;
  font-size: 13px;
  color: #166534;
}

/* Detail screen */
.detail-card {
  border-radius: 16px;
  padding: 26px;
}

.detail-quote {
  background: #f8fafc;
  border: 1px solid #e2e8f0;
  border-left: 4px solid #f59e0b;
  border-radius: 10px;
  padding: 18px 20px;
  font-size: 16px;
  line-height: 1.65;
  color: #0f172a;
  margin-bottom: 18px;
}

.reply-box {
  background: #f0fdf4;
  border: 1px solid #bbf7d0;
  border-left: 4px solid #16a34a;
  border-radius: 10px;
  padding: 14px 16px;
  margin-bottom: 10px;
}

.reply-box-head {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 6px;
  flex-wrap: wrap;
}

.reply-badge {
  background: #16a34a;
  color: #fff;
  font-size: 11px;
  font-weight: 700;
  padding: 2px 8px;
  border-radius: 999px;
}

.reply-box-text {
  font-size: 14px;
  color: #14532d;
  line-height: 1.55;
}

.portal-footer {
  background: #ffffff;
  border-top: 1px solid #e2e8f0;
  color: #64748b;
  text-align: center;
  padding: 20px 20px;
  font-size: 12.5px;
  display: flex;
  flex-direction: column;
  gap: 4px;
}
</style>
