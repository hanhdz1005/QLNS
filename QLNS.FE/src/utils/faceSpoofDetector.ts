export interface DetectedFaceBox {
  x: number;
  y: number;
  width: number;
  height: number;
  videoWidth: number;
  videoHeight: number;
}

export interface SpoofFrameMetrics {
  screenSpoofScore: number;
  skinRatio: number;
  moireScore: number;
  glareRatio: number;
  bezelScore: number;
  isLikelyPhoneScreen: boolean;
}

const SAMPLE_W = 128;
const SAMPLE_H = 96;

let spoofCanvas: HTMLCanvasElement | null = null;
let spoofCtx: CanvasRenderingContext2D | null = null;

function getSpoofContext(): CanvasRenderingContext2D | null {
  if (!spoofCanvas) {
    spoofCanvas = document.createElement('canvas');
    spoofCanvas.width = SAMPLE_W;
    spoofCanvas.height = SAMPLE_H;
    spoofCtx = spoofCanvas.getContext('2d', { willReadFrequently: true });
  }
  return spoofCtx;
}

function clamp(val: number, min: number, max: number): number {
  return Math.max(min, Math.min(max, val));
}

function isSkinPixel(r: number, g: number, b: number, lum: number): boolean {
  const cb = 128 - 0.168736 * r - 0.331264 * g + 0.5 * b;
  const cr = 128 + 0.5 * r - 0.418688 * g - 0.081312 * b;
  return lum > 25 && lum < 250 && cb >= 70 && cb <= 138 && cr >= 125 && cr <= 185;
}

/**
 * Passive screen anti-spoofing analyzer operating on the actual neural-detected face bounding box.
 * Detects rectangular phone bezels, glossy specular glare, LCD blue cast, and pixel-grid moiré
 * without falsely rejecting real human faces under varied lighting.
 */
export function analyzeAntiSpoofing(
  videoEl: HTMLVideoElement,
  faceBox?: DetectedFaceBox
): SpoofFrameMetrics {
  const ctx = getSpoofContext();
  if (!ctx) {
    return {
      screenSpoofScore: 0,
      skinRatio: 0.5,
      moireScore: 0,
      glareRatio: 0,
      bezelScore: 0,
      isLikelyPhoneScreen: false,
    };
  }

  ctx.drawImage(videoEl, 0, 0, SAMPLE_W, SAMPLE_H);
  const rgba = ctx.getImageData(0, 0, SAMPLE_W, SAMPLE_H).data;
  const lumaGrid = new Uint8Array(SAMPLE_W * SAMPLE_H);

  // Map detected face box into 128x96 canvas space (fallback to centered box)
  const scaleX = SAMPLE_W / Math.max(1, faceBox?.videoWidth || videoEl.videoWidth || 640);
  const scaleY = SAMPLE_H / Math.max(1, faceBox?.videoHeight || videoEl.videoHeight || 480);

  const bx1 = faceBox ? Math.max(0, Math.floor(faceBox.x * scaleX)) : Math.floor(SAMPLE_W * 0.28);
  const by1 = faceBox ? Math.max(0, Math.floor(faceBox.y * scaleY)) : Math.floor(SAMPLE_H * 0.18);
  const bx2 = faceBox
    ? Math.min(SAMPLE_W - 1, Math.ceil((faceBox.x + faceBox.width) * scaleX))
    : Math.ceil(SAMPLE_W * 0.72);
  const by2 = faceBox
    ? Math.min(SAMPLE_H - 1, Math.ceil((faceBox.y + faceBox.height) * scaleY))
    : Math.ceil(SAMPLE_H * 0.82);

  let boxPixels = 0;
  let skinPixels = 0;
  let glarePixels = 0;
  let blueCastPixels = 0;

  for (let y = 0; y < SAMPLE_H; y++) {
    for (let x = 0; x < SAMPLE_W; x++) {
      const idx = y * SAMPLE_W + x;
      const p = idx * 4;
      const r = rgba[p] ?? 0;
      const g = rgba[p + 1] ?? 0;
      const b = rgba[p + 2] ?? 0;

      const lum = Math.round(0.299 * r + 0.587 * g + 0.114 * b);
      lumaGrid[idx] = lum;

      if (x < bx1 || x > bx2 || y < by1 || y > by2) continue;
      boxPixels++;

      if (isSkinPixel(r, g, b, lum)) {
        skinPixels++;
      }

      const maxC = Math.max(r, g, b);
      const minC = Math.min(r, g, b);
      if (lum > 242 && maxC - minC < 18) {
        glarePixels++;
      }
      if (b > r * 1.22 && b > 95) {
        blueCastPixels++;
      }
    }
  }

  const safePixels = Math.max(1, boxPixels);
  const skinRatio = Number((skinPixels / safePixels).toFixed(4));
  const glareRatio = Number((glarePixels / safePixels).toFixed(4));
  const blueCastRatio = blueCastPixels / safePixels;

  const bezelScore = detectPhoneBezelScore(lumaGrid);
  const moireScore = detectMoireScore(lumaGrid, bx1, by1, bx2, by2);
  const glareScore = clamp((glareRatio / 0.3) * 100, 0, 100);
  const blueCastScore = clamp((blueCastRatio / 0.38) * 100, 0, 100);

  const screenSpoofScore = Number(
    clamp(
      bezelScore * 0.44 + moireScore * 0.2 + glareScore * 0.24 + blueCastScore * 0.12,
      0,
      100
    ).toFixed(2)
  );

  const isLikelyPhoneScreen =
    screenSpoofScore >= 68 || bezelScore >= 72 || glareRatio >= 0.3;

  return {
    screenSpoofScore,
    skinRatio,
    moireScore,
    glareRatio,
    bezelScore,
    isLikelyPhoneScreen,
  };
}

