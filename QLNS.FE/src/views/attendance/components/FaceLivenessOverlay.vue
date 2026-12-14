<script setup lang="ts">
import { computed } from 'vue';
import { useI18n } from '@/locales';
import type { ScanState } from '@/composables/useRealtimeFaceScan';
import { ShieldCheck, ShieldAlert } from 'lucide-vue-next';

const props = defineProps<{
  scanState: ScanState;
  scanProgress: number;
  isVerifying?: boolean;
  compact?: boolean;
}>();

const { t } = useI18n();

const isSpoofBlocked = computed(() => props.scanState === 'spoof_blocked');

const instructionText = computed(() => {
  if (isSpoofBlocked.value) return t('l_liveness_spoof_warning');
  if (props.scanState === 'loading_models') return t('l_face_loading_models');
  if (props.isVerifying || props.scanState === 'verifying') return t('l_face_analyzing');
  if (props.scanState === 'locking') return t('l_face_locking_progress');
  return t('l_camera_ready_hint');
});

const ovalClass = computed(() => {
  if (isSpoofBlocked.value) {
    return 'border-rose-500 shadow-[0_0_35px_rgba(244,63,94,0.65)] scale-105';
  }
  if (props.scanState === 'locking' || props.scanState === 'verifying') {
    return 'border-emerald-400 shadow-[0_0_35px_rgba(16,185,129,0.55)] scale-105';
  }
  return 'border-dashed border-indigo-400/85 shadow-[0_0_20px_rgba(99,102,241,0.3)]';
});
</script>

<template>
  <div class="absolute inset-0 pointer-events-none flex flex-col items-center justify-between p-3">
    <!-- Top Anti-Spoof Shield Pill -->
    <div
      :class="[
        'inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-[11px] font-bold backdrop-blur-xs border',
        isSpoofBlocked
          ? 'bg-rose-950/90 border-rose-500 text-rose-200 animate-pulse'
          : 'bg-slate-900/80 border-emerald-500/40 text-emerald-300',
      ]"
    >
      <ShieldAlert v-if="isSpoofBlocked" class="w-3.5 h-3.5 text-rose-400 shrink-0" />
      <ShieldCheck v-else class="w-3.5 h-3.5 text-emerald-400 shrink-0" />
      <span>{{ isSpoofBlocked ? t('s_spoof_blocked') : t('l_liveness_shield_active') }}</span>
    </div>

    <!-- Center Face Alignment Oval -->
    <div
      :class="[
        compact ? 'w-36 h-48' : 'w-44 h-56',
        'rounded-full border-2 transition-all duration-200',
        ovalClass,
      ]"
    />

    <!-- Bottom Progress Bar -->
    <div
      :class="[
        compact ? 'w-56' : 'w-72 max-w-full',
        'bg-slate-900/85 backdrop-blur-xs px-3.5 py-2 rounded-2xl border space-y-1.5',
        isSpoofBlocked ? 'border-rose-500/80' : 'border-slate-700',
      ]"
    >
      <div
        :class="[
          'flex items-center justify-between gap-2 text-[11px] font-semibold',
          isSpoofBlocked ? 'text-rose-300' : 'text-emerald-300',
        ]"
      >
        <span class="truncate">{{ instructionText }}</span>
        <span class="font-mono shrink-0">{{ scanProgress }}%</span>
      </div>
      <div class="w-full h-1.5 bg-slate-700 rounded-full overflow-hidden">
        <div
          :class="[
            'h-full transition-all duration-200',
            isSpoofBlocked ? 'bg-rose-500' : 'bg-gradient-to-r from-indigo-500 to-emerald-400',
          ]"
          :style="{ width: `${scanProgress}%` }"
        />
      </div>
    </div>
  </div>
</template>
