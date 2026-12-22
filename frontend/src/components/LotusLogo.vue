<template>
  <svg
    :width="size"
    :height="size"
    viewBox="0 0 64 64"
    fill="none"
    xmlns="http://www.w3.org/2000/svg"
    :aria-label="label"
    role="img"
    class="lotus-logo-svg"
  >
    <!-- Cánh sen ngoài cùng (trái / phải) -->
    <path
      d="M32 48C22 48 12 44 7 34C14 33 21 36 27 42"
      stroke="currentColor"
      stroke-width="2.1"
      stroke-linecap="round"
      stroke-linejoin="round"
      :fill="filled ? 'currentColor' : 'none'"
      :fill-opacity="filled ? 0.14 : 0"
    />
    <path
      d="M32 48C42 48 52 44 57 34C50 33 43 36 37 42"
      stroke="currentColor"
      stroke-width="2.1"
      stroke-linecap="round"
      stroke-linejoin="round"
      :fill="filled ? 'currentColor' : 'none'"
      :fill-opacity="filled ? 0.14 : 0"
    />
    <!-- Cánh sen giữa (trái / phải) -->
    <path
      d="M32 46C22 41 15 32 16 20C23 23 28 30 31 39"
      stroke="currentColor"
      stroke-width="2.1"
      stroke-linecap="round"
      stroke-linejoin="round"
      :fill="filled ? 'currentColor' : 'none'"
      :fill-opacity="filled ? 0.22 : 0"
    />
    <path
      d="M32 46C42 41 49 32 48 20C41 23 36 30 33 39"
      stroke="currentColor"
      stroke-width="2.1"
      stroke-linecap="round"
      stroke-linejoin="round"
      :fill="filled ? 'currentColor' : 'none'"
      :fill-opacity="filled ? 0.22 : 0"
    />
    <!-- Cánh sen trung tâm đang nở -->
    <path
      d="M32 46C24.5 38 24 23 32 12C40 23 39.5 38 32 46Z"
      stroke="currentColor"
      stroke-width="2.2"
      stroke-linecap="round"
      stroke-linejoin="round"
      :fill="filled ? 'currentColor' : 'none'"
      :fill-opacity="filled ? 0.3 : 0"
    />
    <!-- Nhụy hoa sen nhỏ tinh tế -->
    <circle cx="32" cy="36" r="2.1" fill="currentColor" />
    <!-- Đế / lá sen nước cách điệu -->
    <path
      d="M17 51.5C22 54.5 42 54.5 47 51.5"
      stroke="currentColor"
      stroke-width="2.1"
      stroke-linecap="round"
    />
  </svg>
</template>

<script setup>
defineProps({
  size: {
    type: [Number, String],
    default: 26
  },
  filled: {
    type: Boolean,
    default: true
  },
  label: {
    type: String,
    default: 'Logo hoa sen nở Nhà hàng Sen Việt'
  }
})
</script>

<style scoped>
.lotus-logo-svg {
  display: block;
  flex-shrink: 0;
}
</style>
