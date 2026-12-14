namespace SmartParking.Models;

// Raw JSON shapes. Everything is nullable so bad entries can be
// detected and skipped one by one instead of breaking the whole load.

public class SpotRecord
{
    public string? Id { get; set; }
    public string? Size { get; set; }
    public bool? Available { get; set; }
}

public class VehicleRecord
{
    public string? Plate { get; set; }
    public string? Size { get; set; }
}

public class ParkingData
{
    public List<SpotRecord>? ParkingSpots { get; set; } = new();
    public List<VehicleRecord>? Vehicles { get; set; } = new();
}
