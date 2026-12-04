using AdventBase;
using Microsoft.Extensions.Logging;

namespace Advent2026.Solutions;

public class Solution04(ILogger<Solution04> logger) : Solution(2026, "04", "2026-04.txt", singlePart: false)
{
    public override void Run(List<string> inputLines, bool partTwo = false)
    {
        if (!partTwo)
            PartOne(inputLines);
        else
            PartTwo(inputLines);
    }

    private void PartOne(List<string> inputLines)
    {
        var totalInstructions = 0;
        foreach (var line in inputLines)
        {
            totalInstructions += GetMinimumInstructionsForBarcode(line);
        }

        logger.LogInformation("Total of {Instr} instructions necessary for all barcodes", totalInstructions);
    }

    private void PartTwo(List<string> inputLines)
    {
        // same as part one but it's one giant barcode and not separate ones. the algorithm works the same, and
        // performance seems pretty good all things considered.
        var giantBarcode = string.Join("", inputLines.Select(l => l.Trim()));
        var minInstr = GetMinimumInstructionsForBarcode(giantBarcode);
        
        logger.LogInformation("Total of {Instr} instructions necessary for the giant barcode", minInstr);
    }

    private int GetMinimumInstructionsForBarcode(string barcode)
    {
        // barcode input -> something like "???v?bg?r???o"
        var instructionLength = 0;
        while (instructionLength < barcode.Length)
        {
            instructionLength++;
            
            // can we make the barcode with this many instructions?
            if (InstructionLengthFitsBarcode(barcode, instructionLength))
            {
                return instructionLength;
            }
        }
        // if we got here, we need the whole barcode length, no repeats are valid
        return barcode.Length;
    }

    private bool InstructionLengthFitsBarcode(string barcode, int instructionLength)
    {
        // basically we're just checking if any non-wildcard characters would clash over a single instruction slot.
        // modulo operator gives us which "instruction slot" a barcode character would occupy
        // e.g. for instruction set length of 4, and barcode ???v???r,
        // 'v' and 'r' would clash over slot 3, since (3 % 4 = 3) and (7 % 4 = 3)
        var instructionSet = new char[instructionLength];

        for (var i = 0; i < barcode.Length; i++)
        {
            var color = barcode[i];
            if (color == '?') continue; // we can ignore wildcards

            // slot 7 (0-based) for instr set length 4 would occupy slot 3 (7 % 4 = 3)
            var instrIndex = i % instructionLength;
            
            // if this instruction slot is taken by something else, we know we can't do it with this instr set length
            if (instructionSet[instrIndex] != '\0' && instructionSet[instrIndex] != color) return false;
            
            // else slot is open or has our color, so claim it
            instructionSet[instrIndex] = color;
        }
        
        // if we've gotten here, we didn't encounter any instruction conflicts and we're good to go
        logger.LogInformation("L={L} works! Valid instruction set: {Instr}", instructionLength,
            PrettyPrintInstructions(instructionSet));
        return true;
    }

    private string PrettyPrintInstructions(char[] instructionSet)
    {
        for (var i = 0; i < instructionSet.Length; i++)
        {
            if (instructionSet[i] == '\0') instructionSet[i] = '?';
        }
        return new string(instructionSet);
    }

    public override void Reset()
    {
        // no op
    }
}