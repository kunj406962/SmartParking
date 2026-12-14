using SmartParking.Exceptions;
using SmartParking.Models;

namespace SmartParking.Services;

public class ParkingLot
{
    private readonly List<ParkingSpot> _spots = new();
    private readonly Dictionary<string, ParkingSpot> _parkedByPlate =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly AvailabilityChecker _checker;
    private readonly object _lock = new();

    public ParkingLot(AvailabilityChecker checker)
    {
        _checker = checker ?? throw new ArgumentNullException(nameof(checker));
    }

    public void AddSpot(ParkingSpot spot)
    {
        if (spot == null)
        {
            throw new InvalidSpotException("Cannot add a missing spot.");
        }

        lock (_lock)
        {
            bool duplicate = _spots.Any(s => s.Id.Equals(spot.Id, StringComparison.OrdinalIgnoreCase));
            if (duplicate)
            {
                throw new InvalidSpotException($"Duplicate spot ID '{spot.Id}'.");
            }

            _spots.Add(spot);
        }
    }

    public IReadOnlyList<ParkingSpot> GetSpots()
    {
        lock (_lock)
        {
            return _spots.ToList().AsReadOnly();
        }
    }
    public bool IsParked(string plate)
    {
        if (string.IsNullOrWhiteSpace(plate))
        {
            return false;
        }

        lock (_lock)
        {
            return _parkedByPlate.ContainsKey(plate.Trim());
        }
    }

    /// <summary>Parks the vehicle in the best free spot (smallest spot that fits, in lot order).</summary>
    public ParkingSpot Assign(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);

        lock (_lock)
        {
            if (_parkedByPlate.ContainsKey(vehicle.Plate))
            {
                throw new InvalidVehicleException($"Vehicle {vehicle.Plate} is already parked.");
            }

            List<ParkingSpot> candidates = _checker.FindAvailable(_spots, vehicle.Size);

            // Compact sorts before Large, and OrderBy is stable, so compact
            // spots are preferred and lot order is kept inside each size.
            ParkingSpot? best = candidates.OrderBy(spot => spot.Size).FirstOrDefault();

            if (best == null)
            {
                throw new ParkingFullException(
                    $"No free {vehicle.Size} (or larger) spot for vehicle {vehicle.Plate}.");
            }

            best.Occupy(vehicle.Plate);
            _parkedByPlate[vehicle.Plate] = best;
            return best;
        }
    }

    public ParkingSpot Release(string plate)
    {
        string key = plate?.Trim() ?? string.Empty;

        lock (_lock)
        {
            if (!_parkedByPlate.TryGetValue(key, out ParkingSpot? spot))
            {
                throw new VehicleNotFoundException($"Vehicle '{key}' is not parked in this lot.");
            }

            spot.Release();
            _parkedByPlate.Remove(key);
            return spot;
        }
    }
}
