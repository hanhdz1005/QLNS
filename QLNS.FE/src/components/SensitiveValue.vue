<script setup lang="ts">
import { ref, computed, watch } from 'vue';
import { useI18n } from '@/locales';
import { Eye, EyeOff } from 'lucide-vue-next';

const props = defineProps<{
  value?: string | number | null;
  forceReveal?: boolean;
  mono?: boolean;
}>();

const { t } = useI18n();
const isVisible = ref(false);

watch(
  () => props.forceReveal,
  (val) => {
    if (val !== undefined) {
      isVisible.value = val;
    }
  },
  { immediate: true }
);

const hasValue = computed(() => {
  if (props.value === null || props.value === undefined) return false;
  return String(props.value).trim().length > 0;
});

const maskedText = computed(() => {
  if (!hasValue.value) return '—';
  const raw = String(props.value);
  if (raw.length <= 4) return '••••';
  return `${'•'.repeat(Math.min(10, raw.length - 2))}${raw.slice(-2)}`;
});
</script>

<template>
  <span class="inline-flex items-center gap-1.5 min-w-0">
    <span :class="[mono ? 'font-mono' : '', 'font-medium text-slate-800 truncate']">
      {{ !hasValue ? '—' : isVisible ? value : maskedText }}
    </span>
    <button
      v-if="hasValue"
      type="button"
      :title="t('b_toggle_visibility')"
      @click.stop="isVisible = !isVisible"
      class="p-1 rounded-md text-slate-400 hover:text-indigo-600 hover:bg-indigo-50 transition-colors shrink-0"
    >
      <EyeOff v-if="isVisible" class="w-3.5 h-3.5" />
      <Eye v-else class="w-3.5 h-3.5" />
    </button>
  </span>
</template>
