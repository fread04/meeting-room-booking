using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;

namespace MeetingRoomBooking.Api.Tests;

[TestFixture]
public sealed class BookingApiTests
{
    private BookingApiFactory _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new BookingApiFactory();
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task CreateBooking_WithValidInterval_PersistsBooking()
    {
        Assert.That(await ReadBookings(), Is.Empty);
        var start = At("10:00");
        var end = At("11:00");

        using var response = await _client.PostAsJsonAsync("/bookings", new { start, end });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var created = await ReadBooking(response);
        Assert.Multiple(() =>
        {
            Assert.That(created.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(created.Start, Is.EqualTo(start));
            Assert.That(created.End, Is.EqualTo(end));
        });

        var bookings = await ReadBookings();
        Assert.That(bookings, Has.Length.EqualTo(1));
        Assert.That(bookings[0], Is.EqualTo(created));
    }

    [TestCase("08:00", "09:00", 201, null, TestName = "Interval_EntirelyBefore_IsAllowed")]
    [TestCase("09:00", "10:00", 201, null, TestName = "Interval_TouchesStart_IsAllowed")]
    [TestCase("11:00", "12:00", 201, null, TestName = "Interval_TouchesEnd_IsAllowed")]
    [TestCase("12:00", "13:00", 201, null, TestName = "Interval_EntirelyAfter_IsAllowed")]
    [TestCase("10:15", "10:45", 409, "booking_conflict", TestName = "Interval_Contained_IsRejected")]
    [TestCase("09:30", "10:30", 409, "booking_conflict", TestName = "Interval_OverlapsStart_IsRejected")]
    [TestCase("10:30", "11:30", 409, "booking_conflict", TestName = "Interval_OverlapsEnd_IsRejected")]
    [TestCase("09:00", "12:00", 409, "booking_conflict", TestName = "Interval_ContainsExisting_IsRejected")]
    [TestCase("10:00", "11:00", 409, "booking_conflict", TestName = "Interval_ExactDuplicate_IsRejected")]
    [TestCase("12:00", "12:00", 400, "invalid_interval", TestName = "Interval_ZeroLength_IsRejected")]
    [TestCase("13:00", "12:00", 400, "invalid_interval", TestName = "Interval_Reversed_IsRejected")]
    public async Task CreateBooking_IntervalCases_RespectRulesAndPreserveState(
        string startTime, string endTime, int expectedStatus, string? expectedError)
    {
        var existing = await CreateBooking(At("10:00"), At("11:00"));
        var start = At(startTime);
        var end = At(endTime);

        using var response = await _client.PostAsJsonAsync("/bookings", new { start, end });

        Assert.That((int)response.StatusCode, Is.EqualTo(expectedStatus));
        if (expectedError is not null)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            Assert.That(error, Is.Not.Null);
            Assert.That(error!.Code, Is.EqualTo(expectedError));
            Assert.That(await ReadBookings(), Is.EqualTo(new[] { existing }),
                "A rejected request must leave the existing booking unchanged and add nothing.");
            return;
        }

        var created = await ReadBooking(response);
        Assert.Multiple(() =>
        {
            Assert.That(created.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(created.Id, Is.Not.EqualTo(existing.Id));
            Assert.That(created.Start, Is.EqualTo(start));
            Assert.That(created.End, Is.EqualTo(end));
        });
        Assert.That(await ReadBookings(), Is.EquivalentTo(new[] { existing, created }));
    }

    [Test]
    public async Task DeleteBooking_ExistingBooking_AllowsBookingSameIntervalAgain()
    {
        var original = await CreateBooking(At("10:00"), At("11:00"));

        using var deleted = await _client.DeleteAsync($"/bookings/{original.Id}");

        Assert.That(deleted.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await deleted.Content.ReadAsByteArrayAsync(), Is.Empty);
        Assert.That(await ReadBookings(), Is.Empty);

        using var repeatedDelete = await _client.DeleteAsync($"/bookings/{original.Id}");
        Assert.That(repeatedDelete.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        var replacement = await CreateBooking(original.Start, original.End);
        Assert.That(replacement.Id, Is.Not.EqualTo(original.Id));
        Assert.That(await ReadBookings(), Is.EqualTo(new[] { replacement }));
    }

    private async Task<BookingResponse> CreateBooking(DateTimeOffset start, DateTimeOffset end)
    {
        using var response = await _client.PostAsJsonAsync("/bookings", new { start, end });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), "Booking setup must succeed.");
        var booking = await ReadBooking(response);
        Assert.Multiple(() =>
        {
            Assert.That(booking.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(booking.Start, Is.EqualTo(start));
            Assert.That(booking.End, Is.EqualTo(end));
        });
        return booking;
    }

    private async Task<BookingResponse[]> ReadBookings()
    {
        using var response = await _client.GetAsync("/bookings");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var bookings = await response.Content.ReadFromJsonAsync<BookingResponse[]>();
        Assert.That(bookings, Is.Not.Null);
        return bookings!;
    }

    private static async Task<BookingResponse> ReadBooking(HttpResponseMessage response)
    {
        var booking = await response.Content.ReadFromJsonAsync<BookingResponse>();
        Assert.That(booking, Is.Not.Null);
        return booking!;
    }

    private static DateTimeOffset At(string time) =>
        DateTimeOffset.Parse($"2030-01-15T{time}:00Z", CultureInfo.InvariantCulture);

    // Independent HTTP response contracts; tests do not call application internals.
    public sealed record BookingResponse(Guid Id, DateTimeOffset Start, DateTimeOffset End);
    public sealed record ErrorResponse(string Code, string Message);
}
