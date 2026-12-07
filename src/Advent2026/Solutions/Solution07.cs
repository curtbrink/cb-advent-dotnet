using System.Reflection.Metadata.Ecma335;
using AdventBase;
using Microsoft.Extensions.Logging;

namespace Advent2026.Solutions;

public class Solution07(ILogger<Solution07> logger) : Solution(2026, "07", "2026-07.txt", singlePart: false)
{
    public override void Run(List<string> inputLines, bool partTwo = false)
    {
        var nodes = ParseRules(inputLines);
        
        if (!partTwo)
            PartOne(nodes);
        else
            PartTwo(nodes);
    }

    private void PartOne(Dictionary<string, Node> nodes)
    {
        // so turns out a single waypoint can have multiple rules which blew up my initial ideas.
        // now I'm thinking this becomes a tree of some kind.
        
        // start: root node is SHOVEL
        // in order of "ease", we need to calculate its position.
        // (easiest) 1. it has an absolute rule, and its Position is already set.
        //           2. it has one or more translation rules.
        // (hardest) 3. it has one or more between rules.
        
        // so check currentNode's Position and use it if available.
        // otherwise check its Translation rules - do _any_ of them have a Position? yes -> calculate position, return
        // otherwise check its Between rules - do _any_ of them have Positions for both links? yes -> calculate, return
        // otherwise we do not have enough info and need to iterate this calculation.
        // I think what prevents easily doing this via naive recursion is the fact that cycles might exist in the graph.
        // would it work to keep track of the "current stack", and ignore any links that are already in the stack?
        // yeah I think so - and then if we run into a case where we're always gonna be stuck, we return null and bubble
        // that all the way up.
        
        // so like: currentStack = [SHOVEL]
        // iterate translation rules. set currentNode to rule's linked node, and call its calculatePosition.

        var pos = nodes["SHOVEL"].CalculatePosition(nodes);
        logger.LogInformation("Found shovel at: {X},{Y}", pos!.X, pos.Y);
    }

    private void PartTwo(Dictionary<string, Node> nodes)
    {
        // oooh oof. now we gotta plot these I guess
        // do we need to calculate the whole list? probably
        // edit after realizing: it isn't about the points.
        // there _is_ an X waypoint, but it isn't a "source" node in the rules.
        // which made me realize that the rules aren't one-directional

        var pos = nodes["X"].CalculatePosition(nodes);
        logger.LogInformation("Found X at: {X},{Y}", pos!.X, pos.Y);

        // bool calculatedNewPositions;
        // var iteration = 1;
        // do
        // {
        //     calculatedNewPositions = false;
        //     logger.LogInformation("Iteration {I}, calculating as many positions as possible", iteration++);
        //     foreach (var key in nodes.Keys)
        //     {
        //         if (nodes[key].Position is not null) continue;
        //
        //         var pos = nodes[key].CalculatePosition(nodes);
        //         if (pos is not null) calculatedNewPositions = true;
        //     }
        // } while (calculatedNewPositions);
        //
        // // at this point we have all we are ever going to have so trim the dictionary
        // var allKeys = nodes.Keys.ToList();
        // var keysPurged = 0;
        // foreach (var key in allKeys)
        // {
        //     if (nodes[key].Position is not null) continue;
        //     // else purge
        //     nodes.Remove(key);
        //     keysPurged++;
        // }
        //
        // logger.LogInformation("Purged {Count} nodes that are impossible to solve", keysPurged);
        //
        // var newPositionDict = new Dictionary<string, Pos>();
        // foreach (var key in nodes.Keys)
        // {
        //     newPositionDict[key] = nodes[key].Position!;
        // }
        //
        // var minX = newPositionDict.Min(kvp => kvp.Value.X);
        // var maxX = newPositionDict.Max(kvp => kvp.Value.X);
        // var minY = newPositionDict.Min(kvp => kvp.Value.Y);
        // var maxY = newPositionDict.Max(kvp => kvp.Value.Y);
        //
        // logger.LogInformation("Values range from {MinX},{MinY} to {MaxX}, {MaxY}", minX, minY, maxX, maxY);
        //
        // var scaleFactor = 10;
        // var normalizeX = (int v) => (v - minX) / scaleFactor;
        // var normalizeY = (int v) => (v - minY) / scaleFactor;
        //
        // var scaledPosDict = new Dictionary<string, Pos>();
        // foreach (var key in newPositionDict.Keys)
        // {
        //     var pos = newPositionDict[key];
        //     scaledPosDict[key] = new Pos(normalizeX(pos.X), normalizeY(pos.Y));
        // }
        //
        // // can we print that?
        // var path = "2026-07-output.txt";
        //
        // var prettyGrid = new char[400, 1000]; // our plot is ~10k x ~4k, so divide each axis by 10 scale factor
        // foreach (var key in scaledPosDict.Keys)
        // {
        //     var pos = scaledPosDict[key];
        //     prettyGrid[pos.Y, pos.X] = '#';
        // }
        //
        // // print grid
        // var lines = new List<string>();
        // for (var y = 0; y < 400; y++)
        // {
        //     var line = "";
        //     for (var x = 0; x < 1000; x++)
        //     {
        //         var c = prettyGrid[y, x];
        //         line += c == '\0' ? ' ' : c;
        //     }
        //
        //     lines.Add(line);
        // }
        //
        // File.AppendAllLines(path, lines);
    }

