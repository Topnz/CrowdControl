using CrowdControl.Domain;

namespace CrowdControl.Infrastructure.Persistence.Seeding;

/// <summary>
/// Makes up the history of a demo event as the real recorder (RecordHistoryService) stores it:
/// one entry per send interval at the event's start + k × interval while it runs, until now, for
/// the event and every zone (also 0), skipping the event's outages.
/// <para>
/// The counts follow the time of day: the area by its rhythm (the site busiest in the evening,
/// the camps at night) and the weekday; each zone by its kind (a stage fills up for its concerts,
/// a bar in the evening, food at meal times). Rain moves people from the open stages to the tent,
/// the bars and the camps. Every count drifts slowly around its curve, so neighbouring moments
/// look alike as real counts do. Each zone with a capacity is scaled so its busiest moments reach
/// a chosen share of it, from about half to above 110 %, so all of the capacity levels show up.
/// </para>
/// <para>
/// Kept consistent like real counts: no zone above the event's count, a stage's front never more
/// than part of its stage, and the zones that do not overlap never add up to more than the event.
/// Deterministic: the noise is seeded by the event's name.
/// </para>
/// </summary>
internal static class DemoHistory
{
    // How busy the area is in each hour of the day (Danish time), as a share of its peak
    private static readonly double[] FestivalActivity =
    [
        0.80, 0.62, 0.35, 0.15, 0.06, 0.04, 0.04, 0.05, 0.08, 0.12, 0.20, 0.30,
        0.40, 0.48, 0.55, 0.60, 0.66, 0.72, 0.80, 0.87, 0.94, 1.00, 1.00, 0.92
    ];

    private static readonly double[] CampingActivity =
    [
        0.55, 0.70, 0.85, 0.95, 1.00, 1.00, 0.98, 0.95, 0.90, 0.85, 0.80, 0.70,
        0.60, 0.55, 0.50, 0.48, 0.45, 0.42, 0.38, 0.35, 0.32, 0.30, 0.33, 0.42
    ];

    // How much of a zone's usual share is in it in each hour, by kind
    private static readonly double[] BarHours =
    [
        0.90, 0.80, 0.50, 0.20, 0.05, 0.02, 0.02, 0.02, 0.03, 0.05, 0.10, 0.20,
        0.30, 0.35, 0.40, 0.45, 0.50, 0.60, 0.70, 0.80, 0.90, 1.00, 1.00, 0.95
    ];

    private static readonly double[] FoodHours =
    [
        0.35, 0.25, 0.12, 0.05, 0.02, 0.02, 0.02, 0.05, 0.20, 0.35, 0.50, 0.80,
        1.00, 0.85, 0.60, 0.50, 0.60, 0.85, 1.00, 0.90, 0.65, 0.50, 0.45, 0.40
    ];

    private static readonly double[] LoungeHours =
    [
        0.60, 0.50, 0.30, 0.10, 0.03, 0.02, 0.02, 0.03, 0.08, 0.15, 0.30, 0.50,
        0.65, 0.75, 0.85, 0.90, 0.95, 0.95, 0.90, 0.85, 0.80, 0.80, 0.75, 0.70
    ];

    private static readonly double[] SiteEntranceHours =
    [
        0.90, 1.00, 0.70, 0.30, 0.05, 0.02, 0.02, 0.02, 0.05, 0.10, 0.35, 0.80,
        1.00, 0.85, 0.70, 0.65, 0.70, 0.85, 0.90, 0.75, 0.50, 0.40, 0.45, 0.60
    ];

    private static readonly double[] CampingEntranceHours =
    [
        0.50, 0.60, 0.50, 0.30, 0.10, 0.05, 0.05, 0.10, 0.30, 0.60, 0.90, 1.00,
        0.90, 0.70, 0.60, 0.55, 0.50, 0.45, 0.40, 0.35, 0.30, 0.30, 0.35, 0.40
    ];

    // The busiest moments of a zone with a capacity, as a share of it: below the 90 % warning,
    // around it, around full and over
    private static readonly double[] CapacityTargets = [0.45, 0.55, 0.65, 0.72, 0.80, 0.86, 0.90, 0.93, 0.97, 1.02, 1.08];

