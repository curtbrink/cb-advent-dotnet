using AdventBase;
using Microsoft.Extensions.Logging;

namespace Advent2026.Solutions;

public class Solution09(ILogger<Solution09> logger) : Solution(2026, "09", "2026-09.txt", singlePart: true)
{
    public override void Run(List<string> inputLines, bool partTwo = false)
    {
        var grid = new Grid(inputLines);

        grid.InduceMaximumDeductionOfDeducibleCellsThatCanBeDeducedAtThisTime();
        logger.LogInformation("Total cost after maximum initial deductions is {Cost}", grid.GetTimeCost());

        Console.WriteLine("After part one:");
        Console.WriteLine(grid.PrintGrid());
        // ok so part two: closed loop. a single closed loop. that occupies every tile except for obstructions.
        // the first place my brain goes is:
        // - how do we track loops?
        // - when we can track loops, and verification of a board becomes easy, can we do a backtrack?
        // I mean this is really another CSP problem at the end of the day. Wish I had my toy solver. but reimplementing
        // a portion of it is fun too and probably less of a headache than trying to get the zebra genes repo working
        // locally
        
        // I'm thinking:
        // at the start we have a board with maximum initial deductions.
        // then we do a DFS:
        // - base case: no empty traces! we check with our loop checker:
        //   - if more than one loop, not a good solution - return null here
        //   - but, if only one loop, it's good! return this grid since it is a solution!
        // - else find first damaged trace                                              --7
        // - get possible tiles. if there are none, not a good solution. (example case: F.| => trace can't go anywhere)
        // - for each possible tile:                                                    L-J
        //   - copy the grid
        //   - hard set that tile
        //   - induce maximum deduction
        //   - recurse! if this call returns a non-null grid, it's the solution and it includes this tile choice.

        var solvedGrid = RecurseBacktrack(grid);
        if (solvedGrid is not null)
        {
            logger.LogInformation("Got a good solution!");
            Console.WriteLine(solvedGrid.PrintGrid());
        }
    }

    private Grid? RecurseBacktrack(Grid gridToSolve, int d = 0)
    {
        if (d % 100 == 0)
            Console.WriteLine($"d={d}");
        // base case: are there empties left? if not is it a closed loop?
        var firstEmpty = gridToSolve.GetFirstCellOfType('.', connected: true);
        
        var x = firstEmpty.X;
        var y = firstEmpty.Y;

        var northC = y == 0 ? null : gridToSolve.Cells[y - 1, x];
        var eastC = x == gridToSolve.Width - 1 ? null : gridToSolve.Cells[y, x + 1];
        var southC = y == gridToSolve.Height - 1 ? null : gridToSolve.Cells[y + 1, x];
        var westC = x == 0 ? null : gridToSolve.Cells[y, x - 1];
        
        // get possible tiles for this spot
        List<char> options = [];
        char[] northChars = ['L', '|', 'J'];
        char[] eastChars = ['L', '-', 'F'];
        char[] southChars = ['F', '|', '7'];
        char[] westChars = ['7', '-', 'J'];
        if (firstEmpty.ValidDirections.HasFlag(Dir.North | Dir.East) &&
            (southC is null ||
             !northChars.Contains(southC.Value)) && (westC is null || !eastChars.Contains(westC.Value)))
            options.Add('L');
        
        if (firstEmpty.ValidDirections.HasFlag(Dir.North | Dir.South) &&
            (westC is null ||
             !eastChars.Contains(westC.Value)) && (eastC is null || !westChars.Contains(eastC.Value)))
            options.Add('|');
        
        if (firstEmpty.ValidDirections.HasFlag(Dir.North | Dir.West) &&
            (southC is null ||
             !northChars.Contains(southC.Value)) && (eastC is null || !westChars.Contains(eastC.Value)))
            options.Add('J');
        
        if (firstEmpty.ValidDirections.HasFlag(Dir.East | Dir.South) &&
            (northC is null ||
             !southChars.Contains(northC.Value)) && (westC is null || !eastChars.Contains(westC.Value)))
            options.Add('F');
        
        if (firstEmpty.ValidDirections.HasFlag(Dir.East | Dir.West) &&
            (southC is null ||
             !northChars.Contains(southC.Value)) && (northC is null || !southChars.Contains(northC.Value)))
            options.Add('-');
        
        if (firstEmpty.ValidDirections.HasFlag(Dir.South | Dir.West) &&
            (northC is null ||
             !southChars.Contains(northC.Value)) && (eastC is null || !westChars.Contains(eastC.Value)))
            options.Add('7');
        
        // loop options: copy grid, hard set tile, propagate, recurse
        foreach (var o in options)
        {
            var newGrid = gridToSolve.DeepClone();
            newGrid.Cells[y, x].OverrideValue(o);

            Console.WriteLine($"Force set {x},{y} to '{o}'");
            Console.WriteLine(newGrid.PrintGrid());

            newGrid.InduceMaximumDeductionOfDeducibleCellsThatCanBeDeducedAtThisTime();
            
            // does this have _any_ loops?
            var (hasLoop, isSingleLoop) = newGrid.HasLoop();
            if (hasLoop)
            {
                // if it's a single loop, we got it.
                if (isSingleLoop) return newGrid;
                // otherwise, this option can be pruned
                continue;
            }
            
            // recurse
            var solvedGrid = RecurseBacktrack(newGrid, d + 1);
            if (solvedGrid is not null)
                return solvedGrid;
        }
        
        // no good solution for this tile given previous choices.
        return null;
    }

