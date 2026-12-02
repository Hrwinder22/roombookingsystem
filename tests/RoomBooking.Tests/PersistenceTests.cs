using RoomBooking.App.Data;
using RoomBooking.App.Exceptions;
using RoomBooking.App.Logging;
using RoomBooking.App.Models;

namespace RoomBooking.Tests;

public class PersistenceTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "RoomBookingTests_" + Guid.NewGuid().ToString("N"));

    public PersistenceTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        Directory.Delete(_folder, true);
    }

    private string PathFor(string name) => Path.Combine(_folder, name);

    [Fact]
    public void RoomFactory_CreatesTheRightSubclassForEachType()
    {
        Room standard = RoomFactory.Create(new RoomRecord { Type = "Standard", Id = "A", Name = "A", Capacity = 10 });
        Room lab = RoomFactory.Create(new RoomRecord { Type = "ComputerLab", Id = "B", Name = "B", Capacity = 10, Workstations = 8 });
        Room theatre = RoomFactory.Create(new RoomRecord { Type = "Lecture Theatre", Id = "C", Name = "C", Capacity = 100 });

        Assert.IsType<StandardRoom>(standard);
        Assert.IsType<ComputerLab>(lab);
        Assert.IsType<LectureTheatre>(theatre);
    }

    [Fact]
    public void RoomFactory_WithUnknownType_ThrowsDataStorageException()
    {
        Assert.Throws<DataStorageException>(() =>
            RoomFactory.Create(new RoomRecord { Type = "Cafeteria", Id = "X", Name = "X", Capacity = 10 }));
    }

    [Fact]
    public void RoomRepository_RoundTripsRoomsThroughJson()
    {
        var repository = new JsonRoomRepository(PathFor("rooms.json"));

        repository.Save(Samples.Rooms());
        List<Room> loaded = repository.Load();

        Assert.Equal(4, loaded.Count);
        Assert.Equal(36, loaded.OfType<ComputerLab>().Single().Workstations);
    }

    [Fact]
    public void RoomRepository_WithMissingFile_ThrowsDataStorageException()
    {
        var repository = new JsonRoomRepository(PathFor("missing.json"));

        Assert.Throws<DataStorageException>(() => repository.Load());
    }

    [Fact]
    public void RoomRepository_WithMalformedJson_ThrowsDataStorageException()
    {
        File.WriteAllText(PathFor("rooms.json"), "[ { \"id\": \"R1\", ");
        var repository = new JsonRoomRepository(PathFor("rooms.json"));

        Assert.Throws<DataStorageException>(() => repository.Load());
    }

    [Fact]
    public void BookingRepository_WithInvalidTimes_ThrowsDataStorageException()
    {
        File.WriteAllText(PathFor("bookings.json"),
            "[ { \"id\": \"B001\", \"roomId\": \"R1\", \"moduleName\": \"X\", \"studentCount\": 5, " +
            "\"date\": \"2027-01-01\", \"startTime\": \"12:00:00\", \"endTime\": \"10:00:00\" } ]");
        var repository = new JsonBookingRepository(PathFor("bookings.json"));

        Assert.Throws<DataStorageException>(() => repository.Load());
    }

    [Fact]
    public void BookingRepository_RoundTripsBookings()
    {
        var repository = new JsonBookingRepository(PathFor("bookings.json"));
        var booking = new Booking("B001", "R101", Samples.Session(20, new[] { "Projector" }));

        repository.Save(new[] { booking });
        Booking loaded = Assert.Single(repository.Load());

        Assert.Equal("R101", loaded.RoomId);
        Assert.Equal(booking.Session.TimeRange, loaded.Session.TimeRange);
        Assert.Equal("Projector", Assert.Single(loaded.Session.RequiredEquipment));
    }

    [Fact]
    public void FileActivityLogger_AppendsTimestampedLines()
    {
        var logger = new FileActivityLogger(PathFor("logs/activity.log"));

        logger.Log("first");
        logger.Log("second");

        string[] lines = File.ReadAllLines(PathFor("logs/activity.log"));
        Assert.Equal(2, lines.Length);
        Assert.EndsWith("| second", lines[1]);
    }
}
