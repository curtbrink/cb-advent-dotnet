using AdventBase;
using Microsoft.Extensions.Logging;

namespace Advent2026.Solutions;

public class Solution03(ILogger<Solution03> logger) : Solution(2026, "03", "2026-03.txt", singlePart: false)
{
    public override void Run(List<string> inputLines, bool partTwo = false)
    {
        var h = inputLines.First().Length;
        var v = inputLines.Count;

        var grid = new char[v, h];
        for (var y = 0; y < v; y++)
        {
            var line = inputLines[y];
            for (var x = 0; x < h; x++)
            {
                grid[y, x] = line[x];
            }
        }

        if (!partTwo)
            PartOne(h, v, grid);
        else
            PartTwo(h, v, grid);
    }

    private void PartOne(int h, int v, char[,] grid)
    {
        // my thinking here is that every square has a top left coordinate and a bottom right coordinate.
        // if we scan left-to-right, top-to-bottom, and when we hit a tree, we look in a straight diagonal line down and
        // to the right, and find a tree, and then find a tree in the opposite corners (bottom left and top right), then
        // we have a square. seems a lot more efficient than checking "all possible squares" and looking for four trees.

        var totalSquares = 0;
        
        for (var y = 0; y < v; y++)
        {
            for (var x = 0; x < h; x++)
            {
                if (grid[y, x] != '#') continue;
                
                // we have a potential top-left tree. scan the down-right diagonal
                for (var squareSize = 1; squareSize < Math.Min(h - x, v - y); squareSize++)
                {
                    if (grid[y + squareSize, x + squareSize] != '#') continue;
                    
                    // we have a bottom-right tree, let's check the other corners
                    if (grid[y, x + squareSize] != '#' || grid[y + squareSize, x] != '#') continue;
                    
                    // else we have a square yippee!
                    totalSquares++;
                }
            }
        }

        logger.LogInformation("There are {Squares} squares!", totalSquares);
    }

    private void PartTwo(int h, int v, char[,] grid)
    {
        var totalSquares = 0;

        // scan the grid for "top-left" trees
        for (var y = 0; y < v; y++)
        {
            for (var x = 0; x < h; x++)
            {
                // looking for trees
                if (grid[y, x] != '#') continue;
                
                // found one, now look for a valid top right according to a 90 degree "cone"
                // maybe it's easier to do this with the "cone" quadrant aligned with the axes but it was easier
                // for me to think about it in terms of "top left" and with axis-aligned quadrants the "top-left" can
                // become the "top-right" somewhere in there
                // # => "top left" tree at 2,2
                // o => potential "top right" trees
                // x => this diagonal would be covered by another "top left" tree search so skip the overlap
                // . . . . o o     * => y1 range is 1-2
                // . . . o o o     & => y1 range is 0-3
                // . . # o o o     ^ => y1 range is 0-4
                // . . . x o o
                // . . . . x o
                // . . . . . x
                //       * & ^
                
                for (var x1 = x + 1; x1 < h; x1++)
                {
                    var xOffset = x1 - x;
                    for (var y1 = Math.Max(y - xOffset, 0); y1 < Math.Min(y + xOffset, v); y1++)
                    {
                        // looking for top right tree
                        if (grid[y1, x1] != '#') continue;
                        
                        // found one! we have two trees. check it
                        var squareToCheck = GetSquareFromCoords(x, y, x1, y1);
                        var isSquareValid = SquareIsOnGrid(h, v, grid, squareToCheck);
                        if (isSquareValid)
                        {
                            // logger.LogInformation("trace {@Ctx}", new { x, y, x1, y1, xOffset });
                            // logger.LogInformation("Found square at {Sq}", squareToCheck);
                            totalSquares++;
                        }
                    }
                }
            }
        }

        logger.LogInformation("Found a total of {Squares} squares!", totalSquares);
    }

    private record Coord(int X, int Y);

    private record Square(Coord[] Coordinates)
    {
        public override string ToString() => $"({string.Join(", ", Coordinates.Select(c => $"({c.X},{c.Y})"))})";
    }

    private Square GetSquareFromCoords(int x1, int y1, int x2, int y2)
        => GetSquareFromVector(new Coord(x1, y1), new Coord(x2, y2));

    private Square GetSquareFromVector(Coord topLeft, Coord topRight)
    {
        var xVec = topRight.X - topLeft.X;
        var yVec = topRight.Y - topLeft.Y;

        var coords = new Coord[4];
        coords[0] = topLeft;
        coords[1] = topRight;
        // bottom right
        var bottomRight = new Coord(topRight.X - yVec, topRight.Y + xVec);
        coords[2] = bottomRight;
        // bottom left
        var bottomLeft = new Coord(bottomRight.X - xVec, bottomRight.Y - yVec);
        coords[3] = bottomLeft;

        return new Square(coords);
    }

    private bool SquareIsOnGrid(int h, int v, char[,] grid, Square square)
    {
        // given grid which is size h x v, does grid have a tree on the four corners of the given square?

        foreach (var coord in square.Coordinates)
        {
            // check if it's outside the grid
            if (coord.X < 0 || coord.X >= h || coord.Y < 0 || coord.Y >= v) return false;
            
            // check it it's a tree
            if (grid[coord.Y, coord.X] != '#') return false;
        }
        
        // all four corners are a tree yay!
        return true;
    }

    public override void Reset()
    {
        // no op
    }
}