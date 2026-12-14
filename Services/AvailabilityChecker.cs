using SmartParking.Models;

namespace SmartParking.Services;

/// <summary>
/// The parallel component. Finds every free spot that fits a vehicle size
/// using PLINQ. The work is read-only, so it is safe to run in parallel.
/// </summary>
public class AvailabilityChecker
{
    /// <exception cref="AggregateException">If one of the parallel checks fails.</exception>
    public List<ParkingSpot> FindAvailable(IReadOnlyList<ParkingSpot> spots, Size size)
    {
        return spots
            .AsParallel()
            .AsOrdered()                                   // keep lot order (first spot wins)
            .Where(spot => spot.IsAvailable && spot.CanFit(size))
            .ToList();
    }
}
