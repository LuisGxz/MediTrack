export type Lang = 'en' | 'es';

/** Display translation for API enum values (stored in English in the DB). */
export const STATUS_ES: Record<string, string> = {
  Pending: 'Pendiente', Confirmed: 'Confirmada', Completed: 'Completada',
  Cancelled: 'Cancelada', NoShow: 'No asistió', Draft: 'Borrador', Signed: 'Firmada'
};

export const SPECIALTY_ES: Record<string, string> = {
  'Cardiology': 'Cardiología', 'Neurology': 'Neurología',
  'General medicine': 'Medicina general', 'Pediatrics': 'Pediatría'
};

export const AUDIT_ACTION_ES: Record<string, string> = {
  RecordViewed: 'Historia consultada', RecordCreated: 'Consulta registrada',
  PrescriptionViewed: 'Recetas consultadas', PrescriptionCreated: 'Receta creada',
  PrescriptionSigned: 'Receta firmada', PatientListViewed: 'Listado de pacientes',
  PatientViewed: 'Paciente consultado'
};

export interface AppCopy {
  nav: {
    dashboard: string; appointments: string; calendar: string; patients: string;
    myHealth: string; book: string; admin: string; audit: string; about: string; signOut: string;
  };
  common: {
    loading: string; retry: string; empty: string; error: string; save: string; cancel: string;
    back: string; next: string; confirm: string; close: string; search: string; page: string;
    of: string; total: string; actions: string; today: string; never: string; optional: string;
  };
  login: {
    tagline: string; email: string; password: string; signIn: string; signingIn: string;
    noAccount: string; createOne: string; demoLabel: string; aboutLink: string; errorFallback: string;
    coldStart: string;
  };
  register: {
    title: string; subtitle: string; fullName: string; email: string; password: string;
    passwordHint: string; dateOfBirth: string; phone: string; create: string; creating: string;
    already: string; signIn: string; errorFallback: string;
  };
  doctorDash: {
    greeting: string; appointmentsToday: string; confirmedPendingCancelled: string;
    patientsWeek: string; vsLastWeek: string; toSign: string; reviewNow: string;
    schedule: string; noAppointments: string; join: string;
  };
  patientDash: {
    title: string; next: string; noUpcoming: string; bookNow: string; recent: string;
    activePrescriptions: string; viewHistory: string; with: string;
  };
  adminDash: {
    title: string; appointmentsToday: string; pendingConfirmation: string; activeDoctors: string;
    activePatients: string; todaySchedule: string; confirmAction: string;
  };
  appointments: {
    title: string; mine: string; statusFilter: string; all: string; colWhen: string;
    colPatient: string; colDoctor: string; colReason: string; colStatus: string;
    cancelTitle: string; cancelReason: string; cancelConfirm: string; reschedule: string;
    confirm: string; complete: string; noShow: string; rescheduledFrom: string; noResults: string;
  };
  book: {
    title: string; steps: [string, string, string];
    chooseDoctor: string; chooseSlot: string; reasonTitle: string; reasonLabel: string;
    reasonPlaceholder: string; weekOf: string; noSlots: string; confirmBooking: string;
    booking: string; doneTitle: string; doneBody: string; viewAppointments: string; bookAnother: string;
    errorFallback: string;
  };
  calendar: {
    title: string; doctorLabel: string; legendConfirmed: string; legendPending: string;
    legendCancelled: string; prevWeek: string; nextWeek: string;
  };
  patients: {
    title: string; searchPlaceholder: string; colCode: string; colName: string; colAge: string;
    colBlood: string; colLastVisit: string; yrs: string; active: string; inactive: string;
  };
  patientDetail: {
    tabs: { overview: string; history: string; prescriptions: string };
    bloodType: string; allergies: string; phone: string; email: string; born: string;
    vitalsTitle: string; bp: string; hr: string; weight: string; spo2: string;
    activeMedication: string; noMedication: string; newEntry: string; newPrescription: string;
    historyEmpty: string; rxEmpty: string; signedBy: string;
  };
  recordForm: {
    title: string; entryTitle: string; notes: string; diagnosis: string; vitalsSection: string;
    bpSys: string; bpDia: string; heartRate: string; weightKg: string; spo2: string;
    save: string; saving: string; errorFallback: string;
  };
  rxForm: {
    title: string; drug: string; dose: string; frequency: string; durationDays: string;
    instructions: string; addItem: string; removeItem: string; createDraft: string; creating: string;
    sign: string; signing: string; signedNote: string; draftNote: string; errorFallback: string;
  };
  audit: {
    title: string; subtitle: string; colWhen: string; colUser: string; colRole: string;
    colAction: string; colPatient: string; colIp: string; actionFilter: string; allActions: string;
  };
  notifications: { title: string; empty: string; markRead: string };
  availability: {
    title: string; day: string; from: string; to: string; addBlock: string; remove: string;
    save: string; saved: string; errorFallback: string;
  };
}

