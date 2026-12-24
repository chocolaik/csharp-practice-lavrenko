using RouteTickets.Core.Models;
using RouteTickets.Core.Repositories;

namespace RouteTickets.Core.Services;

public sealed class AvailabilityService(ITripRepository repository, TimeProvider clock)
{
    public IReadOnlyList<Seat> FindAvailable(Segment segment)
    {
        var now = clock.GetUtcNow();
        var occupied = repository.ListBookings(segment.Trip.Id)
            .Where(booking => booking.GetStatus(now) is BookingStatus.Reserved or BookingStatus.Paid)
            .Where(booking => booking.Segment.Overlaps(segment))
            .Select(booking => booking.Seat.Number)
            .ToHashSet();

        return segment.Trip.Seats.Where(seat => !occupied.Contains(seat.Number)).ToArray();
    }
}
