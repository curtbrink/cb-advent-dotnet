using AdventBase;
using Microsoft.Extensions.Logging;

namespace Advent2026.Solutions;

public class Solution08(ILogger<Solution08> logger) : Solution(2026, "08", "2026-08.txt", singlePart: false)
{
    public override void Run(List<string> inputLines, bool partTwo = false)
    {
        var seed = inputLines[0].Split(' ')[1];
        var passwordStart = int.Parse(inputLines[1].Split(' ')[2]);
        var passwordLength = int.Parse(inputLines[2].Split(' ')[2]);

        logger.LogInformation("Finding password; seed={Seed}, start={Start}, length={Length}", seed, passwordStart,
            passwordLength);

        if (!partTwo)
            PartOne(seed, passwordStart, passwordLength);
        else
            PartTwo(seed, passwordStart, passwordLength);
    }

    private void PartOne(string seed, int start, int length)
    {
        // part one does build the full string up to the length that we need
        var step = 1;
        var input = new string(seed);
        
        // end loop state: total length is enough to find the password i.e. start + length
        var goalLength = start + length;

        while (input.Length < goalLength)
        {
            // step 1 copies 1 letter from index 0 ending at 0
            // step 2 copies 2 letters from index 2 ending at 1
            // step 3 copies 3 letters from index 4 ending at 2
            // step n copies n letters from index (2n-2) ending at (n-1)
            var charBuf = new char[step];
            var ptr = 2 * step - 2;

            for (var i = 0; ptr >= step - 1; i++, ptr--)
            {
                charBuf[i] = input[ptr];
            }

            input = new string([.. input, .. charBuf]);

            logger.LogInformation("After step {N}, input is {L} chars: {I}", step, input.Length, input);

            step++;
        }
        
        // now we should be able to find our password easily
        var password = input.Substring(start - 1, length);

        logger.LogInformation("Password: {Password}", password);
    }

    private void PartTwo(string seed, int start, int length)
    {
        // part two inverts it - successive retrievals of letters only as required to compute other letters
        // basically -> "I need my password at substring N1..N2;
        //               what letters do I compute those from?
        //               Oh, that comes from P1..P2;
        //               what letters do I compute those from?"
        
        // first determine "end" bucket
        ulong startOffset = 100_000_000_000_000;
        ulong startIdx = startOffset + (ulong)start - 1;
        ulong endIdx = startIdx + (ulong)length;

        var (bucketIdx, bucketOffset) = GetBucketForCharacterIdx(seed, endIdx);

        // technically this wouldn't work if real password crossed a boundary but in my case it does not.
        // could definitely roll this into the recursive if you wanted (specify start+end indexes e.g.)
        var passwordBucketLetters = GetBucketLettersForSeed(seed, bucketIdx, new Dictionary<ulong, string>());

        var passwordStart = (int)(startIdx - bucketOffset);
        var passwordEnd = (int)(endIdx - bucketOffset);
        var password = passwordBucketLetters[passwordStart..passwordEnd];

        logger.LogInformation("Password: {Password}", password);
    }

    private string GetBucketLettersForSeed(string seed, ulong n, Dictionary<ulong, string> memo)
    {
        // so the algorithm kind of becomes
        // "Give me the letters of bucket N"
        // -> reverse(input[N-1..2N-1])
        // -> start bucket S = bucket that contains input[N-1]
        // -> S offset = seedLength + T(S)
        // -> recurse for bucket S since we need its letters
        // -> end bucket E = bucket that contains input[2N-2]
        // -> recurse for bucket E if different from S since we need its letters
        // -> so now we have targetChars [..S, ..E] which is enough to determine result
        // return reverse(targetChars[(N-1-sOffset)..(2N-1-sOffset)])
        
        // base cases:
        // -> already computed this bucket, get from memo, or...
        // -> n = 0 -> just want the seed
        if (memo.TryGetValue(n, out var lettersForSeed)) return lettersForSeed;
        if (n == 0) return seed;
        
        logger.LogInformation("Computing bucket letters for bucket # {B}", n);

        var startIdx = n - 1;
        var endIdx = 2 * n - 1;
        
        // which bucket contains N-1?
        var (startBucket, offset) = GetBucketForCharacterIdx(seed, startIdx);
        var (endBucket, _) = GetBucketForCharacterIdx(seed, endIdx);

        // build up our character pool
        var bucketLetters = "";
        for (var i = startBucket; i <= endBucket; i++)
        {
            bucketLetters += GetBucketLettersForSeed(seed, i, memo);
        }
        
        // now we grab the letters that we require and reverse them
        var sIdx = (int)(n - 1 - offset);
        var eIdx = (int)(2 * n - 1 - offset);
        var substring = bucketLetters[sIdx..eIdx];
        var reversed = new string(substring.Reverse().ToArray());
        
        // memo!
        memo[n] = reversed;

        return reversed;
    }

    private (ulong Bucket, ulong Offset) GetBucketForCharacterIdx(string seed, ulong idx)
    {
        // which bucket contains this character?
        // total length for bucket = seedLength + T(N)
        // find the first bucket that totalLength > idx

        ulong bucket = 0;
        ulong offset = 0;
        var total = (ulong)seed.Length;
        while (total <= idx)
        {
            offset += bucket == 0 ? total : bucket; // bucket 1 offset is the seed, then bucket 2 offset is 1, etc
            total += ++bucket;
        }

        return (bucket, offset);
    }

    public override void Reset()
    {
        // no op
    }
}