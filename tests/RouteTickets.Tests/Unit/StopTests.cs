using RouteTickets.Core.Models;

namespace RouteTickets.Tests.Unit;

public sealed class StopTests
{
    [Fact]
    public void Stop_PreservesNameDistanceAndLocalDeparture()
    {
        var departure = new DateTimeOffset(2026, 12, 23, 12, 30, 0, TimeSpan.FromHours(3));

        var stop = new Stop("B", 20, departure);

        Assert.Equal("B", stop.Name);
        Assert.Equal(20, stop.DistanceFromStartKm);
        Assert.True(departure.EqualsExact(stop.Departure));
    }
}
