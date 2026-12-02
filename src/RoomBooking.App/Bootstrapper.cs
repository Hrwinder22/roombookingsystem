using RoomBooking.App.Data;
using RoomBooking.App.Exceptions;
using RoomBooking.App.Logging;
using RoomBooking.App.Models;
using RoomBooking.App.Rules;
using RoomBooking.App.Services;
using RoomBooking.App.UI;

namespace RoomBooking.App;

public static class Bootstrapper
{
    public static ConsoleApplication CreateApplication()
    {
        string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");

        IActivityLogger logger = new FileActivityLogger(Path.Combine(dataFolder, "activity.log"));
        IRoomRepository roomRepository = new JsonRoomRepository(Path.Combine(dataFolder, "rooms.json"));
        IBookingRepository bookingRepository = new JsonBookingRepository(Path.Combine(dataFolder, "bookings.json"));

        List<Room> rooms = LoadOrEmpty(roomRepository.Load, "rooms", logger);
        List<Booking> bookings = LoadOrEmpty(bookingRepository.Load, "bookings", logger);

        var service = new BookingService(rooms, bookings, bookingRepository, logger, SuitabilityChecker.CreateDefault());
        var input = new ConsoleInput(Console.In, Console.Out);

        return new ConsoleApplication(service, roomRepository, logger, input, Console.Out);
    }

    private static List<T> LoadOrEmpty<T>(Func<List<T>> load, string description, IActivityLogger logger)
    {
        try
        {
            List<T> items = load();
            logger.Log($"Loaded {items.Count} {description}");
            return items;
        }
        catch (DataStorageException ex)
        {
            Console.WriteLine($"Could not load {description}: {ex.Message}");
            Console.WriteLine($"Starting with no {description}.");
            logger.Log($"LOAD FAILED {description}: {ex.Message}");
            return new List<T>();
        }
    }
}
