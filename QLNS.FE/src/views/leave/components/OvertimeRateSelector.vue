<script setup lang="ts">
import { ref, computed, watch } from 'vue';
import { OvertimeType } from '@/types';
import { useCompanySettingsStore } from '@/stores/companySettings';
import { useI18n } from '@/locales';
import { Percent } from 'lucide-vue-next';

const props = defineProps<{
  multiplier: number;
  otType?: OvertimeType | string | number;
}>();

const emit = defineEmits<{
  (e: 'update:multiplier', val: number): void;
  (e: 'update:otType', val: OvertimeType): void;
}>();

const { t } = useI18n();
const settingsStore = useCompanySettingsStore();

const DEFAULT_RATES = [100, 150, 200];

const allPresetRates = computed(() => {
  const custom = (settingsStore.settings.customOtRates || []).filter(
    (r) => r >= 50 && r <= 500 && !DEFAULT_RATES.includes(r)
  );
  return [...DEFAULT_RATES, ...custom.sort((a, b) => a - b)];
});

const currentPercent = computed(() => Math.round((props.multiplier || 1) * 100));
const isCustomMode = ref(false);
const customInput = ref<number | string>('');

const resolveOtType = (percent: number): OvertimeType => {
  if (percent === 100) return OvertimeType.Weekday;
  if (percent === 150) return OvertimeType.Weekend;
  if (percent === 200) return OvertimeType.Holiday;
  return OvertimeType.Custom;
};

watch(
  () => props.multiplier,
  (val) => {
    const pct = Math.round((val || 1) * 100);
    if (!allPresetRates.value.includes(pct)) {
      isCustomMode.value = true;
      customInput.value = pct;
    } else if (!isCustomMode.value) {
      customInput.value = '';
    }
  },
  { immediate: true }
);

const selectPreset = (percent: number) => {
  isCustomMode.value = false;
  customInput.value = '';
  emit('update:multiplier', Number((percent / 100).toFixed(2)));
  emit('update:otType', resolveOtType(percent));
};

const activateCustom = () => {
  isCustomMode.value = true;
  if (!customInput.value) {
    customInput.value = currentPercent.value;
  }
};

const handleCustomChange = (event: Event) => {
  const raw = Number((event.target as HTMLInputElement).value);
  customInput.value = raw;
  if (!Number.isNaN(raw) && raw >= 50 && raw <= 500) {
    isCustomMode.value = true;
    emit('update:multiplier', Number((raw / 100).toFixed(2)));
    emit('update:otType', resolveOtType(raw));
  }
};
</script>

<template>
  <div class="space-y-2">
    <div class="flex items-center justify-between">
      <label class="block text-xs font-semibold text-slate-700">
        {{ t('l_ot_type_label') }}
      </label>
      <span class="text-[11px] font-mono font-bold text-indigo-700 bg-indigo-50 px-2 py-0.5 rounded-md border border-indigo-200">
        {{ currentPercent }}% ({{ (multiplier || 1).toFixed(2) }}x)
      </span>
    </div>

    <div class="flex flex-wrap items-center gap-2">
      <!-- Default Presets (100%, 150%, 200%) & Company Custom Presets -->
      <button
        v-for="rate in allPresetRates"
        :key="rate"
        type="button"
        @click="selectPreset(rate)"
        :class="[
          'px-3 py-1.5 rounded-xl text-xs font-bold border transition-all',
          !isCustomMode && currentPercent === rate
            ? 'bg-indigo-600 text-white border-indigo-600 shadow-xs shadow-indigo-600/20'
            : 'bg-slate-50 text-slate-700 border-slate-200 hover:bg-indigo-50 hover:border-indigo-300 hover:text-indigo-700',
        ]"
      >
        {{ rate }}%
      </button>

      <!-- Custom Rate Input Box -->
      <div
        :class="[
          'flex items-center rounded-xl border px-2.5 py-1 transition-all',
          isCustomMode
            ? 'bg-amber-50/70 border-amber-400 ring-2 ring-amber-400/20'
            : 'bg-slate-50 border-slate-200 hover:border-slate-300',
        ]"
      >
        <input
          :value="customInput"
          type="number"
          min="50"
          max="500"
          step="5"
          :placeholder="t('l_ot_custom_rate_placeholder')"
          @focus="activateCustom"
          @input="handleCustomChange"
          class="w-32 bg-transparent text-xs font-mono font-semibold text-slate-800 placeholder-slate-400 focus:outline-hidden"
        />
        <Percent class="w-3.5 h-3.5 text-slate-400 shrink-0 ml-1" />
      </div>
    </div>

    <p class="text-[11px] text-slate-400">
      {{ t('l_ot_custom_rate_hint') }}
    </p>
  </div>
</template>
