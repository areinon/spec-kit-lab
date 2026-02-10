using System.Text.RegularExpressions;
using DiceEngine.Core.Entities;
using DiceEngine.Core.Enums;

namespace DiceEngine.Application.Services;

public class DiceParser
{
    private const string DiceRegex = "^(\\d+)d(\\d+)((?:[+\\-]\\d+)*)$";
    private const string ModifierRegex = "([+\\-])(\\d+)";

    public DiceExpression Parse(string expression)
    {
        if (string.IsNullOrWhiteSpace(expression))
            throw new ArgumentException("Expression cannot be empty");

        var cleaned = Regex.Replace(expression, "\\s+", "");
        var match = Regex.Match(cleaned, DiceRegex);

        if (!match.Success)
            throw new ArgumentException($"Invalid dice notation: {expression}");

        var diceCount = int.Parse(match.Groups[1].Value);
        var dieSides = int.Parse(match.Groups[2].Value);

        // Validate ranges
        if (diceCount < 1 || diceCount > 100)
            throw new ArgumentException("Dice count must be between 1 and 100");
        if (dieSides < 2 || dieSides > 1000)
            throw new ArgumentException("Die sides must be between 2 and 1000");
        var modifiersStr = match.Groups[3].Value;

        var components = new List<DiceComponent>
        {
            new DiceRollComponent(diceCount, dieSides)
        };

        foreach (Match mod in Regex.Matches(modifiersStr, ModifierRegex))
        {
            var op = mod.Groups[1].Value == "+" ? OperatorType.Plus : OperatorType.Minus;
            var value = int.Parse(mod.Groups[2].Value);
            components.Add(new ModifierComponent(op, value));
        }

        return new DiceExpression(Guid.NewGuid(), cleaned, components);
    }
}
