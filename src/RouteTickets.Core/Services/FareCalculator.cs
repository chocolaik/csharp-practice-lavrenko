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

    public static RefundQuote CalculateRefund(Booking ticket, DateTimeOffset now)
    {
        if (ticket.GetStatus(now) != BookingStatus.Paid)
            throw new ArgumentException("Вернуть можно только оплаченный билет.");

        var segment = ticket.Segment;
        var remaining = segment.Trip.Stops[segment.FromIndex].Departure - now;
        if (remaining <= TimeSpan.Zero)
            throw new ArgumentException("Время отправления уже наступило.");

        decimal rate = remaining >= TimeSpan.FromHours(24) ? 0.10m : 0.25m;
        decimal fee = ticket.Price * rate;
        return new RefundQuote(ticket.Id, fee, ticket.Price - fee);
    }
}

public sealed record RefundQuote(int TicketId, decimal Fee, decimal Amount);
