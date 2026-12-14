using QLNS.Core.Dto;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace QLNS.Core.Common
{
    public static class FaceRecognitionHelper
    {
        // Ngưỡng khoảng cách Euclidean tối đa cho phép xác thực cùng 1 khuôn mặt (chuẩn ResNet-34 128-dim face-api)
        public const double MaxEuclideanDistanceThreshold = 0.55;

        // Ngưỡng chống giả mạo bằng ảnh chụp / màn hình điện thoại (Anti-Spoofing)
        public const double MaxAllowedScreenSpoofScore = 68.0;
        public const double MinAllowedSkinRatio = 0.12;
        public const double MaxAllowedGlareRatio = 0.30;
        public const double MaxAllowedBezelScore = 72.0;
        public const double MaxAllowedBackgroundMotionRatio = 1.45;
        public const double MinPoseChangeDistance = 0.045;
        public const double MaxPoseChangeDistance = 0.85;
        public const int MinLivenessDurationMs = 600;
        public const int MaxLivenessDurationMs = 45000;

        private static readonly ConcurrentDictionary<string, string> LastImageHashByUser = new(StringComparer.OrdinalIgnoreCase);

        public static bool IsValidDescriptor(List<double>? descriptor)
        {
            if (descriptor == null || descriptor.Count < 64)
                return false;

            bool hasNonZero = false;
            foreach (var val in descriptor)
            {
                if (double.IsNaN(val) || double.IsInfinity(val))
                    return false;
                if (Math.Abs(val) > 1e-6)
                    hasNonZero = true;
            }

            return hasNonZero;
        }

        public static string SerializeDescriptor(List<double> descriptor)
        {
            return JsonSerializer.Serialize(descriptor);
        }

        public static List<double>? DeserializeDescriptor(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            try
            {
                return JsonSerializer.Deserialize<List<double>>(json);
            }
            catch
            {
                return null;
            }
        }

        public static double CalculateEuclideanDistance(List<double> descA, List<double> descB)
        {
            if (descA.Count != descB.Count || descA.Count == 0)
                return 999.0;

            double sumSquares = 0.0;
            for (int i = 0; i < descA.Count; i++)
            {
                double diff = descA[i] - descB[i];
                sumSquares += diff * diff;
            }

            return Math.Sqrt(sumSquares);
        }

        public static (bool IsMatch, double Distance, decimal SimilarityPercent) VerifyFaceMatch(
            List<double> storedDescriptor,
            List<double> capturedDescriptor)
        {
            double distance = CalculateEuclideanDistance(storedDescriptor, capturedDescriptor);
            if (distance >= 999.0)
                return (false, 999.0, 0m);

            bool isMatch = distance <= MaxEuclideanDistanceThreshold;
            double rawSimilarity = Math.Max(0.0, (1.0 - (distance / 1.0)) * 100.0);
            decimal similarityPercent = Math.Round((decimal)Math.Min(99.9, rawSimilarity), 2);

            return (isMatch, Math.Round(distance, 4), similarityPercent);
        }

        /// <summary>
        /// Xác thực quét khuôn mặt trực tiếp & chống giả mạo bằng màn hình điện thoại (không yêu cầu quay đầu)
        /// </summary>
        public static (bool IsLive, string? ErrorCode, string Message) VerifyLiveness(
            FaceLivenessDto? liveness,
            List<double> frontDescriptor,
            string? capturedImageBase64,
            string userIdentifier)
        {
            if (liveness == null || !liveness.ChallengePassed)
            {
                return (
                    false,
                    "FACE_LIVENESS_FAILED",
                    "Chưa hoàn tất quá trình quét khuôn mặt ổn định trước camera. Vui lòng nhìn thẳng vào khung ngắm."
                );
            }

            if (liveness.CaptureDurationMs < 250 || liveness.CaptureDurationMs > MaxLivenessDurationMs)
            {
                return (
                    false,
                    "FACE_LIVENESS_FAILED",
                    "Phiên quét khuôn mặt không hợp lệ hoặc bị gián đoạn. Vui lòng quét lại trực tiếp trước camera."
                );
            }

            // 1. Chặn ảnh từ màn hình điện thoại (viền màn hình, phản xạ lóa, moiré, thiếu sắc tố da thật)
            if (liveness.ScreenSpoofScore >= MaxAllowedScreenSpoofScore
                || liveness.BezelScore >= MaxAllowedBezelScore
                || liveness.GlareRatio >= MaxAllowedGlareRatio
                || liveness.SkinRatio < MinAllowedSkinRatio)
            {
                return (
                    false,
                    "FACE_SPOOF_PHONE_SCREEN",
                    "Phát hiện nghi vấn sử dụng ảnh chụp hoặc màn hình điện thoại! Không cho phép chấm công qua màn hình."
                );
            }

            // 2. Chặn tấn công phát lại (Replay Attack) gửi trùng chính xác ảnh cũ
            if (!string.IsNullOrWhiteSpace(capturedImageBase64) && !string.IsNullOrWhiteSpace(userIdentifier))
            {
                var imageHash = ComputeSha256(capturedImageBase64);
                if (LastImageHashByUser.TryGetValue(userIdentifier, out var prevHash)
                    && string.Equals(prevHash, imageHash, StringComparison.Ordinal))
                {
                    return (
                        false,
                        "FACE_SPOOF_PHONE_SCREEN",
                        "Ảnh khuôn mặt bị trùng lặp với lượt gửi trước (Replay Attack). Vui lòng quét trực tiếp từ camera."
                    );
                }
                LastImageHashByUser[userIdentifier] = imageHash;
            }

            return (true, null, string.Empty);
        }

        private static string ComputeSha256(string input)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes);
        }

        public static async Task<string?> SaveBase64ImageAsync(string? base64Data, string subFolder, string filePrefix)
        {
            if (string.IsNullOrWhiteSpace(base64Data))
                return null;

            try
            {
                var cleanBase64 = base64Data;
                var commaIndex = base64Data.IndexOf(',');
                if (commaIndex >= 0)
                {
                    cleanBase64 = base64Data.Substring(commaIndex + 1);
                }

                byte[] imageBytes = Convert.FromBase64String(cleanBase64);
                if (imageBytes.Length == 0)
                    return null;

                var rootFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", subFolder);
                if (!Directory.Exists(rootFolder))
                {
                    Directory.CreateDirectory(rootFolder);
                }

                var fileName = $"{filePrefix}_{DateTime.UtcNow:yyyyMMddHHmmss}.jpg";
                var fullPath = Path.Combine(rootFolder, fileName);
                await File.WriteAllBytesAsync(fullPath, imageBytes);

                return $"/uploads/{subFolder}/{fileName}";
            }
            catch
            {
                return null;
            }
        }
    }
}
