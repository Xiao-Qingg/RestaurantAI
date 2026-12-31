<template>
  <div class="sv-chat-root">
    <!-- Panel chat -->
    <Transition name="sv-chat-pop">
      <section v-if="isOpen" class="sv-chat-panel" role="dialog" aria-label="Trợ lý AI Nhà hàng Sen Việt">
        <header class="sv-chat-head">
          <div class="sv-chat-head-left">
            <div class="sv-chat-avatar" aria-hidden="true">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">
                <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z" />
              </svg>
            </div>
            <div>
              <h3 class="sv-chat-title">Trợ lý Sen Việt</h3>
              <p class="sv-chat-sub">Tra cứu món ăn, giá &amp; chất lượng</p>
            </div>
          </div>
          <div class="sv-chat-head-actions">
            <button type="button" class="sv-icon-btn" title="Xóa lịch sử trò chuyện" aria-label="Xóa lịch sử" @click="resetChat">
              <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round">
                <polyline points="3 6 5 6 21 6" />
                <path d="M19 6l-1 14H6L5 6" />
                <path d="M10 11v6M14 11v6" />
              </svg>
            </button>
            <button type="button" class="sv-icon-btn" title="Thu gọn" aria-label="Đóng chat" @click="isOpen = false">
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round">
                <line x1="18" y1="6" x2="6" y2="18" />
                <line x1="6" y1="6" x2="18" y2="18" />
              </svg>
            </button>
          </div>
        </header>

        <div ref="bodyEl" class="sv-chat-body">
          <div v-for="(m, idx) in messages" :key="idx" class="sv-msg-row" :class="m.role">
            <div class="sv-bubble" :class="m.role">
              <div class="sv-msg-text">{{ m.text }}</div>
              <div v-if="m.dishes?.length" class="sv-dish-list">
                <button
                  v-for="d in m.dishes"
                  :key="d.menuItemID"
                  type="button"
                  class="sv-dish-chip"
                  @click="onPickDish(d)"
                >
                  <img
                    v-if="d.imageUrl"
                    :src="d.imageUrl"
                    :alt="d.name"
                    class="sv-dish-thumb"
                    loading="lazy"
                  />
                  <div class="sv-dish-meta">
                    <span class="sv-dish-name">{{ d.name }}</span>
                    <span class="sv-dish-price">{{ formatPrice(d.price) }}</span>
                  </div>
                </button>
              </div>
            </div>
          </div>

          <div v-if="loading" class="sv-msg-row bot">
            <div class="sv-bubble bot sv-typing" aria-live="polite">
              <span></span><span></span><span></span>
            </div>
          </div>
        </div>

        <div class="sv-quick-row">
          <button
            v-for="q in quickQuestions"
            :key="q"
            type="button"
            class="sv-quick-chip"
            :disabled="loading"
            @click="sendMessage(q)"
          >
            {{ q }}
          </button>
        </div>

        <form class="sv-chat-form" @submit.prevent="sendMessage(inputText)">
          <input
            v-model="inputText"
            type="text"
            class="sv-chat-input"
            maxlength="500"
            placeholder="Hỏi về món ăn, giá, chất lượng..."
            :disabled="loading"
          />
          <button
            type="submit"
            class="sv-send-btn"
            :disabled="loading || !inputText.trim()"
            aria-label="Gửi câu hỏi"
          >
            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
              <line x1="22" y1="2" x2="11" y2="13" />
              <polygon points="22 2 15 22 11 13 2 9 22 2" />
            </svg>
          </button>
        </form>
      </section>
    </Transition>

    <!-- Nút mở chatbot -->
    <button
      type="button"
      class="sv-chat-fab"
      :aria-expanded="isOpen"
      aria-label="Mở Trợ lý AI Sen Việt"
      @click="isOpen = !isOpen"
    >
      <svg v-if="!isOpen" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round">
        <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z" />
      </svg>
      <svg v-else width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round">
        <line x1="18" y1="6" x2="6" y2="18" />
        <line x1="6" y1="6" x2="18" y2="18" />
      </svg>
      <span v-if="!isOpen">Trợ lý AI</span>
    </button>
  </div>
</template>

<script setup>
import { nextTick, ref } from 'vue'
import api from '../services/api'

const emit = defineEmits(['select-dish'])

