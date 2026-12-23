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
}
