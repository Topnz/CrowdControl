using CrowdControl.Simulator.Contracts;
using CrowdControl.Simulator.Simulation;

namespace CrowdControl.Simulator.Tests;

/// <summary>
/// Valid participants must stay inside the festival, so ingestion accepts every position they
/// send; and they should gather at the stages, so the heatmap looks like a festival.
/// </summary>
public class ParticipantTests
{
    private static readonly IReadOnlyList<IReadOnlyList<GeoPointDto>> Stages =
        Festival.Stages.Select(stage => stage.Area).ToList();

    [Fact]
    public void Geo_RandomPointInside_IsInsideThePolygon()
    {
        Random random = new Random(1);
        // An L shape, so the bounding box has corners outside the polygon
        IReadOnlyList<GeoPointDto> lShape =
        [
            new GeoPointDto(56.00, 10.00), new GeoPointDto(56.02, 10.00), new GeoPointDto(56.02, 10.01),
            new GeoPointDto(56.01, 10.01), new GeoPointDto(56.01, 10.02), new GeoPointDto(56.00, 10.02)
        ];

        for (int i = 0; i < 1000; i++)
        {
            GeoPointDto point = Geo.RandomPointInside(lShape, random);
            Assert.True(Geo.Contains(lShape, point.Latitude, point.Longitude));
        }
    }

    [Fact]
    public void Geo_StepTowards_MovesAtMostTheGivenDistance()
    {
        GeoPointDto from = new GeoPointDto(56.03, 9.94);
        GeoPointDto to = Geo.Move(from, 300, 400);

        GeoPointDto step = Geo.StepTowards(from, to, 50);

        Assert.Equal(50, Geo.DistanceMetres(from, step), 1);
        Assert.Equal(450, Geo.DistanceMetres(step, to), 1);
    }

    [Fact]
    public void Festival_CapacitiesFollowTheParticipants()
    {
        Assert.Equal(34, Festival.CapacityFor(0.17, 200));
        Assert.Equal(1, Festival.CapacityFor(0.12, 1));
        Assert.Null(Festival.CapacityFor(null, 200));
    }

    [Fact]
    public void Festival_StagesLieInsideTheArea()
    {
        Assert.All(Festival.Stages.SelectMany(stage => stage.Area),
            corner => Assert.True(Geo.Contains(Festival.Area, corner.Latitude, corner.Longitude)));
    }

    [Fact]
    public void Participant_EveryReportForAnHour_IsInsideTheAreaWithAPhoneLikeAccuracy()
    {
        Random random = new Random(2);
        Guid eventId = Guid.NewGuid();
        DateTimeOffset now = DateTimeOffset.UtcNow;
        List<Participant> participants = Enumerable.Range(0, 50)
            .Select(_ => new Participant(Festival.Area, Stages, random))
            .ToList();

        // 360 sends of 10 s each
        for (int send = 0; send < 360; send++)
        {
            foreach (Participant participant in participants)
            {
                participant.Move(TimeSpan.FromSeconds(10));
                PositionRequestDto report = participant.Report(eventId, now);
                Assert.True(Geo.Contains(Festival.Area, report.Latitude, report.Longitude));
                Assert.InRange(report.Accuracy, 5, 25);
                Assert.Equal(participant.SessionId, report.SessionId);
                Assert.Equal(eventId, report.EventId);
            }
        }
    }

    [Fact]
    public void Participant_ACrowd_GathersAtTheStages()
    {
        Random random = new Random(3);
        List<Participant> participants = Enumerable.Range(0, 500)
            .Select(_ => new Participant(Festival.Area, Stages, random))
            .ToList();
        for (int send = 0; send < 60; send++)
        {
            participants.ForEach(participant => participant.Move(TimeSpan.FromSeconds(10)));
        }

        int atAStage = participants.Count(participant =>
            Stages.Any(stage => Geo.Contains(stage, participant.Position.Latitude, participant.Position.Longitude)));

        // The stages cover about a fifth of the area; random walkers would put about 20 % there
        Assert.True(atAStage > participants.Count * 0.4, $"Only {atAStage} of {participants.Count} at a stage");
    }

    [Fact]
    public void Participant_EachHasItsOwnSessionId()
    {
        Random random = new Random(4);

        List<Guid> sessionIds = Enumerable.Range(0, 100)
            .Select(_ => new Participant(Festival.Area, Stages, random).SessionId)
            .ToList();

        Assert.Equal(100, sessionIds.Distinct().Count());
    }
}