    // The concerts of each stage every day: start hour (past 24 is after midnight), length in
    // hours, and how big a draw it is (1 = the stage's headliner)
    private static readonly Dictionary<string, (double Start, double Hours, double Draw)[]> Timetables = new()
    {
        ["Bøgescenen"] = [(14.5, 1.0, 0.50), (17.5, 1.25, 0.65), (19.75, 1.25, 0.80), (22.25, 1.5, 1.00)],
        ["Stjernescenen"] = [(13.5, 1.0, 0.45), (16.0, 1.0, 0.55), (18.5, 1.25, 0.70), (21.0, 1.25, 0.85), (23.75, 1.25, 1.00)],
        ["Grøn Scene"] = [(13.0, 0.75, 0.50), (15.5, 1.0, 0.65), (18.75, 1.0, 0.85), (21.5, 1.0, 1.00)],
        ["Teltet"] = [(16.0, 1.0, 0.60), (19.0, 1.0, 0.75), (21.75, 1.0, 0.85), (24.5, 1.5, 1.00)],
        ["Lyskæden"] = [(17.0, 1.0, 0.60), (20.0, 1.0, 0.80), (23.0, 1.0, 1.00), (25.0, 0.75, 0.70)],
        ["Klubscenen"] = [(22.0, 5.0, 1.00)],
        ["Skovscenen"] = [(14.5, 0.75, 0.60), (17.5, 0.75, 0.80), (20.5, 1.0, 1.00)],
        ["Gadescenen"] = [(13.5, 0.5, 0.70), (15.0, 0.5, 0.80), (16.5, 0.5, 0.90), (18.0, 0.5, 1.00), (19.5, 0.5, 0.90)],
        ["Silent Disco"] = [(23.0, 3.0, 1.00)],
        ["Morgenscenen"] = [(9.0, 1.5, 1.00), (11.0, 1.0, 0.80), (16.0, 1.0, 0.60)]
    };

    private static readonly (double Start, double Hours, double Draw)[] DefaultTimetable =
        [(15.0, 1.0, 0.60), (19.0, 1.0, 0.80), (22.0, 1.0, 1.00)];

    private const string FrontSuffix = " – Front";

    // How busy the camps are at least, all day, before the site opens
    private const double BeforeTheSiteOpens = 0.72;

    /// <summary>Adds the history of <paramref name="seeded"/> up to <paramref name="now"/>.</summary>
    public static void Add(Event seeded, DemoEvent template, DateTime now, TimeZoneInfo danish,
        List<HistoryEntry> history, List<ZoneHistoryEntry> zoneHistory)
    {
        Random random = new Random(StableHash(seeded.Name));
        bool camping = template.Layout.Rhythm == DemoRhythm.Camping;
        DateTime firstLocalDay = Local(seeded.StartTime, danish).Date;

        List<ZoneModel> zones = seeded.Zones
            .Select(zone => new ZoneModel(zone, template.Zones.Single(candidate => candidate.Name == zone.Name)))
            .ToList();
        foreach (ZoneModel zone in zones)
        {
            zone.Parent = zone.Template.Kind == DemoZoneKind.StageFront
                ? zones.SingleOrDefault(other => other.Zone.Name + FrontSuffix == zone.Zone.Name)
                : null;
            zone.Scale = ScaleFor(zone, template, camping, random);
        }

        TimeSpan step = TimeSpan.FromSeconds(seeded.SendInterval);
        double eventDrift = 0;
        // The noise drifts back to the curve within about 20 minutes (event) and 10 minutes (zone)
        double eventKeep = Math.Exp(-step.TotalSeconds / 1200);
        double zoneKeep = Math.Exp(-step.TotalSeconds / 600);
        double[] counts = new double[zones.Count];

        for (DateTime slot = seeded.StartTime; slot < seeded.EndTime && slot <= now; slot += step)
        {
            if (template.OutageWindows.Any(outage => outage.Contains(slot)))
            {
                continue;
            }

            DateTime local = Local(slot, danish);
            double hour = local.TimeOfDay.TotalHours;
            bool raining = template.RainWindows.Any(rain => rain.Contains(slot));
            double activity = AreaActivity(camping, local, hour, (local.AddHours(-4).Date - firstLocalDay).Days,
                (slot - seeded.StartTime).TotalHours, (seeded.EndTime - slot).TotalHours, raining);

            eventDrift = Drift(eventDrift, eventKeep, 0.03, random);
            int participants = (int)Math.Round(template.Peak * activity * (1 + eventDrift));
            history.Add(new HistoryEntry(seeded.Id, slot, participants));

            for (int i = 0; i < zones.Count; i++)
            {
                ZoneModel zone = zones[i];
                zone.Drift = Drift(zone.Drift, zoneKeep, 0.05, random);
                counts[i] = participants * zone.Template.Share * Pull(zone, camping, hour, raining) * zone.Scale * (1 + zone.Drift);
            }

            // The zones that do not overlap (not a front, not the main path) hold at most 95 % of
            // the event's participants; the rest walk between them
            double held = 0;
            for (int i = 0; i < zones.Count; i++)
            {
                held += Overlaps(zones[i]) ? 0 : counts[i];
            }
            double fit = held > participants * 0.95 ? participants * 0.95 / held : 1;

            for (int i = 0; i < zones.Count; i++)
            {
                if (!Overlaps(zones[i]))
                {
                    counts[i] *= fit;
                }
            }
            for (int i = 0; i < zones.Count; i++)
            {
                if (zones[i].Parent is { } parent)
                {
                    counts[i] = Math.Min(counts[i], counts[zones.IndexOf(parent)] * 0.6);
                }
                int inZone = Math.Clamp((int)Math.Round(counts[i]), 0, participants);
                zoneHistory.Add(new ZoneHistoryEntry(zones[i].Zone.Id, slot, inZone));
            }
        }
    }

