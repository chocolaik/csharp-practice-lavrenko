namespace RouteTickets.Core.Models;

public enum BookingStatus { Reserved, Paid, Expired, Refunded }

public sealed class Booking
{
    public int Id { get; }
    public Segment Segment { get; }
    public Seat Seat { get; }
    public decimal Price { get; }
    public DateTimeOffset ExpiresAt { get; }
    public decimal RefundAmount { get; private set; }
    private bool paid;

    internal void Refund(DateTimeOffset now, decimal amount)
    {
        if (GetStatus(now) != BookingStatus.Paid || now >= Segment.Trip.Stops[Segment.FromIndex].Departure)
            throw new ArgumentException("Возврат недоступен.");
        RefundAmount = amount;
    }

    internal Booking(int id, Segment segment, Seat seat, decimal price, DateTimeOffset expiresAt)
    {
        Id = id;
        Segment = segment;
        Seat = seat;
        Price = price;
        ExpiresAt = expiresAt;
    }

    public void EnsurePayable(DateTimeOffset now)
    {
        if (paid)
            throw new ArgumentException("Билет уже оплачен.");
        if (now >= ExpiresAt)
            throw new ArgumentException("Срок брони истёк.");
    }

    public void Pay(DateTimeOffset now)
    {
        EnsurePayable(now);
        paid = true;
    }

    public BookingStatus GetStatus(DateTimeOffset now)
    {
        if (RefundAmount > 0)
            return BookingStatus.Refunded;
        if (paid)
            return BookingStatus.Paid;
        return now >= ExpiresAt ? BookingStatus.Expired : BookingStatus.Reserved;
    }
}
