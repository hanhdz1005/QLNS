using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace QLNS.Core.Dto
{
    public class AttendanceDto
    {
        public Guid Id { get; set; }
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public DateOnly Date { get; set; }
        public TimeSpan? CheckIn { get; set; }
        public TimeSpan? CheckOut { get; set; }
        public decimal? RegularHours { get; set; }
        public decimal? OvertimeHours { get; set; }
        public decimal? HoursWorked { get; set; }
        public int ScanCount { get; set; } = 1;
        public AttendanceStatus Status { get; set; }
        public string? FaceSnapshotUrl { get; set; }
        public decimal? SimilarityScore { get; set; }
    }

    public class AddAttendanceDto
    {
        [Required(ErrorMessage = "EmployeeId is required")]
        public Guid EmployeeId { get; set; }

        [Required(ErrorMessage = "Date is required")]
        public DateOnly Date { get; set; }

        public TimeSpan? CheckIn { get; set; }
        public TimeSpan? CheckOut { get; set; }

        [Required(ErrorMessage = "Status is required")]
        public AttendanceStatus Status { get; set; }
    }

    public class FaceLivenessDto
    {
        public string ChallengeType { get; set; } = string.Empty;
        public bool ChallengePassed { get; set; }
        public double ScreenSpoofScore { get; set; }
        public double SkinRatio { get; set; }
        public double MoireScore { get; set; }
        public double GlareRatio { get; set; }
        public double BezelScore { get; set; }
        public double MotionScore { get; set; }
        public double BackgroundMotionRatio { get; set; }
        public int CaptureDurationMs { get; set; }
        public List<double> ChallengeDescriptor { get; set; } = new();
    }

    public class FaceRegisterDto
    {
        public string CapturedImageBase64 { get; set; } = string.Empty;
        public List<double> FaceDescriptor { get; set; } = new();
        public FaceLivenessDto? Liveness { get; set; }
    }

    public class FaceCheckInDto
    {
        public string CapturedImageBase64 { get; set; } = string.Empty;
        public List<double> CapturedFaceDescriptor { get; set; } = new();
        public FaceLivenessDto? Liveness { get; set; }
    }

    public class FaceCheckInResultDto
    {
        public bool Success { get; set; } = true;
        public string ActionType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? ErrorCode { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public DateOnly Date { get; set; }
        public TimeSpan Time { get; set; }
        public TimeSpan? FirstCheckIn { get; set; }
        public TimeSpan? LastCheckOut { get; set; }
        public decimal? RegularHours { get; set; }
        public decimal? OvertimeHours { get; set; }
        public decimal? HoursWorked { get; set; }
        public int ScanCount { get; set; } = 1;
        public decimal? SimilarityScore { get; set; }
        public string? SnapshotUrl { get; set; }
    }

    public class CameraErrorReportDto
    {
        public string ErrorCode { get; set; } = "CAMERA_CONNECT_FAILED";
        public string? ErrorDetail { get; set; }
    }
}