function detectPhoneBezelScore(luma: Uint8Array): number {
  let maxVertRun = 0;
  for (let x = 6; x < SAMPLE_W - 6; x++) {
    let run = 0;
    for (let y = 10; y < SAMPLE_H - 10; y++) {
      const left = luma[y * SAMPLE_W + (x - 2)] ?? 0;
      const right = luma[y * SAMPLE_W + (x + 2)] ?? 0;
      const diff = Math.abs(right - left);
      const hasDarkBrightBorder =
        diff > 45 && Math.min(left, right) < 68 && Math.max(left, right) > 135;

      if (hasDarkBrightBorder) {
        run++;
        if (run > maxVertRun) maxVertRun = run;
      } else {
        run = Math.max(0, run - 1);
      }
    }
  }

  let maxHorizRun = 0;
  for (let y = 6; y < SAMPLE_H - 6; y++) {
    let run = 0;
    for (let x = 10; x < SAMPLE_W - 10; x++) {
      const top = luma[(y - 2) * SAMPLE_W + x] ?? 0;
      const bottom = luma[(y + 2) * SAMPLE_W + x] ?? 0;
      const diff = Math.abs(bottom - top);
      const hasDarkBrightBorder =
        diff > 45 && Math.min(top, bottom) < 68 && Math.max(top, bottom) > 135;

      if (hasDarkBrightBorder) {
        run++;
        if (run > maxHorizRun) maxHorizRun = run;
      } else {
        run = Math.max(0, run - 1);
      }
    }
  }

  const vertRatio = maxVertRun / (SAMPLE_H - 20);
  const horizRatio = maxHorizRun / (SAMPLE_W - 20);
  const vertScore = clamp(((vertRatio - 0.32) / 0.42) * 100, 0, 100);
  const horizScore = clamp(((horizRatio - 0.28) / 0.42) * 100, 0, 100);

  // Must exhibit BOTH strong vertical AND horizontal straight dark-to-bright borders (rectangular phone screen)
  return Number(
    clamp(
      vertScore * 0.35 + horizScore * 0.35 + Math.min(vertScore, horizScore) * 0.65,
      0,
      100
    ).toFixed(2)
  );
}

function detectMoireScore(
  luma: Uint8Array,
  bx1: number,
  by1: number,
  bx2: number,
  by2: number
): number {
  let samples = 0;
  let highFreqHits = 0;

  const yStart = Math.max(2, by1 + 2);
  const yEnd = Math.min(SAMPLE_H - 3, by2 - 2);
  const xStart = Math.max(2, bx1 + 2);
  const xEnd = Math.min(SAMPLE_W - 3, bx2 - 2);

  for (let y = yStart; y <= yEnd; y++) {
    for (let x = xStart; x <= xEnd; x++) {
      samples++;
      const idx = y * SAMPLE_W + x;
      const c = luma[idx] ?? 0;
      const l = luma[idx - 1] ?? c;
      const r = luma[idx + 1] ?? c;
      const u = luma[idx - SAMPLE_W] ?? c;
      const d = luma[idx + SAMPLE_W] ?? c;

      const d2x = Math.abs(l - 2 * c + r);
      const d2y = Math.abs(u - 2 * c + d);
      const alternatingX = (l - c) * (r - c) > 0;
      const alternatingY = (u - c) * (d - c) > 0;

      if ((alternatingX && d2x >= 20) || (alternatingY && d2y >= 20)) {
        highFreqHits++;
      }
    }
  }

  const ratio = highFreqHits / Math.max(1, samples);
  return Number(clamp((ratio / 0.3) * 100, 0, 100).toFixed(2));
}
