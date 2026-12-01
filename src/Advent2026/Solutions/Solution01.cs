using AdventBase;
using Microsoft.Extensions.Logging;

namespace Advent2026.Solutions;

public class Solution01(ILogger<Solution01> logger) : Solution(2026, "01", "2026-01.txt", singlePart: true)
{
    private Dictionary<string, int> _idCounts = new();

    public override void Reset()
    {
        _idCounts.Clear();
    }

    public override void Run(List<string> inputLines, bool partTwo = false)
    {
        foreach (var line in inputLines)
        {
            _idCounts.TryAdd(line, 0);
            _idCounts[line]++;
        }

        var entries = _idCounts.ToArray();
        entries.Sort((e1, e2) => e2.Value.CompareTo(e1.Value));

        var top3 = entries[..3];
        var bottom3 = entries[^3..];

        var product = 1;
        foreach (var entry in top3)
        {
            product *= int.Parse(entry.Key);
        }

        logger.LogInformation("The product of the 3 most frequent keys is: {Product}", product);

        product = 1;
        foreach (var entry in bottom3)
        {
            product *= int.Parse(entry.Key);
        }
        
        logger.LogInformation("The product of the 3 least frequent keys is: {Product}", product);
    }
}