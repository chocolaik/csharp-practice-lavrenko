using RouteTickets.Core.Models;
using RouteTickets.Core.Repositories;

namespace RouteTickets.Core.Services;

public sealed class TripService(ITripRepository repository)
{
    public Trip Create(string id, IReadOnlyList<Stop> stops, int standard, int comfort)
    {
        var trip = new Trip(id, stops, standard, comfort);
        repository.AddTrip(trip);
        return trip;
    }

    public IReadOnlyList<Trip> ListTrips() => repository.ListTrips();
}
