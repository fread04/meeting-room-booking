using MeetingRoomBooking.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<BookingStore>();
var app = builder.Build();

app.MapPost("/bookings", IResult (CreateBookingRequest request, BookingStore store) =>
{
    if (request.Start is not { } start || request.End is not { } end)
    {
        return Results.BadRequest(new ApiError("missing_time", "Start and end are required."));
    }

    if (start >= end)
    {
        return Results.BadRequest(new ApiError("invalid_interval", "Start must be earlier than end."));
    }

    var booking = store.TryCreate(start, end);
    return booking is null
        ? Results.Conflict(new ApiError("booking_conflict", "The requested time overlaps an existing booking."))
        : Results.Json(booking, statusCode: StatusCodes.Status201Created);
});

app.MapGet("/bookings", (BookingStore store) => Results.Ok(store.GetAll()));

app.MapDelete("/bookings/{id:guid}", IResult (Guid id, BookingStore store) =>
    store.Delete(id)
        ? Results.NoContent()
        : Results.NotFound(new ApiError("booking_not_found", "Booking was not found.")));

app.Run();

// Exposes the application entry point to WebApplicationFactory in the test project.
public partial class Program { }
