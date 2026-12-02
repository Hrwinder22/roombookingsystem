using RoomBooking.App.Algorithms;
using RoomBooking.App.Data;
using RoomBooking.App.Exceptions;
using RoomBooking.App.Logging;
using RoomBooking.App.Models;
using RoomBooking.App.Rules;
using RoomBooking.App.Services;

namespace RoomBooking.App.UI;

public class ConsoleApplication
{
    private const string RoomHeader = "ID    Name                    Type            Cap.  Equipment";

    private readonly BookingService _service;
    private readonly IRoomRepository _roomRepository;
    private readonly IActivityLogger _logger;
    private readonly ConsoleInput _input;
    private readonly TextWriter _output;

    public ConsoleApplication(BookingService service, IRoomRepository roomRepository, IActivityLogger logger,
        ConsoleInput input, TextWriter output)
    {
        _service = service;
        _roomRepository = roomRepository;
        _logger = logger;
        _input = input;
        _output = output;
    }

    public void Run()
    {
        _logger.Log("Application started");

        try
        {
            bool running = true;
            while (running)
            {
                ShowMenu();
                int choice = _input.ReadInt("Select an option", 1, 7);
                running = Execute(choice);
            }
        }
        catch (EndOfInputException)
        {
            _output.WriteLine();
        }

        SaveRooms();
        _logger.Log("Application closed");
        _output.WriteLine("Goodbye.");
    }

    private void ShowMenu()
    {
        _output.WriteLine();
        _output.WriteLine("=== University Room Booking System ===");
        _output.WriteLine("1. View rooms");
        _output.WriteLine("2. Check room suitability");
        _output.WriteLine("3. Create a booking");
        _output.WriteLine("4. Search rooms");
        _output.WriteLine("5. Sort rooms");
        _output.WriteLine("6. View bookings");
        _output.WriteLine("7. Exit");
    }

    private bool Execute(int choice)
    {
        try
        {
            switch (choice)
            {
                case 1:
                    ViewRooms();
                    break;
                case 2:
                    CheckSuitability();
                    break;
                case 3:
                    CreateBooking();
                    break;
                case 4:
                    SearchRooms();
                    break;
                case 5:
                    SortRooms();
                    break;
                case 6:
                    ViewBookings();
                    break;
                case 7:
                    return false;
            }
        }
        catch (BookingException ex)
        {
            _output.WriteLine($"Booking not created: {ex.Message}");
            foreach (string reason in ex.Reasons)
            {
                _output.WriteLine($"  - {reason}");
            }
        }
        catch (DataStorageException ex)
        {
            _output.WriteLine($"File problem: {ex.Message}");
        }

        return true;
    }

    private void ViewRooms()
    {
        PrintRooms(_service.Rooms);
    }

    private void CheckSuitability()
    {
        TeachingSession session = ReadSession();
        string roomId = _input.ReadLine("Room ID to check (leave blank to check every room)");

        if (roomId.Length > 0)
        {
            Room? room = _service.FindRoomById(roomId);
            if (room == null)
            {
                _output.WriteLine($"No room with the ID '{roomId}' was found.");
                return;
            }

            PrintSuitability(room, session);
            return;
        }

        foreach (Room room in _service.Rooms)
        {
            PrintSuitability(room, session);
        }
    }

    private void PrintSuitability(Room room, TeachingSession session)
    {
        SuitabilityResult result = _service.Evaluate(room, session);
        _logger.Log($"CHECK {room.Id} for {session.ModuleName} on {session.TimeRange}: " +
                    (result.IsSuitable ? "suitable" : "not suitable"));

        if (result.IsSuitable)
        {
            _output.WriteLine($"{room.Id,-6}{room.Name,-24}SUITABLE");
            return;
        }

        _output.WriteLine($"{room.Id,-6}{room.Name,-24}NOT SUITABLE");
        foreach (string issue in result.Issues)
        {
            _output.WriteLine($"        - {issue}");
        }
    }

    private void CreateBooking()
    {
        TeachingSession session = ReadSession();

        List<Room> available = _service.FindAvailableRooms(session);
        if (available.Count == 0)
        {
            _output.WriteLine("No room satisfies the capacity, equipment and time requirements for this session.");
            return;
        }

        _output.WriteLine();
        _output.WriteLine("Rooms that can be booked:");
        PrintRooms(available);

        string roomId = _input.ReadRequired("Enter the ID of the room to book");
        Booking booking = _service.CreateBooking(roomId, session);

        _output.WriteLine($"Booking {booking.Id} created: {booking.RoomId} on {session.TimeRange} for {session.ModuleName}.");
    }

    private void SearchRooms()
    {
        string term = _input.ReadRequired("Enter a room ID or part of a room name");
        List<Room> results = _service.SearchRooms(term);

        if (results.Count == 0)
        {
            _output.WriteLine("No rooms matched that search.");
            return;
        }

        PrintRooms(results);
    }

    private void SortRooms()
    {
        IReadOnlyList<RoomSortOption> options = RoomSortOptions.All;
        for (int i = 0; i < options.Count; i++)
        {
            _output.WriteLine($"{i + 1}. {options[i].Label}");
        }

        int choice = _input.ReadInt("Sort by", 1, options.Count);
        PrintRooms(_service.SortRooms(options[choice - 1]));
    }

    private void ViewBookings()
    {
        List<Booking> bookings = _service.GetBookingsInOrder();
        if (bookings.Count == 0)
        {
            _output.WriteLine("There are no bookings yet.");
            return;
        }

        _output.WriteLine("ID    Room  Date        Time         Module                      Students");
        foreach (Booking booking in bookings)
        {
            _output.WriteLine(booking);
        }
    }

    private TeachingSession ReadSession()
    {
        string module = _input.ReadRequired("Module name");
        int students = _input.ReadInt("Number of students", 1, 1000);
        List<string> equipment = _input.ReadList("Required equipment, separated by commas (blank for none)");

        DateOnly date;
        while (true)
        {
            date = _input.ReadDate("Date");
            if (date >= DateOnly.FromDateTime(DateTime.Today))
            {
                break;
            }

            _output.WriteLine("The date cannot be in the past.");
        }

        TimeOnly start = _input.ReadTime("Start time");
        TimeOnly end;
        while (true)
        {
            end = _input.ReadTime("End time");
            if (end > start)
            {
                break;
            }

            _output.WriteLine("The end time must be after the start time.");
        }

        return new TeachingSession(module, students, equipment, date, start, end);
    }

    private void PrintRooms(IEnumerable<Room> rooms)
    {
        _output.WriteLine(RoomHeader);
        foreach (Room room in rooms)
        {
            _output.WriteLine(room);
        }
    }

    private void SaveRooms()
    {
        try
        {
            _roomRepository.Save(_service.Rooms);
        }
        catch (DataStorageException ex)
        {
            _output.WriteLine($"File problem: {ex.Message}");
            _logger.Log($"SAVE FAILED {ex.Message}");
        }
    }
}