    // How busy the whole area is, as a share of its peak
    private static double AreaActivity(bool camping, DateTime local, double hour, int day, double hoursSinceStart,
        double hoursToEnd, bool raining)
    {
        if (camping)
        {
            double busy = Interpolate(CampingActivity, hour);
            // Before the site opens (the first four days) the camps are busy all day
            if (day < 4)
            {
                busy = Math.Max(busy, BeforeTheSiteOpens);
            }
            // The camps fill up over the first day and a half and empty on the last morning
            busy *= Math.Min(1, 0.1 + hoursSinceStart / 36);
            busy *= hoursToEnd < 18 ? Math.Max(0.03, hoursToEnd / 18) : 1;
            return raining ? busy * 1.1 : busy;
        }

        // A night past midnight belongs to the day before
        double weekday = local.AddHours(-4).DayOfWeek switch
        {
            DayOfWeek.Wednesday => 0.78,
            DayOfWeek.Thursday => 0.90,
            DayOfWeek.Friday or DayOfWeek.Saturday => 1.00,
            DayOfWeek.Sunday => 0.85,
            DayOfWeek.Monday => 0.70,
            _ => 0.80
        };
        double site = Interpolate(FestivalActivity, hour) * weekday;
        // The gates open: the site fills over the first two hours, and empties in the last one
        site *= hoursSinceStart < 2 ? 0.4 + 0.6 * hoursSinceStart / 2 : 1;
        site *= hoursToEnd < 1 ? Math.Max(0.1, hoursToEnd) : 1;
        return raining ? site * 0.92 : site;
    }

    // How strongly the zone pulls its share of the participants at this hour (1 = its busiest)
    private static double Pull(ZoneModel zone, bool camping, double hour, bool raining)
    {
        bool tent = zone.Zone.Name.StartsWith("Teltet", StringComparison.Ordinal);
        return zone.Template.Kind switch
        {
            DemoZoneKind.Stage => (0.12 + 0.88 * Concert(zone.Zone.Name, hour)) * (raining ? tent ? 1.4 : 0.6 : 1),
            DemoZoneKind.StageFront => (0.02 + 0.98 * Concert(zone.Parent?.Zone.Name ?? zone.Zone.Name, hour))
                                       * (raining ? tent ? 1.3 : 0.5 : 1),
            DemoZoneKind.Bar => Interpolate(BarHours, hour) * (raining ? 1.3 : 1),
            DemoZoneKind.Food => Interpolate(FoodHours, hour),
            DemoZoneKind.Lounge => Interpolate(LoungeHours, hour) * (raining ? 1.2 : 1),
            DemoZoneKind.Entrance => Interpolate(camping ? CampingEntranceHours : SiteEntranceHours, hour),
            DemoZoneKind.Camp => raining ? 1.2 : 1,
            _ => 1
        };
    }

