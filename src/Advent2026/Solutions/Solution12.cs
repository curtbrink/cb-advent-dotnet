using System.Reflection.Metadata.Ecma335;
using AdventBase;
using Microsoft.Extensions.Logging;

namespace Advent2026.Solutions;

public class Solution12(ILogger<Solution12> logger) : Solution(2026, "12", "2026-12.txt")
{
    public override void Run(List<string> inputLines, bool partTwo = false)
    {
        // oh boy this is interesting.
        // ohhhh ok after having been thinking about it already, I got tripped up by assuming the doors could be on
        // _any_ spot on the walls of each tile, so I was thinking I'd have to keep track of which neighbors can
        // actually access a tile.
        // but, it appears the doors are always centered. thank goodness.
        
        // I'm thinking despite the recursive element to this problem it's still at its core a weighted-graph-traversal
        // problem. The search space just needs to be _massively_ pruned from the deepest layer up.
        
        // like, ok, each room's mundane configuration is going to consist of 4 nodes, each connected to each other by
        // weights indicating shortest distance. for example, room X has 4 nodes N E S W. it might take 10 steps to get
        // from node N to node E (or vice versa), 15 to go N-S, 11 to go N-W, etc etc.
        // so each mundane room is that 4-node graph.
        // the first _recursive_ layer amps it up. if room Y has some tiles X, N, A etc, then it essentially consists of
        // these 4-node graphs, linked by a single path of weight 1 (it takes one step always to step from one tile to
        // its neighbor).
        
        // also from scouring some reddit posts I found another gotcha I needed to wrap my head around the search space:
        // the input is nice enough such that at any recursion level there _is_ only _one_ path from one side to any
        // other side. here I was thinking I need to account for all 19 entry points on each wall for a recursive room!
        
        // so this:
        // ##.##
        // ##..#
        // ..#..
        // #...#
        // ##.##
        // just becomes a weighted graph:
        //   N
        // 8/ \4
        // W   E
        // 4\ /4
        //   S
        // and neighboring tiles get the same treatment with distance 1
        //   N
        // 8/|\4
        // W-+-E --1-- W ...
        // 4\|/4
        //   S
        //   | 1
        //   N
        // 8/ \4
        // W   E --1-- W ...
        // 4\ /4
        //   S
        
        // step 1. gotta parse the input

        var rooms = ParseInput(inputLines);
        // test it out
        var w = rooms['T'].GetRecursiveWeights(9, rooms);

        logger.LogInformation("It's gonna take {L} steps at recursion layer 9! (8 expansions + 1 mundane)",
            w[Wall.West | Wall.East]);
    }

    public override void Reset()
    {
        // no op
    }

    private enum ParseMode
    {
        RoomId,
        RecursiveGrid,
        MundaneGrid
    }

    private Dictionary<char, Room> ParseInput(List<string> inputLines)
    {
        var currentRoom = '\0';
        char[,] currentRecursive = new char[1, 1];
        char[,] currentMundane = new char[1, 1];

        var currentLineMode = ParseMode.RoomId;
        var nextLineMode = ParseMode.RoomId;
        
        var gridIdx = -1;
        var gridSize = -1;

        var d = new Dictionary<char, Room>();

        foreach (var line in inputLines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            switch (currentLineMode)
            {
                case ParseMode.RoomId:
                    var split = line.Split(' ');
                    if (split.Length != 2 || split[0] != "Room" || !split[1].StartsWith('"') ||
                        !split[1].EndsWith("\":"))
                        throw new Exception($"Expected room id line but found: \"{line}\"");
                    currentRoom = split[1][1];
                    nextLineMode = ParseMode.RecursiveGrid;
                    break;
                case ParseMode.RecursiveGrid:
                    if (gridIdx == -1)
                    {
                        // init grid
                        if (gridSize == -1) gridSize = line.Length;
                        currentRecursive = new char[gridSize, gridSize];
                        gridIdx = 0;
                    }

                    for (var i = 0; i < gridSize; i++)
                    {
                        if (line[i] == '#' || line[i] == '.')
                            throw new Exception($"Expected recursive grid line but found: \"{line}\"");
                        currentRecursive[gridIdx, i] = line[i];
                    }

                    gridIdx++;
                    if (gridIdx == gridSize)
                    {
                        // commit the grid
                        nextLineMode = ParseMode.MundaneGrid;
                        gridIdx = -1;
                    }

                    break;
                case ParseMode.MundaneGrid:
                    if (gridIdx == -1)
                    {
                        // init grid
                        if (gridSize == -1) gridSize = line.Length;
                        currentMundane = new char[gridSize, gridSize];
                        gridIdx = 0;
                    }

                    for (var i = 0; i < gridSize; i++)
                    {
                        if (line[i] != '#' && line[i] != '.')
                            throw new Exception($"Expected mundane grid line but found: \"{line}\"");
                        currentMundane[gridIdx, i] = line[i];
                    }

                    gridIdx++;
                    if (gridIdx == gridSize)
                    {
                        // commit the grid
                        nextLineMode = ParseMode.RoomId;
                        gridIdx = -1;
                        
                        // commit the room
                        d[currentRoom] = new Room(currentRoom, currentMundane, currentRecursive);
                    }

                    break;
            }

            currentLineMode = nextLineMode;
        }

        return d;
    }

