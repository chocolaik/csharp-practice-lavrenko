using RouteTickets.Core.Models;
using RouteTickets.Core.Repositories;

namespace RouteTickets.Tests.Unit;

public sealed class SegmentTests
{
    private readonly Trip trip = Example.Create(new InMemoryTripRepository());

    [Fact]
    public void SameStationIsInvalid() =>
        Assert.Throws<InvalidSegmentException>(() => new Segment(trip, 1, 1));

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, 4)]
    public void InvalidIndexIsRejected(int from, int to) =>
        Assert.Throws<InvalidSegmentException>(() => new Segment(trip, from, to));

    [Fact]
    public void NestedSegmentsOverlap()
    {
        var whole = new Segment(trip, 0, 3);
        var part = new Segment(trip, 1, 2);
        Assert.True(whole.Overlaps(part));
        Assert.True(part.Overlaps(whole));
    }

    [Fact]
    public void TouchingSegmentsDoNotOverlap() =>
        Assert.False(new Segment(trip, 1, 3).Overlaps(new Segment(trip, 0, 1)));
}
