import * as faceapi from '@vladmandic/face-api';
import { analyzeAntiSpoofing, type SpoofFrameMetrics } from './faceSpoofDetector';

export interface FaceExtractionResult {
  valid: boolean;
  errorCode?: 'FACE_NOT_DETECTED' | 'FACE_MULTIPLE_DETECTED';
  imageBase64: string;
  descriptor: number[];
  spoofMetrics?: SpoofFrameMetrics;
}

const MODEL_BASE_URL = '/models';
let modelLoadPromise: Promise<void> | null = null;
let modelsReady = false;

/**
 * Tải 1 lần duy nhất các mô hình neural từ local `/models`:
 * - TinyFaceDetector (phát hiện khuôn mặt người thật, bỏ qua khung hình trống)
 * - FaceLandmark68TinyNet (căn chỉnh 68 điểm mốc khuôn mặt)
 * - FaceRecognitionNet (ResNet-34 trích xuất vector đặc trưng 128 chiều chuẩn xác)
 */
export async function ensureFaceModelsLoaded(): Promise<void> {
  if (modelsReady) return;
  if (!modelLoadPromise) {
    modelLoadPromise = (async () => {
      await Promise.all([
        faceapi.nets.tinyFaceDetector.loadFromUri(MODEL_BASE_URL),
        faceapi.nets.faceLandmark68TinyNet.loadFromUri(MODEL_BASE_URL),
        faceapi.nets.faceRecognitionNet.loadFromUri(MODEL_BASE_URL),
      ]);
      modelsReady = true;
    })().catch((err) => {
      modelLoadPromise = null;
      throw err;
    });
  }
  await modelLoadPromise;
}

export function areFaceModelsReady(): boolean {
  return modelsReady;
}

let snapshotCanvas: HTMLCanvasElement | null = null;
let snapshotCtx: CanvasRenderingContext2D | null = null;

function captureSnapshotBase64(videoEl: HTMLVideoElement): string {
  const width = videoEl.videoWidth || 640;
  const height = videoEl.videoHeight || 480;
  if (!snapshotCanvas) {
    snapshotCanvas = document.createElement('canvas');
    snapshotCanvas.width = 480;
    snapshotCanvas.height = 360;
    snapshotCtx = snapshotCanvas.getContext('2d');
  }
  if (!snapshotCtx) return '';
  snapshotCtx.drawImage(videoEl, 0, 0, width, height, 0, 0, 480, 360);
  return snapshotCanvas.toDataURL('image/jpeg', 0.85);
}

/**
 * Phát hiện khuôn mặt thật bằng AI (TinyFaceDetector + 68 Landmarks)
 * và trích xuất vector sinh trắc học 128 chiều (ResNet-34) từ Video Stream.
 */
export async function extractFaceFromVideo(
  videoEl: HTMLVideoElement
): Promise<FaceExtractionResult> {
  if (videoEl.readyState < 2 || videoEl.videoWidth === 0 || videoEl.videoHeight === 0) {
    return {
      valid: false,
      errorCode: 'FACE_NOT_DETECTED',
      imageBase64: '',
      descriptor: [],
    };
  }

  await ensureFaceModelsLoaded();

  const detectorOptions = new faceapi.TinyFaceDetectorOptions({
    inputSize: 320,
    scoreThreshold: 0.5,
  });

  const detections = await faceapi
    .detectAllFaces(videoEl, detectorOptions)
    .withFaceLandmarks(true)
    .withFaceDescriptors();

  if (detections.length === 0) {
    return {
      valid: false,
      errorCode: 'FACE_NOT_DETECTED',
      imageBase64: '',
      descriptor: [],
    };
  }

  if (detections.length > 1) {
    return {
      valid: false,
      errorCode: 'FACE_MULTIPLE_DETECTED',
      imageBase64: '',
      descriptor: [],
    };
  }

  const detection = detections[0]!;
  const box = detection.detection.box;

  // Đảm bảo khuôn mặt đủ rõ nét trong khung ngắm (không quá nhỏ/quá xa)
  if (box.width < videoEl.videoWidth * 0.14 || box.height < videoEl.videoHeight * 0.16) {
    return {
      valid: false,
      errorCode: 'FACE_NOT_DETECTED',
      imageBase64: '',
      descriptor: [],
    };
  }

  const spoofMetrics = analyzeAntiSpoofing(videoEl, {
    x: box.x,
    y: box.y,
    width: box.width,
    height: box.height,
    videoWidth: videoEl.videoWidth,
    videoHeight: videoEl.videoHeight,
  });

  const imageBase64 = captureSnapshotBase64(videoEl);
  const descriptor = Array.from(detection.descriptor).map((v) => Number(v.toFixed(6)));

  return {
    valid: true,
    imageBase64,
    descriptor,
    spoofMetrics,
  };
}

export function calculateDescriptorDistance(descA: number[], descB: number[]): number {
  if (descA.length === 0 || descA.length !== descB.length) return 999;
  let sumSq = 0;
  for (let i = 0; i < descA.length; i++) {
    const diff = (descA[i] ?? 0) - (descB[i] ?? 0);
    sumSq += diff * diff;
  }
  return Math.sqrt(sumSq);
}

export function getFaceErrorLocaleKey(
  code: string | null,
  fallbackKey: 'e_camera_connect_failed' | 'e_face_register_failed' = 'e_camera_connect_failed'
) {
  switch (code) {
    case 'CAMERA_PERMISSION_DENIED':
      return 'e_camera_permission_denied' as const;
    case 'CAMERA_NOT_FOUND':
      return 'e_camera_not_found' as const;
    case 'CAMERA_IN_USE':
      return 'e_camera_in_use' as const;
    case 'CAMERA_CONNECT_FAILED':
      return 'e_camera_connect_failed' as const;
    case 'FACE_NOT_DETECTED':
      return 'e_face_not_detected' as const;
    case 'FACE_MULTIPLE_DETECTED':
      return 'e_face_multiple_detected' as const;
    case 'FACE_NOT_REGISTERED':
      return 'e_face_not_registered' as const;
    case 'FACE_MISMATCH':
      return 'e_face_mismatch' as const;
    case 'EMPLOYEE_NOT_FOUND':
      return 'e_employee_not_found' as const;
    case 'FACE_SPOOF_PHONE_SCREEN':
      return 'e_face_spoof_phone_screen' as const;
    case 'FACE_LIVENESS_FAILED':
      return 'e_face_liveness_failed' as const;
    default:
      return fallbackKey;
  }
}
