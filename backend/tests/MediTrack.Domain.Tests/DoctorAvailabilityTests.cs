using MediTrack.Domain.Entities;
using MediTrack.Domain.Exceptions;

namespace MediTrack.Domain.Tests;

public class DoctorAvailabilityTests
{
    [Fact]
    public void Validate_EndAfterStart_Passes()
    {
        var block = new DoctorAvailability
        {
            DoctorProfileId = Guid.NewGuid(),
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(13, 0)
        };
        block.Validate();
    }

    [Theory]
    [InlineData(9, 0, 9, 0)]
    [InlineData(13, 0, 9, 0)]
    public void Validate_EndNotAfterStart_Throws(int sh, int sm, int eh, int em)
    {
        var block = new DoctorAvailability
        {
            DoctorProfileId = Guid.NewGuid(),
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(sh, sm),
            EndTime = new TimeOnly(eh, em)
        };
        Assert.Throws<DomainException>(block.Validate);
    }
}
