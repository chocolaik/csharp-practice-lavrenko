using RouteTickets.Core.Models;

namespace RouteTickets.Core.Repositories;

public interface ITripRepository
{
    IReadOnlyList<Trip> ListTrips();
    Trip? FindTrip(string tripId);
    void AddTrip(Trip trip);
    IReadOnlyList<Booking> ListBookings(string tripId);
    void AddBooking(string tripId, Booking booking);
}
