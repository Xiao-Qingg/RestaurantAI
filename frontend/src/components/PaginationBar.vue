<template>
  <div v-if="total > 0" class="pagination-bar">
    <div class="pagination-info">
      Hiển thị <b>{{ startItem }}–{{ endItem }}</b> / <b>{{ total }}</b> {{ itemLabel }}
    </div>

    <div class="pagination-controls">
      <label v-if="pageSizeOptions && pageSizeOptions.length > 1" class="pagination-size">
        <span>Hiển thị</span>
        <select
          :value="pageSize"
          class="select pagination-select"
          @change="onPageSizeChange(Number($event.target.value))"
        >
          <option v-for="opt in pageSizeOptions" :key="opt" :value="opt">{{ opt }} / trang</option>
        </select>
      </label>

      <div v-if="totalPages > 1" class="pagination-nav" role="navigation" aria-label="Phân trang">
        <button
          type="button"
          class="pg-btn"
          :disabled="page <= 1"
          title="Trang trước"
          @click="goTo(page - 1)"
        >
          ‹ Trước
        </button>

        <template v-for="(item, idx) in visiblePages" :key="`${item}-${idx}`">
          <span v-if="item === '...'" class="pg-ellipsis">…</span>
          <button
            v-else
            type="button"
            class="pg-btn pg-num"
            :class="{ active: item === page }"
            @click="goTo(item)"
          >
            {{ item }}
          </button>
        </template>

        <button
          type="button"
          class="pg-btn"
          :disabled="page >= totalPages"
          title="Trang sau"
          @click="goTo(page + 1)"
        >
          Sau ›
        </button>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue'

const props = defineProps({
  page: { type: Number, required: true },
  pageSize: { type: Number, required: true },
  total: { type: Number, required: true },
  pageSizeOptions: { type: Array, default: () => [10, 20, 50] },
  itemLabel: { type: String, default: 'mục' }
})

const emit = defineEmits(['update:page', 'update:pageSize', 'change'])

const totalPages = computed(() => Math.max(1, Math.ceil(props.total / Math.max(1, props.pageSize))))
const startItem = computed(() => (props.total === 0 ? 0 : (props.page - 1) * props.pageSize + 1))
const endItem = computed(() => Math.min(props.total, props.page * props.pageSize))

const visiblePages = computed(() => {
  const tp = totalPages.value
  const cur = props.page
  if (tp <= 7) {
    return Array.from({ length: tp }, (_, i) => i + 1)
  }
  const pages = [1]
  if (cur > 3) pages.push('...')
  const start = Math.max(2, cur - 1)
  const end = Math.min(tp - 1, cur + 1)
  for (let i = start; i <= end; i++) pages.push(i)
  if (cur < tp - 2) pages.push('...')
  pages.push(tp)
  return pages
})

function goTo(target) {
  const next = Math.min(Math.max(1, target), totalPages.value)
  if (next === props.page) return
  emit('update:page', next)
  emit('change', { page: next, pageSize: props.pageSize })
}

function onPageSizeChange(newSize) {
  emit('update:pageSize', newSize)
  emit('update:page', 1)
  emit('change', { page: 1, pageSize: newSize })
}
</script>

<style scoped>
.pagination-bar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  flex-wrap: wrap;
  gap: 12px;
  margin-top: 14px;
  padding-top: 12px;
  border-top: 1px solid var(--border);
  font-size: 13px;
  font-variant-numeric: tabular-nums;
}

.pagination-info {
  color: var(--muted);
}

.pagination-info b {
  color: var(--text);
}

.pagination-controls {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 12px;
}

.pagination-size {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: var(--muted);
  font-size: 12.5px;
}

.pagination-select {
  padding: 5px 8px;
  font-size: 12.5px;
  min-width: auto;
}

.pagination-nav {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  flex-wrap: wrap;
}

.pg-btn {
  min-width: 32px;
  height: 32px;
  padding: 0 10px;
  border-radius: 8px;
  border: 1px solid var(--border);
  background: var(--surface);
  color: var(--text);
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 0.15s ease, border-color 0.15s ease, color 0.15s ease;
}

.pg-btn:hover:not(:disabled):not(.active) {
  border-color: var(--primary-border);
  background: var(--primary-soft);
  color: var(--primary);
}

.pg-btn.active {
  background: var(--primary);
  border-color: var(--primary);
  color: #ffffff;
  font-weight: 700;
  box-shadow: 0 3px 8px rgba(31, 74, 60, 0.22);
}

.pg-btn:disabled {
  opacity: 0.45;
  cursor: not-allowed;
}

.pg-num {
  padding: 0 6px;
}

.pg-ellipsis {
  padding: 0 4px;
  color: var(--muted);
  user-select: none;
}
</style>
