using RouteTickets.Core.Models;
using RouteTickets.Core.Repositories;
using RouteTickets.Core.Services;

namespace RouteTickets.Tests;

internal static class Example
{
    public static readonly DateTimeOffset Start = new(2026, 12, 23, 12, 0, 0, TimeSpan.FromHours(3));

    public static Stop[] Stops() =>
    [
        new("A", 0, Start),
        new("B", 20, Start.AddMinutes(30)),
        new("C", 50, Start.AddMinutes(75)),
        new("D", 90, Start.AddMinutes(135))
    ];

    public static Trip Create(ITripRepository repository) =>
        new TripService(repository).Create("R1", Stops(), 2, 1);
}