    [Flags]
    private enum Wall
    {
        None = 0,
        North = 1,
        East = 2,
        South = 4,
        West = 8
    }

    private record Pos(int X, int Y);

    private record PosWall(int X, int Y, Wall W);

    private class Room(char id, char[,] mundane, char[,] recursive)
    {
        public char Id => id;
        public char[,] Mundane => mundane;
        public char[,] Recursive => recursive;

        private readonly int _gridSize = mundane.GetLength(0); // square grid
        private int _midPoint => _gridSize / 2;

        // always memoize base weights and weights for each recursion level in each room
        private Dictionary<Wall, ulong>? _baseWeights = null;
        private Dictionary<int, Dictionary<Wall, ulong>> _recursiveWeights = new();

        public Dictionary<Wall, ulong> GetMundaneWeights()
        {
            if (_baseWeights is not null) return _baseWeights;
            
            // otherwise compute with dijkstra's
            // I know this repeats some, but it's for my sanity

            var westWall = new Pos(0, _midPoint);
            var northWall = new Pos(_midPoint, 0);
            var eastWall = new Pos(_gridSize - 1, _midPoint);
            var southWall = new Pos(_midPoint, _gridSize - 1);

            var fromWest = DijkstraMundane(westWall);
            var fromNorth = DijkstraMundane(northWall);
            var fromEast = DijkstraMundane(eastWall);
            var fromSouth = DijkstraMundane(southWall);
            
            // verify bidirectionality
            if (fromWest[northWall] != fromNorth[westWall] || fromWest[eastWall] != fromEast[westWall] ||
                fromWest[southWall] != fromSouth[westWall] || fromNorth[eastWall] != fromEast[northWall] ||
                fromNorth[southWall] != fromSouth[northWall] || fromEast[southWall] != fromSouth[eastWall])
                throw new Exception("Dijkstra bug detected!");

            _baseWeights = new Dictionary<Wall, ulong>
            {
                { Wall.West | Wall.North, fromWest[northWall] },
                { Wall.West | Wall.East, fromWest[eastWall] },
                { Wall.West | Wall.South, fromWest[southWall] },
                { Wall.North | Wall.East, fromNorth[eastWall] },
                { Wall.North | Wall.South, fromNorth[southWall] },
                { Wall.East | Wall.South, fromEast[southWall] },
            };
            return _baseWeights;
        }

        public Dictionary<Wall, ulong> GetRecursiveWeights(int l, Dictionary<char, Room> rooms)
        {
            // base case: l = 0 -> mundane weights
            if (l == 0) return GetMundaneWeights();
            
            // check if we memo'd it
            if (_recursiveWeights.TryGetValue(l, out var weights)) return weights;

            // else we need to calculate the dijkstra for this level of recursion
            var westWall = new PosWall(0, _midPoint, Wall.West);
            var northWall = new PosWall(_midPoint, 0, Wall.North);
            var eastWall = new PosWall(_gridSize - 1, _midPoint, Wall.East);
            var southWall = new PosWall(_midPoint, _gridSize - 1, Wall.South);

            var fromWest = DijkstraRecursive(westWall, l, rooms);
            var fromNorth = DijkstraRecursive(northWall, l, rooms);
            var fromEast = DijkstraRecursive(eastWall, l, rooms);
            var fromSouth = DijkstraRecursive(southWall, l, rooms);
            
            // verify bidirectionality
            if (fromWest[northWall] != fromNorth[westWall] || fromWest[eastWall] != fromEast[westWall] ||
                fromWest[southWall] != fromSouth[westWall] || fromNorth[eastWall] != fromEast[northWall] ||
                fromNorth[southWall] != fromSouth[northWall] || fromEast[southWall] != fromSouth[eastWall])
                throw new Exception("Dijkstra bug detected!");

            _recursiveWeights[l] = new Dictionary<Wall, ulong>
            {
                { Wall.West | Wall.North, fromWest[northWall] },
                { Wall.West | Wall.East, fromWest[eastWall] },
                { Wall.West | Wall.South, fromWest[southWall] },
                { Wall.North | Wall.East, fromNorth[eastWall] },
                { Wall.North | Wall.South, fromNorth[southWall] },
                { Wall.East | Wall.South, fromEast[southWall] },
            };
            return _recursiveWeights[l];
        }

        private List<Pos> GetEmptyNeighbors(Pos p)
        {
            if (mundane[p.Y, p.X] != '.') return [];

            List<Pos> neighbors = [];
            // north
            if (p.Y > 0 && mundane[p.Y - 1, p.X] == '.') neighbors.Add(p with { Y = p.Y - 1 });
            // east
            if (p.X < _gridSize - 1 && mundane[p.Y, p.X + 1] == '.') neighbors.Add(p with { X = p.X + 1 });
            // south
            if (p.Y < _gridSize - 1 && mundane[p.Y + 1, p.X] == '.') neighbors.Add(p with { Y = p.Y + 1 });
            // west
            if (p.X > 0 && mundane[p.Y, p.X - 1] == '.') neighbors.Add(p with { X = p.X - 1 });

            return neighbors;
        }

