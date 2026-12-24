using Microsoft.Extensions.Time.Testing;
using RouteTickets.Core.Models;
using RouteTickets.Core.Repositories;
using RouteTickets.Core.Services;

namespace RouteTickets.Tests.Scenarios;

public sealed class TicketScenarios
{
    private readonly InMemoryTripRepository repository = new();

    [Fact, Trait("TestStory", "TS-01")]
    public void CreateTrip()
    {
        Example.Create(repository);
        var trip = Assert.Single(repository.ListTrips());
        Assert.Equal("R1", trip.Id);
        Assert.Equal(90, trip.Stops[^1].DistanceFromStartKm);
        Assert.Equal([SeatClass.Standard, SeatClass.Standard, SeatClass.Comfort],
            trip.Seats.Select(seat => seat.Class));
    }

    [Fact, Trait("TestStory", "TS-02")]
    public void RejectZeroDistance()
    {
        var stops = Example.Stops();
        stops[2] = stops[2] with { DistanceFromStartKm = 20 };
        var service = new TripService(repository);
        var error = Assert.Throws<InvalidTripException>(() => service.Create("R1", stops, 2, 1));
        Assert.Contains("B-C", error.Message);
        Assert.Empty(repository.ListTrips());
    }

    private readonly FakeTimeProvider clock = new(Example.Start.AddDays(-1).AddHours(-2));

    private Trip OccupyFirstSeat()
    {
        var trip = Example.Create(repository);
        var service = new BookingService(repository, clock);
        var booking = service.Reserve(new Segment(trip, 0, 2), 1);
        service.Pay(booking.Id);
        return trip;
    }

    [Fact, Trait("TestStory", "TS-03")]
    public void HideOverlap()
    {
        var segment = new Segment(OccupyFirstSeat(), 1, 3);
        var seats = new AvailabilityService(repository, clock).FindAvailable(segment);
        Assert.Equal([2, 3], seats.Select(s => s.Number));
    }

    [Fact, Trait("TestStory", "TS-04")]
    public void AllowAdjacent()
    {
        var segment = new Segment(OccupyFirstSeat(), 2, 3);
        var seats = new AvailabilityService(repository, clock).FindAvailable(segment);
        Assert.Equal([1, 2, 3], seats.Select(s => s.Number));
    }

    [Fact, Trait("TestStory", "TS-05")]
    public void RejectDirection()
    {
        var trip = Example.Create(repository);
        Assert.Throws<InvalidSegmentException>(() => new Segment(trip, 2, 0));
        Assert.Empty(repository.ListBookings(trip.Id));
    }

    [Fact, Trait("TestStory", "TS-06")]
    public void CompareClasses()
    {
        var trip = Example.Create(repository);
        var segment = new Segment(trip, 0, 2);
        Assert.Equal(100m, FareCalculator.Calculate(segment, trip.Seats[0].Class));
        Assert.Equal(150m, FareCalculator.Calculate(segment, trip.Seats[2].Class));
    }

    [Fact, Trait("TestStory", "TS-07")]
    public void ShortestSegment()
    {
        var segment = new Segment(Example.Create(repository), 0, 1);
        Assert.Equal(40m, FareCalculator.Calculate(segment, SeatClass.Standard));
    }

    [Fact, Trait("TestStory", "TS-08")]
    public void ReserveSeat()
    {
        var trip = Example.Create(repository);
        var booking = new BookingService(repository, clock).Reserve(new Segment(trip, 0, 2), 1);
        Assert.True(booking.Id > 0);
        Assert.Equal(100m, booking.Price);
        Assert.Equal(Example.Start.AddDays(-1).AddHours(-2).AddMinutes(15), booking.ExpiresAt);
        Assert.Equal(BookingStatus.Reserved, booking.GetStatus(clock.GetUtcNow()));
        var seats = new AvailabilityService(repository, clock).FindAvailable(new Segment(trip, 1, 2));
        Assert.DoesNotContain(seats, seat => seat.Number == 1);
    }

    [Fact, Trait("TestStory", "TS-09")]
    public void RejectConflict()
    {
        var trip = Example.Create(repository);
        var service = new BookingService(repository, clock);
        var requested = new Segment(trip, 1, 3);
        Assert.Contains(trip.Seats[0], new AvailabilityService(repository, clock).FindAvailable(requested));
        service.Reserve(new Segment(trip, 0, 2), 1);
        Assert.Throws<SeatUnavailableException>(() => service.Reserve(requested, 1));
        Assert.Single(repository.ListBookings(trip.Id));
    }

    [Fact, Trait("TestStory", "TS-10")]
    public void LimitByDeparture()
    {
        clock.SetUtcNow(Example.Start.AddMinutes(25));
        var segment = new Segment(Example.Create(repository), 1, 3);
        var booking = new BookingService(repository, clock).Reserve(segment, 1);
        Assert.Equal(Example.Start.AddMinutes(30), booking.ExpiresAt);
    }

