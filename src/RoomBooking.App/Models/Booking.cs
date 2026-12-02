namespace RoomBooking.App.Models;

public class Booking
{
    public Booking(string id, string roomId, TeachingSession session)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Booking ID is required.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(roomId))
        {
            throw new ArgumentException("Room ID is required.", nameof(roomId));
        }

        Id = id.Trim();
        RoomId = roomId.Trim();
        Session = session ?? throw new ArgumentNullException(nameof(session));
    }

    public string Id { get; }
    public string RoomId { get; }
    public TeachingSession Session { get; }

    public override string ToString()
    {
        return $"{Id,-6}{RoomId,-6}{Session.Date:yyyy-MM-dd}  {Session.StartTime:HH:mm}-{Session.EndTime:HH:mm}  " +
               $"{Session.ModuleName,-28}{Session.StudentCount,4} students";
    }
}
