namespace RouteTickets.Core.Models;

public enum BookingStatus { Reserved, Paid, Expired }

public sealed class Booking
{
    public int Id { get; }
    public Segment Segment { get; }
    public Seat Seat { get; }
    public decimal Price { get; }
    public DateTimeOffset ExpiresAt { get; }
    private readonly bool paid;

    internal Booking(int id, Segment segment, Seat seat, decimal price, DateTimeOffset expiresAt, bool paid = false)
    {
        Id = id;
        Segment = segment;
        Seat = seat;
        Price = price;
        ExpiresAt = expiresAt;
        this.paid = paid;
    }

    public static Booking Paid(int id, Segment segment, Seat seat, decimal price) =>
        new(id, segment, seat, price, segment.Trip.Stops[segment.FromIndex].Departure, true);

    public BookingStatus GetStatus(DateTimeOffset now)
    {
        if (paid)
            return BookingStatus.Paid;
        return now >= ExpiresAt ? BookingStatus.Expired : BookingStatus.Reserved;
    }
}
