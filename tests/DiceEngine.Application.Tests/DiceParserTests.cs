using System;
using DiceEngine.Application.Services;
using FluentAssertions;
using Xunit;

namespace DiceEngine.Application.Tests;

public class DiceParserTests
{
    [Theory]
    [InlineData("1d20")]
    [InlineData("2d6+5")]
    [InlineData("3d8-2")]
    [InlineData("2d6 + 5")]
    public void Parse_ValidExpressions_Succeeds(string expr)
    {
        var parser = new DiceParser();
        var result = parser.Parse(expr);
        result.OriginalExpression.Should().Be(expr.Replace(" ", ""));
        result.DiceComponents.Should().NotBeEmpty();
    }

    [Theory]
    [InlineData("0d6")]
    [InlineData("1d0")]
    [InlineData("abc")]
    public void Parse_InvalidExpressions_Throws(string expr)
    {
        var parser = new DiceParser();
        Assert.Throws<ArgumentException>(() => parser.Parse(expr));
    }
}
