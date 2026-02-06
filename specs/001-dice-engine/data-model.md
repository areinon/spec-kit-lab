# Phase 1 Design: Data Model & Entities

**Feature**: 001-dice-engine  
**Date**: 2026-02-06  
**Status**: Design Complete  
**Input**: From spec.md requirements + research.md findings

## Domain Entities

### DiceExpression

**Purpose**: Immutable representation of a parsed dice expression

**Fields**:

```
- Id: Guid (unique identifier)
- OriginalExpression: string (original user input, e.g., "2d6+5")
- DiceComponents: List<DiceComponent> (parsed components)
- CreatedAt: DateTime (parsing timestamp)
```

**Validation Rules**:

- OriginalExpression must match regex: `^(\d+)d(\d+)((?:[+\-]\d+)*)$` or complex form
- OriginalExpression length: 1–100 characters
- Max 10 DiceComponent entries
- Total dice count across all components: ≤100

**Immutability**: Once created, all properties are read-only (C# property init-only accessors)

**Invariants**:

- All DiceComponent instances must be valid (see below)
- Sum of all dice counts must be ≤100

---

### DiceComponent

**Purpose**: Single element of a dice expression (NdM or fixed modifier)

**Fields**:

```
- Type: ComponentType (enum: DiceRoll, Modifier)
- DiceCount: int? (null for Modifier type)
- DieSides: int? (null for Modifier type)
- ModifierValue: int? (null for DiceRoll type)
- Operator: OperatorType? (for Modifier: Plus, Minus; null for DiceRoll)
```

**Validation Rules**:

- If Type = DiceRoll:
  - DiceCount: 1–100
  - DieSides: 2–1000
  - ModifierValue: null
  - Operator: null
- If Type = Modifier:
  - ModifierValue: -1000 to +1000
  - Operator: Plus or Minus
  - DiceCount: null
  - DieSides: null

**Examples**:

- `2d6` → DiceRoll(count=2, sides=6)
- `+5` → Modifier(value=5, op=Plus)
- `-3` → Modifier(value=3, op=Minus)
- `1d4+1d6` → Two DiceRoll components (no modifiers)

---

### DiceResult

**Purpose**: Outcome of a single roll execution

**Fields**:

```
- Id: Guid
- ExpressionId: Guid (foreign key to DiceExpression)
- IndividualRolls: List<int> (all die results)
- Total: int (sum of rolls + modifiers)
- Modifier: RollModifier (Normal, Advantage, Disadvantage)
- EffectiveResult: int? (for Advantage/Disadvantage: the selected value)
- AlternateRolls: List<int>? (for Advantage/Disadvantage: second roll set)
- CreatedAt: DateTime
```

**Validation Rules**:

- IndividualRolls: Each value >= 1 and <= DieSides of corresponding component
- Total: Calculated (not user-provided)
- EffectiveResult (if Modifier=Advantage/Disadvantage):
  - For Advantage: max(Total, AlternateRolls.Sum)
  - For Disadvantage: min(Total, AlternateRolls.Sum)
- CreatedAt: Set at creation; immutable

**Examples**:

**Normal Roll "1d20"**:

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "expressionId": "6ba7b810-9dad-11d1-80b4-00c04fd430c8",
  "individualRolls": [17],
  "total": 17,
  "modifier": "Normal",
  "effectiveResult": null,
  "alternateRolls": null,
  "createdAt": "2026-02-06T12:00:00Z"
}
```

**Advantage Roll "2d6"**:

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440001",
  "expressionId": "6ba7b810-9dad-11d1-80b4-00c04fd430c9",
  "individualRolls": [5, 3],
  "total": 8,
  "modifier": "Advantage",
  "effectiveResult": 11,
  "alternateRolls": [6, 5],
  "createdAt": "2026-02-06T12:00:01Z"
}
```

---

## Enums

### RollModifier

```csharp
public enum RollModifier {
    Normal = 0,       // Standard roll
    Advantage = 1,    // Roll twice, take higher
    Disadvantage = 2  // Roll twice, take lower
}
```

### ComponentType

```csharp
public enum ComponentType {
    DiceRoll = 0,
    Modifier = 1
}
```

### OperatorType

