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

    private Trip OccupyFirstSeat()
    {
        var trip = Example.Create(repository);
        repository.AddBooking(trip.Id, new Booking(new Segment(trip, 0, 2), trip.Seats[0]));
        return trip;
    }

    [Fact, Trait("TestStory", "TS-03")]
    public void HideOverlap()
    {
        var segment = new Segment(OccupyFirstSeat(), 1, 3);
        var seats = new AvailabilityService(repository).FindAvailable(segment);
        Assert.Equal([2, 3], seats.Select(s => s.Number));
    }

    [Fact, Trait("TestStory", "TS-04")]
    public void AllowAdjacent()
    {
        var segment = new Segment(OccupyFirstSeat(), 2, 3);
        var seats = new AvailabilityService(repository).FindAvailable(segment);
        Assert.Equal([1, 2, 3], seats.Select(s => s.Number));
    }

    [Fact, Trait("TestStory", "TS-05")]
    public void RejectDirection()
    {
        var trip = Example.Create(repository);
        Assert.Throws<InvalidSegmentException>(() => new Segment(trip, 2, 1));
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
}
