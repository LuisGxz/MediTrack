using MediTrack.Domain.Enums;

namespace MediTrack.Domain.Exceptions;

public class InvalidAppointmentTransitionException(AppointmentStatus from, string action)
    : DomainException($"Cannot {action} an appointment in status '{from}'.");
