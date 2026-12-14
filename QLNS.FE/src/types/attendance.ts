import type { AttendanceStatus } from './enums';

export interface AttendanceDto {
  id: string;
  employeeId: string;
  employeeName: string;
  date: string;
  checkIn?: string;
  checkOut?: string;
  firstCheckIn?: string;
  lastCheckOut?: string;
  regularHours?: number;
  overtimeHours?: number;
  hoursWorked?: number;
  scanCount?: number;
  status: AttendanceStatus;
  faceSnapshotUrl?: string | null;
  similarityScore?: number | null;
}

export interface AddAttendanceDto {
  employeeId: string;
  date: string;
  checkIn?: string;
  checkOut?: string;
  status: AttendanceStatus;
}

export type CameraErrorCode =
  | 'CAMERA_PERMISSION_DENIED'
  | 'CAMERA_NOT_FOUND'
  | 'CAMERA_IN_USE'
  | 'CAMERA_CONNECT_FAILED';

export type LivenessChallengeType = 'STRAIGHT_SCAN';

export interface FaceLivenessDto {
  challengeType: LivenessChallengeType;
  challengePassed: boolean;
  screenSpoofScore: number;
  skinRatio: number;
  moireScore: number;
  glareRatio: number;
  bezelScore: number;
  motionScore: number;
  backgroundMotionRatio: number;
  captureDurationMs: number;
  challengeDescriptor: number[];
}

export interface FaceRegisterDto {
  capturedImageBase64: string;
  faceDescriptor: number[];
  liveness?: FaceLivenessDto;
}

export interface FaceRegisterResultDto {
  hasRegisteredFace: boolean;
  faceImageUrl?: string | null;
}

export interface FaceCheckInDto {
  capturedImageBase64: string;
  capturedFaceDescriptor: number[];
  liveness?: FaceLivenessDto;
}

export interface FaceCheckInResultDto {
  success: boolean;
  actionType: string;
  message: string;
  errorCode?: string | null;
  employeeName: string;
  date: string;
  time: string;
  firstCheckIn?: string | null;
  lastCheckOut?: string | null;
  regularHours?: number;
  overtimeHours?: number;
  hoursWorked?: number;
  scanCount?: number;
  similarityScore?: number;
  snapshotUrl?: string | null;
}
