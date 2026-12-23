using RouteTickets.Core.Models;

namespace RouteTickets.Core.Services;

public static class FareCalculator
{
    public static decimal Calculate(Segment segment, SeatClass category)
    {
        var stops = segment.Trip.Stops;
        int distance = stops[segment.ToIndex].DistanceFromStartKm
            - stops[segment.FromIndex].DistanceFromStartKm;

        decimal rate = category switch
        {
            SeatClass.Standard => 2m,
            SeatClass.Comfort => 3m,
            _ => throw new ArgumentOutOfRangeException(nameof(category))
        };
        return distance * rate;
    }
}
