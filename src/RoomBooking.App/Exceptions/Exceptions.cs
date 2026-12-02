namespace RoomBooking.App.Exceptions;

public class DataStorageException : Exception
{
    public DataStorageException(string message) : base(message)
    {
    }

    public DataStorageException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

public class BookingException : Exception
{
    public BookingException(string message, IEnumerable<string>? reasons = null) : base(message)
    {
        Reasons = reasons?.ToList() ?? new List<string>();
    }

    public IReadOnlyList<string> Reasons { get; }
}

public class EndOfInputException : Exception
{
    public EndOfInputException() : base("The input stream has ended.")
    {
    }
}
