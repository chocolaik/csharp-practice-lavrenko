using RouteTickets.Core.Models;

namespace RouteTickets.Core.Repositories;

public sealed class InMemoryTripRepository : ITripRepository
{
    private readonly Dictionary<string, Trip> trips = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<Booking>> bookings = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<Trip> ListTrips() => trips.Values.ToArray();
    public Trip? FindTrip(string tripId) => trips.GetValueOrDefault(tripId);

    public void AddTrip(Trip trip)
    {
        if (!trips.TryAdd(trip.Id, trip))
            throw new InvalidTripException("Код рейса уже используется.");
        bookings.Add(trip.Id, []);
    }

    public IReadOnlyList<Booking> ListBookings(string tripId) => bookings[tripId].AsReadOnly();

    public void AddBooking(string tripId, Booking booking) => bookings[tripId].Add(booking);
}
