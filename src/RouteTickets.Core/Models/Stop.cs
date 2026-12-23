namespace RouteTickets.Core.Models;

public sealed record Stop(string Name, int DistanceFromStartKm, DateTimeOffset Departure);
