using DiceEngine.Core.Entities;

namespace DiceEngine.Core.Interfaces;

public interface IDiceParser
{
    DiceExpression Parse(string expression);
}
