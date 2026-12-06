using System.Collections.ObjectModel;
using AdventBase;
using Microsoft.Extensions.Logging;

namespace Advent2026.Solutions;

public class Solution05(ILogger<Solution05> logger) : Solution(2026, "05", "2026-05.txt", singlePart: false)
{
    public override void Run(List<string> inputLines, bool partTwo = false)
    {
        var buttons = ParseButtons(inputLines.First());
        
        if (!partTwo)
            PartOne(buttons);
        else
            PartTwo(buttons);
    }

    private void PartOne(List<IButton> buttons)
    {
        // goal: what are the possible displayed numbers after at most 3 button presses?
        // for 9 buttons, there are only 729 combos so easily brute forced. part two probably requires something smarter

        var currentDisplay = "0";
        var allDisplays = new HashSet<string>();

        CheckPressesMaxDepth(currentDisplay, allDisplays, 3, buttons.AsReadOnly());

        logger.LogInformation("There are {L} unique displays achievable", allDisplays.Count);

        var sum = 0;
        foreach (var display in allDisplays)
        {
            sum += int.Parse(display);
        }

        logger.LogInformation("The sum of the unique displays is {S}", sum);
    }

    private void PartTwo(List<IButton> buttons)
    {
        var currentDisplay = "0";
        var allDisplays = new HashSet<string>();

        CheckPressesAnyDepth(currentDisplay, allDisplays, buttons.AsReadOnly());
        
        logger.LogInformation("There are {L} unique displays achievable", allDisplays.Count);

        var sum = 0;
        foreach (var display in allDisplays)
        {
            sum += int.Parse(display);
        }

        logger.LogInformation("The sum of the unique displays is {S}", sum);
    }

    public override void Reset()
    {
        // no op
    }
    
    // ===
    // search
    // ===
    private void CheckPressesMaxDepth(string currentDisplay, HashSet<string> allDisplays, int pressesRemaining,
        ReadOnlyCollection<IButton> buttons)
    {
        // any display we manage to land on within x presses should be added. this is the only place we add to the set
        allDisplays.Add(currentDisplay);

        // base case: no presses remaining
        if (pressesRemaining == 0)
        {
            return;
        }

        // else we recurse. try each button at this depth
        foreach (var button in buttons)
        {
            var afterPress = button.Transform(currentDisplay);
            CheckPressesMaxDepth(afterPress, allDisplays, pressesRemaining - 1, buttons);
        }
    }

    private void CheckPressesAnyDepth(string currentDisplay, HashSet<string> allDisplays,
        ReadOnlyCollection<IButton> buttons)
    {
        // any display we manage to land on should be added. this is the only place we add to the set
        var isNewDisplay = allDisplays.Add(currentDisplay);
        
        // if we've seen this before, we're either done iterating it or in the middle of iterating it - skip
        if (!isNewDisplay) return;
        
        // haven't seen this before, so we check all the buttons against it and continue recursing
        foreach (var button in buttons)
        {
            var afterPress = button.Transform(currentDisplay);
            CheckPressesAnyDepth(afterPress, allDisplays, buttons);
        }
    }

    // ===
    // parsing
    // ===
    private List<IButton> ParseButtons(string input)
    {
        var buttons = new List<IButton>();
        var rawButtons = input.Split(' ').ToList();
        foreach (var rawButton in rawButtons)
        {
            if (rawButton == "[oct]") buttons.Add(new OctalButton());
            else if (rawButton == "[bksp]") buttons.Add(new BackspaceButton());
            
            else if (rawButton[1] == '*') buttons.Add(new MultiplyButton(int.Parse(rawButton[2].ToString())));
            else if (rawButton[1] == '/') buttons.Add(new DivideButton(int.Parse(rawButton[2].ToString())));

            else if (rawButton[2] == '-')
                buttons.Add(new ReplaceButton(int.Parse(rawButton[1].ToString()), int.Parse(rawButton[4].ToString())));

            // else it should be an append
            else buttons.Add(new AppendButton(int.Parse(rawButton[1].ToString())));
        }

        return buttons;
    }

    // ===
    // button definitions
    // ===
    private interface IButton
    {
        string Transform(string input);
    }

    private abstract class ButtonBase : IButton
    {
        protected abstract string TransformInner(string input);
        public string Transform(string input)
        {
            var newDisplay = TransformInner(input);
            // if new display is longer than 4 digits consider it a no-op. No effect since you can't get 4 digits out of
            // 3 presses, so this works for part one as well.
            return newDisplay.Length > 4 ? input : newDisplay;
        }
    }

    private class AppendButton(int appendNum) : ButtonBase
    {
        protected override string TransformInner(string input) => input == "0" ? appendNum.ToString() : $"{input}{appendNum}";
    }

    private class MultiplyButton(int mult) : ButtonBase
    {
        protected override string TransformInner(string input) => (int.Parse(input) * mult).ToString();
    }

    private class DivideButton(int div) : ButtonBase
    {
        protected override string TransformInner(string input) => (int.Parse(input) / div).ToString();
    }

    private class ReplaceButton(int oldDigit, int newDigit) : ButtonBase
    {
        protected override string TransformInner(string input) =>
            input.Replace(oldDigit.ToString(), newDigit.ToString());
    }

    private class OctalButton() : ButtonBase
    {
        protected override string TransformInner(string input) => Convert.ToString(int.Parse(input), 8);
    }

    private class BackspaceButton() : ButtonBase
    {
        protected override string TransformInner(string input) => input.Length == 1 ? "0" : input[..^1];
    }
    
    
}