    [Flags]
    private enum Dir
    {
        None = 0,
        North = 1,
        East = 2,
        South = 4,
        West = 8
    }

    private class Cell
    {
        public int X { get; private set; }
        public int Y { get; private set; }
        public char Value { get; private set; }

        public Dir ValidDirections { get; private set; }
        
        private Cell() {}

        public Cell(char c, int x, int y)
        {
            X = x;
            Y = y;
            Value = c;
            ValidDirections = GetInitialDirections(c);
        }

        public Cell DeepClone() => new()
        {
            X = X,
            Y = Y,
            Value = Value,
            ValidDirections = ValidDirections
        };

        public bool RemoveDirection(Dir dir)
        {
            if (Value != '.') return false;
            if (!ValidDirections.HasFlag(dir)) return false;
            
            ValidDirections &= ~dir;
            
            // check if we can lock it in
            Value = ValidDirections switch
            {
                // corners
                Dir.North | Dir.East => 'L',
                Dir.East | Dir.South => 'F',
                Dir.South | Dir.West => '7',
                Dir.West | Dir.North => 'J',
                // lines
                Dir.North | Dir.South => '|',
                Dir.East | Dir.West => '-',
                _ => Value
            };
            return true;
        }

        public void OverrideValue(char c)
        {
            Value = c;
            ValidDirections = GetInitialDirections(c);
        }

        private static Dir GetInitialDirections(char c) => c switch
        {
            '#' => Dir.None,
            '.' => Dir.North | Dir.East | Dir.South | Dir.West,
            '|' => Dir.North | Dir.South,
            '-' => Dir.West | Dir.East,
            'F' => Dir.East | Dir.South,
            '7' => Dir.West | Dir.South,
            'L' => Dir.North | Dir.East,
            'J' => Dir.North | Dir.West,
            _ => throw new ArgumentOutOfRangeException(nameof(c), $"Invalid char {c}")
        };
    }

    private class Grid
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public Cell[,] Cells { get; private set; }

        public int NumberOfWalls { get; private set; }
        public int NumberOfTraces => Width * Height - NumberOfWalls;

        private static string _validChars = "#.|-F7LJ";

        private Grid(int w, int h, int walls)
        {
            Width = w;
            Height = h;
            Cells = new Cell[h, w];
            NumberOfWalls = walls;
        }
        
        public Grid(List<string> lines)
        {
            var validLines = lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();
            Width = validLines.First().Length;
            Height = validLines.Length;
            Cells = new Cell[Height, Width];

            var y = 0;
            var numberOfWalls = 0; // this (and the derived trace count) will be useful for loop checking!
            foreach (var line in validLines)
            {
                var x = 0;
                foreach (var c in line)
                {
                    if (!_validChars.Contains(c)) throw new ArgumentException($"Invalid char in grid: {c}");
                    Cells[y, x] = new Cell(c, x, y);
                    if (c == '#') numberOfWalls++;
                    x++;
                }

                y++;
            }

            NumberOfWalls = numberOfWalls;
            
            // Console.WriteLine("Successfully parsed grid:");
            // Console.WriteLine(PrintGrid());
        }

