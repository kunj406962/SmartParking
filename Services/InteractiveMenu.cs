using SmartParking.Exceptions;
using SmartParking.Models;

namespace SmartParking.Services;

/// <summary>
/// Keyboard-driven menu on top of ParkingManager.
/// Every action reuses the same classes and exception handling as the demo.
/// </summary>
public class InteractiveMenu
{
    private readonly ParkingLot _lot;
    private readonly ParkingManager _manager;
    private readonly ParkingData _data;

    public InteractiveMenu(ParkingLot lot, ParkingManager manager, ParkingData data)
    {
        _lot = lot;
        _manager = manager;
        _data = data;
    }

    public void Run()
    {
        Console.WriteLine("=== Smart Parking Allocation System (interactive) ===");
        Console.WriteLine($"Lot ready with {_lot.GetSpots().Count} spot(s).");

        while (true)
        {
            PrintMenu();
            string? choice = Prompt("Choose an option");
            if (choice == null)
            {
                return; // input ended (Ctrl+D / Ctrl+Z)
            }

            try
            {
                switch (choice.Trim())
                {
                    case "1": ParkVehicle(); break;
                    case "2": ReleaseVehicle(); break;
                    case "3": _manager.PrintStatus(); break;
                    case "4": AddSpot(); break;
                    case "5": QueueVehiclesFromFile(); break;
                    case "0":
                    case "q":
                        Console.WriteLine("Goodbye.");
                        return;
                    default:
                        Logger.Warn($"'{choice}' is not a menu option. Enter a number from the list.");
                        break;
                }
            }
            catch (AggregateException ex)
            {
                Logger.Error($"A parallel availability check failed: {ex.Flatten().InnerException?.Message ?? ex.Message}");
            }
        }
    }

    private static void PrintMenu()
    {
        Console.WriteLine();
        Console.WriteLine("  1) Park a vehicle");
        Console.WriteLine("  2) Release a vehicle");
        Console.WriteLine("  3) Show status");
        Console.WriteLine("  4) Add a parking spot");
        Console.WriteLine("  5) Queue the vehicles from the data file");
        Console.WriteLine("  0) Exit");
    }

    private void ParkVehicle()
    {
        string? plate = Prompt("Plate");
        if (plate == null) return;

        Size? size = ReadSize();
        if (size == null) return;

        try
        {
            _manager.AddToQueue(new Vehicle(plate, size.Value));
            _manager.ProcessQueue();
        }
        catch (InvalidVehicleException ex)
        {
            Logger.Warn($"Vehicle rejected: {ex.Message}");
        }
    }

    private void ReleaseVehicle()
    {
        string? plate = Prompt("Plate to release");
        if (plate == null) return;

        _manager.ReleaseVehicle(plate);
    }

    private void AddSpot()
    {
        string? id = Prompt("New spot ID");
        if (id == null) return;

        Size? size = ReadSize();
        if (size == null) return;

        try
        {
            _lot.AddSpot(new ParkingSpot(id, size.Value, true));
            Logger.Info($"Added spot {id.Trim()} ({size.Value}).");
            _manager.RetryOverflow(); // a new spot may fit a waiting vehicle
        }
        catch (InvalidSpotException ex)
        {
            Logger.Warn($"Spot rejected: {ex.Message}");
        }
    }

    private void QueueVehiclesFromFile()
    {
        List<Vehicle> vehicles = DataLoader.LoadVehicles(_data);
        Console.WriteLine($"Queued {vehicles.Count} vehicle(s) from the data file.");

        foreach (Vehicle vehicle in vehicles)
        {
            _manager.AddToQueue(vehicle);
        }
        _manager.ProcessQueue();
    }

    private static Size? ReadSize()
    {
        string? text = Prompt("Size (compact or large, or c / l)");
        if (text == null) return null;

        text = text.Trim().ToLowerInvariant();
        if (text == "c") text = "compact";
        if (text == "l") text = "large";

        if (SizeParser.TryParse(text, out Size size))
        {
            return size;
        }

        Logger.Warn($"Unknown size '{text}'. Enter compact or large.");
        return null;
    }

    private static string? Prompt(string label)
    {
        Console.Write($"{label}: ");
        return Console.ReadLine();
    }
}
