namespace RouteTickets.Core.Models;

public enum BookingStatus { Reserved, Paid, Expired }

public sealed class Booking
{
    public int Id { get; }
    public Segment Segment { get; }
    public Seat Seat { get; }
    public decimal Price { get; }
    public DateTimeOffset ExpiresAt { get; }
    private bool paid;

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
        if (paid)
            return BookingStatus.Paid;
        return now >= ExpiresAt ? BookingStatus.Expired : BookingStatus.Reserved;
    }
}
