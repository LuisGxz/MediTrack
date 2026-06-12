using MediTrack.Application.Common.Interfaces;

namespace MediTrack.Infrastructure;

public class Clock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
