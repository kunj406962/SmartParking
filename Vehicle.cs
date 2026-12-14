using SmartParking.Exceptions;

namespace SmartParking.Models;

public class Vehicle
{
    public string Plate { get; }
    public Size Size { get; }

    public Vehicle(string plate, Size size)
    {
        if (string.IsNullOrWhiteSpace(plate))
        {
            throw new InvalidVehicleException("Vehicle plate cannot be blank.");
        }

        if (!Enum.IsDefined(size))
        {
            throw new InvalidVehicleException($"Vehicle '{plate}' has an unknown size.");
        }

        Plate = plate.Trim().ToUpperInvariant();
        Size = size;
    }

    public override string ToString() => $"{Plate} ({Size})";
}
