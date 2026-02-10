# Phase 0 Research: Dice Rolling Engine

**Feature**: 001-dice-engine  
**Date**: 2026-02-06  
**Status**: Research Complete  
**Input**: From plan.md Phase 0 research tasks

## Research Summary

All Phase 0 clarification items resolved. No external dependencies or architectural risks identified. All chosen technologies have proven implementations and community support for the requirements.

---

## Research Tasks

### Task 1: Cryptographic RNG in C#

**Decision**: Use `System.Security.Cryptography.RandomNumberGenerator`

**Rationale**:

- Native to .NET framework, no external dependency
- FIPS 140-2 compliant on Windows; uses `/dev/urandom` on Linux
- Passes NIST SP 800-22 statistical tests (documented in Microsoft security bulletins)
- Suitable for gaming and non-security-critical cryptographic operations
- Entropy source: OS-provided (Windows CNG, Linux /dev/urandom)

**Implementation Pattern**:

```csharp
using (var rng = new System.Security.Cryptography.RNGCryptoServiceProvider())
{
    byte[] randomBytes = new byte[4];
    rng.GetBytes(randomBytes);
    int randomValue = BitConverter.ToInt32(randomBytes, 0);
}
```

**Alternative Considered**: `Random.Shared` (new in .NET 6)

- Less cryptographically assured; acceptable for non-security dice rolls but not preferred
- Rejected: Does not meet "cryptographically secure" requirement in FR-006

**Testing**: Can validate randomness with chi-squared distribution test on 10,000 rolls across dice sizes

---

### Task 2: Regex Patterns for Dice Notation

**Decision**: Use single regex with capture groups; store pattern as constant

**Rationale**:

- Standard RPG notation is simple and deterministic
- Regex provides fast validation without complex state machine
- Easy to document and test
- One-liner approach suitable for MVP

**Regex Pattern**:

```regex
^(\d+)d(\d+)((?:[+\-]\d+)*)$
```

**Pattern Breakdown**:

- `^` - Start of string
- `(\d+)` - Capture Group 1: Number of dice (1+)
- `d` - Literal 'd'
- `(\d+)` - Capture Group 2: Dice sides (1+)
- `((?:[+\-]\d+)*)` - Capture Group 3: Modifiers (zero or more `+/-NUMBER` tokens)
- `$` - End of string

**Examples**:

- ✅ `1d20` → captures (1, 20, "")
- ✅ `2d6+5` → captures (2, 6, "+5")
- ✅ `3d8-2+1d4+3` → requires iterative parsing (see below)
- ❌ `0d6` → fails validation (0 dice)
- ❌ `2d0` → fails validation (0 sided)
- ❌ `2d6 + 5` → fails validation (whitespace)

**Complex Expression Parsing**:
For expressions like `1d4+1d6+3`, implement iterative parser:

1. Match first dice group (`1d4`) with main regex
2. Parse modifiers with secondary regex: `([+\-])(\d+d\d+|\d+)` to distinguish dice rolls from numeric modifiers
3. Continue until end of string reached

**Whitespace Handling**:
Pre-process input with `expression = Regex.Replace(expression, @"\s+", "")` to remove all whitespace before parsing

**Alternative Considered**: Hand-written parser with switch statements

- Rejected: More verbose, harder to read, less maintainable than regex

---

### Task 3: Entity Framework Core 10 with PostgreSQL

**Decision**: Use async/await repository pattern; EF Core 10 stable for production

**Rationale**:

- EF Core 10 released with LTS support
- PostgreSQL driver (Npgsql EF Core) mature and performant
- Async operations required for <200ms API latency target
- Repository pattern isolates data access from business logic

**Entity Configuration**:

```csharp
public class Roll {
    public Guid Id { get; set; }
    public string Expression { get; set; }
    public List<int> IndividualRolls { get; set; }  // Stored as JSON array
    public int Total { get; set; }
    public RollModifier Modifier { get; set; }      // Normal, Advantage, Disadvantage
    public int? EffectiveResult { get; set; }       // For Advantage/Disadvantage
    public DateTime CreatedAt { get; set; }
}
```

