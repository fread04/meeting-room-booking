namespace MeetingRoomBooking.Api;

public sealed record Booking(Guid Id, DateTimeOffset Start, DateTimeOffset End);

public sealed record CreateBookingRequest(DateTimeOffset? Start, DateTimeOffset? End);

public sealed record ApiError(string Code, string Message);
