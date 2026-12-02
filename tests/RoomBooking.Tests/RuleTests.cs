using RoomBooking.App.Models;
using RoomBooking.App.Rules;

namespace RoomBooking.Tests;

public class RuleTests
{
    private readonly SuitabilityChecker _checker = SuitabilityChecker.CreateDefault();

    [Fact]
    public void Room_WithEnoughCapacityAndEquipment_IsSuitable()
    {
        var room = new StandardRoom("R101", "Rutherford 101", 30, new[] { "Projector", "Whiteboard" });

        SuitabilityResult result = _checker.Evaluate(room, Samples.Session(25, new[] { "projector" }));

        Assert.True(result.IsSuitable);
    }

    [Fact]
    public void Room_TooSmall_IsRejectedForCapacity()
    {
        var room = new StandardRoom("R102", "Rutherford 102", 24, new[] { "Whiteboard" });

        SuitabilityResult result = _checker.Evaluate(room, Samples.Session(30));

        Assert.False(result.IsSuitable);
        Assert.Contains(result.Issues, issue => issue.Contains("Capacity"));
    }

    [Fact]
    public void Room_MissingEquipment_ListsTheMissingItems()
    {
        var room = new StandardRoom("R102", "Rutherford 102", 24, new[] { "Whiteboard" });

        SuitabilityResult result = _checker.Evaluate(room, Samples.Session(10, new[] { "Projector", "Microphone" }));

        Assert.False(result.IsSuitable);
        Assert.Contains(result.Issues, issue => issue.Contains("Projector") && issue.Contains("Microphone"));
    }

    [Fact]
    public void ComputerLab_WithFewerWorkstationsThanStudents_IsRejected()
    {
        var lab = new ComputerLab("LAB3", "Hopper Lab", 40, new[] { "Computers" }, 36);

        SuitabilityResult result = _checker.Evaluate(lab, Samples.Session(38));

        Assert.False(result.IsSuitable);
        Assert.Contains(result.Issues, issue => issue.Contains("workstations"));
    }

    [Fact]
    public void LectureTheatre_RejectsSmallGroups()
    {
        var theatre = new LectureTheatre("LT1", "Newton Theatre", 150, new[] { "Projector" });

        SuitabilityResult result = _checker.Evaluate(theatre, Samples.Session(LectureTheatre.MinimumAttendance - 1));

        Assert.False(result.IsSuitable);
    }

    [Fact]
    public void Sessions_OverlapOnlyWhenTimesIntersectOnTheSameDay()
    {
        TeachingSession morning = Samples.Session(start: "09:00", end: "11:00");

        Assert.True(morning.OverlapsWith(Samples.Session(start: "10:00", end: "12:00")));
        Assert.False(morning.OverlapsWith(Samples.Session(start: "11:00", end: "12:00")));
        Assert.False(morning.OverlapsWith(new TeachingSession("Other", 10, null, Samples.Day.AddDays(1),
            new TimeOnly(9, 0), new TimeOnly(11, 0))));
    }

    [Fact]
    public void TeachingSession_WithEndBeforeStart_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => Samples.Session(start: "12:00", end: "10:00"));
    }
}
