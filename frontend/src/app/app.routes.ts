import { Routes } from '@angular/router';
import { authGuard, roleGuard } from './core/guards';

export const routes: Routes = [
  { path: 'auth/login', loadComponent: () => import('./features/auth/login.component').then(m => m.LoginComponent) },
  { path: 'auth/register', loadComponent: () => import('./features/auth/register.component').then(m => m.RegisterComponent) },
  { path: 'about', loadComponent: () => import('./features/about/about.component').then(m => m.AboutComponent) },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/shell.component').then(m => m.ShellComponent),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      { path: 'dashboard', loadComponent: () => import('./features/dashboard/dashboard.component').then(m => m.DashboardComponent) },
      { path: 'appointments', loadComponent: () => import('./features/appointments/appointments.component').then(m => m.AppointmentsComponent) },
      {
        path: 'book',
        canActivate: [roleGuard('Patient', 'Admin')],
        loadComponent: () => import('./features/appointments/book.component').then(m => m.BookComponent)
      },
      {
        path: 'calendar',
        canActivate: [roleGuard('Doctor', 'Admin')],
        loadComponent: () => import('./features/calendar/calendar.component').then(m => m.CalendarComponent)
      },
      {
        path: 'patients',
        canActivate: [roleGuard('Doctor', 'Admin')],
        loadComponent: () => import('./features/patients/patients.component').then(m => m.PatientsComponent)
      },
      {
        path: 'patients/:id',
        loadComponent: () => import('./features/patients/patient-detail.component').then(m => m.PatientDetailComponent)
      },
      {
        path: 'audit',
        canActivate: [roleGuard('Admin')],
        loadComponent: () => import('./features/audit/audit.component').then(m => m.AuditComponent)
      }
    ]
  },
  { path: '**', redirectTo: 'dashboard' }
];
