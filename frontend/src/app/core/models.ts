export interface UserDto {
  id: string;
  email: string;
  fullName: string;
  role: 'Patient' | 'Doctor' | 'Admin';
  doctorProfileId: string | null;
  patientProfileId: string | null;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresInSeconds: number;
  user: UserDto;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
}

export interface DoctorDto {
  id: string;
  fullName: string;
  specialty: string;
  bio: string | null;
  slotMinutes: number;
  isActive: boolean;
}

export interface AvailabilityBlockDto {
  dayOfWeek: number;
  startTime: string;
  endTime: string;
}

export interface SlotDto {
  startUtc: string;
  durationMinutes: number;
}

export type AppointmentStatus = 'Pending' | 'Confirmed' | 'Completed' | 'Cancelled' | 'NoShow';

export interface AppointmentDto {
  id: string;
  patientProfileId: string;
  patientName: string;
  patientCode: string;
  doctorProfileId: string;
  doctorName: string;
  specialty: string;
  scheduledStartUtc: string;
  durationMinutes: number;
  status: AppointmentStatus;
  reason: string;
  cancellationReason: string | null;
  rescheduledFromUtc: string | null;
}

export interface VitalsDto {
  bpSystolic: number | null;
  bpDiastolic: number | null;
  heartRate: number | null;
  weightKg: number | null;
  spO2: number | null;
}

export interface RecordEntryDto {
  id: string;
  patientProfileId: string;
  title: string;
  notes: string;
  diagnosis: string | null;
  vitals: VitalsDto;
  doctorName: string;
  specialty: string;
  occurredAtUtc: string;
}

export interface PrescriptionItemDto {
  drugName: string;
  dose: string;
  frequency: string;
  durationDays: number | null;
  instructions: string | null;
}

export interface PrescriptionDto {
  id: string;
  patientProfileId: string;
  patientName: string;
  doctorName: string;
  status: 'Draft' | 'Signed';
  signedAtUtc: string | null;
  createdAtUtc: string;
  items: PrescriptionItemDto[];
}

export interface PatientSummaryDto {
  id: string;
  patientCode: string;
  fullName: string;
  dateOfBirth: string;
  bloodType: string | null;
  allergiesNote: string | null;
  phone: string | null;
  isActive: boolean;
  lastVisitUtc: string | null;
}

export interface PatientDetailDto extends Omit<PatientSummaryDto, 'lastVisitUtc'> {
  email: string;
}

export interface NotificationDto {
  id: string;
  type: string;
  titleEn: string;
  titleEs: string;
  bodyEn: string;
  bodyEs: string;
  isRead: boolean;
  relatedAppointmentId: string | null;
  createdAtUtc: string;
}

export interface DoctorDashboardDto {
  appointmentsToday: number;
  confirmedToday: number;
  pendingToday: number;
  cancelledToday: number;
  patientsThisWeek: number;
  prescriptionsToSign: number;
  todaySchedule: AppointmentDto[];
}

export interface PatientDashboardDto {
  nextAppointment: AppointmentDto | null;
  recent: AppointmentDto[];
  activePrescriptions: number;
}

export interface AdminDashboardDto {
  appointmentsToday: number;
  pendingConfirmation: number;
  activeDoctors: number;
  activePatients: number;
  todayAll: AppointmentDto[];
}

export interface AuditEntryDto {
  id: number;
  userId: string;
  userName: string;
  userRole: string;
  action: string;
  resourceType: string;
  resourceId: string;
  patientProfileId: string | null;
  patientName: string | null;
  ipAddress: string | null;
  occurredAtUtc: string;
}
