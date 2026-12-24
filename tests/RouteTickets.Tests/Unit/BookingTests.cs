using Microsoft.Extensions.Time.Testing;
using RouteTickets.Core.Models;
using RouteTickets.Core.Repositories;
using RouteTickets.Core.Services;

namespace RouteTickets.Tests.Unit;

public sealed class BookingTests
{
    private readonly InMemoryTripRepository repository = new();
    private readonly FakeTimeProvider clock = new(Example.Start.AddHours(-1));
    private readonly Segment segment;
    private readonly BookingService service;

    public BookingTests()
    {
        segment = new Segment(Example.Create(repository), 0, 2);
        service = new BookingService(repository, clock);
    }

    [Fact]
    public void DepartureClosesBooking()
    {
        clock.Advance(TimeSpan.FromHours(1));
        Assert.Throws<ArgumentException>(() => service.Reserve(segment, 1));
        Assert.Empty(repository.ListBookings("R1"));
    }

    [Fact]
    public void MissingSeatIsRejected() =>
        Assert.Throws<ArgumentException>(() => service.Reserve(segment, 4));

    [Fact]
    public void ComfortPriceIsRecorded() =>
        Assert.Equal(150m, service.Reserve(segment, 3).Price);

    [Fact]
    public void ExpiryReleasesSeat()
    {
        var first = service.Reserve(segment, 1);
        clock.Advance(TimeSpan.FromMinutes(15));
        Assert.Equal(BookingStatus.Expired, first.GetStatus(clock.GetUtcNow()));
        var second = service.Reserve(segment, 1);
        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void DifferentTripsHaveIndependentSeats()
    {
        var trip = new TripService(repository).Create("R2", Example.Stops(), 2, 1);
        var first = service.Reserve(segment, 1);
        var second = service.Reserve(new Segment(trip, 0, 2), 1);
        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void MissingBookingCannotBePaid() =>
        Assert.Throws<ArgumentException>(() => service.Pay(999));

    [Fact]
    public void PreviewDoesNotCharge()
    {
        var booking = service.Reserve(segment, 1);
        var preview = service.GetForPayment(booking.Id);
        Assert.Equal(BookingStatus.Reserved, preview.GetStatus(clock.GetUtcNow()));
    }

    [Fact]
    public void PaidSeatStaysOccupiedAfterDeadline()
    {
        var booking = service.Reserve(segment, 1);
        service.Pay(booking.Id);
        clock.Advance(TimeSpan.FromMinutes(16));
        Assert.Throws<SeatUnavailableException>(() => service.Reserve(segment, 1));
    }

    [Fact]
    public void PaymentUsesSelectedBooking()
    {
        var first = service.Reserve(segment, 1);
        var second = service.Reserve(segment, 3);
        var ticket = service.Pay(second.Id);
        Assert.Equal(150m, ticket.Price);
        Assert.Equal(3, ticket.Seat.Number);
        Assert.Equal(BookingStatus.Reserved, first.GetStatus(clock.GetUtcNow()));
    }

    [Fact]
    public void UnpaidBookingCannotBeRefunded()
    {
        var booking = service.Reserve(segment, 1);
        Assert.Throws<ArgumentException>(() => service.PreviewRefund(booking.Id));
    }

    [Fact]
    public void RefundCannotBeRepeated()
    {
        var ticket = service.Pay(service.Reserve(segment, 1).Id);
        var quote = service.PreviewRefund(ticket.Id);
        service.Refund(quote);
        Assert.Throws<ArgumentException>(() => service.Refund(quote));
        Assert.Throws<ArgumentException>(() => service.Pay(ticket.Id));
        Assert.Equal(BookingStatus.Refunded, ticket.GetStatus(clock.GetUtcNow()));
    }

    [Fact]
    public void FeeChangeRequiresNewConfirmation()
    {
        var time = new FakeTimeProvider(Example.Start.AddDays(-1));
        var sales = new BookingService(repository, time);
        var ticket = sales.Pay(sales.Reserve(segment, 1).Id);
        var quote = sales.PreviewRefund(ticket.Id);
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.Throws<ArgumentException>(() => sales.Refund(quote));
        Assert.Equal(0m, ticket.RefundAmount);
    }
}