const isOpen = ref(false)
const inputText = ref('')
const loading = ref(false)
const bodyEl = ref(null)

const quickQuestions = [
  'Món đặc sắc nên thử?',
  'Chất lượng & đánh giá khách?',
  'Món dưới 100.000đ?',
  'Giờ mở cửa & phòng VIP?'
]

const initialGreeting = () => ({
  role: 'bot',
  text: 'Xin chào! Mình là trợ lý của Nhà hàng Sen Việt. Bạn muốn tra cứu món ăn, giá tham khảo, chất lượng phục vụ hay thông tin không gian nào?',
  dishes: []
})

const messages = ref([initialGreeting()])

function formatPrice(p) {
  return Number(p || 0).toLocaleString('vi-VN') + 'đ'
}

function resetChat() {
  messages.value = [initialGreeting()]
  inputText.value = ''
}

function onPickDish(dish) {
  emit('select-dish', dish)
  isOpen.value = false
}

async function scrollToBottom() {
  await nextTick()
  if (bodyEl.value) {
    bodyEl.value.scrollTop = bodyEl.value.scrollHeight
  }
}

async function sendMessage(raw) {
  const text = (raw || '').trim()
  if (!text || loading.value) return
  messages.value.push({ role: 'user', text, dishes: [] })
  inputText.value = ''
  loading.value = true
  await scrollToBottom()

  try {
    const { data } = await api.post('/customer/chatbot', { message: text })
    messages.value.push({
      role: 'bot',
      text: data.reply || 'Mình chưa có câu trả lời phù hợp lúc này.',
      dishes: data.dishes || []
    })
  } catch (err) {
    messages.value.push({
      role: 'bot',
      text: err.response?.data?.message || 'Không thể kết nối trợ lý lúc này. Bạn vui lòng thử lại sau.',
      dishes: []
    })
  } finally {
    loading.value = false
    await scrollToBottom()
  }
}
</script>

<style scoped>
.sv-chat-root {
  position: fixed;
  right: 22px;
  bottom: 22px;
  z-index: 950;
  display: flex;
  flex-direction: column;
  align-items: flex-end;
  gap: 12px;
}

.sv-chat-fab {
  height: 48px;
  padding: 0 18px;
  border-radius: 999px;
  border: 1px solid rgba(255, 255, 255, 0.22);
  background: #1f4a3c;
  color: #ffffff;
  font-family: inherit;
  font-size: 13.5px;
  font-weight: 600;
  display: inline-flex;
  align-items: center;
  gap: 8px;
  cursor: pointer;
  box-shadow: 0 10px 28px rgba(31, 74, 60, 0.28);
  transition: background-color 0.16s ease, transform 0.16s ease;
}

.sv-chat-fab:hover {
  background: #143127;
  transform: translateY(-1px);
}

