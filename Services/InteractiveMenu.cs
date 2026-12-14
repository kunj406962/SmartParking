using SmartParking.Exceptions;
using SmartParking.Models;

namespace SmartParking.Services;

public class ParkingManager
{
    private readonly ParkingLot _lot;
    private readonly Queue<Vehicle> _queue = new();
    private readonly List<Vehicle> _overflow = new();

    public ParkingManager(ParkingLot lot)
    {
        _lot = lot ?? throw new ArgumentNullException(nameof(lot));
    }

    public void AddToQueue(Vehicle vehicle)
    {
        _queue.Enqueue(vehicle);
    }

    /// <summary>Serves arrivals in first-come, first-served order.</summary>
    public void ProcessQueue()
    {
        while (_queue.Count > 0)
        {
            Vehicle vehicle = _queue.Dequeue();

            if (_overflow.Any(v => v.Plate == vehicle.Plate))
            {
                Logger.Warn($"Vehicle {vehicle.Plate} is already waiting in overflow. Duplicate ignored.");
                continue;
            }

            try
            {
                ParkingSpot spot = _lot.Assign(vehicle);
                Logger.Info($"Parked {vehicle} in spot {spot}.");
            }
            catch (ParkingFullException ex)
            {
                _overflow.Add(vehicle);
                Logger.Warn($"OVERFLOW: {ex.Message} Added to the waiting list.");
            }
            catch (InvalidVehicleException ex)
            {
                Logger.Warn($"Skipped vehicle: {ex.Message}");
            }
            catch (InvalidSpotException ex)
            {
                Logger.Error($"Spot problem while parking {vehicle.Plate}: {ex.Message}");
            }
        }
    }

    public void ReleaseVehicle(string plate)
    {
        try
        {
            ParkingSpot spot = _lot.Release(plate);
            Logger.Info($"Released {plate.Trim().ToUpperInvariant()} from spot {spot}.");
            RetryOverflow();
        }
        catch (VehicleNotFoundException ex)
        {
            Logger.Warn(ex.Message);
        }
        catch (InvalidSpotException ex)
        {
            Logger.Error($"Spot problem while releasing: {ex.Message}");
        }
    }

    public IReadOnlyList<Vehicle> GetOverflow() => _overflow.AsReadOnly();

    public void PrintStatus()
    {
        Console.WriteLine();
        Console.WriteLine("---------------- PARKING STATUS ----------------");
        foreach (ParkingSpot spot in _lot.GetSpots())
        {
            string state = spot.ParkedPlate != null
                ? $"occupied by {spot.ParkedPlate}"
                : spot.IsAvailable ? "free" : "out of service";
            Console.WriteLine($"  {spot.Id,-6} {spot.Size,-8} {state}");
        }

        if (_overflow.Count == 0)
        {
            Console.WriteLine("  Overflow list: empty");
        }
        else
        {
            Console.WriteLine($"  Overflow list: {string.Join(", ", _overflow)}");
        }
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine();
    }

    /// <summary>After a spot is freed or added, gives every waiting vehicle (in order) another try.</summary>
    public void RetryOverflow()
    {
        foreach (Vehicle vehicle in _overflow.ToList())
        {
            try
            {
                ParkingSpot spot = _lot.Assign(vehicle);
                _overflow.Remove(vehicle);
                Logger.Info($"Overflow vehicle {vehicle} now parked in spot {spot}.");
            }
            catch (ParkingFullException)
            {
                // Still no room for this one; it keeps waiting.
            }
            catch (InvalidVehicleException ex)
            {
                _overflow.Remove(vehicle);
                Logger.Warn($"Removed from overflow: {ex.Message}");
            }
            catch (InvalidSpotException ex)
            {
                Logger.Error($"Spot problem during overflow retry: {ex.Message}");
            }
        }
    }
}
