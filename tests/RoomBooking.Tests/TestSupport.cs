using RoomBooking.App.Data;
using RoomBooking.App.Logging;
using RoomBooking.App.Models;

namespace RoomBooking.Tests;

internal class InMemoryLogger : IActivityLogger
{
    public List<string> Entries { get; } = new();

    public void Log(string message) => Entries.Add(message);
}

internal class InMemoryBookingRepository : IBookingRepository
{
    public List<Booking> Saved { get; private set; } = new();
    public int SaveCount { get; private set; }

    public List<Booking> Load() => Saved.ToList();

    public void Save(IEnumerable<Booking> bookings)
    {
        Saved = bookings.ToList();
        SaveCount++;
    }
}

internal static class Samples
{
    public static readonly DateOnly Day = new(2027, 3, 1);

    public static TeachingSession Session(int students = 20, string[]? equipment = null,
        string start = "09:00", string end = "11:00", string module = "CET2007")
    {
        return new TeachingSession(module, students, equipment ?? Array.Empty<string>(), Day,
            TimeOnly.Parse(start), TimeOnly.Parse(end));
    }

    public static List<Room> Rooms()
    {
        return new List<Room>
        {
            new LectureTheatre("LT1", "Newton Theatre", 150, new[] { "Projector", "Microphone" }),
            new StandardRoom("R102", "Rutherford 102", 24, new[] { "Whiteboard" }),
            new ComputerLab("LAB3", "Hopper Lab", 40, new[] { "Computers", "Projector" }, 36),
            new StandardRoom("R101", "Rutherford 101", 30, new[] { "Projector", "Whiteboard" })
        };
    }
}
