namespace RouteTickets.Core.Models;

public enum SeatClass { Standard, Comfort }

public sealed record Seat(int Number, SeatClass Class);
