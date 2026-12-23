namespace RouteTickets.Core.Models;

public sealed class InvalidSegmentException() : ArgumentException("Выберите разные станции в порядке маршрута.");

public sealed class Segment
{
    public Trip Trip { get; }
    public int FromIndex { get; }
    public int ToIndex { get; }

    public Segment(Trip trip, int fromIndex, int toIndex)
    {
        if (fromIndex < 0 || fromIndex >= toIndex || toIndex >= trip.Stops.Count)
            throw new InvalidSegmentException();

        Trip = trip;
        FromIndex = fromIndex;
        ToIndex = toIndex;
    }

    public bool Overlaps(Segment other) =>
        Trip.Id == other.Trip.Id && FromIndex < other.ToIndex && other.FromIndex < ToIndex;
}