    public override void Reset()
    {
        // no op
    }

    // ===
    // parsing
    // ===
    private Dictionary<string, Node> ParseRules(List<string> inputLines)
    {
        var nodeDict = new Dictionary<string, Node>();

        foreach (var line in inputLines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            
            // I thought about a fun mini tokenizer/lexer/parser but that's overkill
            var parts = line.Split(' ');
            
            // part 0 is always id, part 1 is always "is"
            var nodeId = parts[0];

            nodeDict.TryAdd(nodeId, new Node(nodeId, logger));
            
            if (parts[1] != "is") throw new Exception($"Can't parse line: '{line}'");
            
            // if part 2 is "at", it's an absolute position node
            if (parts[2] == "at")
            {
                var xy = parts[3].Split(',');
                if (xy.Length != 2) throw new Exception($"Can't parse line: '{line}'");

                nodeDict[nodeId].AddRule(new AbsoluteRule(int.Parse(xy[0]), int.Parse(xy[1])));
            }
            // if part 2 is "between", it's a between node
            else if (parts[2] == "between")
            {
                // part 3 is node 1, part 4 should be "and", and part 5 is node 2
                if (parts[4] != "and") throw new Exception($"Can't parse line: '{line}'");

                nodeDict[nodeId].AddRule(new BetweenRule(parts[3], parts[5]));
            }
            // otherwise part 2 is an XY pair, a translation from a node id
            else
            {
                if (parts[3] != "from") throw new Exception($"Can't parse line: '{line}'");

                var xy = parts[2].Split(',');
                // int.Parse handles a positive sign equally as well as a negative sign
                var x = int.Parse(xy[0]);
                var y = int.Parse(xy[1]);
                nodeDict[nodeId].AddRule(new TranslationRule(parts[4], x, y));
                // if A is some distance away from B, then it's also true that B is some distance away from A
                nodeDict.TryAdd(parts[4], new Node(parts[4], logger));
                nodeDict[parts[4]].AddRule(new TranslationRule(nodeId, -x, -y));
            }
        }

        return nodeDict;
    }

    // ===
    // node definitions
    // ===
    private record Pos(int X, int Y)
    {
        public Pos Apply(Translate translate) => new(X + translate.X, Y + translate.Y);

        public static Pos Between(Pos start, Pos end) => new((start.X + end.X) / 2, (start.Y + end.Y) / 2);
    }

    private record Translate(int X, int Y) // only separate for clarity
    {
        public static Translate FromVec(Pos a, Pos b) => new(b.X - a.X, b.Y - a.Y);
    }

    private class Node(string id, ILogger<Solution07> logger)
    {
        public List<IRule> Rules { get; } = [];

        public Pos? Position
        {
            get;
            set
            {
                logger.LogInformation("Found pos for {Id}: {X},{Y}", id, value!.X, value.Y);
                field = value;
            }
        }

