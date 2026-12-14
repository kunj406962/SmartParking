# Smart Parking Allocation System (C#)

Advanced Programming Final Exam Hackathon, Project 3.

**Team:**
Kunj Kalpeshkumar Patel
Zeynep Ozdemir
Temiloluwa Bankole
Sehajbir Kaur

## Project description

A console program that assigns parking spots to vehicles based on **size, availability and arrival order**. It assigns and releases spots, detects overflow (no suitable spot left), checks availability in parallel, and handles invalid vehicle and spot data without crashing.

Rules we chose (the brief does not set them):

- Sizes are `compact` and `large`.
- A compact vehicle may use a compact or a large spot, but a compact spot is preferred.
- A large vehicle may use only a large spot.
- Vehicles are served in file order (first come, first served).
- A vehicle that cannot be parked goes to an overflow list and is retried after every release.

## Why C#

- Static typing catches many mistakes at compile time (for example, `Size` is an enum, not a free string).
- Strong object-oriented features: encapsulation, properties with private setters, custom exception classes.
- JSON support is built in (`System.Text.Json`), so there are no extra packages.
- PLINQ (`AsParallel`) gives simple, safe parallel searching.

## System design

```
SmartParking/
├── Program.cs                  Entry point, demo flow, top-level error handling
├── Data/parking.json           Demo data (extra rows trigger overflow and errors)
├── Data/parking_starter.json   The original starter data from the brief
├── Models/                     Size, Vehicle, ParkingSpot, ParkingData (raw JSON records)
├── Services/                   AvailabilityChecker, ParkingLot, ParkingManager, DataLoader, Logger, InteractiveMenu
├── Exceptions/                 Four custom exceptions
└── Tests/SelfTests.cs          Dependency-free checks (dotnet run -- --selftest)
```

| Class | Responsibility |
|---|---|
| `Vehicle` | Holds a validated plate and size. |
| `ParkingSpot` | Holds its own state. `CanFit`, `Occupy` and `Release` enforce the size rules and block bad state changes. |
| `ParkingLot` | Owns the spots. `Assign` and `Release` run inside a `lock`. |
| `AvailabilityChecker` | The parallel search (PLINQ). |
| `ParkingManager` | Queue of arrivals, overflow list, retry after release, status report. |
| `DataLoader` | Reads the JSON and validates every entry, skipping bad ones. |

Fields are private and state changes go through methods (for example `ParkingSpot` has private setters).

## Parallel component

`AvailabilityChecker.FindAvailable` runs the spot list through PLINQ (`AsParallel().AsOrdered()`) and filters for free spots that fit the vehicle. `ParkingLot.Assign` calls it, then picks the compact spot first on the calling thread.

- **Why it is safe:** the parallel part only reads. `Assign` and `Release` share one `lock`, so two vehicles can never claim the same spot.
- **`AsOrdered()`** keeps lot order, so results are predictable and repeatable.
- **Honest note:** on a lot with a few spots PLINQ gives no speed-up. The design pays off on a large lot. `dotnet run -- --stress` compares sequential LINQ and PLINQ on 500,000 spots, and the result depends on the number of CPU cores.

## Exception handling strategy

| Exception | When | Recovery |
|---|---|---|
| `InvalidVehicleException` | Blank plate, bad size, vehicle already parked | Log and skip |
| `InvalidSpotException` | Blank ID, bad size, duplicate ID, occupying a taken spot, releasing a free spot | Log and skip |
| `ParkingFullException` | No suitable free spot | Vehicle goes to the overflow list |
| `VehicleNotFoundException` | Releasing a plate that is not parked | Show a message and continue |

- `DataLoader` catches bad entries one by one, so one bad row does not stop the load.
- `ParkingManager` catches the parking exceptions in `ProcessQueue`, `ReleaseVehicle` and the overflow retry.
- `Program.Main` catches `IOException` (missing file), `JsonException` (malformed file) and `AggregateException` (failed parallel check) and prints a clear message.
- Events and errors are written to the console and to `parking.log` next to the program.

## How to run

Requires the **.NET 8 SDK** or newer (the project targets `net8.0`).

```
dotnet run                                  # demo with Data/parking.json
dotnet run -- --interactive                 # menu: park, release, status, add spot
dotnet run -- Data/parking_starter.json     # the original two-spot starter data
dotnet run -- path/to/your.json             # any data file
dotnet run -- --selftest                    # 13 automated checks
dotnet run -- --stress                      # sequential vs parallel timing
```

**Interactive mode** (`--interactive` or `-i`) starts from the two-spot starter lot and shows a menu: park a vehicle, release a vehicle, show status, add a spot, or queue the vehicles from the data file. A full lot sends the vehicle to the overflow list, and a release or a new spot retries the waiting vehicles. Bad input (blank plate, unknown size, unknown plate, duplicate spot ID) shows a message and returns to the menu.

The default demo parks vehicles, shows a compact vehicle falling back to a large spot, sends two large vehicles to overflow, skips bad data, releases a vehicle so an overflow vehicle parks, and handles an unknown plate.

## Data format

```json
{
  "parkingSpots": [ {"id": "P1", "size": "compact", "available": true} ],
  "vehicles":     [ {"plate": "ABC123", "size": "compact"} ]
}
```
Property names ignore letter case. `available: false` means the spot is out of service.
