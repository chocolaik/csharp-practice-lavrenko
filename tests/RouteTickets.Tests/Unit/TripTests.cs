using RouteTickets.Core.Models;
using RouteTickets.Core.Repositories;
using RouteTickets.Core.Services;

namespace RouteTickets.Tests.Unit;

public class TripTests
{
    private readonly InMemoryTripRepository repository = new();

    [Fact]
    public void DuplicateCodePreservesOriginal()
    {
        var first = Example.Create(repository);
        Assert.Throws<InvalidTripException>(() => Example.Create(repository));
        Assert.Same(first, repository.FindTrip("r1"));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 1)]
    public void RejectInvalidCapacity(int standard, int comfort)
    {
        var service = new TripService(repository);
        Assert.Throws<InvalidTripException>(() => service.Create("R", Example.Stops(), standard, comfort));
    }

    [Fact]
    public void RejectReverseSchedule()
    {
        var stops = Example.Stops();
        stops[1] = stops[1] with { Departure = Example.Start.AddMinutes(-1) };
        Assert.Throws<InvalidTripException>(() => new TripService(repository).Create("R", stops, 1, 0));
    }

    [Fact]
    public void SeatNumbersStartAtOne()
    {
        var trip = Example.Create(repository);
        Assert.Equal([1, 2, 3], trip.Seats.Select(s => s.Number));
    }
}
