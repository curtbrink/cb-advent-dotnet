using AdventBase;
using Microsoft.Extensions.Logging;

namespace Advent2026.Solutions;

public class Solution11(ILogger<Solution11> logger) : Solution(2026, "11", "2026-11.txt", singlePart: true)
{
    

    public override void Run(List<string> inputLines, bool partTwo = false)
    {
        var ip = new InstructionParser();
        var instructions = ip.ParseInstructions(inputLines);

        var cpu = new LogisticsCpu(2026, instructions);
        var output = cpu.ExecuteProgram();

        logger.LogInformation("CPU output: {O}", output);

        var rCpu = new ReverseLogisticsCpu(2026, instructions, logger);
        var validInitialValues = rCpu.FindValidInitialValues();

        var totalCounts = validInitialValues.Sum(v => v.Total);

        logger.LogInformation("valid initial values: {C}", totalCounts);
    }
    
    public override void Reset()
    {
        // no op
    }

    private enum Compare
    {
        GT,
        LT
    }

    private record Comparison(Compare c, long threshold)
    {
        public bool Check(long l) => c == Compare.GT ? l > threshold :
            c == Compare.LT ? l < threshold :
            throw new InvalidOperationException($"Unsupported comparison operator: {c}");
    }

    private abstract class Instruction(Comparison? conditional = null)
    {
        protected abstract long ExecuteInner(long l);
        protected abstract long ExecuteReverseInner(long l);

        public long Execute(long l) => conditional is null || conditional.Check(l) ? ExecuteInner(l) : l;

        public List<RegRange> ExecuteReverse(RegRange regRange)
        {
            var valid = new List<RegRange>();
            
            // map this range with instruction reversal
            var start = ExecuteReverseInner(regRange.Start);
            var end = ExecuteReverseInner(regRange.End);
            var newRange = this is SubtractFromLiteral sfl
                ? new RegRange(end, start) // the "acc = x - acc" instructions "mirror" the range
                : new RegRange(start, end);
            var unchangedRange = new RegRange(regRange.Start, regRange.End);
            
            if (conditional is null) return [newRange];
            
            // cap it based on conditional
            // ex. instr: "if acc > 304"
            // two cases to hit target t
            // old range x1..x2 - some are below 304, some are above.
            // for xn to hit target t, it'd have to be <= 304 so cap max at threshold (+ 1 to account for LTE)
            // likewise for "if acc < 304"
            // for xn to hit target t, it'd have to be >= 304, so cap min at threshold (- 1 to account for LTE)
            if (conditional.c == Compare.GT)
            {
                newRange.CapMin(conditional.threshold);
                unchangedRange.CapMax(conditional.threshold + 1);
            }
            else if (conditional.c == Compare.LT)
            {
                newRange.CapMax(conditional.threshold);
                unchangedRange.CapMin(conditional.threshold - 1);
            }

            if (newRange.End >= newRange.Start) valid.Add(newRange);
            if (unchangedRange.End >= unchangedRange.Start) valid.Add(unchangedRange);

            return valid;
        }
    }

    private class AddLiteral(long rhs, Comparison? c = null) : Instruction(c)
    {
        // acc = acc + rhs
        protected override long ExecuteInner(long l) => l + rhs;
        protected override long ExecuteReverseInner(long l) => l - rhs;
    }
    
    private class SubtractFromLiteral(long lhs, Comparison? c = null) : Instruction(c)
    {
        // (out)acc = lhs - (in)acc
        // therefore (in)acc = lhs - (out)acc
        protected override long ExecuteInner(long l) => lhs - l;
        protected override long ExecuteReverseInner(long l) => ExecuteInner(l);
    }

    private class InstructionParser
    {
        public List<Instruction> ParseInstructions(List<string> inputLines)
        {
            var instr = new List<Instruction>();
            foreach (var line in inputLines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                instr.Add(ParseInstruction(line));
            }

            return instr;
        }

