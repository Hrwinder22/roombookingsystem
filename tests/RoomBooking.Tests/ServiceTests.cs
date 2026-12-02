using RoomBooking.App.Algorithms;
using RoomBooking.App.Exceptions;
using RoomBooking.App.Models;
using RoomBooking.App.Rules;
using RoomBooking.App.Services;

namespace RoomBooking.Tests;

public class ServiceTests
{
    private readonly InMemoryLogger _logger = new();
    private readonly InMemoryBookingRepository _repository = new();

    private BookingService CreateService(IEnumerable<Booking>? bookings = null)
    {
        return new BookingService(Samples.Rooms(), bookings ?? Enumerable.Empty<Booking>(), _repository, _logger,
            SuitabilityChecker.CreateDefault());
    }

    [Fact]
    public void CreateBooking_WithValidRoom_StoresSavesAndLogsTheBooking()
    {
        BookingService service = CreateService();

        Booking booking = service.CreateBooking("R101", Samples.Session(20, new[] { "Projector" }));

        Assert.Equal("B001", booking.Id);
        Assert.Single(service.Bookings);
        Assert.Equal(1, _repository.SaveCount);
        Assert.Contains(_logger.Entries, entry => entry.StartsWith("BOOKING CREATED"));
    }

    [Fact]
    public void CreateBooking_WhenTimeOverlapsExistingBooking_IsRejected()
    {
        var existing = new Booking("B001", "R101", Samples.Session(start: "09:00", end: "11:00"));
        BookingService service = CreateService(new[] { existing });

        var ex = Assert.Throws<BookingException>(() =>
            service.CreateBooking("R101", Samples.Session(start: "10:00", end: "12:00")));

        Assert.Contains(ex.Reasons, reason => reason.Contains("Already booked"));
        Assert.Single(service.Bookings);
        Assert.Equal(0, _repository.SaveCount);
    }

    [Fact]
    public void CreateBooking_BackToBackWithExistingBooking_IsAllowed()
    {
        var existing = new Booking("B001", "R101", Samples.Session(start: "09:00", end: "11:00"));
        BookingService service = CreateService(new[] { existing });

        Booking booking = service.CreateBooking("R101", Samples.Session(start: "11:00", end: "12:00"));

        Assert.Equal("B002", booking.Id);
    }

    [Fact]
    public void CreateBooking_ForUnknownRoom_ThrowsAndLogsRejection()
    {
        BookingService service = CreateService();

        Assert.Throws<BookingException>(() => service.CreateBooking("NOPE", Samples.Session()));

        Assert.Contains(_logger.Entries, entry => entry.StartsWith("BOOKING REJECTED"));
    }

    [Fact]
    public void SearchRooms_FindsRoomsByIdAndByPartialName()
    {
        BookingService service = CreateService();

        Assert.Equal("LT1", Assert.Single(service.SearchRooms("lt1")).Id);
        Assert.Equal(2, service.SearchRooms("Rutherford").Count);
        Assert.Empty(service.SearchRooms("Atlantis"));
    }

    [Fact]
    public void BinarySearch_ReturnsIndexOfIdOrMinusOne()
    {
        List<Room> rooms = SortAlgorithms.Sorted(Samples.Rooms(), RoomSortOptions.ById);

        int found = SearchAlgorithms.BinarySearch(rooms, "R102", r => r.Id, StringComparer.OrdinalIgnoreCase);
        int missing = SearchAlgorithms.BinarySearch(rooms, "ZZZ", r => r.Id, StringComparer.OrdinalIgnoreCase);

        Assert.Equal("R102", rooms[found].Id);
        Assert.Equal(-1, missing);
    }

    [Fact]
    public void InsertionSort_OrdersRoomsByCapacity()
    {
        List<Room> sorted = SortAlgorithms.Sorted(Samples.Rooms(), RoomSortOptions.ByCapacityAscending);

        Assert.Equal(new[] { 24, 30, 40, 150 }, sorted.Select(r => r.Capacity));
    }

    [Fact]
    public void SortRooms_DescendingCapacityPutsLargestFirst()
    {
        BookingService service = CreateService();

        List<Room> sorted = service.SortRooms(RoomSortOptions.All[1]);

        Assert.Equal("LT1", sorted[0].Id);
    }
}