```csharp
public enum OperatorType {
    Plus = 0,
    Minus = 1
}
```

---

## Data Transfer Objects (DTOs)

### RollRequest

**Purpose**: HTTP request body for POST /api/rolls

**Fields**:

```csharp
public class RollRequest {
    [Required]
    [RegularExpression(@"^(\d+)d(\d+)((?:[+\-]\d+)*)$")]
    public string Expression { get; set; }

    [EnumDataType(typeof(RollModifier))]
    public RollModifier Modifier { get; set; } = RollModifier.Normal;
}
```

**Validation**:

- Expression: required, matches dice notation regex, no whitespace
- Modifier: must be valid enum value

**Examples**:

```json
{"expression": "1d20", "modifier": "Normal"}
{"expression": "2d6+5", "modifier": "Advantage"}
```

---

### RollResponse

**Purpose**: HTTP response body for successful roll

**Fields**:

```csharp
public class RollResponse {
    public Guid Id { get; set; }
    public string Expression { get; set; }
    public List<int> IndividualRolls { get; set; }
    public int Total { get; set; }
    public string Modifier { get; set; }        // "Normal", "Advantage", "Disadvantage"
    public int? EffectiveResult { get; set; }
    public List<int>? AlternateRolls { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Message { get; set; }         // e.g., "Advantage: rolled 8 and 11, keeping 11"
}
```

**Example Response** (Advantage):

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440001",
  "expression": "2d6",
  "individualRolls": [5, 3],
  "total": 8,
  "modifier": "Advantage",
  "effectiveResult": 11,
  "alternateRolls": [6, 5],
  "createdAt": "2026-02-06T12:00:01Z",
  "message": "Advantage: rolled 8 and 11, keeping 11"
}
```

---

## Relationships

```
DiceExpression (1) ──< (Many) DiceComponent
                  └─ (1) ──< (Many) DiceResult
```

**Cascade Behavior**:

- Delete DiceExpression → Delete all associated DiceResult records
- DiceComponent lifecycle tied to parent DiceExpression (not independently deletable)

---

## Constraints & Invariants

| Rule                                 | Why                | Enforcement                    |
| ------------------------------------ | ------------------ | ------------------------------ |
| Max 100 total dice                   | Performance (<1ms) | Application layer validation   |
| DieSides ≥ 2                         | Invalid die        | Regex + application validation |
| DiceCount ≥ 1                        | Invalid roll       | Regex + application validation |
| ModifierValue range -1000 to +1000   | Prevent overflow   | Application layer              |
| NoSQL-style storage of rolls in JSON | Query flexibility  | Entity Framework Core JSONB    |

---

## Entity Framework Mapping

### DbContext Configuration

```csharp
modelBuilder.Entity<DiceExpression>()
    .HasKey(e => e.Id);
modelBuilder.Entity<DiceExpression>()
    .Property(e => e.DiceComponents)
    .HasConversion(
        v => JsonSerializer.Serialize(v, new JsonSerializerOptions()),
        v => JsonSerializer.Deserialize<List<DiceComponent>>(v, new JsonSerializerOptions())
    );

modelBuilder.Entity<DiceResult>()
    .HasKey(r => r.Id);
modelBuilder.Entity<DiceResult>()
    .HasOne<DiceExpression>()
    .WithMany()
    .HasForeignKey("ExpressionId")
    .OnDelete(DeleteBehavior.Cascade);
modelBuilder.Entity<DiceResult>()
    .Property(r => r.IndividualRolls)
    .HasConversion(
        v => JsonSerializer.Serialize(v, new JsonSerializerOptions()),
        v => JsonSerializer.Deserialize<List<int>>(v, new JsonSerializerOptions())
    );
modelBuilder.Entity<DiceResult>()
    .Property(r => r.AlternateRolls)
    .HasConversion(
        v => v != null ? JsonSerializer.Serialize(v, new JsonSerializerOptions()) : null,
        v => v != null ? JsonSerializer.Deserialize<List<int>>(v, new JsonSerializerOptions()) : null
    );
```

---

## Version

**Schema Version**: 1.0.0  
**EF Core Migrations**: None yet (generated in implementation phase)  
**Date**: 2026-02-06  
**Status**: Design Complete
