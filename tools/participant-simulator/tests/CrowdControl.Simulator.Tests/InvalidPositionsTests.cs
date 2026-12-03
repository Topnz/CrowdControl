using System.Net;
using CrowdControl.Simulator.Contracts;
using CrowdControl.Simulator.Simulation;

namespace CrowdControl.Simulator.Tests;

/// <summary>
/// Each invalid kind must break exactly one rule, so the check it aims at is the one that answers.
/// </summary>
public class InvalidPositionsTests
{
    private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 12, 3, 14, 0, 0, TimeSpan.Zero);
    private static readonly PositionRequestDto Valid = new PositionRequestDto(
        Guid.NewGuid(), Guid.NewGuid(), 56.031, 9.940, 12, Start.AddMinutes(10));

    [Fact]
    public void OutsideArea_IsOutsideTheAreaAndOtherwiseValid()
    {
        PositionRequestDto invalid = InvalidPositions.Build(InvalidKind.OutsideArea, Valid, Start, Festival.Area);

        Assert.False(Geo.Contains(Festival.Area, invalid.Latitude, invalid.Longitude));
        Assert.NotEqual(Valid.SessionId, invalid.SessionId);
        Assert.Equal(Valid.Accuracy, invalid.Accuracy);
        Assert.Equal(Valid.Timestamp, invalid.Timestamp);
    }

    [Fact]
    public void RepeatedAtOnce_IsTheSamePositionFromTheSameSession()
    {
        Assert.Equal(Valid, InvalidPositions.Build(InvalidKind.RepeatedAtOnce, Valid, Start, Festival.Area));
    }

    [Fact]
    public void Inaccurate_IsAboveTheApisLimitOf50Metres()
    {
        PositionRequestDto invalid = InvalidPositions.Build(InvalidKind.Inaccurate, Valid, Start, Festival.Area);

        Assert.True(invalid.Accuracy > 50);
        Assert.Equal((Valid.Latitude, Valid.Longitude, Valid.Timestamp), (invalid.Latitude, invalid.Longitude, invalid.Timestamp));
        Assert.NotEqual(Valid.SessionId, invalid.SessionId);
    }

    [Fact]
    public void BeforeStart_HasATimestampBeforeTheEvent()
    {
        PositionRequestDto invalid = InvalidPositions.Build(InvalidKind.BeforeStart, Valid, Start, Festival.Area);

        Assert.True(invalid.Timestamp < Start);
        Assert.Equal((Valid.Latitude, Valid.Longitude, Valid.Accuracy), (invalid.Latitude, invalid.Longitude, invalid.Accuracy));
        Assert.NotEqual(Valid.SessionId, invalid.SessionId);
    }

    [Fact]
    public void Statistics_CountAnswersPerKindAgainstTheExpectedOne()
    {
        SendStatistics statistics = new SendStatistics();

        statistics.Record(null, HttpStatusCode.Accepted);
        statistics.Record(null, HttpStatusCode.Accepted);
        statistics.Record(InvalidKind.OutsideArea, HttpStatusCode.UnprocessableEntity);
        statistics.Record(InvalidKind.RepeatedAtOnce, HttpStatusCode.Accepted);
        statistics.Record(InvalidKind.Inaccurate, null);

        Assert.Equal(5, statistics.Sent);
        Assert.Equal(2, statistics.Unexpected);
        Assert.Equal(1, statistics.Unreachable);
        Assert.Equal(2, statistics.AsExpectedOf(null));
        Assert.Equal(0, statistics.AsExpectedOf(InvalidKind.RepeatedAtOnce));
        Assert.Equal(
            "valid 202: 2/2 | outside 422: 1/1 | repeated 429: 0/1 (last other answer: 202) | inaccurate 202: 0/1 | before start 422: 0/0 | no answer: 1",
            statistics.Summary());
    }
}