        public Grid DeepClone()
        {
            var newGrid = new Grid(Width, Height, NumberOfWalls);
            // want to deep copy the cells, not just carry over references
            for (var i = 0; i < Height; i++)
            {
                for (var j = 0; j < Width; j++)
                {
                    newGrid.Cells[i, j] = Cells[i, j].DeepClone();
                }
            }

            return newGrid;
        }

        public Cell GetFirstCellOfType(char c, bool connected = false)
        {
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    if (Cells[y, x].Value == c)
                    {
                        // found one
                        if (!connected) return Cells[y, x];
                        
                        // we also want to check if it's connected to a set tile (basic heuristic)
                        var cell = Cells[y, x];
                        if (cell.ValidDirections.HasFlag(Dir.North) && y > 0)
                        {
                            var t = Cells[y - 1, x];
                            if (t.Value != '.' && t.Value != '#' && t.ValidDirections.HasFlag(Dir.South)) return cell;
                        }
                        if (cell.ValidDirections.HasFlag(Dir.East) && x < Width - 1)
                        {
                            var t = Cells[y, x + 1];
                            if (t.Value != '.' && t.Value != '#' && t.ValidDirections.HasFlag(Dir.West)) return cell;
                        }
                        if (cell.ValidDirections.HasFlag(Dir.South) && y < Height - 1)
                        {
                            var t = Cells[y + 1, x];
                            if (t.Value != '.' && t.Value != '#' && t.ValidDirections.HasFlag(Dir.North)) return cell;
                        }
                        if (cell.ValidDirections.HasFlag(Dir.West) && x > 0)
                        {
                            var t = Cells[y, x - 1];
                            if (t.Value != '.' && t.Value != '#' && t.ValidDirections.HasFlag(Dir.East)) return cell;
                        }
                    }
                }
            }

            throw new Exception($"Cell of type {c} not found");
        }

        public void InduceMaximumDeductionOfDeducibleCellsThatCanBeDeducedAtThisTime()
        {
            // oooooh I bet part 2 is to use a backtracking search to fill in the full grid maybe
            
            // basically we just want to loop the whole grid, eliminating possibilities.
            // Cell's RemoveDirection method handles the cell value update when its valid directions limit options to
            // one possible tile.

            var updatesMadeThisPass = true; // always start with one pass
            // convenience func to bundle the direction removal and "did do updates" flag set
            void RemoveCellDir(Cell c, Dir dir, ref bool updateFlag)
            {
                if (c.RemoveDirection(dir)) updateFlag = true;
            }

            var pass = 0;
            while (updatesMadeThisPass)
            {
                // Console.WriteLine($"Pass [{++pass}]");
                updatesMadeThisPass = false;
                
                // loop the grid.
                // for each cell, check its neighbors. if that neighbor does not support a direction, update this cell's
                // directions.
                // for example: if the neighboring cell north of our cell does not have south as a valid direction, then
                // this cell cannot have north as a valid direction.
                // example 2: if two neighboring cells are _set_ (i.e. not # or .) and have directions leading into this
                // cell, then this cell must connect them - e.g. - . J -> the . must be a - to connect the - and J

                for (var y = 0; y < Height; y++)
                {
                    for (var x = 0; x < Width; x++)
                    {
                        var c = Cells[y, x];
                        if (c.Value != '.') continue; // only care about updating unset cells

                        // handy for later
                        Cell? northC = null;
                        Cell? eastC = null;
                        Cell? southC = null;
                        Cell? westC = null;
                        
                        // basic checks: check grid bounds
                        if (y == 0)
                            RemoveCellDir(c, Dir.North, ref updatesMadeThisPass);
                        else
                            northC = Cells[y - 1, x];

                        if (x == 0)
                            RemoveCellDir(c, Dir.West, ref updatesMadeThisPass);
                        else
                            westC = Cells[y, x - 1];

                        if (y == Height - 1)
                            RemoveCellDir(c, Dir.South, ref updatesMadeThisPass);
                        else
                            southC = Cells[y + 1, x];

                        if (x == Width - 1)
                            RemoveCellDir(c, Dir.East, ref updatesMadeThisPass);
                        else
                            eastC = Cells[y, x + 1];
                        
                        // check individual neighbors
                        
                        // north
                        if (!(northC?.ValidDirections.HasFlag(Dir.South) ?? false))
                            RemoveCellDir(c, Dir.North, ref updatesMadeThisPass);
                        // east
                        if (!(eastC?.ValidDirections.HasFlag(Dir.West) ?? false))
                            RemoveCellDir(c, Dir.East, ref updatesMadeThisPass);
                        // south
                        if (!(southC?.ValidDirections.HasFlag(Dir.North) ?? false))
                            RemoveCellDir(c, Dir.South, ref updatesMadeThisPass);
                        // west
                        if (!(westC?.ValidDirections.HasFlag(Dir.East) ?? false))
                            RemoveCellDir(c, Dir.West, ref updatesMadeThisPass);
                        
                        // check pairs of neighbors
                        // north + east
                        if (northC is not null && northC.Value != '.' && northC.ValidDirections.HasFlag(Dir.South) &&
                            eastC is not null && eastC.Value != '.' && eastC.ValidDirections.HasFlag(Dir.West))
                        {
                            // lock in an 'L'
                            RemoveCellDir(c, Dir.South, ref updatesMadeThisPass);
                            RemoveCellDir(c, Dir.West, ref updatesMadeThisPass);
                        }
                        // north + south
                        if (northC is not null && northC.Value != '.' && northC.ValidDirections.HasFlag(Dir.South) &&
                            southC is not null && southC.Value != '.' && southC.ValidDirections.HasFlag(Dir.North))
                        {
                            // lock in a '|'
                            RemoveCellDir(c, Dir.East, ref updatesMadeThisPass);
                            RemoveCellDir(c, Dir.West, ref updatesMadeThisPass);
                        }
                        // north + west
                        if (northC is not null && northC.Value != '.' && northC.ValidDirections.HasFlag(Dir.South) &&
                            westC is not null && westC.Value != '.' && westC.ValidDirections.HasFlag(Dir.East))
                        {
                            // lock in a 'J'
                            RemoveCellDir(c, Dir.South, ref updatesMadeThisPass);
                            RemoveCellDir(c, Dir.East, ref updatesMadeThisPass);
                        }
                        // east + south
                        if (eastC is not null && eastC.Value != '.' && eastC.ValidDirections.HasFlag(Dir.West) &&
                            southC is not null && southC.Value != '.' && southC.ValidDirections.HasFlag(Dir.North))
                        {
                            // lock in an 'F'
                            RemoveCellDir(c, Dir.North, ref updatesMadeThisPass);
                            RemoveCellDir(c, Dir.West, ref updatesMadeThisPass);
                        }
                        // east + west
                        if (eastC is not null && eastC.Value != '.' && eastC.ValidDirections.HasFlag(Dir.West) &&
                            westC is not null && westC.Value != '.' && westC.ValidDirections.HasFlag(Dir.East))
                        {
                            // lock in a '-'
                            RemoveCellDir(c, Dir.North, ref updatesMadeThisPass);
                            RemoveCellDir(c, Dir.South, ref updatesMadeThisPass);
                        }
                        // south + west
                        if (southC is not null && southC.Value != '.' && southC.ValidDirections.HasFlag(Dir.North) &&
                            westC is not null && westC.Value != '.' && westC.ValidDirections.HasFlag(Dir.East))
                        {
                            // lock in a '7'
                            RemoveCellDir(c, Dir.North, ref updatesMadeThisPass);
                            RemoveCellDir(c, Dir.East, ref updatesMadeThisPass);
                        }
                    }
                }
                
                // Console.WriteLine("After this step:");
                // Console.WriteLine(PrintGrid());
            }
            
            // now print the grid
            Console.WriteLine("After deductions:");
            Console.WriteLine(PrintGrid());
        }

        public string PrintGrid()
        {
            var s = "";
            for (var i = 0; i < Height; i++)
            {
                for (var j = 0; j < Width; j++)
                {
                    s += Cells[i, j].Value;
                }

                s += '\n';
            }

            return s;
        }

        public ulong GetTimeCost()
        {
            var costs = new Dictionary<char, ulong>
            {
                { '|', 2 },
                { '-', 3 },
                { 'F', 5 },
                { '7', 7 },
                { 'L', 11 },
                { 'J', 13 },
            };
            var posFactor = (int x, int y) => (ulong)(1 + y + (1000 * x));

            ulong totalCost = 0;

            // count up all the tiles
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    var c = Cells[y, x].Value;
                    if (!costs.ContainsKey(c)) continue;

                    totalCost += costs[c] * posFactor(x, y);
                }
            }

            return totalCost;
        }

        public (bool HasLoop, bool IsSingleLoop) HasLoop()
        {
            var visited = new bool[Height, Width];

            for (var i = 0; i < Height; i++)
            {
                for (var j = 0; j < Width; j++)
                {
                    if (visited[i, j]) continue;
                    var (hasLoop, isSingleLoop) = SearchLoop(j, i, ref visited);
                    if (hasLoop)
                    {
                        Console.WriteLine($"Found loop at {j},{i} (is single = {isSingleLoop})");
                        return (hasLoop, isSingleLoop);
                    }
                }
            }

            return (false, false);
        }

        private (bool HasLoop, bool IsSingleLoop) SearchLoop(int x, int y, ref bool[,] visited)
        {
            visited[y, x] = true;
            if (Cells[y, x].Value == '.' || Cells[y, x].Value == '#')
            {
                return (false, false); // not a loop
            }
            
            // start here, traverse it
            var (dirA, dirB) = Cells[y, x].Value switch
            {
                'L' => (Dir.East, Dir.North),
                'F' => (Dir.East, Dir.South),
                '7' => (Dir.West, Dir.South),
                'J' => (Dir.North, Dir.West),
                '-' => (Dir.East, Dir.West),
                '|' => (Dir.North, Dir.South),
                _ => throw new Exception("hmmmm")
            };
            
            // traverse both ways, if we have a loop it'd go both ways
            var loopCount = TraverseFrom(x, y, dirA, ref visited);
            if (loopCount is not null) return (true, loopCount == NumberOfTraces); // has a loop
            TraverseFrom(x, y, dirB, ref visited);

            return (false, false);
        }

        // returns count of cells in loop if this traversal is a loop.
        private int? TraverseFrom(int x, int y, Dir initialDir, ref bool[,] visited)
        {
            var cellCount = 1;
            var dir = initialDir;
            var (targetX, targetY) = dir switch
            {
                Dir.East => (x + 1, y),
                Dir.South => (x, y + 1),
                Dir.West => (x - 1, y),
                Dir.North => (x, y - 1),
                _ => throw new Exception("hmmmm")
            };
            
            while (targetX >= 0 && targetX < Width && targetY >= 0 && targetY < Height && Cells[targetY, targetX].Value != '.')
            {
                if (visited[targetY, targetX])
                {
                    // hold up that's a loop yo
                    return cellCount;
                }
                
                visited[targetY, targetX] = true;
                cellCount++;
                
                // else what do we do with this cell?
                switch (Cells[targetY, targetX].Value)
                {
                    // keep going in same dir
                    case '-':
                        targetX += (dir == Dir.East ? 1 : -1);
                        break;
                    // keep going in same dir
                    case '|':
                        targetY += (dir == Dir.South ? 1 : -1);
                        break;
                    // heading north, right turn
                    case 'F' when dir == Dir.North:
                        targetX += 1;
                        dir = Dir.East;
                        break;
                    // heading west, left turn
                    case 'F' when dir == Dir.West:
                        targetY += 1;
                        dir = Dir.South;
                        break;
                    // heading north, left turn
                    case '7' when dir == Dir.North:
                        targetX -= 1;
                        dir = Dir.West;
                        break;
                    // heading east, right turn
                    case '7' when dir == Dir.East:
                        targetY += 1;
                        dir = Dir.South;
                        break;
                    // heading south, right turn
                    case 'J' when dir == Dir.South:
                        targetX -= 1;
                        dir = Dir.West;
                        break;
                    // heading east, left turn
                    case 'J' when dir == Dir.East:
                        targetY -= 1;
                        dir = Dir.North;
                        break;
                    // heading south, left turn
                    case 'L' when dir == Dir.South:
                        targetX += 1;
                        dir = Dir.East;
                        break;
                    // heading west, right turn
                    case 'L' when dir == Dir.West:
                        targetY -= 1;
                        dir = Dir.North;
                        break;
                    default:
                        // invalid situation we have here
                        throw new Exception("hmmmm");
                }
            }

            return null;
        }
    }

    public override void Reset()
    {
        // no op
    }
}