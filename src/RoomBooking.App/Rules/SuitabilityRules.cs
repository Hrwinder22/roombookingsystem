using RoomBooking.App.Models;

namespace RoomBooking.App.Rules;

public interface ISuitabilityRule
{
    IEnumerable<string> Check(Room room, TeachingSession session);
}

public class CapacityRule : ISuitabilityRule
{
    public IEnumerable<string> Check(Room room, TeachingSession session)
    {
        if (room.Capacity < session.StudentCount)
        {
            yield return $"Capacity is {room.Capacity} but {session.StudentCount} students need a seat.";
        }
    }
}

public class EquipmentRule : ISuitabilityRule
{
    public IEnumerable<string> Check(Room room, TeachingSession session)
    {
        List<string> missing = session.RequiredEquipment.Where(item => !room.HasEquipment(item)).ToList();
        if (missing.Count > 0)
        {
            yield return $"Missing equipment: {string.Join(", ", missing)}.";
        }
    }
}

public class RoomTypeRule : ISuitabilityRule
{
    public IEnumerable<string> Check(Room room, TeachingSession session)
    {
        return room.GetTypeSpecificIssues(session);
    }
}

public sealed record SuitabilityResult(IReadOnlyList<string> Issues)
{
    public bool IsSuitable => Issues.Count == 0;
}

public class SuitabilityChecker
{
    private readonly IReadOnlyList<ISuitabilityRule> _rules;

    public SuitabilityChecker(IEnumerable<ISuitabilityRule> rules)
    {
        _rules = rules.ToList();
    }

    public static SuitabilityChecker CreateDefault()
    {
        return new SuitabilityChecker(new ISuitabilityRule[]
        {
            new CapacityRule(),
            new EquipmentRule(),
            new RoomTypeRule()
        });
    }

    public SuitabilityResult Evaluate(Room room, TeachingSession session)
    {
        List<string> issues = _rules.SelectMany(rule => rule.Check(room, session)).ToList();
        return new SuitabilityResult(issues);
    }
}