        private List<PosWall> GetRecursiveNeighbors(PosWall p)
        {
            var n = new List<PosWall>();
            // can always get to any node within itself
            List<Wall> walls = [Wall.West, Wall.North, Wall.East, Wall.South];
            foreach (var w in walls)
            {
                if (w == p.W) continue;
                n.Add(p with { W = w });
            }
            // north tile neighbor
            if (p is { W: Wall.North, Y: > 0 }) n.Add(p with { Y = p.Y - 1, W = Wall.South });
            // east tile neighbor
            if (p.W == Wall.East && p.X < _gridSize - 1) n.Add(p with { X = p.X + 1, W = Wall.West });
            // south tile neighbor
            if (p.W == Wall.South && p.Y < _gridSize - 1) n.Add(p with { Y = p.Y + 1, W = Wall.North });
            // west tile neighbor
            if (p is { W: Wall.West, X: > 0 }) n.Add(p with { X = p.X - 1, W = Wall.East });

            return n;
        }

        private Dictionary<Pos, ulong> DijkstraMundane(Pos startNode)
        {
            // init distances and queue
            var distances = new Dictionary<Pos, ulong>();
            var priorityQueue = new PriorityQueue<Pos, ulong>();
            for (var y = 0; y < _gridSize; y++)
            {
                for (var x = 0; x < _gridSize; x++)
                {
                    var nodeIsStartNode = startNode.X == x && startNode.Y == y;

                    if (mundane[y, x] != '.')
                        if (nodeIsStartNode)
                            throw new Exception("Start node is not an empty cell!");
                        else
                            continue;
                    
                    var distance = nodeIsStartNode ? 0 : ulong.MaxValue;
                    var p = new Pos(x, y);
                    distances[p] = distance;
                    priorityQueue.Enqueue(p, distance);
                }
            }
            
            // run the queue
            while (priorityQueue.TryDequeue(out var p, out var distance))
            {
                if (distance > distances[p]) continue; // skip if better path already found
                if (distance == ulong.MaxValue) continue; // if we are popping maxvalues off, they are either unreachable or stale

                var neighbors = GetEmptyNeighbors(p);
                var newDistance = distance + 1;
                foreach (var neighbor in neighbors)
                {
                    if (newDistance < distances[neighbor])
                    {
                        distances[neighbor] = newDistance;
                        priorityQueue.Enqueue(neighbor, newDistance);
                    }
                }
            }

            return distances;
        }

        private Dictionary<PosWall, ulong> DijkstraRecursive(PosWall startPos, int l, Dictionary<char, Room> rooms)
        {
            // init distances and queue
            List<Wall> walls = [Wall.West, Wall.North, Wall.East, Wall.South];
            var distances = new Dictionary<PosWall, ulong>();
            var priorityQueue = new PriorityQueue<PosWall, ulong>();
            for (var y = 0; y < _gridSize; y++)
            {
                for (var x = 0; x < _gridSize; x++)
                {
                    foreach (var w in walls)
                    {
                        var nodeIsStartNode = startPos.X == x && startPos.Y == y && startPos.W == w;
                        var distance = nodeIsStartNode ? 0 : ulong.MaxValue;
                        var p = new PosWall(x, y, w);
                        distances[p] = distance;
                        priorityQueue.Enqueue(p, distance);
                    }
                }
            }
            
            // run the queue
            while (priorityQueue.TryDequeue(out var p, out var distance))
            {
                if (distance > distances[p]) continue; // skip if better path already found
                if (distance == ulong.MaxValue) continue; // if we are popping maxvalues off, they are either unreachable or stale

                var neighbors = GetRecursiveNeighbors(p);
                foreach (var neighbor in neighbors)
                {
                    ulong newDistance;
                    if (neighbor.Y != p.Y || neighbor.X != p.X)
                        // different tile, always connected by just one step
                        newDistance = distance + 1;
                    else
                    {
                        // need to get the internal weights for this room, one level lower.
                        // e.g. if we are in a room on r=1, looking at tile 'q', then we need to get q's weights for r=0
                        // (r=0 => mundane weights / base case, r > 0 will recurse and memoize)
                        var roomCode = recursive[p.Y, p.X];
                        var room = rooms[roomCode];
                        var roomWeights = room.GetRecursiveWeights(l - 1, rooms);
                        var edge = p.W | neighbor.W;
                        var edgeWeight = roomWeights[edge];
                        if (edgeWeight == ulong.MaxValue) continue; // unreachable / not a real neighbor!
                        
                        newDistance = distance + roomWeights[edge];
                    }
                    
                    if (newDistance < distances[neighbor])
                    {
                        distances[neighbor] = newDistance;
                        priorityQueue.Enqueue(neighbor, newDistance);
                    }
                }
            }

            return distances;
        }
    }
}