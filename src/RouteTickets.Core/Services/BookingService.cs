using RouteTickets.Core.Models;
using RouteTickets.Core.Repositories;

namespace RouteTickets.Core.Services;

public sealed class SeatUnavailableException() : ArgumentException("Место уже занято на этом участке.");

public sealed class BookingService(ITripRepository repository, TimeProvider clock)
{
    public Booking Reserve(Segment segment, int seatNumber)
    {
        var trip = segment.Trip;
        var departure = trip.Stops[segment.FromIndex].Departure;
        var now = clock.GetUtcNow();
        if (now >= departure)
            throw new ArgumentException("Время отправления уже наступило.");

        var seat = trip.Seats.FirstOrDefault(s => s.Number == seatNumber)
            ?? throw new ArgumentException("Такого места нет.");

        var available = new AvailabilityService(repository, clock).FindAvailable(segment);
        if (!available.Contains(seat))
            throw new SeatUnavailableException();

        var deadline = now.AddMinutes(15);
        var expiresAt = deadline < departure ? deadline.ToOffset(departure.Offset) : departure;
        decimal price = FareCalculator.Calculate(segment, seat.Class);
        int id = repository.ListTrips().Sum(t => repository.ListBookings(t.Id).Count) + 1;
        var booking = new Booking(id, segment, seat, price, expiresAt);
        repository.AddBooking(trip.Id, booking);
        return booking;
    }

    private Booking Find(int id) =>
        repository.ListTrips()
            .SelectMany(trip => repository.ListBookings(trip.Id))
            .FirstOrDefault(item => item.Id == id)
            ?? throw new ArgumentException("Бронь не найдена.");

    public RefundQuote PreviewRefund(int id) =>
        FareCalculator.CalculateRefund(Find(id), clock.GetUtcNow());

    public void Refund(RefundQuote confirmed)
    {
        var ticket = Find(confirmed.TicketId);
        var now = clock.GetUtcNow();
        if (confirmed != FareCalculator.CalculateRefund(ticket, now))
            throw new ArgumentException("Сумма изменилась. Проверьте условия возврата ещё раз.");

        ticket.Refund(now, confirmed.Amount);
    }

    public Booking GetForPayment(int id)
    {
        var booking = Find(id);
        booking.EnsurePayable(clock.GetUtcNow());
        return booking;
    }

    public Booking Pay(int id)
    {
        var booking = GetForPayment(id);
        booking.Pay(clock.GetUtcNow());
        return booking;
    }
}
