# University Room Booking System

Console application (C#, .NET 10, Visual Studio 2026) for CET2007 Systems Design and Development, Scenario 3.
Staff can view rooms, check whether a room suits a teaching session, create bookings, search and sort rooms,
and view bookings. Rooms and bookings are stored as JSON and every action is written to a text log.

## Running it

1. Open `RoomBookingSystem.slnx` in Visual Studio 2026.
2. Set `RoomBooking.App` as the startup project and press F5.
3. Run the tests with Test Explorer, or `dotnet test` from the solution folder.

Data files live in `src/RoomBooking.App/Data` (`rooms.json`, `bookings.json`, `activity.log`) and are copied next to the
executable. Bookings are saved to the copy in the output folder.

## Booking rules

A booking is only created when all of these hold:

- the room capacity covers the number of students
- the room has every required item of equipment
- room-type rules pass (a Computer Lab needs a workstation per student, a Lecture Theatre is reserved for 40+ students)
- no existing booking in the same room overlaps the requested time (back-to-back sessions are allowed)

## Project layout

| Folder | Contents |
| --- | --- |
| `Models` | `Room` and its subclasses, `TeachingSession`, `Booking`, `RoomFactory` |
| `Rules` | `ISuitabilityRule` implementations and `SuitabilityChecker` |
| `Algorithms` | generic linear search, binary search, insertion sort, room comparers |
| `Data` | JSON repositories and sample data |
| `Logging` | `IActivityLogger` and the file logger |
| `Services` | `BookingService`, the application logic |
| `UI` | `ConsoleApplication` (menus) and `ConsoleInput` (validated input) |

`Program.cs` only calls `Bootstrapper`, which wires the objects together.

## Design choices

- **Inheritance and polymorphism**: `Room` is abstract; `StandardRoom`, `ComputerLab` and `LectureTheatre` override
  `GetTypeSpecificIssues`, so each room type applies its own requirement without type checks in the service.
- **Factory pattern**: `RoomFactory` builds the right `Room` subclass from a JSON record and rejects unknown types.
- **Strategy pattern**: each suitability check is an `ISuitabilityRule`; `SuitabilityChecker` runs a list of them.
  Sorting uses interchangeable `IComparer<Room>` strategies.
- **Repository pattern**: `IRoomRepository` and `IBookingRepository` hide JSON storage from the service, which lets the
  tests use in-memory fakes.
- **Algorithms**: rooms are kept ordered by ID and found with a binary search; name and partial matches use a linear
  search; sorting uses a manual insertion sort. All are generic and run on the real room and booking lists.
- **Error handling**: file problems and bad data become `DataStorageException`; rule failures become
  `BookingException` with the reasons; console input is re-prompted until valid.

## UML class diagram

```mermaid
classDiagram
    class Room {
        <<abstract>>
        +string Id
        +string Name
        +int Capacity
        +IReadOnlyList~string~ Equipment
        +RoomType string
        +HasEquipment(item) bool
        +GetTypeSpecificIssues(session) IEnumerable~string~
    }
    class StandardRoom
    class ComputerLab {
        +int Workstations
    }
    class LectureTheatre {
        +MinimumAttendance int
    }
    Room <|-- StandardRoom
    Room <|-- ComputerLab
    Room <|-- LectureTheatre

    class TeachingSession {
        +string ModuleName
        +int StudentCount
        +DateOnly Date
        +TimeOnly StartTime
        +TimeOnly EndTime
        +OverlapsWith(other) bool
    }
    class Booking {
        +string Id
        +string RoomId
    }
    Booking --> TeachingSession
    Booking ..> Room : roomId

    class RoomFactory {
        +Create(record) Room$
    }
    RoomFactory ..> Room : creates

    class ISuitabilityRule {
        <<interface>>
        +Check(room, session) IEnumerable~string~
    }
    class CapacityRule
    class EquipmentRule
    class RoomTypeRule
    ISuitabilityRule <|.. CapacityRule
    ISuitabilityRule <|.. EquipmentRule
    ISuitabilityRule <|.. RoomTypeRule
    class SuitabilityChecker {
        +Evaluate(room, session) SuitabilityResult
    }
    SuitabilityChecker o--> ISuitabilityRule

    class IRoomRepository {
        <<interface>>
    }
    class IBookingRepository {
        <<interface>>
    }
    class JsonRoomRepository
    class JsonBookingRepository
    IRoomRepository <|.. JsonRoomRepository
    IBookingRepository <|.. JsonBookingRepository
    JsonRoomRepository ..> RoomFactory

    class IActivityLogger {
        <<interface>>
        +Log(message)
    }
    class FileActivityLogger
    IActivityLogger <|.. FileActivityLogger

    class BookingService {
        +FindRoomById(id) Room
        +SearchRooms(term) List~Room~
        +SortRooms(option) List~Room~
        +Evaluate(room, session) SuitabilityResult
        +CreateBooking(roomId, session) Booking
    }
    BookingService o--> Room
    BookingService o--> Booking
    BookingService --> SuitabilityChecker
    BookingService --> IBookingRepository
    BookingService --> IActivityLogger

    class ConsoleApplication {
        +Run()
    }
    class ConsoleInput
    ConsoleApplication --> BookingService
    ConsoleApplication --> ConsoleInput
    ConsoleApplication --> IRoomRepository
```

## UML sequence diagram: creating a booking

```mermaid
sequenceDiagram
    actor Staff
    participant UI as ConsoleApplication
    participant Svc as BookingService
    participant Chk as SuitabilityChecker
    participant Repo as IBookingRepository
    participant Log as IActivityLogger

    Staff->>UI: choose "Create a booking" and enter session details
    UI->>Svc: FindAvailableRooms(session)
    Svc->>Chk: Evaluate(room, session) for each room
    Svc-->>UI: rooms that fit and are free
    Staff->>UI: choose a room ID
    UI->>Svc: CreateBooking(roomId, session)
    Svc->>Svc: FindRoomById (binary search)
    Svc->>Chk: Evaluate(room, session)
    Svc->>Svc: FindConflictingBooking (overlap check)
    alt any rule fails
        Svc->>Log: Log("BOOKING REJECTED ...")
        Svc-->>UI: BookingException(reasons)
        UI-->>Staff: show reasons
    else all rules pass
        Svc->>Repo: Save(bookings)
        Svc->>Log: Log("BOOKING CREATED ...")
        Svc-->>UI: Booking
        UI-->>Staff: confirmation
    end
```

## Tests

`tests/RoomBooking.Tests` (xUnit) covers the suitability rules, overlap detection, booking creation and rejection,
searching, sorting, the room factory, JSON round trips, missing and malformed files, and the file logger.