.sv-chat-panel {
  width: 376px;
  max-width: calc(100vw - 28px);
  height: 520px;
  max-height: calc(100vh - 110px);
  background: #fbf9f5;
  border: 1px solid #e7e0d6;
  border-radius: 16px;
  box-shadow: 0 20px 54px rgba(31, 25, 22, 0.22);
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

.sv-chat-head {
  padding: 13px 14px;
  background: #1f4a3c;
  color: #ffffff;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.sv-chat-head-left {
  display: flex;
  align-items: center;
  gap: 10px;
}

.sv-chat-avatar {
  width: 34px;
  height: 34px;
  border-radius: 10px;
  background: rgba(255, 255, 255, 0.14);
  display: flex;
  align-items: center;
  justify-content: center;
}

.sv-chat-title {
  margin: 0;
  font-size: 14.5px;
  font-weight: 700;
  line-height: 1.2;
}

.sv-chat-sub {
  margin: 2px 0 0;
  font-size: 11.5px;
  color: rgba(255, 255, 255, 0.78);
}

.sv-chat-head-actions {
  display: flex;
  gap: 4px;
}

.sv-icon-btn {
  width: 30px;
  height: 30px;
  border-radius: 8px;
  border: 0;
  background: rgba(255, 255, 255, 0.12);
  color: #ffffff;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  transition: background-color 0.15s ease;
}

.sv-icon-btn:hover {
  background: rgba(255, 255, 255, 0.24);
}

.sv-chat-body {
  flex: 1;
  padding: 14px;
  overflow-y: auto;
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.sv-msg-row {
  display: flex;
}

.sv-msg-row.user {
  justify-content: flex-end;
}

.sv-msg-row.bot {
  justify-content: flex-start;
}

.sv-bubble {
  max-width: 88%;
  padding: 10px 12px;
  border-radius: 12px;
  font-size: 13.2px;
  line-height: 1.5;
  white-space: pre-line;
}

.sv-bubble.user {
  background: #1f4a3c;
  color: #ffffff;
  border-bottom-right-radius: 4px;
}

.sv-bubble.bot {
  background: #ffffff;
  color: #1f1916;
  border: 1px solid #e7e0d6;
  border-bottom-left-radius: 4px;
}

.sv-dish-list {
  display: flex;
  flex-direction: column;
  gap: 6px;
  margin-top: 9px;
}

.sv-dish-chip {
  display: flex;
  align-items: center;
  gap: 9px;
  width: 100%;
  padding: 6px 8px;
  border-radius: 9px;
  border: 1px solid #e7e0d6;
  background: #f6f3ee;
  color: #1f1916;
  font-family: inherit;
  text-align: left;
  cursor: pointer;
  transition: border-color 0.15s ease, background-color 0.15s ease;
}

.sv-dish-chip:hover {
  border-color: #1f4a3c;
  background: #edf4f1;
}

.sv-dish-thumb {
  width: 40px;
  height: 36px;
  object-fit: cover;
  border-radius: 6px;
  flex-shrink: 0;
}

.sv-dish-meta {
  display: flex;
  flex-direction: column;
  min-width: 0;
}

.sv-dish-name {
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.sv-dish-price {
  font-size: 11.5px;
  font-weight: 600;
  color: #9a7332;
}

.sv-quick-row {
  padding: 8px 12px 6px;
  border-top: 1px solid #e7e0d6;
  background: #f6f3ee;
  display: flex;
  gap: 6px;
  overflow-x: auto;
}

.sv-quick-chip {
  flex: 0 0 auto;
  padding: 5px 10px;
  border-radius: 999px;
  border: 1px solid #c5dad2;
  background: #ffffff;
  color: #1f4a3c;
  font-family: inherit;
  font-size: 11.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: background-color 0.15s ease;
}

.sv-quick-chip:hover:not(:disabled) {
  background: #edf4f1;
}

.sv-chat-form {
  padding: 10px 12px;
  background: #ffffff;
  border-top: 1px solid #e7e0d6;
  display: flex;
  gap: 8px;
}

.sv-chat-input {
  flex: 1;
  min-width: 0;
  height: 38px;
  padding: 0 12px;
  border: 1px solid #d5cbc0;
  border-radius: 10px;
  font-family: inherit;
  font-size: 13px;
  color: #1f1916;
  background: #fbf9f5;
}

.sv-chat-input:focus {
  outline: none;
  border-color: #1f4a3c;
}

.sv-send-btn {
  width: 38px;
  height: 38px;
  border: 0;
  border-radius: 10px;
  background: #1f4a3c;
  color: #ffffff;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  transition: background-color 0.15s ease;
}

.sv-send-btn:hover:not(:disabled) {
  background: #143127;
}

.sv-send-btn:disabled {
  opacity: 0.45;
  cursor: not-allowed;
}

.sv-typing {
  display: inline-flex;
  gap: 4px;
  padding: 12px 14px;
}

.sv-typing span {
  width: 6px;
  height: 6px;
  border-radius: 999px;
  background: #8f847b;
  animation: sv-bounce 1s infinite ease-in-out;
}

.sv-typing span:nth-child(2) { animation-delay: 0.15s; }
.sv-typing span:nth-child(3) { animation-delay: 0.3s; }

@keyframes sv-bounce {
  0%, 80%, 100% { transform: translateY(0); opacity: 0.5; }
  40% { transform: translateY(-4px); opacity: 1; }
}

.sv-chat-pop-enter-active,
.sv-chat-pop-leave-active {
  transition: opacity 0.18s ease, transform 0.18s ease;
}

.sv-chat-pop-enter-from,
.sv-chat-pop-leave-to {
  opacity: 0;
  transform: translateY(8px) scale(0.98);
}
</style>
