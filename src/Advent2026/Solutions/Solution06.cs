using AdventBase;
using Microsoft.Extensions.Logging;

namespace Advent2026.Solutions;

public class Solution06(ILogger<Solution06> logger) : Solution(2026, "06", "2026-06.txt", singlePart: true)
{
    public override void Run(List<string> inputLines, bool partTwo = false)
    {
        var grid = BuildLightGrid(inputLines);

        var lightCells = PrintGrid(grid);

        // after that process, there should only be 1 light left in grid - the middle one
        logger.LogInformation("The very middle light is {X}", grid.Keys.First());
        
        // we'll use the lightCells 2d array for part two
        // need to find where 1, 2, and 3 are at.

        var onePos = FindLight(lightCells, 1);
        logger.LogInformation("Light 1 is at {X},{Y}", onePos?.X, onePos?.Y);
        var oneDiffX = 47 - onePos?.X;
        var oneDiffY = 30 - onePos?.Y;
        logger.LogInformation("Light 1 needs to be at 47,30 - a difference of {X},{Y}", oneDiffX, oneDiffY);
        var twoPos = FindLight(lightCells, 2);
        logger.LogInformation("Light 2 is at {X},{Y}", twoPos?.X, twoPos?.Y);
        var twoDiffX = 29 - twoPos?.X;
        var twoDiffY = 59 - twoPos?.Y;
        logger.LogInformation("Light 2 needs to be at 29,59 - a difference of {X},{Y}", twoDiffX, twoDiffY);
        var threePos = FindLight(lightCells, 3);
        logger.LogInformation("Light 3 is at {X},{Y}", threePos?.X, threePos?.Y);
        var threeDiffX = 56 - threePos?.X;
        var threeDiffY = 35 - threePos?.Y;
        logger.LogInformation("Light 3 needs to be at 56,35 - a difference of {X},{Y}", threeDiffX, threeDiffY);
        
        var goalPos = FindLight(lightCells, 2026);
        logger.LogInformation("Light 2026 is currently at {X},{Y}", goalPos?.X, goalPos?.Y);
        
        // I ended up just plotting these points out manually and solving visually.
        // for my input, a horizontal mirror + counterclockwise rotation 90 degrees + translation (+20, +26)
    }

    private (int X, int Y)? FindLight(int[,] grid, int lightId)
    {
        for (var i = 0; i < grid.GetLength(0); i++)
        {
            for (var j = 0; j < grid.GetLength(1); j++)
            {
                if (grid[i, j] == lightId) return (j, i);
            }
        }

        return null;
    }

    private Dictionary<int, HashSet<int>> BuildLightGrid(List<string> inputLines)
    {
        var grid = new Dictionary<int, HashSet<int>>();
        foreach (var line in inputLines)
        {
            if (string.IsNullOrEmpty(line)) continue;
            var split = line.Split('-');
            var id = int.Parse(split[0]);

            grid.TryAdd(id, []);

            var splitTwo = split[1].Split(',');
            foreach (var connection in splitTwo)
            {
                var conId = int.Parse(connection);

                grid.TryAdd(conId, []);

                grid[id].Add(conId);
                grid[conId].Add(id);
            }
        }

        return grid;
    }

    private int[,] PrintGrid(Dictionary<int, HashSet<int>> grid)
    {
        // actually whittles down the grid until left with just the middle light
        var gridSize = (int)Math.Sqrt(grid.Count);
        var prettyGrid = new int[gridSize, gridSize];
        
        // scan for a corner
        var allKeys = grid.Keys.ToList();
        int idX = -1;
        foreach (var key in allKeys)
        {
            var connections = grid[key];
            if (connections.Count == 2)
            {
                idX = key;
                break;
            }
        }

        if (idX == -1)
        {
            logger.LogError("Something wrong, couldn't find a corner");
        }
        
        // initial Y and Z
        var conIds = grid[idX].ToList();
        // pick one, store the other
        var idY = conIds[0];
        var idZ = conIds[1];

        for (var gridLayer = 0; gridLayer < gridSize / 2; gridLayer++) // going to gridSize / 2 brings us to an empty middle cell
        {
            var comingFrom = idX;
            var goingTo = idY;
        
            // start pos; starting at layer 0 you start at the very corner. starting at layer 1 you start at 1,1 etc
            prettyGrid[gridLayer, gridLayer] = idX; // start with corner and end filled in
            prettyGrid[gridLayer + 1, gridLayer] = idZ;
            HashSet<int> layerIdsSeen = [idX, idZ];
            var gridX = gridLayer + 1; // start at second cell
            var gridY = gridLayer;
            var direction = "east";

            int? idYPrime = null; // used for orientation of the next layer
            
            while (goingTo != idZ)
            {
                // logger.LogInformation("Setting [{X},{Y}]...", gridX, gridY);
                prettyGrid[gridY, gridX] = goingTo; // start by filling in "this" node and adding it to our list
                layerIdsSeen.Add(goingTo);
            
                // find next with 2 or 3 connections
                var newEdgeId = grid[goingTo].First(id => id != comingFrom && (grid[id].Count == 2 || grid[id].Count == 3));

                // if this is the immediate first node after idY, make note of it - the "new Y" has to connect to this
                if (idYPrime is null) idYPrime = newEdgeId;

                var isCorner = grid[newEdgeId].Count == 2;

                string newDir = direction;
                switch (direction)
                {
                    case "east":
                        if (isCorner) newDir = "south";
                        gridX++;
                        break;
                    case "south":
                        if (isCorner) newDir = "west";
                        gridY++;
                        break;
                    case "west":
                        if (isCorner) newDir = "north";
                        gridX--;
                        break;
                    case "north":
                        if (isCorner) newDir = "east";
                        gridY--;
                        break;
                }

                comingFrom = goingTo;
                goingTo = newEdgeId;
                direction = newDir;
            }
        
            // now we want to set up the next "layer" of the grid.
            // what's the new X? whatever is connected to Y and Z that isn't X
            var newX = grid.First(kvp => kvp.Key != idX && kvp.Value.Contains(idY) && kvp.Value.Contains(idZ)).Key;
            // what's the new Y? whatever is connected to newX and "YPrime" that isn't Y
            if (idYPrime is null) throw new Exception("Why no Y prime??");
            var newY =
                grid.First(kvp => kvp.Key != idY && kvp.Value.Contains(newX) && kvp.Value.Contains((int)idYPrime)).Key;
            // what's the new Z? whatever is connected to newX that isn't Y, Z, or newY
            var newZ = grid[newX].First(id => id != idY && id != idZ && id != newY);
        
            // now we want to imagine the outer layer doesn't exist, and repeat our logic.
            foreach (var keySeen in layerIdsSeen)
            {
                // remove its node
                grid.Remove(keySeen);
                // and any connections to it
                var remainingKeys = grid.Keys.ToList();
                foreach (var key in remainingKeys)
                {
                    grid[key].Remove(keySeen);
                }
            }

            idX = newX;
            idY = newY;
            idZ = newZ;
        }
        
        // now print the whole grid
        for (var i = 0; i < gridSize; i++)
        {
            var line = "";
            for (var j = 0; j < gridSize; j++)
            {
                line += $"[{prettyGrid[i, j].ToString().PadRight(4)}]";
            }

            Console.WriteLine(line);
        }

        return prettyGrid;
    }
    
    public override void Reset()
    {
        // no op
    }
}