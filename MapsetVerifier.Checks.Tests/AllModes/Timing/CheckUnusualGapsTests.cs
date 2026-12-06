using MapsetVerifier.Checks.AllModes.Timing;
using MapsetVerifier.Framework.Objects;
using Xunit;

namespace MapsetVerifier.Checks.Tests.AllModes.Timing;

public class CheckUnusualGapsTests
{
    private static List<Issue> Run(
        IEnumerable<double> circleTimes,
        double msPerBeat = 400.0,
        string extraTimingPoints = ""
    )
    {
        var hitObjects = circleTimes.Select(t => TestHitObjects.Circle((int)Math.Round(t)));

        var builder = new OsuBuilder()
            .Version("Test")
            .TimingPoints(
                TestTimingPoints.Uninherited(0, msPerBeat)
                    + (string.IsNullOrEmpty(extraTimingPoints) ? "" : "\n" + extraTimingPoints)
            )
            .HitObjects(hitObjects);

        using var context = CheckTestContext.CreateFromOsu(builder);
        return context.RunBeatmapCheck<CheckUnusualGaps>("Test");
    }

    [Fact]
    public void Rare3EighthsGap_WhenEighthsAndQuartersAreCommon_FlagsWarning()
    {
        var times = new List<double>();
        double t = 0;

        for (var i = 0; i < 20; i++)
        {
            times.Add(t);
            t += 100; // 1/4
            times.Add(t);
            t += 50; // 1/8
        }

        times.Add(t);
        t += 150; // 3/8
        times.Add(t);

        var issues = Run(times);
        var issue = Assert.Single(issues);
        Assert.Equal(Issue.Level.Warning, issue.level);
        Assert.Contains("3/8", issue.message);
    }

    [Fact]
    public void Rare5EighthsAnd3QuartersGaps_FlaggedSeparately()
    {
        var times = new List<double>();
        double t = 0;

        for (var i = 0; i < 25; i++)
        {
            times.Add(t);
            t += 100; // 1/4
        }

        times.Add(t);
        t += 250; // 5/8
        times.Add(t);
        t += 100;

        times.Add(t);
        t += 300; // 3/4
        times.Add(t);

        var issues = Run(times);
        Assert.Equal(2, issues.Count);
        Assert.Contains(issues, i => i.message.Contains("5/8") && i.level == Issue.Level.Warning);
        Assert.Contains(issues, i => i.message.Contains("3/4") && i.level == Issue.Level.Warning);
    }

    [Fact]
    public void Common3QuartersGap_IsNotFlagged()
    {
        var times = new List<double>();
        double t = 0;

        for (var i = 0; i < 10; i++)
        {
            times.Add(t);
            t += 300; // 3/4
            times.Add(t);
            t += 100; // 1/4
        }

        Assert.Empty(Run(times));
    }

    [Fact]
    public void RareUnitFractions_AreNotFlaggedByGapCheck()
    {
        var times = new List<double>();
        double t = 0;

        for (var i = 0; i < 20; i++)
        {
            times.Add(t);
            t += 200; // 1/2
        }

        times.Add(t);
        t += 50; // 1/8
        times.Add(t);

        Assert.Empty(Run(times));
    }

    [Fact]
    public void GapAcrossBpmChange_IsIgnored()
    {
        var times = new List<double> { 0, 100, 200, 300, 400, 550 };
        var issues = Run(
            times,
            msPerBeat: 400.0,
            extraTimingPoints: TestTimingPoints.Uninherited(500, 500)
        );
        Assert.Empty(issues);
    }

    [Fact]
    public void CommonPassive3EighthsGap_DoesNotMaskRareActive3EighthsGap()
    {
        var objects = new List<string>();
        double t = 0;

        for (var i = 0; i < 10; i++)
        {
            objects.Add($"100,100,{Math.Round(t)},2,0,L|150:100,1,17.5");
            t += 50 + 150; // 1/8 slider + 3/8 passive gap
        }

        for (var i = 0; i < 10; i++)
        {
            objects.Add(TestHitObjects.Circle((int)Math.Round(t)));
            t += 100;
        }

        objects.Add(TestHitObjects.Circle((int)Math.Round(t)));
        t += 150; // 3/8 active gap
        objects.Add(TestHitObjects.Circle((int)Math.Round(t)));

        var builder = new OsuBuilder()
            .Version("Test")
            .TimingPoints(TestTimingPoints.Uninherited(0, 400))
            .HitObjects(objects);

        using var context = CheckTestContext.CreateFromOsu(builder);
        var issues = context.RunBeatmapCheck<CheckUnusualGaps>("Test");

        var issue = Assert.Single(issues);
        Assert.Contains("3/8 active", issue.message);
    }

    [Fact]
    public void QuarterSliderFollowedByHalfGap_FlagsRare3QuartersActiveGap()
    {
        var objects = new List<string>();
        double t = 0;

        for (var i = 0; i < 15; i++)
        {
            objects.Add($"100,100,{Math.Round(t)},2,0,L|150:100,1,35");
            t += 100 + 100; // 1/4 slider + 1/4 passive gap = 1/2 active gap
        }

        objects.Add($"100,100,{Math.Round(t)},2,0,L|150:100,1,35");
        t += 100 + 200; // 1/4 slider + 1/2 passive gap = 3/4 active gap
        objects.Add(TestHitObjects.Circle((int)Math.Round(t)));

        var builder = new OsuBuilder()
            .Version("Test")
            .TimingPoints(TestTimingPoints.Uninherited(0, 400))
            .HitObjects(objects);

        using var context = CheckTestContext.CreateFromOsu(builder);
        var issues = context.RunBeatmapCheck<CheckUnusualGaps>("Test");

        var issue = Assert.Single(issues);
        Assert.Equal(Issue.Level.Warning, issue.level);
        Assert.Contains("3/4 active", issue.message);
    }
}