**Storage Strategy**:

- Individual rolls stored as JSON array in PostgreSQL `jsonb` column
- Query performance: ~1-2ms for single insert/read on modern hardware
- No N+1 query problem with single entity per roll

**Connection String** (appsettings.json):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=DiceEngine;Username=postgres;Password=<env>"
  }
}
```

**Migration Strategy**:

- Code-first migrations with `dotnet ef migrations add InitialCreate`
- Deploy with `dotnet ef database update` in CI/CD

**Alternative Considered**: NoSQL (MongoDB)

- Rejected: Overkill for simple structured data; PostgreSQL JSONB sufficient

---

### Task 4: xUnit Best Practices for Async/Cryptographic Testing

**Decision**: Use xUnit + Moq + FluentAssertions; avoid flakiness with seeded randomness

**Rationale**:

- xUnit is industry-standard for .NET testing
- Moq provides clean mocking for IDiceRoller interface
- FluentAssertions improves test readability
- Async/await support built-in

**Test Structure**:

```csharp
public class DiceParserTests {
    [Theory]
    [InlineData("1d20", 1, 20)]
    [InlineData("2d6+5", 2, 6)]
    public void Parse_ValidExpression_ReturnsCorrectComponents(string expr, int expectedDice, int expectedSides)
    {
        // Arrange & Act & Assert
        var result = DiceParser.Parse(expr);
        result.DiceCount.Should().Be(expectedDice);
        result.DieSides.Should().Be(expectedSides);
    }

    [Fact]
    public async Task Roll_ExecutesInUnderMillisecond() {
        // Arrange
        var diceService = new DiceService(new CryptoRandomProvider());
        var stopwatch = Stopwatch.StartNew();

        // Act
        var result = diceService.Roll("2d6");
        stopwatch.Stop();

        // Assert
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(1);
        result.Total.Should().BeGreaterThanOrEqualTo(2).And.BeLessThanOrEqualTo(12);
    }
}
```

**Handling Randomness in Tests**:

- Test distribution with [Theory] + loop (roll 1000x, check bounds)
- Test selection logic for Advantage/Disadvantage with mocked IRandom
- Do NOT mock RandomNumberGenerator; test actual cryptographic source
- Use [Collection] attribute to prevent parallel execution of flaky tests (if any)

**Code Coverage**:

- Use OpenCover or Coverlet: `dotnet test /p:CollectCoverage=true`
- Aim for ≥95% line coverage

**Alternative Considered**: NUnit

- Rejected: xUnit simpler, more modern, better async support

---

### Task 5: ASP.NET Core 10 Middleware and Error Handling

**Decision**: Custom `ErrorHandlingMiddleware`; use `ProblemDetails` per RFC 7807

**Rationale**:

- RFC 7807 standardizes error responses; improves API consistency
- Middleware catches exceptions before response is sent
- Supports both validation errors (422) and server errors (500)
- Integrates with Swagger/OpenAPI documentation

**Middleware Implementation**:

```csharp
public class ErrorHandlingMiddleware {
    public async Task InvokeAsync(HttpContext context) {
        try {
            await _next(context);
        }
        catch (Exception ex) {
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = ex switch {
                ValidationException => StatusCodes.Status422UnprocessableEntity,
                _ => StatusCodes.Status500InternalServerError
            };

            await context.Response.WriteAsJsonAsync(new ProblemDetails {
                Type = "https://api.diceengine.local/problems/dice-error",
                Title = "Invalid Dice Expression",
                Status = context.Response.StatusCode,
                Detail = ex.Message,
                Instance = context.Request.Path
            });
        }
    }
}
```

**Request Validation**:

```csharp
public class RollRequest {
    [Required(ErrorMessage = "Expression is required")]
    [RegularExpression(@"^\d+d\d+((?:[+\-]\d+)*)?$", ErrorMessage = "Invalid dice notation")]
    public string Expression { get; set; }

