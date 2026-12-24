using Microsoft.Extensions.Time.Testing;
using RouteTickets.Core.Models;
using RouteTickets.Core.Repositories;
using RouteTickets.Core.Services;

namespace RouteTickets.Tests.Unit;

public sealed class ReportTests
{
    private readonly InMemoryTripRepository repository = new();
    private readonly FakeTimeProvider clock = new(Example.Start.AddHours(-1));

    [Fact]
    public void UnknownTripIsRejected()
    {
        var reports = new ReportService(repository, clock);
        Assert.Throws<ArgumentException>(() => reports.Create("R2"));
    }

    [Fact]
    public void UnpaidAndExpiredBookingsDoNotCount()
    {
        var trip = Example.Create(repository);
        var service = new BookingService(repository, clock);
        service.Reserve(new Segment(trip, 0, 2), 1);
        clock.Advance(TimeSpan.FromMinutes(16));
        service.Reserve(new Segment(trip, 1, 3), 2);
        var report = new ReportService(repository, clock).Create(trip.Id);
        Assert.Equal(0m, report.Revenue);
        Assert.Equal(0, report.TicketCount);
        Assert.All(report.Legs, leg => Assert.Equal(0, leg.Sold));
    }

    [Fact]
    public void CountsDifferentSeatsOnSharedLeg()
    {
        var trip = Example.Create(repository);
        var service = new BookingService(repository, clock);
        service.Pay(service.Reserve(new Segment(trip, 0, 2), 1).Id);
        service.Pay(service.Reserve(new Segment(trip, 1, 3), 2).Id);
        var report = new ReportService(repository, clock).Create(trip.Id);
        Assert.Equal([1, 2, 1], report.Legs.Select(leg => leg.Sold));
        Assert.Equal(240m, report.Revenue);
    }
}
