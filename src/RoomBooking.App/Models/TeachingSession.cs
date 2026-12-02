namespace RoomBooking.App.Models;

public class TeachingSession
{
    private readonly List<string> _requiredEquipment;

    public TeachingSession(string moduleName, int studentCount, IEnumerable<string>? requiredEquipment,
        DateOnly date, TimeOnly startTime, TimeOnly endTime)
    {
        if (string.IsNullOrWhiteSpace(moduleName))
        {
            throw new ArgumentException("Module name is required.", nameof(moduleName));
        }

        if (studentCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(studentCount), "Student count must be greater than zero.");
        }

        if (endTime <= startTime)
        {
            throw new ArgumentException("End time must be after the start time.", nameof(endTime));
        }

        ModuleName = moduleName.Trim();
        StudentCount = studentCount;
        Date = date;
        StartTime = startTime;
        EndTime = endTime;
        _requiredEquipment = (requiredEquipment ?? Enumerable.Empty<string>())
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public string ModuleName { get; }
    public int StudentCount { get; }
    public IReadOnlyList<string> RequiredEquipment => _requiredEquipment;
    public DateOnly Date { get; }
    public TimeOnly StartTime { get; }
    public TimeOnly EndTime { get; }

    public bool OverlapsWith(TeachingSession other)
    {
        return Date == other.Date && StartTime < other.EndTime && other.StartTime < EndTime;
    }

    public string TimeRange => $"{Date:yyyy-MM-dd} {StartTime:HH:mm}-{EndTime:HH:mm}";
}