        public Pos? CalculatePosition(Dictionary<string, Node> nodes, List<string>? currentStack = null)
        {
            // already done?
            if (Position is not null) return Position;
            
            // can we solve it in one step?
            // first try translates
            foreach (var tr in Rules.OfType<TranslationRule>())
            {
                if (!nodes.TryGetValue(tr.ParentId, out var trParent)) continue; // can't do anything with that one
                if (trParent.Position is not null)
                {
                    // we can calculate this node
                    Position = trParent.Position.Apply(tr.Translate);
                    return Position;
                }
            }
            
            // then try betweens
            foreach (var br in Rules.OfType<BetweenRule>())
            {
                if (br.ParentIds.Any(i => !nodes.ContainsKey(i))) continue; // can't do anything with that one
                
                var brParents = br.ParentIds.Select(parentId => nodes[parentId]).ToList();
                if (brParents.All(n => n.Position is not null))
                {
                    // we can calculate this node
                    Position = Pos.Between(brParents[0].Position!, brParents[1].Position!);
                }
            }
            
            // last immediate deduction attempt - the dark arts
            // we can deduce the position of this node (X) if:
            // - another node A has a between rule that references X and another node B
            // - A's position is known
            // - B's position is known
            foreach (var otherNodeId in nodes.Keys)
            {
                var otherNode = nodes[otherNodeId];
                if (otherNode.Position is null) continue;
                
                foreach (var onbr in otherNode.Rules.OfType<BetweenRule>().Where(r => r.ParentIds.Contains(id)))
                {
                    var otherOtherNodeId = onbr.ParentIds.First(p => p != id);
                    var otherOtherNode = nodes[otherOtherNodeId];
                    if (otherOtherNode.Position is null) continue;
                    
                    // A and B are known so we can deduce our own position
                    // first get translation from B to A
                    var translate = Translate.FromVec(otherOtherNode.Position, otherNode.Position);
                    // then apply it again to A
                    logger.LogInformation("was able to do the dark arts!");
                    Position = otherNode.Position.Apply(translate);
                    return Position;
                }
            }
            
            // otherwise we will need to calculate it from its links, while avoiding cycles in the graph
            var stack = currentStack ?? [];
            stack.Add(id); // this node
            
            // first try translates
            foreach (var tr in Rules.OfType<TranslationRule>())
            {
                if (stack.Contains(tr.ParentId) || !nodes.ContainsKey(tr.ParentId)) continue;
                
                // see if it can calculate its position recursively
                var calculatedParentPos = nodes[tr.ParentId].CalculatePosition(nodes, stack);
                if (calculatedParentPos is not null)
                {
                    // neat, it was able to. so now we can calculate ourself
                    Position = calculatedParentPos.Apply(tr.Translate);
                    return Position;
                }
            }
            
            // then try betweens
            foreach (var br in Rules.OfType<BetweenRule>())
            {
                var dict = new Dictionary<string, Pos>();
                foreach (var brParent in br.ParentIds)
                {
                    if (stack.Contains(brParent) || !nodes.TryGetValue(brParent, out var parentNode)) continue;

                    var parentPos = parentNode.CalculatePosition(nodes, stack);
                    if (parentPos is not null)
                    {
                        dict[brParent] = parentPos;
                    }
                }

                if (dict.Keys.Count == 2) // got both positions for this rule, can calculate this position
                {
                    var posA = dict[br.ParentIds[0]];
                    var posB = dict[br.ParentIds[1]];
                    Position = Pos.Between(posA, posB);
                    return Position;
                }
            }
            
            // if we're still here, that means there's not enough info.
            return null;
        }

        public void AddRule(IRule rule)
        {
            Rules.Add(rule);
            // if rule is an absolute position rule, we know we can already definitively determine this node's position
            if (rule is AbsoluteRule abs)
            {
                Position = abs.Position;
            }
        }
    }

    private interface IRule;

    private class AbsoluteRule(int x, int y) : IRule
    {
        public Pos Position { get; } = new(x, y);
    }

    private class TranslationRule(string parentNodeId, int xOffset, int yOffset) : IRule
    {
        public Translate Translate { get; } = new(xOffset, yOffset);

        public string ParentId { get; } = parentNodeId;
    }

    private class BetweenRule(string nodeOneId, string nodeTwoId) : IRule
    {
        public string[] ParentIds { get; } = [nodeOneId, nodeTwoId];
    }
}