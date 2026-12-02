namespace RoomBooking.App.Models;

public abstract class Room
{
    private readonly List<string> _equipment;

    protected Room(string id, string name, int capacity, IEnumerable<string>? equipment)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Room ID is required.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Room name is required.", nameof(name));
        }

        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero.");
        }

        Id = id.Trim();
        Name = name.Trim();
        Capacity = capacity;
        _equipment = (equipment ?? Enumerable.Empty<string>())
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public string Id { get; }
    public string Name { get; }
    public int Capacity { get; }
    public IReadOnlyList<string> Equipment => _equipment;

    public abstract string RoomType { get; }

    public bool HasEquipment(string item)
    {
        return _equipment.Contains(item, StringComparer.OrdinalIgnoreCase);
    }

    public virtual IEnumerable<string> GetTypeSpecificIssues(TeachingSession session)
    {
        return Enumerable.Empty<string>();
    }

    public virtual string ExtraDetails => string.Empty;

    public override string ToString()
    {
        string equipment = _equipment.Count == 0 ? "none" : string.Join(", ", _equipment);
        string extra = string.IsNullOrEmpty(ExtraDetails) ? string.Empty : $" [{ExtraDetails}]";
        return $"{Id,-6}{Name,-24}{RoomType,-16}{Capacity,5}  {equipment}{extra}";
    }
}

public class StandardRoom : Room
{
    public StandardRoom(string id, string name, int capacity, IEnumerable<string>? equipment)
        : base(id, name, capacity, equipment)
    {
    }

    public override string RoomType => "Standard Room";
}

public class ComputerLab : Room
{
    public ComputerLab(string id, string name, int capacity, IEnumerable<string>? equipment, int workstations)
        : base(id, name, capacity, equipment)
    {
        if (workstations <= 0 || workstations > capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(workstations),
                "Workstations must be between 1 and the room capacity.");
        }

        Workstations = workstations;
    }

    public int Workstations { get; }

    public override string RoomType => "Computer Lab";

    public override string ExtraDetails => $"{Workstations} workstations";

    public override IEnumerable<string> GetTypeSpecificIssues(TeachingSession session)
    {
        if (Workstations < session.StudentCount)
        {
            yield return $"Only {Workstations} workstations are available for {session.StudentCount} students.";
        }
    }
}

public class LectureTheatre : Room
{
    public const int MinimumAttendance = 40;

    public LectureTheatre(string id, string name, int capacity, IEnumerable<string>? equipment)
        : base(id, name, capacity, equipment)
    {
    }

    public override string RoomType => "Lecture Theatre";

    public override string ExtraDetails => $"min. {MinimumAttendance} students";

    public override IEnumerable<string> GetTypeSpecificIssues(TeachingSession session)
    {
        if (session.StudentCount < MinimumAttendance)
        {
            yield return $"Lecture theatres are reserved for sessions of at least {MinimumAttendance} students.";
        }
    }
}
