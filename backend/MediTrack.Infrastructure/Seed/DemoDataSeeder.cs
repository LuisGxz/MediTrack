using MediTrack.Application.Common.Interfaces;
using MediTrack.Domain.Entities;
using MediTrack.Domain.Enums;
using MediTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MediTrack.Infrastructure.Seed;

/// <summary>
/// Realistic demo dataset: 4 doctors with weekly availability, 24 patients (mockup names included),
/// ~120 appointments across past/current/future weeks with coherent records, prescriptions,
/// notifications and audit entries. Idempotent: skips if users already exist.
/// Demo logins: doctor@meditrack.dev · patient@meditrack.dev · admin@meditrack.dev / Demo1234!
/// </summary>
public class DemoDataSeeder(MediTrackDbContext db, IPasswordHasherService hasher, ILogger<DemoDataSeeder> logger)
{
    private const string DemoPassword = "Demo1234!";
    private readonly Random _rng = new(20260612); // deterministic seed → same demo data on every fresh DB

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct))
        {
            logger.LogInformation("Seed skipped: users already exist.");
            return;
        }

        var passwordHash = hasher.Hash(DemoPassword);
        var now = DateTime.UtcNow;
        var today = now.Date;

        // ── Doctors ────────────────────────────────────────────────
        var doctorSpecs = new (string Name, string Email, string Specialty, string License, string Bio)[]
        {
            ("Dr. Evelyn Walsh", "doctor@meditrack.dev", "Cardiology", "MD-48211", "Cardiologist with 12 years of experience in hypertension and preventive care."),
            ("Dr. Adwin Osei", "a.osei@meditrack.dev", "Neurology", "MD-51902", "Neurologist focused on migraine and epilepsy treatment."),
            ("Dr. Sofia Andrade", "s.andrade@meditrack.dev", "General medicine", "MD-39844", "Family physician. Preventive medicine and chronic disease management."),
            ("Dr. Kenji Yamamoto", "k.yamamoto@meditrack.dev", "Pediatrics", "MD-60127", "Pediatrician. Newborn care, vaccinations and child development.")
        };

        var doctors = new List<DoctorProfile>();
        foreach (var (name, email, specialty, license, bio) in doctorSpecs)
        {
            var user = new User { Email = email, FullName = name, PasswordHash = passwordHash, Role = UserRole.Doctor };
            var profile = new DoctorProfile { UserId = user.Id, Specialty = specialty, LicenseNumber = license, Bio = bio, SlotMinutes = 30 };
            db.Users.Add(user);
            db.DoctorProfiles.Add(profile);
            doctors.Add(profile);

            // Mon–Fri, morning + afternoon blocks
            foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                db.DoctorAvailabilities.Add(new DoctorAvailability
                {
                    DoctorProfileId = profile.Id, DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(12, 0)
                });
                db.DoctorAvailabilities.Add(new DoctorAvailability
                {
                    DoctorProfileId = profile.Id, DayOfWeek = day,
                    StartTime = new TimeOnly(13, 0), EndTime = new TimeOnly(16, 0)
                });
            }
        }

        // ── Patients (mockup names first) ──────────────────────────
        var patientSpecs = new (string Name, string Email, int BirthYear, string? Blood, string? Allergies)[]
        {
            ("Maria Reyes", "patient@meditrack.dev", 1984, "O+", "Penicillin"),
            ("James Carter", "j.carter@mail.dev", 1979, "A+", null),
            ("Priya Natarajan", "p.natarajan@mail.dev", 1992, "B+", null),
            ("Tom Albright", "t.albright@mail.dev", 1988, "O-", "Sulfa drugs"),
            ("Grace Okafor", "g.okafor@mail.dev", 1995, "AB+", null),
            ("Aiden Kim", "a.kim@mail.dev", 1990, "A-", null),
            ("Rahul Patel", "r.patel@mail.dev", 1983, "B-", "Aspirin"),
            ("Lena Moore", "l.moore@mail.dev", 1998, "O+", null),
            ("Sam Brooks", "s.brooks@mail.dev", 1975, "A+", null),
            ("Diego Fox", "d.fox@mail.dev", 1987, "O+", null),
            ("Keiko Yamada", "k.yamada@mail.dev", 1993, "AB-", "Latex"),
            ("Elena Costa", "e.costa@mail.dev", 1981, "B+", null),
            ("Bjorn Nilsen", "b.nilsen@mail.dev", 1969, "O-", null),
            ("Hassan Ali", "h.ali@mail.dev", 1991, "A+", null),
            ("Wei Zhang", "w.zhang@mail.dev", 1986, "B+", null),
            ("Carmen Delgado", "c.delgado@mail.dev", 1978, "O+", "Ibuprofen"),
            ("Noah Fischer", "n.fischer@mail.dev", 1996, "A-", null),
            ("Amara Diallo", "a.diallo@mail.dev", 1989, "AB+", null),
            ("Lucas Romero", "l.romero@mail.dev", 1994, "O+", null),
            ("Ingrid Svensson", "i.svensson@mail.dev", 1972, "B-", null),
            ("Mateo Vargas", "m.vargas@mail.dev", 1985, "A+", "Shellfish-derived media"),
            ("Yuki Tanaka", "y.tanaka@mail.dev", 1999, "O+", null),
            ("Fatima Hussein", "f.hussein@mail.dev", 1982, "B+", null),
            ("Oliver Grant", "o.grant@mail.dev", 1977, "A+", null)
        };

        var patients = new List<PatientProfile>();
        var code = 20831;
        foreach (var (name, email, birthYear, blood, allergies) in patientSpecs)
        {
            var user = new User { Email = email, FullName = name, PasswordHash = passwordHash, Role = UserRole.Patient };
            var profile = new PatientProfile
            {
                UserId = user.Id,
                PatientCode = $"PT-{code}",
                DateOfBirth = new DateOnly(birthYear, 1 + _rng.Next(12), 1 + _rng.Next(28)),
                BloodType = blood,
                AllergiesNote = allergies,
                Phone = $"+1 555-0{_rng.Next(100, 200)}"
            };
            code += _rng.Next(7, 60);
            db.Users.Add(user);
            db.PatientProfiles.Add(profile);
            patients.Add(profile);
        }

        // ── Admin ──────────────────────────────────────────────────
        var admin = new User { Email = "admin@meditrack.dev", FullName = "Front Desk", PasswordHash = passwordHash, Role = UserRole.Admin };
        db.Users.Add(admin);
        await db.SaveChangesAsync(ct);

        // ── Appointments: past 8 weeks (completed + records), this/next week (mixed) ──
        var reasons = new[]
        {
            "Hypertension check", "Annual physical", "Migraine follow-up", "Lab results review",
            "New patient intake", "Prescription renewal", "Chest discomfort evaluation",
            "Routine vaccination", "Dizziness episodes", "Back pain assessment"
        };
        var drugs = new (string Drug, string Dose, string Freq)[]
        {
            ("Lisinopril", "10 mg", "1x day"), ("Sumatriptan", "50 mg", "as needed"),
            ("Atorvastatin", "20 mg", "1x night"), ("Metformin", "500 mg", "2x day"),
            ("Amoxicillin", "500 mg", "3x day"), ("Loratadine", "10 mg", "1x day"),
            ("Omeprazole", "20 mg", "1x morning"), ("Ibuprofen", "400 mg", "3x day with food")
        };

        var doctorUsers = await db.Users.Where(u => u.Role == UserRole.Doctor).ToDictionaryAsync(u => u.Id, ct);
        var patientUsers = await db.Users.Where(u => u.Role == UserRole.Patient).ToDictionaryAsync(u => u.Id, ct);

        var appointmentCount = 0;

        // Past: 8 weeks back, weekdays, 2 per doctor per week
        for (var week = 8; week >= 1; week--)
        {
            foreach (var doctor in doctors)
            {
                for (var k = 0; k < 2; k++)
                {
                    var day = today.AddDays(-7 * week + _rng.Next(5) - (int)today.DayOfWeek + 1);
                    if (day >= today) continue;
                    var start = day.AddHours(9 + _rng.Next(6)).AddMinutes(30 * _rng.Next(2));
                    var patient = patients[_rng.Next(patients.Count)];
                    var reason = reasons[_rng.Next(reasons.Length)];

                    var appt = new Appointment(patient.Id, doctor.Id, start, 30, reason);
                    appt.Confirm();
                    appt.Complete();
                    db.Appointments.Add(appt);
                    appointmentCount++;

                    // Clinical record for the completed visit
                    var record = new MedicalRecordEntry
                    {
                        PatientProfileId = patient.Id,
                        DoctorProfileId = doctor.Id,
                        AppointmentId = appt.Id,
                        Title = reason,
                        Notes = $"Patient seen for {reason.ToLowerInvariant()}. Condition stable, follow-up as discussed.",
                        Diagnosis = _rng.Next(3) == 0 ? null : reason,
                        BpSystolic = 105 + _rng.Next(35),
                        BpDiastolic = 65 + _rng.Next(25),
                        HeartRate = 58 + _rng.Next(40),
                        WeightKg = 52 + _rng.Next(48),
                        SpO2 = 95 + _rng.Next(5),
                        OccurredAtUtc = start
                    };
                    db.MedicalRecordEntries.Add(record);

                    // ~60% of visits end with a signed prescription
                    if (_rng.Next(10) < 6)
                    {
                        var rx = new Prescription
                        {
                            MedicalRecordEntryId = record.Id,
                            PatientProfileId = patient.Id,
                            DoctorProfileId = doctor.Id
                        };
                        var (drug, dose, freq) = drugs[_rng.Next(drugs.Length)];
                        rx.AddItem(new PrescriptionItem
                        {
                            PrescriptionId = rx.Id, DrugName = drug, Dose = dose, Frequency = freq,
                            DurationDays = 7 * (1 + _rng.Next(4))
                        });
                        rx.Sign(start.AddMinutes(25));
                        db.Prescriptions.Add(rx);

                        // Coherent audit trail for the visit
                        db.AccessAuditLogs.Add(new AccessAuditLog
                        {
                            UserId = doctor.UserId, UserRole = UserRole.Doctor,
                            Action = AuditAction.PrescriptionSigned, ResourceType = "Prescription",
                            ResourceId = rx.Id, PatientProfileId = patient.Id,
                            IpAddress = "10.0.0.12", OccurredAtUtc = start.AddMinutes(25)
                        });
                    }

                    db.AccessAuditLogs.Add(new AccessAuditLog
                    {
                        UserId = doctor.UserId, UserRole = UserRole.Doctor,
                        Action = AuditAction.RecordCreated, ResourceType = "MedicalRecord",
                        ResourceId = record.Id, PatientProfileId = patient.Id,
                        IpAddress = "10.0.0.12", OccurredAtUtc = start.AddMinutes(20)
                    });
                }
            }
        }

        // Current/next two weeks: mix of statuses on weekdays
        for (var dayOffset = 0; dayOffset < 14; dayOffset++)
        {
            var day = today.AddDays(dayOffset);
            if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;

            foreach (var doctor in doctors)
            {
                var perDay = 2 + _rng.Next(3);
                var usedHours = new HashSet<double>();
                for (var k = 0; k < perDay; k++)
                {
                    var hour = new[] { 9, 9.5, 10, 10.5, 11, 13, 13.5, 14, 14.5, 15 }[_rng.Next(10)];
                    if (!usedHours.Add(hour)) continue;
                    var start = day.AddHours(hour);

                    // Today's already-elapsed hours stay in the dataset (as done visits) so the
                    // doctor dashboard is never empty; future days skip anything too close to now.
                    var isPastSlot = start <= now.AddHours(1);
                    if (isPastSlot && dayOffset > 0) continue;

                    var patient = patients[_rng.Next(patients.Count)];
                    var appt = new Appointment(patient.Id, doctor.Id, start, 30, reasons[_rng.Next(reasons.Length)]);

                    if (isPastSlot)
                    {
                        appt.Confirm();
                        if (start < now) appt.Complete();
                    }
                    else
                    {
                        var roll = _rng.Next(10);
                        if (roll < 5) appt.Confirm();                        // 50% confirmed
                        else if (roll < 6) appt.Cancel("Patient request", now); // 10% cancelled
                        // else stays Pending (40%)
                    }

                    db.Appointments.Add(appt);
                    appointmentCount++;

                    if (appt.Status == AppointmentStatus.Confirmed)
                    {
                        db.Notifications.Add(new Notification
                        {
                            UserId = patient.UserId,
                            Type = NotificationType.AppointmentConfirmed,
                            TitleEn = "Appointment confirmed", TitleEs = "Cita confirmada",
                            BodyEn = $"Your appointment with {doctorUsers[doctor.UserId].FullName} ({start:MMM d, HH:mm} UTC).",
                            BodyEs = $"Tu cita con {doctorUsers[doctor.UserId].FullName} ({start:MMM d, HH:mm} UTC).",
                            RelatedAppointmentId = appt.Id
                        });
                    }
                }
            }
        }

        // Persist records before querying them back for the draft prescriptions below.
        await db.SaveChangesAsync(ct);

        // A few draft prescriptions for the "to sign" KPI on the doctor dashboard
        var walsh = doctors[0];
        var walshRecords = await db.MedicalRecordEntries
            .Where(r => r.DoctorProfileId == walsh.Id)
            .Take(3)
            .ToListAsync(ct);
        foreach (var record in walshRecords)
        {
            var draft = new Prescription
            {
                MedicalRecordEntryId = record.Id,
                PatientProfileId = record.PatientProfileId,
                DoctorProfileId = walsh.Id
            };
            var (drug, dose, freq) = drugs[_rng.Next(drugs.Length)];
            draft.AddItem(new PrescriptionItem
            {
                PrescriptionId = draft.Id, DrugName = drug, Dose = dose, Frequency = freq, DurationDays = 14
            });
            db.Prescriptions.Add(draft);
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Demo data seeded: {Doctors} doctors, {Patients} patients, {Appointments} appointments.",
            doctors.Count, patients.Count, appointmentCount);
    }
}
