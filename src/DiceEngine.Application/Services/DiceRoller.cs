using System.Security.Cryptography;
using DiceEngine.Core.Entities;
using DiceEngine.Core.Enums;

namespace DiceEngine.Application.Services;

public class DiceRoller
{
    public DiceResult Roll(DiceExpression expression, RollModifier modifier = RollModifier.Normal)
    {
        var diceComponent = expression.DiceComponents.OfType<DiceRollComponent>().First();
        var rolls = RollDice(diceComponent.DiceCount, diceComponent.DieSides);
        var total = CalculateTotal(rolls, expression.DiceComponents);

        if (modifier == RollModifier.Normal)
        {
            return new DiceResult(Guid.NewGuid(), expression.Id, rolls, total, modifier,
                null, null, $"Rolled {expression.OriginalExpression} = {total}");
        }

        // Advantage/Disadvantage
        var alternateRolls = RollDice(diceComponent.DiceCount, diceComponent.DieSides);
        var alternateTotal = CalculateTotal(alternateRolls, expression.DiceComponents);
        var effective = modifier == RollModifier.Advantage ? Math.Max(total, alternateTotal) : Math.Min(total, alternateTotal);

        var msg = $"{modifier}: rolled {total} and {alternateTotal}, keeping {effective}";
        return new DiceResult(Guid.NewGuid(), expression.Id, rolls, total, modifier,
            effective, alternateRolls, msg);
    }

    private List<int> RollDice(int count, int sides)
    {
        var rolls = new List<int>();
        using (var rng = RandomNumberGenerator.Create())
        {
            for (int i = 0; i < count; i++)
            {
                var bytes = new byte[4];
                rng.GetBytes(bytes);
                var val = Math.Abs(BitConverter.ToInt32(bytes, 0));
                var randomValue = (val % sides) + 1;
                rolls.Add(randomValue);
            }
        }
        return rolls;
    }

    private int CalculateTotal(List<int> rolls, List<DiceComponent> components)
    {
        var total = rolls.Sum();
        foreach (var mod in components.OfType<ModifierComponent>())
        {
            total += mod.Operator == OperatorType.Plus ? mod.ModifierValue : -mod.ModifierValue;
        }
        return total;
    }
}
