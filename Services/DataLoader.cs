using System.Text.Json;
using SmartParking.Exceptions;
using SmartParking.Models;

namespace SmartParking.Services;

public static class DataLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true
    };

    /// <exception cref="IOException">File missing or unreadable.</exception>
    /// <exception cref="JsonException">File is not valid parking JSON.</exception>
    public static ParkingData Load(string path)
    {
        string json = File.ReadAllText(path);
        ParkingData? data = JsonSerializer.Deserialize<ParkingData>(json, Options);

        if (data == null)
        {
            throw new JsonException("The file is empty or does not contain a JSON object.");
        }

        return data;
    }

    /// <summary>Adds every valid spot to the lot. Bad entries are logged and skipped.</summary>
    public static void LoadSpots(ParkingData data, ParkingLot lot)
    {
        List<SpotRecord> records = data.ParkingSpots ?? new List<SpotRecord>();

        for (int i = 0; i < records.Count; i++)
        {
            SpotRecord record = records[i];
            try
            {
                if (!SizeParser.TryParse(record?.Size, out Size size))
                {
                    throw new InvalidSpotException(
                        $"Unknown size '{record?.Size}' (expected compact or large).");
                }

                if (record!.Available == null)
                {
                    throw new InvalidSpotException("Missing 'available' value.");
                }

                lot.AddSpot(new ParkingSpot(record.Id ?? string.Empty, size, record.Available.Value));
            }
            catch (InvalidSpotException ex)
            {
                Logger.Warn($"Skipping spot entry #{i + 1}: {ex.Message}");
            }
        }
    }

    /// <summary>Returns valid vehicles in file order. Bad entries are logged and skipped.</summary>
    public static List<Vehicle> LoadVehicles(ParkingData data)
    {
        var vehicles = new List<Vehicle>();
        List<VehicleRecord> records = data.Vehicles ?? new List<VehicleRecord>();

        for (int i = 0; i < records.Count; i++)
        {
            VehicleRecord record = records[i];
            try
            {
                if (!SizeParser.TryParse(record?.Size, out Size size))
                {
                    throw new InvalidVehicleException(
                        $"Unknown size '{record?.Size}' (expected compact or large).");
                }

                vehicles.Add(new Vehicle(record!.Plate ?? string.Empty, size));
            }
            catch (InvalidVehicleException ex)
            {
                Logger.Warn($"Skipping vehicle entry #{i + 1}: {ex.Message}");
            }
        }

        return vehicles;
    }
}