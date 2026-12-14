using SmartParking.Exceptions;

namespace SmartParking.Models;

public class ParkingSpot
{
    public string Id { get; }
    public Size Size { get; }
    public bool IsAvailable { get; private set; }
    public string? ParkedPlate { get; private set; }

    /// <param name="available">false means the spot starts out of service.</param>
    public ParkingSpot(string id, Size size, bool available)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new InvalidSpotException("Parking spot ID cannot be blank.");
        }

        if (!Enum.IsDefined(size))
        {
            throw new InvalidSpotException($"Spot '{id}' has an unknown size.");
        }

        Id = id.Trim();
        Size = size;
        IsAvailable = available;
    }

    /// <summary>
    /// Size rules: a large vehicle needs a large spot,
    /// a compact vehicle fits in a compact or a large spot.
    /// </summary>
    public bool CanFit(Size vehicleSize)
    {
        if (vehicleSize == Size.Large)
        {
            return Size == Size.Large;
        }

        return true;
    }

    public void Occupy(string plate)
    {
        if (!IsAvailable)
        {
            throw new InvalidSpotException($"Spot {Id} is not available.");
        }

        IsAvailable = false;
        ParkedPlate = plate;
    }

    public void Release()
    {
        if (ParkedPlate == null)
        {
            throw new InvalidSpotException($"Spot {Id} is not occupied, so it cannot be released.");
        }

        IsAvailable = true;
        ParkedPlate = null;
    }

    public override string ToString() => $"{Id} ({Size})";
}
