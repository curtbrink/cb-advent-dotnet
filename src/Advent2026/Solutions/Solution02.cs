using AdventBase;
using Microsoft.Extensions.Logging;

namespace Advent2026.Solutions;

public class Solution02(ILogger<Solution01> logger) : Solution(2026, "02", "2026-02.txt", singlePart: false,
    fileParseOption: SolutionParseOption.SingleLine)
{
    private static readonly Dictionary<int, string> _offsetToState = new()
    {
        { 0, "roygbv" },
        { 1, "oygbvr" },
        { 2, "ygbvro" },
        { 3, "gbvroy" },
        { 4, "bvroyg" },
        { 5, "vroygb" }
    };

    private static readonly Dictionary<char, int> _instructionCounts = new()
    {
        { 'r', 0 },
        { 'o', 0 },
        { 'y', 0 },
        { 'g', 0 },
        { 'b', 0 },
        { 'v', 0 }
    };
    
    public override void Run(List<string> inputLines, bool partTwo = false)
    {
        var inputLine = inputLines.First();
        if (!partTwo)
            PartOne(inputLine);
        else
            PartTwo(inputLine);
    }

    private void PartOne(string input)
    {
        var total = 0;

        foreach (var instruction in input)
        {
            var offset = total % 6;
            var state = _offsetToState[offset];
            var index = state.IndexOf(instruction);
            // if the robot is on 'r' and the instruction is 'r', index should be 6 since it will move to the next 'r'
            if (index == -1)
                throw new Exception($"Invalid instruction or unknown state! I: {instruction}, S: {state}");
            if (index == 0)
                index = 6;
            total += index;
        }

        logger.LogInformation("Total rotations after program 1 is: {Total}", total);
    }

    private void PartTwo(string input)
    {
        // when starting at 'r', the most optimal will always be to move 6 to the next 'r' as many times as possible,
        // then 5 to the next 'v', 6 to the next 'v' as many times as possible, etc. etc.
        // so (6 * r) + (6 * v - 1) + ...
        // this still works even if there are no instructions for a certain color, since its term will end up being (-1)
        // which is equivalent to saying (6 * y - 2) if you're skipping green (my input has no green :3)
        
        foreach (var instruction in input)
        {
            _instructionCounts[instruction]++;
        }

        var total = (6 * _instructionCounts['r']) +
                    (6 * _instructionCounts['o'] - 1) +
                    (6 * _instructionCounts['y'] - 1) +
                    (6 * _instructionCounts['g'] - 1) +
                    (6 * _instructionCounts['b'] - 1) +
                    (6 * _instructionCounts['v'] - 1);

        logger.LogInformation("Total moves after rearranging the program is: {Total}", total);
    }

    public override void Reset()
    {
        // no op
    }
}