    [Fact, Trait("TestStory", "TS-11")]
    public void PayOnce()
    {
        var service = new BookingService(repository, clock);
        var segment = new Segment(Example.Create(repository), 0, 2);
        var booking = service.Reserve(segment, 1);
        clock.Advance(TimeSpan.FromSeconds(899));
        var ticket = service.Pay(booking.Id);
        Assert.Equal(BookingStatus.Paid, ticket.GetStatus(clock.GetUtcNow()));
        Assert.Throws<ArgumentException>(() => service.Pay(booking.Id));
        Assert.Same(ticket, Assert.Single(repository.ListBookings("R1")));
    }

    [Fact, Trait("TestStory", "TS-12")]
    public void RejectAtExpiry()
    {
        var service = new BookingService(repository, clock);
        var segment = new Segment(Example.Create(repository), 0, 2);
        var booking = service.Reserve(segment, 1);
        service.GetForPayment(booking.Id);
        clock.Advance(TimeSpan.FromMinutes(15));
        Assert.Throws<ArgumentException>(() => service.Pay(booking.Id));
        Assert.Contains(booking.Seat, new AvailabilityService(repository, clock).FindAvailable(segment));
    }

    [Fact, Trait("TestStory", "TS-13")]
    public void ReleaseExpired()
    {
        var segment = new Segment(Example.Create(repository), 0, 2);
        var booking = new BookingService(repository, clock).Reserve(segment, 1);
        clock.Advance(TimeSpan.FromMinutes(16));
        Assert.Contains(booking.Seat, new AvailabilityService(repository, clock).FindAvailable(segment));
    }

    private Booking Buy(Segment segment)
    {
        var service = new BookingService(repository, clock);
        var booking = service.Reserve(segment, 1);
        return service.Pay(booking.Id);
    }

    [Fact, Trait("TestStory", "TS-14")]
    public void RefundAt24Hours()
    {
        var ticket = Buy(new Segment(Example.Create(repository), 0, 2));
        clock.SetUtcNow(Example.Start.AddDays(-1));
        var service = new BookingService(repository, clock);
        var quote = service.PreviewRefund(ticket.Id);
        Assert.Equal(10m, quote.Fee);
        service.Refund(quote);
        Assert.Equal(90m, ticket.RefundAmount);
        Assert.Contains(ticket.Seat, new AvailabilityService(repository, clock).FindAvailable(ticket.Segment));
    }

    [Fact, Trait("TestStory", "TS-15")]
    public void RefundUnder24Hours()
    {
        var ticket = Buy(new Segment(Example.Create(repository), 0, 2));
        clock.SetUtcNow(Example.Start.AddDays(-1).AddSeconds(1));
        var service = new BookingService(repository, clock);
        var quote = service.PreviewRefund(ticket.Id);
        Assert.Equal(25m, quote.Fee);
        service.Refund(quote);
        Assert.Equal(75m, ticket.RefundAmount);
    }

    [Fact, Trait("TestStory", "TS-16")]
    public void RefundFromMiddle()
    {
        var ticket = Buy(new Segment(Example.Create(repository), 1, 3));
        clock.SetUtcNow(Example.Start.AddMinutes(5));
        var service = new BookingService(repository, clock);
        var quote = service.PreviewRefund(ticket.Id);
        Assert.Equal(35m, quote.Fee);
        service.Refund(quote);
        Assert.Equal(105m, ticket.RefundAmount);
    }

    [Fact, Trait("TestStory", "TS-17")]
    public void RejectAtDeparture()
    {
        var ticket = Buy(new Segment(Example.Create(repository), 1, 3));
        var service = new BookingService(repository, clock);
        var quote = service.PreviewRefund(ticket.Id);
        clock.SetUtcNow(Example.Start.AddMinutes(30));
        Assert.Throws<ArgumentException>(() => service.Refund(quote));
        Assert.Equal(BookingStatus.Paid, ticket.GetStatus(clock.GetUtcNow()));
    }

    [Fact, Trait("TestStory", "TS-18")]
    public void CountSegments()
    {
        var trip = Example.Create(repository);
        Buy(new Segment(trip, 0, 2));
        Buy(new Segment(trip, 2, 3));
        var report = new ReportService(repository, clock).Create(trip.Id);
        Assert.Equal(2, report.TicketCount);
        Assert.Equal(180m, report.Revenue);
        Assert.Equal([1, 1, 1], report.Legs.Select(leg => leg.Sold));
        Assert.All(report.Legs, leg => Assert.Equal(3, leg.Capacity));
    }

    [Fact, Trait("TestStory", "TS-19")]
    public void KeepFee()
    {
        var trip = Example.Create(repository);
        var first = Buy(new Segment(trip, 0, 2));
        Buy(new Segment(trip, 2, 3));
        clock.SetUtcNow(Example.Start.AddDays(-1));
        var service = new BookingService(repository, clock);
        service.Refund(service.PreviewRefund(first.Id));
        var report = new ReportService(repository, clock).Create(trip.Id);
        Assert.Equal(1, report.TicketCount);
        Assert.Equal(90m, report.Revenue);
        Assert.Equal([0, 0, 1], report.Legs.Select(leg => leg.Sold));
    }
}
