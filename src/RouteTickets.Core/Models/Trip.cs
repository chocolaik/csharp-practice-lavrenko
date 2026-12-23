namespace RouteTickets.Core.Models;

public sealed class InvalidTripException(string message) : ArgumentException(message);

public sealed class Trip
{
    public string Id { get; }
    public IReadOnlyList<Stop> Stops { get; }
    public IReadOnlyList<Seat> Seats { get; }

    internal Trip(string id, IReadOnlyList<Stop> stops, int standard, int comfort)
    {
        if (string.IsNullOrWhiteSpace(id) || stops.Count < 2)
            throw new InvalidTripException("Укажите код рейса и минимум две станции.");
        if (standard < 0 || comfort < 0 || standard > 10000 || comfort > 10000 || standard + comfort == 0)
            throw new InvalidTripException("Укажите от 0 до 10000 мест каждого класса и хотя бы одно место.");
        if (stops[0].DistanceFromStartKm != 0)
            throw new InvalidTripException("Начальная отметка должна быть равна нулю.");

        for (int i = 0; i < stops.Count; i++)
        {
            var stop = stops[i];
            if (string.IsNullOrWhiteSpace(stop.Name))
                throw new InvalidTripException("Укажите название станции.");
            if (i == 0) continue;
            var previous = stops[i - 1];
            if (stop.DistanceFromStartKm <= previous.DistanceFromStartKm)
                throw new InvalidTripException($"Расстояние {previous.Name}-{stop.Name} должно быть больше нуля.");
            if (stop.Departure <= previous.Departure)
                throw new InvalidTripException($"Проверьте время на станции {stop.Name}.");
        }

        Id = id.Trim();
        Stops = Array.AsReadOnly(stops.ToArray());
        Seats = Array.AsReadOnly(Enumerable.Range(1, standard + comfort)
            .Select(number => new Seat(number, number <= standard ? SeatClass.Standard : SeatClass.Comfort))
            .ToArray());
    }
}
