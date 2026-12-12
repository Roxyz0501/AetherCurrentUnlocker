using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using AetherCurrentUnlocker.Automation;
using AetherCurrentUnlocker.Data;
using AetherCurrentUnlocker.Models;
using AetherCurrentUnlocker.Windows;

internal static class PerformanceChecks
{
    public static void Run()
    {
        CheckProgress();
        CheckDistances();
        // No game services or ImGui context: any accidental access fails the check.
        var window = (MainWindow)RuntimeHelpers.GetUninitializedObject(typeof(MainWindow));
        var idle = new AutomationController(null!, null!, null!, null!, null!, null!, null!, () => 0, null!);
        Measure("closed Draw + idle Tick", () => { window.Draw(); idle.Tick(); return 0; }, 100000);
    }

    private static void CheckProgress()
    {
        var areas = Enumerable.Range(1, 29).Select(i => new TerritoryProgress((uint)i, "", "", "", "",
            (uint)((i + 6) / 6), Enumerable.Range(0, i <= 23 ? 4 : 10)
                .Select(j => new FieldCurrent((uint)i, (uint)(i * 10 + j), 0, default)).ToArray(),
            Enumerable.Range(i * 4, 4).Select(x => (ushort)x).ToArray())).ToArray();
        var snapshots = areas.Select(t => new TerritoryReadout(t)).ToArray();
        int calls = 0, generation = 0;
        Func<uint, bool> field = id => { calls++; return (id + generation) % 3 == 0; };
        Func<ushort, bool> quest = id => { calls++; return (id + generation) % 5 == 0; };
        int Before()
        {
            int total = areas.Sum(t => t.FieldCurrents.Count(f => field(f.CurrentId))) +
                        areas.Sum(t => t.QuestIds.Count(quest));
            foreach (var area in areas)
            {
                total += area.FieldCurrents.Count(f => field(f.CurrentId)) + area.QuestIds.Count(quest);
                foreach (var f in area.FieldCurrents) if (field(f.CurrentId)) total++;
                foreach (var q in area.QuestIds) if (quest(q)) total++;
            }
            return total;
        }
        int After()
        {
            int total = 0;
            foreach (var snapshot in snapshots)
            {
                snapshot.Refresh(field, quest);
                total += 2 * (snapshot.FieldDone + snapshot.QuestDone);
                foreach (bool done in snapshot.Fields) if (done) total++;
                foreach (bool done in snapshot.Quests) if (done) total++;
            }
            return total;
        }
        for (; generation < 15; generation++)
        {
            calls = 0;
            int expected = Before();
            Require(calls == 804);
            calls = 0;
            Require(After() == expected && calls == 268);
            for (int i = 0; i < areas.Length; i++)
            {
                Require(snapshots[i].Fields.SequenceEqual(areas[i].FieldCurrents.Select(x => field(x.CurrentId))));
                Require(snapshots[i].Quests.SequenceEqual(areas[i].QuestIds.Select(x => quest(x))));
            }
        }
        Console.WriteLine("29 areas fully open: 804 -> 268 flag reads; 15 changing states matched.");
        Measure("progress before", Before, 2000);
        Measure("progress after", After, 2000);
    }

    private static void CheckDistances()
    {
        var random = new Random(127);
        Vector3 Point() => new(random.Next(-1000, 1001), random.Next(-500, 501), random.Next(-1000, 1001));
        for (int i = 0; i < 512; i++)
        {
            var candidates = Enumerable.Range(0, i % 8)
                .Select(j => new TeleportDestination((uint)(j % 3), (byte)(j % 2), j.ToString(), Point())).ToList();
            var player = Point();
            bool swimming = i % 3 == 0;
            var scores = new TravelDistances(player, swimming, candidates);
            foreach (var target in new[] { Point(), player, Vector3.Zero })
            {
                var expected = OldOrder(candidates, target);
                Require(expected.SequenceEqual(TravelDistances.OrderCandidates(candidates, target)));
                Require(scores.Score(target) == OldScore(player, swimming, target, expected));
            }
        }
        List<TeleportDestination> ties = [new(1, 0, "a", new(-1, 999, 0)), new(2, 0, "b", new(1, 0, 0)),
            new(1, 0, "c", new(1, 0, 0)), new(1, 1, "d", new(0, 1, 1))];
        Require(TravelDistances.OrderCandidates(ties, default).Select(x => x.Name).SequenceEqual(["a", "b", "d"]));
        var targets = Enumerable.Range(0, 14).Select(_ => Point()).ToArray();
        var source = AetheryteCatalog.Get(1192);
        Require(source.Count == 3);
        int scans = 0;
        List<TeleportDestination> Scan() { scans++; return source.ToList(); }
        int Before()
        {
            float sum = 0;
            foreach (var target in targets) sum += OldScore(default, true, target, OldOrder(Scan(), target));
            return BitConverter.SingleToInt32Bits(sum);
        }
        int After()
        {
            var distances = new TravelDistances(default, true, Scan());
            float sum = 0;
            foreach (var target in targets) sum += distances.Score(target);
            return BitConverter.SingleToInt32Bits(sum);
        }
        int expectedSum = Before();
        Require(scans == 14);
        scans = 0;
        Require(After() == expectedSum && scans == 1);
        Console.WriteLine("1536 score/order comparisons and stable ties passed. 14 targets: 14 -> 1 simulated scans.");
        Measure("scoring before", Before, 2000);
        Measure("scoring after", After, 2000);
    }

    private static float OldSquared(Vector3 a, Vector3 b)
    {
        float x = a.X - b.X, z = a.Z - b.Z;
        return x * x + z * z;
    }

    private static List<TeleportDestination> OldOrder(List<TeleportDestination> candidates, Vector3 target)
    {
        List<(TeleportDestination Destination, float Distance)> items = [];
        foreach (var d in candidates) items.Add((d, OldSquared(d.Position, target)));
        return items.GroupBy(x => (x.Destination.AetheryteId, x.Destination.SubIndex))
            .Select(g => g.OrderBy(y => y.Distance).First()).OrderBy(x => x.Distance)
            .Select(x => x.Destination).ToList();
    }

    private static float OldScore(Vector3 player, bool swimming, Vector3 target, List<TeleportDestination> ordered) =>
        MathF.Min(MathF.Sqrt(OldSquared(player, target)) * (swimming ? 2.2f : 1f),
            ordered.Count == 0 ? float.PositiveInfinity : MathF.Sqrt(OldSquared(ordered[0].Position, target)) + 100f);

    private static void Measure(string label, Func<int> work, int count)
    {
        int checksum = 0;
        for (int i = 0; i < 500; i++) checksum ^= work();
        double[] elapsed = new double[5];
        long bytes = 0;
        for (int trial = 0; trial < elapsed.Length; trial++)
        {
            long start = GC.GetAllocatedBytesForCurrentThread();
            long time = Stopwatch.GetTimestamp();
            for (int i = 0; i < count; i++) checksum = unchecked(checksum + work());
            elapsed[trial] = Stopwatch.GetElapsedTime(time).TotalMicroseconds / count;
            bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        }
        Array.Sort(elapsed);
        Console.WriteLine($"{label}: {elapsed[2]:F3} us/op, {(double)bytes/count:F1} B/op, checksum {checksum}");
    }

    private static void Require(bool condition, [CallerArgumentExpression(nameof(condition))] string? expression = null)
    {
        if (!condition) throw new InvalidOperationException(expression);
    }
}