export const EN: AppCopy = {
  nav: {
    dashboard: 'Dashboard', appointments: 'Appointments', calendar: 'Calendar', patients: 'Patients',
    myHealth: 'My health', book: 'Book appointment', admin: 'Admin', audit: 'Audit log',
    about: 'About this project', signOut: 'Sign out'
  },
  common: {
    loading: 'Loading…', retry: 'Retry', empty: 'Nothing here yet', error: 'Something went wrong',
    save: 'Save', cancel: 'Cancel', back: 'Back', next: 'Next', confirm: 'Confirm', close: 'Close',
    search: 'Search', page: 'Page', of: 'of', total: 'total', actions: 'Actions', today: 'Today',
    never: 'Never', optional: 'optional'
  },
  login: {
    tagline: 'Clinic management & telemedicine',
    email: 'Email', password: 'Password', signIn: 'Sign in', signingIn: 'Signing in…',
    noAccount: 'No account?', createOne: 'Register as a patient', demoLabel: 'Demo accounts',
    aboutLink: 'About this project →',
    errorFallback: 'Could not sign in. Check your credentials.',
    coldStart: 'The demo API may take up to a minute to wake up on the first request. Hold on…'
  },
  register: {
    title: 'Create your patient account', subtitle: 'Book appointments and follow your medical history.',
    fullName: 'Full name', email: 'Email', password: 'Password',
    passwordHint: 'Min. 8 characters with uppercase, lowercase and a digit.',
    dateOfBirth: 'Date of birth', phone: 'Phone', create: 'Create account', creating: 'Creating…',
    already: 'Already registered?', signIn: 'Sign in', errorFallback: 'Could not create the account.'
  },
  doctorDash: {
    greeting: 'Good day', appointmentsToday: "Today's appointments",
    confirmedPendingCancelled: 'confirmed · pending · cancelled',
    patientsWeek: 'Patients this week', vsLastWeek: 'distinct patients', toSign: 'Prescriptions to sign',
    reviewNow: 'Review now →', schedule: "Today's schedule", noAppointments: 'No appointments today.',
    join: 'Open'
  },
  patientDash: {
    title: 'My health', next: 'Next appointment', noUpcoming: 'No upcoming appointments.',
    bookNow: 'Book one now', recent: 'Recent appointments', activePrescriptions: 'Signed prescriptions',
    viewHistory: 'View my history', with: 'with'
  },
  adminDash: {
    title: 'Front desk', appointmentsToday: 'Appointments today', pendingConfirmation: 'Pending confirmation',
    activeDoctors: 'Active doctors', activePatients: 'Active patients', todaySchedule: "Today's appointments",
    confirmAction: 'Confirm'
  },
  appointments: {
    title: 'Appointments', mine: 'My appointments', statusFilter: 'Status', all: 'All',
    colWhen: 'When', colPatient: 'Patient', colDoctor: 'Doctor', colReason: 'Reason', colStatus: 'Status',
    cancelTitle: 'Cancel appointment', cancelReason: 'Reason for cancelling',
    cancelConfirm: 'Cancel appointment', reschedule: 'Reschedule', confirm: 'Confirm',
    complete: 'Complete', noShow: 'No-show', rescheduledFrom: 'Rescheduled from', noResults: 'No appointments match.'
  },
  book: {
    title: 'Book an appointment', steps: ['Doctor', 'Date & time', 'Confirm'],
    chooseDoctor: 'Choose a specialist', chooseSlot: 'Pick a free slot', reasonTitle: 'Reason for the visit',
    reasonLabel: 'Briefly describe the reason', reasonPlaceholder: 'e.g. Quarterly hypertension check',
    weekOf: 'Week of', noSlots: 'No free slots this week. Try the next one.',
    confirmBooking: 'Confirm booking', booking: 'Booking…', doneTitle: 'Appointment requested!',
    doneBody: 'Your appointment is pending confirmation by the clinic.',
    viewAppointments: 'View my appointments', bookAnother: 'Book another',
    errorFallback: 'Could not book. The slot may have just been taken.'
  },
  calendar: {
    title: 'Weekly calendar', doctorLabel: 'Doctor', legendConfirmed: 'Confirmed',
    legendPending: 'Pending', legendCancelled: 'Cancelled', prevWeek: 'Previous week', nextWeek: 'Next week'
  },
  patients: {
    title: 'Patients', searchPlaceholder: 'Search by name or code…', colCode: 'Code', colName: 'Name',
    colAge: 'Age', colBlood: 'Blood', colLastVisit: 'Last visit', yrs: 'yrs', active: 'Active', inactive: 'Inactive'
  },
  patientDetail: {
    tabs: { overview: 'Overview', history: 'Medical history', prescriptions: 'Prescriptions' },
    bloodType: 'Blood type', allergies: 'Allergy', phone: 'Phone', email: 'Email', born: 'Born',
    vitalsTitle: 'Latest vitals', bp: 'Blood pressure', hr: 'Heart rate', weight: 'Weight', spo2: 'SpO₂',
    activeMedication: 'Active medication', noMedication: 'No signed prescriptions.',
    newEntry: 'New consultation', newPrescription: 'New prescription',
    historyEmpty: 'No clinical entries yet.', rxEmpty: 'No prescriptions yet.', signedBy: 'Signed'
  },
  recordForm: {
    title: 'New consultation entry', entryTitle: 'Title', notes: 'Clinical notes', diagnosis: 'Diagnosis',
    vitalsSection: 'Vitals', bpSys: 'BP systolic', bpDia: 'BP diastolic', heartRate: 'Heart rate (bpm)',
    weightKg: 'Weight (kg)', spo2: 'SpO₂ (%)', save: 'Save entry', saving: 'Saving…',
    errorFallback: 'Could not save the entry.'
  },
  rxForm: {
    title: 'New prescription', drug: 'Drug', dose: 'Dose', frequency: 'Frequency',
    durationDays: 'Days', instructions: 'Instructions', addItem: '+ Add medication',
    removeItem: 'Remove', createDraft: 'Create draft', creating: 'Creating…', sign: 'Sign prescription',
    signing: 'Signing…', signedNote: 'Signed prescriptions are immutable.',
    draftNote: 'Draft — not valid until signed.', errorFallback: 'Could not save the prescription.'
  },
  audit: {
    title: 'Access audit log', subtitle: 'Every access to clinical data, immutable.',
    colWhen: 'When', colUser: 'User', colRole: 'Role', colAction: 'Action', colPatient: 'Patient',
    colIp: 'IP', actionFilter: 'Action', allActions: 'All actions'
  },
  notifications: { title: 'Notifications', empty: 'No notifications.', markRead: 'Mark as read' },
  availability: {
    title: 'Weekly availability', day: 'Day', from: 'From', to: 'To', addBlock: '+ Add block',
    remove: 'Remove', save: 'Save availability', saved: 'Availability saved.',
    errorFallback: 'Could not save availability.'
  }
};

