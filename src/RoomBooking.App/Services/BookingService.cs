using RoomBooking.App.Algorithms;
using RoomBooking.App.Data;
using RoomBooking.App.Exceptions;
using RoomBooking.App.Logging;
using RoomBooking.App.Models;
using RoomBooking.App.Rules;

namespace RoomBooking.App.Services;

public class BookingService
{
    private readonly List<Room> _rooms;
    private readonly List<Booking> _bookings;
    private readonly IBookingRepository _bookingRepository;
    private readonly IActivityLogger _logger;
    private readonly SuitabilityChecker _checker;

    public BookingService(IEnumerable<Room> rooms, IEnumerable<Booking> bookings,
        IBookingRepository bookingRepository, IActivityLogger logger, SuitabilityChecker checker)
    {
        // Kept ordered by ID so that rooms can be found with a binary search.
        _rooms = SortAlgorithms.Sorted(rooms, RoomSortOptions.ById);
        _bookings = bookings.ToList();
        _bookingRepository = bookingRepository;
        _logger = logger;
        _checker = checker;
    }

    public IReadOnlyList<Room> Rooms => _rooms;
    public IReadOnlyList<Booking> Bookings => _bookings;

    public Room? FindRoomById(string id)
    {
        int index = SearchAlgorithms.BinarySearch(_rooms, id.Trim(), r => r.Id, StringComparer.OrdinalIgnoreCase);
        return index >= 0 ? _rooms[index] : null;
    }

    public List<Room> SearchRooms(string term)
    {
        term = term.Trim();
        var results = new List<Room>();

        Room? exact = FindRoomById(term);
        if (exact != null)
        {
            results.Add(exact);
        }

        List<Room> partial = SearchAlgorithms.LinearSearch(_rooms, r =>
            r.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            r.Id.Contains(term, StringComparison.OrdinalIgnoreCase));

        results.AddRange(partial.Where(r => !results.Contains(r)));

        _logger.Log($"SEARCH \"{term}\" returned {results.Count} room(s)");
        return results;
    }

    public List<Room> SortRooms(RoomSortOption option)
    {
        List<Room> sorted = SortAlgorithms.Sorted(_rooms, option.Comparer);
        _logger.Log($"SORT rooms by {option.Label}");
        return sorted;
    }

    public List<Booking> GetBookingsInOrder()
    {
        var comparer = Comparer<Booking>.Create((a, b) =>
        {
            int byDate = a.Session.Date.CompareTo(b.Session.Date);
            return byDate != 0 ? byDate : a.Session.StartTime.CompareTo(b.Session.StartTime);
        });

        return SortAlgorithms.Sorted(_bookings, comparer);
    }

    public Booking? FindConflictingBooking(Room room, TeachingSession session)
    {
        return SearchAlgorithms
            .LinearSearch(_bookings, b => string.Equals(b.RoomId, room.Id, StringComparison.OrdinalIgnoreCase)
                                          && b.Session.OverlapsWith(session))
            .FirstOrDefault();
    }

    public SuitabilityResult Evaluate(Room room, TeachingSession session)
    {
        var issues = new List<string>(_checker.Evaluate(room, session).Issues);

        Booking? conflict = FindConflictingBooking(room, session);
        if (conflict != null)
        {
            issues.Add($"Already booked for {conflict.Session.ModuleName} " +
                       $"({conflict.Session.StartTime:HH:mm}-{conflict.Session.EndTime:HH:mm}).");
        }

        return new SuitabilityResult(issues);
    }

    public List<Room> FindAvailableRooms(TeachingSession session)
    {
        return _rooms.Where(room => Evaluate(room, session).IsSuitable).ToList();
    }

    public Booking CreateBooking(string roomId, TeachingSession session)
    {
        Room? room = FindRoomById(roomId);
        if (room == null)
        {
            _logger.Log($"BOOKING REJECTED room '{roomId}' does not exist");
            throw new BookingException($"Room '{roomId}' does not exist.");
        }

        SuitabilityResult result = Evaluate(room, session);
        if (!result.IsSuitable)
        {
            _logger.Log($"BOOKING REJECTED {room.Id} for {session.ModuleName} on {session.TimeRange}: " +
                        string.Join(" ", result.Issues));
            throw new BookingException($"{room.Name} cannot be booked for this session.", result.Issues);
        }

        var booking = new Booking(NextBookingId(), room.Id, session);
        _bookings.Add(booking);

        try
        {
            _bookingRepository.Save(_bookings);
        }
        catch (DataStorageException ex)
        {
            _bookings.Remove(booking);
            _logger.Log($"BOOKING FAILED {room.Id} for {session.ModuleName}: {ex.Message}");
            throw;
        }

        _logger.Log($"BOOKING CREATED {booking.Id} {room.Id} for {session.ModuleName} " +
                    $"({session.StudentCount} students) on {session.TimeRange}");
        return booking;
    }

    private string NextBookingId()
    {
        int highest = 0;
        foreach (Booking booking in _bookings)
        {
            if (booking.Id.Length > 1 && int.TryParse(booking.Id.AsSpan(1), out int number) && number > highest)
            {
                highest = number;
            }
        }

        return $"B{highest + 1:D3}";
    }
}
