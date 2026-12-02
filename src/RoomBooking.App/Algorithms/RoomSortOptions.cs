using RoomBooking.App.Models;

namespace RoomBooking.App.Algorithms;

public sealed record RoomSortOption(string Label, IComparer<Room> Comparer);

public static class RoomSortOptions
{
    public static readonly IComparer<Room> ById =
        Comparer<Room>.Create((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Id, b.Id));

    public static readonly IComparer<Room> ByName =
        Comparer<Room>.Create((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name));

    public static readonly IComparer<Room> ByCapacityAscending =
        Comparer<Room>.Create((a, b) => a.Capacity.CompareTo(b.Capacity));

    public static readonly IComparer<Room> ByCapacityDescending =
        Comparer<Room>.Create((a, b) => b.Capacity.CompareTo(a.Capacity));

    public static IReadOnlyList<RoomSortOption> All { get; } = new List<RoomSortOption>
    {
        new("Capacity (smallest first)", ByCapacityAscending),
        new("Capacity (largest first)", ByCapacityDescending),
        new("Name (A-Z)", ByName),
        new("Room ID", ById)
    };
}
