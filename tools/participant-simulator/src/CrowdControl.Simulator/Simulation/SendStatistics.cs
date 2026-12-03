using System.Net;

namespace CrowdControl.Simulator.Simulation;

/// <summary>
/// Counts ingestion's answers to POST /positions per kind (valid and each invalid kind),
/// thread-safe, and how many were what the check should answer.
/// </summary>
public class SendStatistics
{
    // Index 0 is the valid positions, then one per InvalidKind
    private readonly long[] _sent = new long[InvalidPositions.Kinds.Count + 1];
    private readonly long[] _asExpected = new long[InvalidPositions.Kinds.Count + 1];
    private readonly int[] _lastUnexpected = new int[InvalidPositions.Kinds.Count + 1];
    private long _unreachable;

    public long Sent => _sent.Sum(count => Interlocked.Read(ref count));
    public long Unexpected => Enumerable.Range(0, _sent.Length).Sum(i => Interlocked.Read(ref _sent[i]) - Interlocked.Read(ref _asExpected[i]));
    public long Unreachable => Interlocked.Read(ref _unreachable);

    /// <param name="kind">The invalid kind, or null for a valid position.</param>
    /// <param name="status">The answer, or null when ingestion did not answer.</param>
    public void Record(InvalidKind? kind, HttpStatusCode? status)
    {
        int i = Index(kind);
        Interlocked.Increment(ref _sent[i]);
        if (status is null)
        {
            Interlocked.Increment(ref _unreachable);
            return;
        }
        HttpStatusCode expected = kind is { } invalid ? InvalidPositions.ExpectedStatus(invalid) : HttpStatusCode.Accepted;
        if (status == expected)
        {
            Interlocked.Increment(ref _asExpected[i]);
        }
        else
        {
            Volatile.Write(ref _lastUnexpected[i], (int)status);
        }
    }

    public long SentOf(InvalidKind? kind) => Interlocked.Read(ref _sent[Index(kind)]);
    public long AsExpectedOf(InvalidKind? kind) => Interlocked.Read(ref _asExpected[Index(kind)]);

    /// <summary>
    /// One line with "as expected/sent" per kind, e.g.
    /// "valid 202: 800/800 | outside 422: 10/10 | … | no answer: 0"; a kind with a wrong answer
    /// also shows the last status it got.
    /// </summary>
    public string Summary()
    {
        IEnumerable<string> parts = new InvalidKind?[] { null }
            .Concat(InvalidPositions.Kinds.Select(kind => (InvalidKind?)kind))
            .Select(Part);
        return string.Join(" | ", parts) + $" | no answer: {Unreachable}";
    }

    private string Part(InvalidKind? kind)
    {
        int i = Index(kind);
        string label = kind is { } invalid ? InvalidPositions.Label(invalid) : "valid";
        HttpStatusCode expected = kind is { } k ? InvalidPositions.ExpectedStatus(k) : HttpStatusCode.Accepted;
        long sent = Interlocked.Read(ref _sent[i]);
        long asExpected = Interlocked.Read(ref _asExpected[i]);
        int last = Volatile.Read(ref _lastUnexpected[i]);
        string wrong = last != 0 ? $" (last other answer: {last})" : "";
        return $"{label} {(int)expected}: {asExpected}/{sent}{wrong}";
    }

    private static int Index(InvalidKind? kind) => kind is { } invalid ? (int)invalid + 1 : 0;
}
