import { ref, onUnmounted, type Ref } from 'vue';
import {
  extractFaceFromVideo,
  ensureFaceModelsLoaded,
  areFaceModelsReady,
  calculateDescriptorDistance,
  type FaceExtractionResult,
} from '@/utils/faceAnalyzer';
import type { FaceLivenessDto } from '@/types';

export type ScanState =
  | 'idle'
  | 'loading_models'
  | 'scanning'
  | 'locking'
  | 'verifying'
  | 'cooldown'
  | 'spoof_blocked'
  | 'error';

export function useRealtimeFaceScan(
  videoRef: Ref<HTMLVideoElement | null>,
  isCameraConnected: Ref<boolean>,
  onFaceLocked: (extraction: FaceExtractionResult, liveness: FaceLivenessDto) => Promise<boolean>,
  options?: {
    requiredStableFrames?: number;
    intervalMs?: number;
    cooldownTotalSeconds?: number;
  }
) {
  const requiredFrames = options?.requiredStableFrames ?? 3;
  const intervalMs = options?.intervalMs ?? 300;
  const cooldownTotal = options?.cooldownTotalSeconds ?? 8;

  const autoScanEnabled = ref(true);
  const scanState = ref<ScanState>('idle');
  const scanProgress = ref(0);
  const cooldownSeconds = ref(0);
  const spoofErrorCode = ref<string | null>(null);

  let scanTimer: ReturnType<typeof setInterval> | null = null;
  let cooldownTimer: ReturnType<typeof setInterval> | null = null;
  let isProcessing = false;
  let isTicking = false;

  let stableCount = 0;
  let spoofStreak = 0;
  let prevDescriptor: number[] = [];
  let sessionStartMs = 0;

  let worstSpoofScore = 0;
  let minSkinRatio = 1;
  let worstMoireScore = 0;
  let worstGlareRatio = 0;
  let worstBezelScore = 0;

  const resetSessionTrackers = () => {
    stableCount = 0;
    prevDescriptor = [];
    sessionStartMs = 0;
    worstSpoofScore = 0;
    minSkinRatio = 1;
    worstMoireScore = 0;
    worstGlareRatio = 0;
    worstBezelScore = 0;
    scanProgress.value = 0;
  };

  const clearTimers = () => {
    if (scanTimer) {
      clearInterval(scanTimer);
      scanTimer = null;
    }
    if (cooldownTimer) {
      clearInterval(cooldownTimer);
      cooldownTimer = null;
    }
  };

  const startCooldown = (seconds = cooldownTotal) => {
    if (cooldownTimer) clearInterval(cooldownTimer);
    scanState.value = 'cooldown';
    cooldownSeconds.value = seconds;
    scanProgress.value = 100;

    cooldownTimer = setInterval(() => {
      cooldownSeconds.value -= 1;
      if (cooldownSeconds.value <= 0) {
        if (cooldownTimer) clearInterval(cooldownTimer);
        cooldownTimer = null;
        resetProgress();
      }
    }, 1000);
  };

  const resetProgress = () => {
    if (cooldownTimer) {
      clearInterval(cooldownTimer);
      cooldownTimer = null;
    }
    cooldownSeconds.value = 0;
    spoofStreak = 0;
    spoofErrorCode.value = null;
    resetSessionTrackers();
    scanState.value = isCameraConnected.value && autoScanEnabled.value ? 'scanning' : 'idle';
  };

  const tickScan = async () => {
    if (
      !autoScanEnabled.value ||
      !isCameraConnected.value ||
      !videoRef.value ||
      isProcessing ||
      isTicking ||
      scanState.value === 'cooldown'
    ) {
      return;
    }

    if (videoRef.value.readyState < 2) return;

    isTicking = true;
    try {
      if (!areFaceModelsReady()) {
        scanState.value = 'loading_models';
        await ensureFaceModelsLoaded();
      }

      const extracted = await extractFaceFromVideo(videoRef.value);

      if (extracted.errorCode === 'FACE_MULTIPLE_DETECTED') {
        spoofErrorCode.value = 'FACE_MULTIPLE_DETECTED';
        resetSessionTrackers();
        scanState.value = 'scanning';
        return;
      }

      // Không phát hiện khuôn mặt người thật trong khung hình -> giữ nguyên 0%
      if (!extracted.valid || extracted.descriptor.length === 0 || !extracted.spoofMetrics) {
        if (spoofErrorCode.value === 'FACE_MULTIPLE_DETECTED') {
          spoofErrorCode.value = null;
        }
        resetSessionTrackers();
        scanState.value = 'scanning';
        return;
      }

      const metrics = extracted.spoofMetrics;

      // Chặn giả mạo màn hình điện thoại thụ động
      if (metrics.isLikelyPhoneScreen) {
        spoofStreak += 1;
        if (spoofStreak >= 3) {
          spoofErrorCode.value = 'FACE_SPOOF_PHONE_SCREEN';
          scanState.value = 'spoof_blocked';
          resetSessionTrackers();
        }
        return;
      }

      spoofStreak = 0;
      if (
        scanState.value === 'spoof_blocked' ||
        spoofErrorCode.value === 'FACE_MULTIPLE_DETECTED'
      ) {
        spoofErrorCode.value = null;
        scanState.value = 'scanning';
      }

      // So sánh tính nhất quán giữa 2 frame liên tiếp của cùng 1 khuôn mặt (ResNet-34)
      const dist =
        prevDescriptor.length > 0
          ? calculateDescriptorDistance(prevDescriptor, extracted.descriptor)
          : 0;
      prevDescriptor = extracted.descriptor;

      if (dist <= 0.42) {
        if (stableCount === 0) {
          sessionStartMs = Date.now();
          worstSpoofScore = 0;
          minSkinRatio = 1;
          worstMoireScore = 0;
          worstGlareRatio = 0;
          worstBezelScore = 0;
        }
        stableCount += 1;
        worstSpoofScore = Math.max(worstSpoofScore, metrics.screenSpoofScore);
        minSkinRatio = Math.min(minSkinRatio, metrics.skinRatio);
        worstMoireScore = Math.max(worstMoireScore, metrics.moireScore);
        worstGlareRatio = Math.max(worstGlareRatio, metrics.glareRatio);
        worstBezelScore = Math.max(worstBezelScore, metrics.bezelScore);
        scanState.value = 'locking';
      } else {
        stableCount = 1;
        sessionStartMs = Date.now();
        scanState.value = 'scanning';
      }

      scanProgress.value = Math.min(100, Math.round((stableCount / requiredFrames) * 100));

      if (stableCount >= requiredFrames) {
        const livenessPayload: FaceLivenessDto = {
          challengeType: 'STRAIGHT_SCAN',
          challengePassed: true,
          screenSpoofScore: Number(worstSpoofScore.toFixed(2)),
          skinRatio: Number(minSkinRatio.toFixed(4)),
          moireScore: Number(worstMoireScore.toFixed(2)),
          glareRatio: Number(worstGlareRatio.toFixed(4)),
          bezelScore: Number(worstBezelScore.toFixed(2)),
          motionScore: 0,
          backgroundMotionRatio: 0,
          captureDurationMs: Math.max(350, Date.now() - sessionStartMs),
          challengeDescriptor: extracted.descriptor,
        };

        isProcessing = true;
        scanState.value = 'verifying';
        scanProgress.value = 100;
        stableCount = 0;

        try {
          const succeeded = await onFaceLocked(extracted, livenessPayload);
          if (succeeded) {
            startCooldown(cooldownTotal);
          } else {
            startCooldown(2);
          }
        } finally {
          isProcessing = false;
        }
      }
    } catch {
      scanState.value = 'scanning';
    } finally {
      isTicking = false;
    }
  };

  const startAutoScanLoop = () => {
    if (scanTimer) clearInterval(scanTimer);
    resetProgress();
    void ensureFaceModelsLoaded();
    scanTimer = setInterval(() => {
      void tickScan();
    }, intervalMs);
  };

  const stopAutoScanLoop = () => {
    clearTimers();
    scanState.value = 'idle';
    scanProgress.value = 0;
  };

  onUnmounted(() => {
    clearTimers();
  });

  return {
    autoScanEnabled,
    scanState,
    scanProgress,
    cooldownSeconds,
    spoofErrorCode,
    startAutoScanLoop,
    stopAutoScanLoop,
    resetProgress,
  };
}
