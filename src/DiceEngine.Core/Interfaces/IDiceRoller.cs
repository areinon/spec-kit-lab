using DiceEngine.Core.Entities;

namespace DiceEngine.Core.Interfaces;

public interface IDiceRoller
{
    DiceResult Roll(DiceExpression expression, DiceEngine.Core.Enums.RollModifier modifier = DiceEngine.Core.Enums.RollModifier.Normal);
}
