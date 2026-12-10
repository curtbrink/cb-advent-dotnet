using AdventBase;
using Microsoft.Extensions.Logging;

namespace Advent2016.Solutions;

public class Solution03(ILogger<Solution03> logger) : Solution(2016, "03", "2016-03.txt")
{
    public override void Run(List<string> inputLines, bool partTwo = false)
    {
        if (partTwo) return;

        
    }

    private void PartOne(List<string> inputLines)
    {
        var totalTriangles = 0;
        foreach (var line in inputLines)
        {
            var parsed = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(int.Parse)
                .ToArray();
            if (parsed.Length != 3) throw new Exception($"Weird line: {line}");

            if (CheckTriangle(parsed))
                totalTriangles++;
        }

        logger.LogInformation("Total triangles: {T}", totalTriangles);
    }
    
    private void PartTwo(List<string> inputLines)
    {
        var totalTriangles = 0;
        var lines = new List<int[]>();
        foreach (var line in inputLines)
        {
            var parsed = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(int.Parse)
                .ToArray();
            if (parsed.Length != 3) throw new Exception($"Weird line: {line}");

            lines.Add(parsed);

            if (lines.Count == 3)
            {
                
            }
        }

        logger.LogInformation("Total triangles: {T}", totalTriangles);
    }

    private bool CheckTriangle(int[] points) => points[0] + points[1] > points[2] &&
                                                points[1] + points[2] > points[0] &&
                                                points[2] + points[0] > points[1];

    public override void Reset()
    {
        
    }
}