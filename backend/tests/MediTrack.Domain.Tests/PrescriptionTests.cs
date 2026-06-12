using MediTrack.Domain.Entities;
using MediTrack.Domain.Enums;
using MediTrack.Domain.Exceptions;

namespace MediTrack.Domain.Tests;

public class PrescriptionTests
{
    private static readonly DateTime Now = new(2026, 6, 12, 10, 0, 0, DateTimeKind.Utc);

    private static Prescription Create() => new()
    {
        MedicalRecordEntryId = Guid.NewGuid(),
        PatientProfileId = Guid.NewGuid(),
        DoctorProfileId = Guid.NewGuid()
    };

    private static PrescriptionItem Item(Guid prescriptionId) => new()
    {
        PrescriptionId = prescriptionId,
        DrugName = "Lisinopril",
        Dose = "10 mg",
        Frequency = "1x day"
    };

    [Fact]
    public void NewPrescription_IsDraft()
    {
        Assert.Equal(PrescriptionStatus.Draft, Create().Status);
    }

    [Fact]
    public void Sign_WithItems_BecomesSignedAndStamped()
    {
        var rx = Create();
        rx.AddItem(Item(rx.Id));
        rx.Sign(Now);
        Assert.True(rx.IsSigned);
        Assert.Equal(Now, rx.SignedAtUtc);
    }

    [Fact]
    public void Sign_WithoutItems_Throws()
    {
        Assert.Throws<DomainException>(() => Create().Sign(Now));
    }

    [Fact]
    public void Sign_Twice_Throws()
    {
        var rx = Create();
        rx.AddItem(Item(rx.Id));
        rx.Sign(Now);
        Assert.Throws<DomainException>(() => rx.Sign(Now));
    }

    [Fact]
    public void AddItem_AfterSigning_Throws()
    {
        var rx = Create();
        rx.AddItem(Item(rx.Id));
        rx.Sign(Now);
        Assert.Throws<DomainException>(() => rx.AddItem(Item(rx.Id)));
    }
}
