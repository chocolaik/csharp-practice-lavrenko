using RouteTickets.Core.Models;
using RouteTickets.Core.Repositories;
using RouteTickets.Core.Services;

namespace RouteTickets.Tests.Unit;

public sealed class FareTests
{
    private readonly Trip trip = Example.Create(new InMemoryTripRepository());

    [Fact]
    public void ExcludesDistanceBeforeBoarding()
    {
        var segment = new Segment(trip, 1, 3);
        Assert.Equal(140m, FareCalculator.Calculate(segment, SeatClass.Standard));
    }

    [Fact]
    public void IncludesAllLegs()
    {
        var segment = new Segment(trip, 0, 3);
        Assert.Equal(270m, FareCalculator.Calculate(segment, SeatClass.Comfort));
    }

    [Fact]
    public void RejectsUnknownClass()
    {
        var segment = new Segment(trip, 1, 2);
        Assert.Throws<ArgumentOutOfRangeException>(() => FareCalculator.Calculate(segment, (SeatClass)99));
    }
}