    // 0 to 1: how much of the stage's audience is there. The audience gathers in the half hour
    // before a concert and leaves within 20 minutes after it.
    private static double Concert(string stage, double hour)
    {
        (double Start, double Hours, double Draw)[] timetable = Timetables.GetValueOrDefault(stage, DefaultTimetable);
        double best = 0;
        foreach ((double start, double hours, double draw) in timetable)
        {
            foreach (double time in new[] { hour, hour + 24 })
            {
                double ramp = time < start - 0.5 ? 0
                    : time < start ? (time - (start - 0.5)) / 0.5
                    : time <= start + hours ? 1
                    : time <= start + hours + 0.33 ? 1 - (time - start - hours) / 0.33
                    : 0;
                best = Math.Max(best, draw * ramp);
            }
        }
        return best;
    }

    // The scale that makes a zone with a capacity reach its target at its busiest moments (the
    // 98th percentile, without noise) of a full festival day, or for a camp of the busier of a
    // day before and a day during the festival; a zone without capacity keeps its share
    private static double ScaleFor(ZoneModel zone, DemoEvent template, bool camping, Random random)
    {
        double drawn = CapacityTargets[random.Next(CapacityTargets.Length)];
        if (zone.Zone.Capacity is not int capacity)
        {
            return 1;
        }

        double target = zone.Template.Busiest ?? drawn;
        double busiest = BusiestOfDay(zone, template, camping, beforeTheSite: false);
        if (camping)
        {
            busiest = Math.Max(busiest, BusiestOfDay(zone, template, camping, beforeTheSite: true));
        }
        return busiest > 0 ? target * capacity / busiest : 1;
    }

    private static double BusiestOfDay(ZoneModel zone, DemoEvent template, bool camping, bool beforeTheSite)
    {
        List<double> day = [];
        for (int minute = 0; minute < 24 * 60; minute++)
        {
            double hour = minute / 60.0;
            double busy = Interpolate(camping ? CampingActivity : FestivalActivity, hour);
            if (beforeTheSite)
            {
                busy = Math.Max(busy, BeforeTheSiteOpens);
            }
            day.Add(template.Peak * busy * zone.Template.Share * Pull(zone, camping, hour, raining: false));
        }
        day.Sort();
        return day[(int)(day.Count * 0.98)];
    }

    // Fronts lie inside their stage, and the entrances on the main path, so they are not added up
    private static bool Overlaps(ZoneModel zone) => zone.Template.Kind is DemoZoneKind.StageFront or DemoZoneKind.Path;

    // A value that drifts back towards 0, with the given spread
    private static double Drift(double previous, double keep, double spread, Random random) =>
        previous * keep + spread * Math.Sqrt(1 - keep * keep) * Gaussian(random);

    private static double Gaussian(Random random) =>
        Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());

    private static double Interpolate(double[] hours, double hour)
    {
        int whole = (int)Math.Floor(hour) % 24;
        double fraction = hour - Math.Floor(hour);
        return hours[whole] + (hours[(whole + 1) % 24] - hours[whole]) * fraction;
    }

    private static DateTime Local(DateTime utc, TimeZoneInfo danish) => utc + danish.GetUtcOffset(utc);

    // string.GetHashCode differs between runs; this one does not
    private static int StableHash(string text)
    {
        unchecked
        {
            uint hash = 2166136261;
            foreach (char c in text)
            {
                hash = (hash ^ c) * 16777619;
            }
            return (int)(hash & 0x7FFFFFFF);
        }
    }

    private sealed class ZoneModel(Zone zone, DemoZone template)
    {
        public Zone Zone { get; } = zone;
        public DemoZone Template { get; } = template;
        public ZoneModel? Parent { get; set; }
        public double Scale { get; set; } = 1;
        public double Drift { get; set; }
    }
}