export const ES: AppCopy = {
  nav: {
    dashboard: 'Panel', appointments: 'Citas', calendar: 'Calendario', patients: 'Pacientes',
    myHealth: 'Mi salud', book: 'Reservar cita', admin: 'Administración', audit: 'Auditoría',
    about: 'Sobre este proyecto', signOut: 'Cerrar sesión'
  },
  common: {
    loading: 'Cargando…', retry: 'Reintentar', empty: 'Aún no hay nada aquí', error: 'Algo salió mal',
    save: 'Guardar', cancel: 'Cancelar', back: 'Atrás', next: 'Siguiente', confirm: 'Confirmar',
    close: 'Cerrar', search: 'Buscar', page: 'Página', of: 'de', total: 'en total',
    actions: 'Acciones', today: 'Hoy', never: 'Nunca', optional: 'opcional'
  },
  login: {
    tagline: 'Gestión clínica y telemedicina',
    email: 'Correo', password: 'Contraseña', signIn: 'Entrar', signingIn: 'Entrando…',
    noAccount: '¿Sin cuenta?', createOne: 'Regístrate como paciente', demoLabel: 'Cuentas demo',
    aboutLink: 'Sobre este proyecto →',
    errorFallback: 'No se pudo iniciar sesión. Revisa tus credenciales.',
    coldStart: 'El API de la demo puede tardar hasta un minuto en despertar en la primera petición. Un momento…'
  },
  register: {
    title: 'Crea tu cuenta de paciente', subtitle: 'Reserva citas y consulta tu historia clínica.',
    fullName: 'Nombre completo', email: 'Correo', password: 'Contraseña',
    passwordHint: 'Mín. 8 caracteres con mayúscula, minúscula y un dígito.',
    dateOfBirth: 'Fecha de nacimiento', phone: 'Teléfono', create: 'Crear cuenta', creating: 'Creando…',
    already: '¿Ya tienes cuenta?', signIn: 'Inicia sesión', errorFallback: 'No se pudo crear la cuenta.'
  },
  doctorDash: {
    greeting: 'Buen día', appointmentsToday: 'Citas de hoy',
    confirmedPendingCancelled: 'confirmadas · pendientes · canceladas',
    patientsWeek: 'Pacientes esta semana', vsLastWeek: 'pacientes distintos', toSign: 'Recetas por firmar',
    reviewNow: 'Revisar ahora →', schedule: 'Agenda de hoy', noAppointments: 'No hay citas hoy.',
    join: 'Abrir'
  },
  patientDash: {
    title: 'Mi salud', next: 'Próxima cita', noUpcoming: 'No tienes citas próximas.',
    bookNow: 'Reservar ahora', recent: 'Citas recientes', activePrescriptions: 'Recetas firmadas',
    viewHistory: 'Ver mi historia', with: 'con'
  },
  adminDash: {
    title: 'Recepción', appointmentsToday: 'Citas hoy', pendingConfirmation: 'Por confirmar',
    activeDoctors: 'Médicos activos', activePatients: 'Pacientes activos', todaySchedule: 'Citas de hoy',
    confirmAction: 'Confirmar'
  },
  appointments: {
    title: 'Citas', mine: 'Mis citas', statusFilter: 'Estado', all: 'Todas', colWhen: 'Cuándo',
    colPatient: 'Paciente', colDoctor: 'Médico', colReason: 'Motivo', colStatus: 'Estado',
    cancelTitle: 'Cancelar cita', cancelReason: 'Motivo de la cancelación',
    cancelConfirm: 'Cancelar cita', reschedule: 'Reprogramar', confirm: 'Confirmar',
    complete: 'Completar', noShow: 'No asistió', rescheduledFrom: 'Reprogramada desde', noResults: 'Ninguna cita coincide.'
  },
  book: {
    title: 'Reservar una cita', steps: ['Médico', 'Fecha y hora', 'Confirmar'],
    chooseDoctor: 'Elige un especialista', chooseSlot: 'Elige un horario libre', reasonTitle: 'Motivo de la visita',
    reasonLabel: 'Describe brevemente el motivo', reasonPlaceholder: 'ej. Control trimestral de hipertensión',
    weekOf: 'Semana del', noSlots: 'Sin horarios libres esta semana. Prueba la siguiente.',
    confirmBooking: 'Confirmar reserva', booking: 'Reservando…', doneTitle: '¡Cita solicitada!',
    doneBody: 'Tu cita está pendiente de confirmación por la clínica.',
    viewAppointments: 'Ver mis citas', bookAnother: 'Reservar otra',
    errorFallback: 'No se pudo reservar. Puede que el horario se acabe de ocupar.'
  },
  calendar: {
    title: 'Calendario semanal', doctorLabel: 'Médico', legendConfirmed: 'Confirmada',
    legendPending: 'Pendiente', legendCancelled: 'Cancelada', prevWeek: 'Semana anterior', nextWeek: 'Semana siguiente'
  },
  patients: {
    title: 'Pacientes', searchPlaceholder: 'Buscar por nombre o código…', colCode: 'Código',
    colName: 'Nombre', colAge: 'Edad', colBlood: 'Sangre', colLastVisit: 'Última visita',
    yrs: 'años', active: 'Activo', inactive: 'Inactivo'
  },
  patientDetail: {
    tabs: { overview: 'Datos', history: 'Historia clínica', prescriptions: 'Recetas' },
    bloodType: 'Tipo de sangre', allergies: 'Alergia', phone: 'Teléfono', email: 'Correo', born: 'Nacimiento',
    vitalsTitle: 'Últimos signos vitales', bp: 'Presión arterial', hr: 'Pulso', weight: 'Peso', spo2: 'SpO₂',
    activeMedication: 'Medicación activa', noMedication: 'Sin recetas firmadas.',
    newEntry: 'Nueva consulta', newPrescription: 'Nueva receta',
    historyEmpty: 'Aún no hay entradas clínicas.', rxEmpty: 'Aún no hay recetas.', signedBy: 'Firmada'
  },
  recordForm: {
    title: 'Nueva entrada de consulta', entryTitle: 'Título', notes: 'Notas clínicas', diagnosis: 'Diagnóstico',
    vitalsSection: 'Signos vitales', bpSys: 'PA sistólica', bpDia: 'PA diastólica', heartRate: 'Pulso (lpm)',
    weightKg: 'Peso (kg)', spo2: 'SpO₂ (%)', save: 'Guardar entrada', saving: 'Guardando…',
    errorFallback: 'No se pudo guardar la entrada.'
  },
  rxForm: {
    title: 'Nueva receta', drug: 'Medicamento', dose: 'Dosis', frequency: 'Frecuencia',
    durationDays: 'Días', instructions: 'Instrucciones', addItem: '+ Añadir medicamento',
    removeItem: 'Quitar', createDraft: 'Crear borrador', creating: 'Creando…', sign: 'Firmar receta',
    signing: 'Firmando…', signedNote: 'Las recetas firmadas son inmutables.',
    draftNote: 'Borrador — no es válida hasta firmarse.', errorFallback: 'No se pudo guardar la receta.'
  },
  audit: {
    title: 'Auditoría de accesos', subtitle: 'Todo acceso a datos clínicos, inmutable.',
    colWhen: 'Cuándo', colUser: 'Usuario', colRole: 'Rol', colAction: 'Acción', colPatient: 'Paciente',
    colIp: 'IP', actionFilter: 'Acción', allActions: 'Todas las acciones'
  },
  notifications: { title: 'Notificaciones', empty: 'Sin notificaciones.', markRead: 'Marcar leída' },
  availability: {
    title: 'Disponibilidad semanal', day: 'Día', from: 'Desde', to: 'Hasta', addBlock: '+ Añadir bloque',
    remove: 'Quitar', save: 'Guardar disponibilidad', saved: 'Disponibilidad guardada.',
    errorFallback: 'No se pudo guardar la disponibilidad.'
  }
};

export const COPY: Record<Lang, AppCopy> = { en: EN, es: ES };

export const DAY_NAMES: Record<Lang, string[]> = {
  en: ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'],
  es: ['Domingo', 'Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes', 'Sábado']
};
