using System.Globalization;
using RoomBooking.App.Exceptions;

namespace RoomBooking.App.UI;

public class ConsoleInput
{
    private readonly TextReader _reader;
    private readonly TextWriter _writer;

    public ConsoleInput(TextReader reader, TextWriter writer)
    {
        _reader = reader;
        _writer = writer;
    }

    public string ReadLine(string prompt)
    {
        _writer.Write($"{prompt}: ");
        string? line = _reader.ReadLine();
        if (line == null)
        {
            throw new EndOfInputException();
        }

        return line.Trim();
    }

    public string ReadRequired(string prompt)
    {
        while (true)
        {
            string value = ReadLine(prompt);
            if (value.Length > 0)
            {
                return value;
            }

            _writer.WriteLine("This value cannot be empty.");
        }
    }

    public int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            string value = ReadLine(prompt);
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)
                && number >= min && number <= max)
            {
                return number;
            }

            _writer.WriteLine($"Please enter a whole number between {min} and {max}.");
        }
    }

    public DateOnly ReadDate(string prompt)
    {
        while (true)
        {
            string value = ReadLine($"{prompt} (yyyy-MM-dd)");
            if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None,
                    out DateOnly date))
            {
                return date;
            }

            _writer.WriteLine("That is not a valid date. Use the format yyyy-MM-dd, for example 2027-02-15.");
        }
    }

    public TimeOnly ReadTime(string prompt)
    {
        while (true)
        {
            string value = ReadLine($"{prompt} (HH:mm)");
            if (TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None,
                    out TimeOnly time))
            {
                return time;
            }

            _writer.WriteLine("That is not a valid time. Use the 24-hour format HH:mm, for example 14:30.");
        }
    }

    public List<string> ReadList(string prompt)
    {
        string value = ReadLine(prompt);
        return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
    }

    public bool ReadYesNo(string prompt)
    {
        while (true)
        {
            string value = ReadLine($"{prompt} (y/n)").ToLowerInvariant();
            if (value is "y" or "yes")
            {
                return true;
            }

            if (value is "n" or "no")
            {
                return false;
            }

            _writer.WriteLine("Please answer y or n.");
        }
    }
}
