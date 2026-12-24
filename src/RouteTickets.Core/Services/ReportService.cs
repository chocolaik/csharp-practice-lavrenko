using RouteTickets.Core.Models;
using RouteTickets.Core.Repositories;

namespace RouteTickets.Core.Services;

public sealed record LegLoad(string From, string To, int Sold, int Capacity);

public sealed record TripReport(int TicketCount, decimal Revenue, IReadOnlyList<LegLoad> Legs);

public sealed class ReportService(ITripRepository repository, TimeProvider clock)
{
    public TripReport Create(string tripId)
    {
        var trip = repository.FindTrip(tripId) ?? throw new ArgumentException("Рейс не найден.");
        var now = clock.GetUtcNow();
        var loads = new int[trip.Stops.Count - 1];
        int tickets = 0;
        decimal revenue = 0m;

        foreach (var booking in repository.ListBookings(trip.Id))
        {
            var status = booking.GetStatus(now);
            if (status == BookingStatus.Refunded)
            {
                revenue += booking.Price - booking.RefundAmount;
                continue;
            }
            if (status != BookingStatus.Paid)
                continue;

            tickets++;
            revenue += booking.Price;
            for (int i = booking.Segment.FromIndex; i < booking.Segment.ToIndex; i++)
                loads[i]++;
        }

        var legs = new List<LegLoad>();
        for (int i = 0; i < loads.Length; i++)
            legs.Add(new LegLoad(trip.Stops[i].Name, trip.Stops[i + 1].Name, loads[i], trip.Seats.Count));

        return new TripReport(tickets, revenue, legs);
    }
}