        private Instruction ParseInstruction(string raw)
        {
            var tokens = raw.Trim().Split(" ");
            if (tokens[0] != "acc" || tokens[1] != "=") throw new ArgumentException($"Invalid instruction: {raw}");

            Comparison? c = null;
            if (tokens.Length == 9)
            {
                // there is a conditional
                if (tokens[5] != "if" || tokens[6] != "acc") throw new ArgumentException($"Invalid instruction: {raw}");
                var op = tokens[7] switch
                {
                    "<" => Compare.LT,
                    ">" => Compare.GT,
                    _ => throw new ArgumentException($"Invalid instruction: {raw}")
                };
                var literal = long.Parse(tokens[8]);
                c = new Comparison(op, literal);
            }

            return tokens[3] switch
            {
                "+" => new AddLiteral(long.Parse(tokens[4]), c),
                "-" => new SubtractFromLiteral(long.Parse(tokens[2]), c),
                _ => throw new ArgumentException($"Invalid instruction: {raw}")
            };
        }
    }

    private class LogisticsCpu(long initReg, List<Instruction> program)
    {
        private long _acc = initReg;
        
        public long ExecuteProgram()
        {
            foreach (var i in program)
            {
                _acc = i.Execute(_acc);
            }

            return _acc;
        }
    }
    
    private class RegRange(long s, long e)
    {
        public long Start { get; private set; } = s;
        public long End { get; private set; } = e;

        public long Total => End - Start + 1; // 5-10 -> six numbers inclusive
            
        public bool TryMerge(RegRange other)
        {
            // this assumes the minVal of this range is equal to or less than the minVal of other
            // since we're sorting our ranges by minVal before trying to merge.
            if (other.Start <= End + 1) // catch adjacents too
            {
                End = Math.Max(End, other.End);
                return true;
            }

            return false;
        }

        public void CapMin(long threshold)
        {
            // evaluating an instruction with a "> x" conditional -> min is now max(x + 1, start)
            Start = Math.Max(Start, threshold + 1);
        }

        public void CapMax(long threshold)
        {
            // evaluating an instruction with a "< x" conditional -> max is now min(x - 1, end)
            End = Math.Min(End, threshold - 1);
        }
    }

    private class ReverseLogisticsCpu(long targetReg, List<Instruction> program, ILogger<Solution11> logger)
    {
        

        private List<RegRange> _acc = [new(targetReg, targetReg)]; // start with a single range of only the 1 value

        public List<RegRange> FindValidInitialValues()
        {
            List<Instruction> reversed = [.. program];
            reversed.Reverse();

            var total = reversed.Count;
            var i = 0;
            foreach (var instruction in reversed)
            {
                logger.LogInformation("Undoing instruction {I} / {C} ...", ++i, total);
                var newRegisters = new List<RegRange>();
                foreach (var regVal in _acc)
                {
                    newRegisters.AddRange(instruction.ExecuteReverse(regVal));
                }

                _acc = MergeRanges(newRegisters);
            }

            return _acc;
        }

        private List<RegRange> MergeRanges(List<RegRange> regRanges)
        {
            var initial = regRanges.Count;
            var merged = new List<RegRange>();
            // sort input ranges by min val
            List<RegRange> sorted = [.. regRanges];
            sorted.Sort((a, b) =>
            {
                var diff = a.Start - b.Start;
                return diff < 0 ? -1 : diff > 0 ? 1 : 0;
            });

            RegRange? workingRange = null;

            foreach (var range in sorted)
            {
                if (workingRange != null)
                {
                    var wrs = workingRange.Start;
                    var wre = workingRange.End;
                    if (workingRange.TryMerge(range))
                    {
                        logger.LogInformation("merged: {WRS}-{WRE} and {RS}-{RE} -> {NS}-{NE}", wrs, wre, range.Start,
                            range.End, workingRange.Start, workingRange.End);
                        continue;
                    }
                    
                    // otherwise, these ranges are exclusive
                    merged.Add(workingRange);
                }
                
                // either haven't set workingRange yet (first loop), or we just finished merging one
                workingRange = range;
            }

            // clean up any remaining working range
            if (workingRange is not null) merged.Add(workingRange);

            logger.LogInformation("Condensed {I} ranges down to {N}", initial, merged.Count);

            return merged;
        }
    }
}