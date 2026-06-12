import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { API_URL } from './config';
import {
  AdminDashboardDto, AppointmentDto, AuditEntryDto, AvailabilityBlockDto, DoctorDashboardDto,
  DoctorDto, NotificationDto, PagedResult, PatientDashboardDto, PatientDetailDto,
  PatientSummaryDto, PrescriptionDto, PrescriptionItemDto, RecordEntryDto, SlotDto, VitalsDto
} from './models';

function toParams(obj: Record<string, unknown>): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(obj)) {
    if (value !== undefined && value !== null && value !== '') params = params.set(key, String(value));
  }
  return params;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  // Doctors & slots
  getDoctors() {
    return this.http.get<DoctorDto[]>(`${API_URL}/doctors`);
  }

  getSlots(doctorId: string, fromUtc: string, toUtc: string) {
    return this.http.get<SlotDto[]>(`${API_URL}/doctors/${doctorId}/slots`, { params: { from: fromUtc, to: toUtc } });
  }

  getAvailability(doctorId: string) {
    return this.http.get<AvailabilityBlockDto[]>(`${API_URL}/doctors/${doctorId}/availability`);
  }

  setAvailability(doctorId: string, blocks: AvailabilityBlockDto[]) {
    return this.http.put<void>(`${API_URL}/doctors/${doctorId}/availability`, { blocks });
  }

  // Appointments
  bookAppointment(body: { doctorProfileId: string; startUtc: string; reason: string; patientProfileId?: string }) {
    return this.http.post<AppointmentDto>(`${API_URL}/appointments`, body);
  }

  getAppointments(filters: { fromUtc?: string; toUtc?: string; status?: string; doctorProfileId?: string; page?: number; pageSize?: number }) {
    return this.http.get<PagedResult<AppointmentDto>>(`${API_URL}/appointments`, { params: toParams(filters) });
  }

  confirmAppointment(id: string) {
    return this.http.patch<AppointmentDto>(`${API_URL}/appointments/${id}/confirm`, {});
  }

  completeAppointment(id: string) {
    return this.http.patch<AppointmentDto>(`${API_URL}/appointments/${id}/complete`, {});
  }

  cancelAppointment(id: string, reason: string) {
    return this.http.patch<AppointmentDto>(`${API_URL}/appointments/${id}/cancel`, { reason });
  }

  markNoShow(id: string) {
    return this.http.patch<AppointmentDto>(`${API_URL}/appointments/${id}/no-show`, {});
  }

  rescheduleAppointment(id: string, newStartUtc: string) {
    return this.http.patch<AppointmentDto>(`${API_URL}/appointments/${id}/reschedule`, { newStartUtc });
  }

  // Patients & clinical
  searchPatients(filters: { search?: string; page?: number; pageSize?: number }) {
    return this.http.get<PagedResult<PatientSummaryDto>>(`${API_URL}/patients`, { params: toParams(filters) });
  }

  getPatient(id: string) {
    return this.http.get<PatientDetailDto>(`${API_URL}/patients/${id}`);
  }

  getRecords(patientId: string) {
    return this.http.get<RecordEntryDto[]>(`${API_URL}/patients/${patientId}/records`);
  }

  createRecord(patientId: string, body: {
    title: string; notes: string; diagnosis?: string; vitals?: Partial<VitalsDto>; appointmentId?: string;
  }) {
    return this.http.post<RecordEntryDto>(`${API_URL}/patients/${patientId}/records`, body);
  }

  getPrescriptions(patientId: string) {
    return this.http.get<PrescriptionDto[]>(`${API_URL}/patients/${patientId}/prescriptions`);
  }

  createPrescription(patientId: string, body: { medicalRecordEntryId: string; items: PrescriptionItemDto[] }) {
    return this.http.post<PrescriptionDto>(`${API_URL}/patients/${patientId}/prescriptions`, body);
  }

  signPrescription(id: string) {
    return this.http.patch<PrescriptionDto>(`${API_URL}/prescriptions/${id}/sign`, {});
  }

  // Dashboards
  getDoctorDashboard() {
    return this.http.get<DoctorDashboardDto>(`${API_URL}/dashboard/doctor`);
  }

  getPatientDashboard() {
    return this.http.get<PatientDashboardDto>(`${API_URL}/dashboard/patient`);
  }

  getAdminDashboard() {
    return this.http.get<AdminDashboardDto>(`${API_URL}/dashboard/admin`);
  }

  // Notifications & audit
  getNotifications() {
    return this.http.get<NotificationDto[]>(`${API_URL}/notifications`);
  }

  markNotificationRead(id: string) {
    return this.http.patch<void>(`${API_URL}/notifications/${id}/read`, {});
  }

  searchAudit(filters: { userId?: string; patientProfileId?: string; action?: string; page?: number; pageSize?: number }) {
    return this.http.get<PagedResult<AuditEntryDto>>(`${API_URL}/audit`, { params: toParams(filters) });
  }
}
