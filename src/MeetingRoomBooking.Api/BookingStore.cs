namespace MeetingRoomBooking.Api;

public sealed class BookingStore
{
    private readonly object _gate = new();
    private readonly List<Booking> _bookings = [];

    public Booking? TryCreate(DateTimeOffset start, DateTimeOffset end)
    {
        if (start >= end)
        {
            throw new ArgumentException("Start must be earlier than end.");
        }

        lock (_gate)
        {
            // Half-open intervals [start, end): touching endpoints do not overlap.
            if (_bookings.Any(existing => start < existing.End && end > existing.Start))
            {
                return null;
            }

            var booking = new Booking(Guid.NewGuid(), start.ToUniversalTime(), end.ToUniversalTime());
            _bookings.Add(booking);
            return booking;
        }
    }

    public Booking[] GetAll()
    {
        lock (_gate)
        {
            return _bookings.OrderBy(booking => booking.Start).ToArray();
        }
    }

    public bool Delete(Guid id)
    {
        lock (_gate)
        {
            return _bookings.RemoveAll(booking => booking.Id == id) != 0;
        }
    }
}
