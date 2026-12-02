using System.Text.Json;
using RoomBooking.App.Exceptions;
using RoomBooking.App.Models;

namespace RoomBooking.App.Data;

public interface IRoomRepository
{
    List<Room> Load();
    void Save(IEnumerable<Room> rooms);
}

public interface IBookingRepository
{
    List<Booking> Load();
    void Save(IEnumerable<Booking> bookings);
}

public class BookingRecord
{
    public string Id { get; set; } = string.Empty;
    public string RoomId { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public List<string>? RequiredEquipment { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

internal static class JsonFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static List<T> Read<T>(string path, string description)
    {
        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new DataStorageException($"The {description} file was not found: {path}", ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new DataStorageException($"The {description} file could not be read: {ex.Message}", ex);
        }

        try
        {
            List<T>? items = JsonSerializer.Deserialize<List<T>>(json, Options);
            return items ?? throw new DataStorageException($"The {description} file is empty.");
        }
        catch (JsonException ex)
        {
            throw new DataStorageException($"The {description} file is malformed: {ex.Message}", ex);
        }
    }

    public static void Write<T>(string path, IEnumerable<T> items, string description)
    {
        try
        {
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, JsonSerializer.Serialize(items, Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new DataStorageException($"The {description} file could not be saved: {ex.Message}", ex);
        }
    }
}

public class JsonRoomRepository : IRoomRepository
{
    private readonly string _path;

    public JsonRoomRepository(string path)
    {
        _path = path;
    }

    public List<Room> Load()
    {
        List<RoomRecord> records = JsonFile.Read<RoomRecord>(_path, "room");
        var rooms = new List<Room>();
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (RoomRecord record in records)
        {
            Room room = RoomFactory.Create(record);
            if (!seenIds.Add(room.Id))
            {
                throw new DataStorageException($"The room file contains the ID '{room.Id}' more than once.");
            }

            rooms.Add(room);
        }

        return rooms;
    }

    public void Save(IEnumerable<Room> rooms)
    {
        JsonFile.Write(_path, rooms.Select(RoomFactory.ToRecord), "room");
    }
}

public class JsonBookingRepository : IBookingRepository
{
    private readonly string _path;

    public JsonBookingRepository(string path)
    {
        _path = path;
    }

    public List<Booking> Load()
    {
        List<BookingRecord> records = JsonFile.Read<BookingRecord>(_path, "booking");
        var bookings = new List<Booking>();
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (BookingRecord record in records)
        {
            try
            {
                var session = new TeachingSession(record.ModuleName, record.StudentCount, record.RequiredEquipment,
                    record.Date, record.StartTime, record.EndTime);
                var booking = new Booking(record.Id, record.RoomId, session);

                if (!seenIds.Add(booking.Id))
                {
                    throw new DataStorageException($"The booking file contains the ID '{booking.Id}' more than once.");
                }

                bookings.Add(booking);
            }
            catch (ArgumentException ex)
            {
                throw new DataStorageException($"Invalid booking '{record.Id}': {ex.Message}", ex);
            }
        }

        return bookings;
    }

    public void Save(IEnumerable<Booking> bookings)
    {
        IEnumerable<BookingRecord> records = bookings.Select(b => new BookingRecord
        {
            Id = b.Id,
            RoomId = b.RoomId,
            ModuleName = b.Session.ModuleName,
            StudentCount = b.Session.StudentCount,
            RequiredEquipment = b.Session.RequiredEquipment.ToList(),
            Date = b.Session.Date,
            StartTime = b.Session.StartTime,
            EndTime = b.Session.EndTime
        });

        JsonFile.Write(_path, records, "booking");
    }
}
