using RoomBooking.App.Exceptions;

namespace RoomBooking.App.Models;

public class RoomRecord
{
    public string Type { get; set; } = string.Empty;
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public List<string>? Equipment { get; set; }
    public int? Workstations { get; set; }
}

public static class RoomFactory
{
    public static Room Create(RoomRecord record)
    {
        if (record == null)
        {
            throw new DataStorageException("A room entry in the file is empty.");
        }

        try
        {
            string type = (record.Type ?? string.Empty).Replace(" ", string.Empty).ToLowerInvariant();

            return type switch
            {
                "standard" or "standardroom" =>
                    new StandardRoom(record.Id, record.Name, record.Capacity, record.Equipment),
                "computerlab" =>
                    new ComputerLab(record.Id, record.Name, record.Capacity, record.Equipment,
                        record.Workstations ?? throw new ArgumentException("A computer lab needs a workstation count.")),
                "lecturetheatre" =>
                    new LectureTheatre(record.Id, record.Name, record.Capacity, record.Equipment),
                _ => throw new ArgumentException($"Unknown room type '{record.Type}'.")
            };
        }
        catch (ArgumentException ex)
        {
            throw new DataStorageException($"Invalid room '{record.Id}': {ex.Message}", ex);
        }
    }

    public static RoomRecord ToRecord(Room room)
    {
        string type = room switch
        {
            ComputerLab => "ComputerLab",
            LectureTheatre => "LectureTheatre",
            _ => "Standard"
        };

        return new RoomRecord
        {
            Type = type,
            Id = room.Id,
            Name = room.Name,
            Capacity = room.Capacity,
            Equipment = room.Equipment.ToList(),
            Workstations = (room as ComputerLab)?.Workstations
        };
    }
}
