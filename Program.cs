using System.Diagnostics;
using System.Text.Json;
using SmartParking.Models;
using SmartParking.Services;

namespace SmartParking;

internal static class Program
{
    private static int Main(string[] args)
    {

        if (args.Contains("--stress"))
        {
            return RunStressDemo();
        }

        bool interactive = args.Contains("--interactive") || args.Contains("-i");

        // The menu starts from the small starter lot; the demo uses the extended data.
        string defaultFile = interactive ? "parking_starter.json" : "parking.json";
        string path = args.FirstOrDefault(a => !a.StartsWith("-"))
                      ?? Path.Combine(AppContext.BaseDirectory, "Data", defaultFile);

        Logger.LogFilePath = Path.Combine(AppContext.BaseDirectory, "parking.log");

        try
        {
            if (interactive)
            {
                RunInteractive(path);
            }
            else
            {
                RunDemo(path);
            }
            return 0;
        }
        catch (FileNotFoundException)
        {
            Logger.Error($"Data file not found: {path}");
        }
        catch (IOException ex)
        {
            Logger.Error($"Could not read the data file: {ex.Message}");
        }
        catch (JsonException ex)
        {
            Logger.Error($"The data file is not valid parking JSON: {ex.Message}");
        }
        catch (AggregateException ex)
        {
            Logger.Error($"A parallel availability check failed: {ex.Flatten().InnerException?.Message ?? ex.Message}");
        }

        return 1;
    }

    private static void RunInteractive(string path)
    {
        var lot = new ParkingLot(new AvailabilityChecker());
        var manager = new ParkingManager(lot);

        ParkingData data = DataLoader.Load(path);
        DataLoader.LoadSpots(data, lot);

        new InteractiveMenu(lot, manager, data).Run();
    }

    private static void RunDemo(string path)
    {
        Console.WriteLine("=== Smart Parking Allocation System ===");
        Console.WriteLine($"Data file: {path}");
        Console.WriteLine();

        var checker = new AvailabilityChecker();
        var lot = new ParkingLot(checker);
        var manager = new ParkingManager(lot);

        ParkingData data = DataLoader.Load(path);
        DataLoader.LoadSpots(data, lot);
        List<Vehicle> vehicles = DataLoader.LoadVehicles(data);

        Console.WriteLine();
        Console.WriteLine($"Loaded {lot.GetSpots().Count} spot(s) and {vehicles.Count} vehicle(s).");
        Console.WriteLine();

        Console.WriteLine("--- Processing arrivals (first come, first served) ---");
        foreach (Vehicle vehicle in vehicles)
        {
            manager.AddToQueue(vehicle);
        }
        manager.ProcessQueue();
        manager.PrintStatus();

        Console.WriteLine("--- Releasing GHI111 (overflow vehicles retry) ---");
        manager.ReleaseVehicle("GHI111");
        manager.PrintStatus();

        Console.WriteLine("--- Releasing an unknown plate (error handling) ---");
        manager.ReleaseVehicle("ZZZ999");
        manager.PrintStatus();
    }

    // Optional: shows how the parallel search behaves on a large lot.
    private static int RunStressDemo()
    {
        const int spotCount = 500_000;
        var spots = new List<ParkingSpot>(spotCount);
        for (int i = 0; i < spotCount; i++)
        {
            bool freeNearTheEnd = i >= spotCount - 3;
            spots.Add(new ParkingSpot($"S{i}", i % 4 == 0 ? Size.Large : Size.Compact, freeNearTheEnd));
        }

        var checker = new AvailabilityChecker();
        checker.FindAvailable(spots, Size.Compact); // warm-up

        var timer = Stopwatch.StartNew();
        List<ParkingSpot> sequential = spots.Where(s => s.IsAvailable && s.CanFit(Size.Compact)).ToList();
        timer.Stop();
        long sequentialMs = timer.ElapsedMilliseconds;

        timer.Restart();
        List<ParkingSpot> parallel = checker.FindAvailable(spots, Size.Compact);
        timer.Stop();

        Console.WriteLine($"Lot size: {spotCount:N0} spots, {Environment.ProcessorCount} CPU core(s)");
        Console.WriteLine($"Sequential LINQ: {sequentialMs} ms, found {sequential.Count}");
        Console.WriteLine($"Parallel PLINQ : {timer.ElapsedMilliseconds} ms, found {parallel.Count}");
        Console.WriteLine("Results can vary by machine. On small lots PLINQ is not faster.");
        return 0;
    }
}