    [EnumDataType(typeof(RollModifier))]
    public RollModifier? Modifier { get; set; } = RollModifier.Normal;
}
```

**Integration in Program.cs**:

```csharp
app.UseMiddleware<ErrorHandlingMiddleware>();
app.MapPost("/api/rolls", HandleRollRequest)
    .WithOpenApi()
    .Produces<RollResponse>(201)
    .Produces<ProblemDetails>(422)
    .Produces<ProblemDetails>(500);
```

**Alternative Considered**: Exception Filters

- Rejected: Middleware approach is more flexible; can catch setup/teardown errors

---

### Task 6: OpenAPI/Swagger Integration

**Decision**: Use Swashbuckle.AspNetCore 6.4+; auto-generate from code attributes

**Rationale**:

- Swashbuckle reads XML comments and data attributes automatically
- Generates OpenAPI 3.0.1 compatible specification
- Swagger UI endpoint provides interactive documentation
- Client code generation possible from spec

**Setup in Program.cs**:

```csharp
builder.Services.AddSwaggerGen(c => {
    c.SwaggerDoc("v1", new OpenApiInfo {
        Title = "Dice Engine API",
        Version = "1.0.0",
        Description = "REST API for rolling dice with RPG notation support"
    });
    c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "DiceEngine.API.xml"));
});

app.UseSwagger();
app.UseSwaggerUI(c => {
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Dice Engine API v1");
});
```

**Custom Schema for DiceResult**:

```csharp
public class DiceResult {
    /// <summary>Unique identifier for this roll</summary>
    public Guid Id { get; set; }

    /// <summary>The expression that was rolled (e.g., "2d6+5")</summary>
    public string Expression { get; set; }

    /// <summary>Individual result from each die (e.g., [3, 5])</summary>
    public List<int> IndividualRolls { get; set; }

    /// <summary>Sum of all rolls and modifiers</summary>
    public int Total { get; set; }

    /// <summary>For Advantage: array of [roll1Total, roll2Total]. For Disadvantage: same structure</summary>
    public int[]? AlternateRolls { get; set; }
}
```

**Swagger Output**:

- Spec served at `/swagger/v1/swagger.json`
- UI at `/swagger/index.html`
- Can be exported to contracts/dice-roll-api.openapi.yaml in CI/CD

**Alternative Considered**: NSwag

- Rejected: Swashbuckle simpler, more widely used in .NET ecosystem

---

## Resolved Clarifications

| Item                 | Clarification         | Resolution                                                          |
| -------------------- | --------------------- | ------------------------------------------------------------------- |
| Cryptographic RNG    | Implementation detail | System.Security.Cryptography.RandomNumberGenerator                  |
| Regex for parsing    | Pattern design        | Single regex `^(\d+)d(\d+)((?:[+\-]\d+)*)$` + iterative for complex |
| EF Core + PostgreSQL | Persistence pattern   | Async repository pattern, JSON storage for rolls                    |
| xUnit testing        | Flakiness handling    | Property-based testing + mocking for edge cases                     |
| Error handling       | Response format       | RFC 7807 ProblemDetails + ErrorHandlingMiddleware                   |
| OpenAPI docs         | Integration           | Swashbuckle auto-generation from code attributes                    |

---

## Phase 0 Gate: ✅ PASS

All research questions resolved. No external vendor lock-in or unproven dependencies. All technologies have:

- ✅ Production-ready status
- ✅ Active community support
- ✅ Documented security properties
- ✅ Performance suitable for <1ms requirement
- ✅ Integration with ASP.NET Core ecosystem

**Status**: Ready for Phase 1 (Design & Contracts generation)

---

**Version**: 1.0.0 | **Date**: 2026-02-06 | **Status**: Complete
