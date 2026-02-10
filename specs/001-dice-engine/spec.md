# Feature Specification: Dice Rolling Engine

**Feature Branch**: `001-dice-engine`  
**Created**: 2026-02-06  
**Status**: Draft  
**Input**: User description: "Build a dice rolling engine that supports:

- Standard dice notation (e.g., 2d6, 1d20+5, 3d8-2)
- Parsing expressions like \"2d6+1d4+3\"
- Return individual rolls and total
- Support for advantage/disadvantage (roll twice, take higher/lower)
- Cryptographically secure random number generation"

## User Scenarios & Testing _(mandatory)_

### User Story 1 - Basic Dice Rolling (Priority: P1)

A game engine needs to roll standard dice in the `NdM` format (e.g., `2d6`, `1d20`) and receive the individual roll results plus the total sum. This is the foundational feature that enables any dice-based game mechanic.

**Why this priority**: This is the MVP core. All other features build on this. A game engine can function with only this capability—players can experience basic combat, skill checks, and damage rolls.

**Independent Test**: Can be fully tested by creating a DiceEngine, rolling `2d6` 100 times, and verifying:

- Each roll produces 2 individual die results (1-6 each)
- The total is the sum of those results
- Distribution is uniform across multiple trials

**Acceptance Scenarios**:

1. **Given** the dice engine is initialized, **When** rolling `1d20`, **Then** returns one result between 1 and 20 inclusive, plus total of 1
2. **Given** the dice engine is initialized, **When** rolling `3d8`, **Then** returns three individual results (each 1-8), plus total between 3 and 24
3. **Given** rolling `2d6` multiple times, **When** checking results across 1000 rolls, **Then** distribution of sums (2-12) shows expected bell curve centered on 7

---

### User Story 2 - Modifiers and Complex Expressions (Priority: P2)

Game rules often require adding or subtracting fixed values to rolls (e.g., `1d20+5` for ability check with bonus, `2d6-1` for reduced damage). The engine must parse these expressions and combine dice rolls with arithmetic operations.

**Why this priority**: Required for D&D-style games with ability modifiers, magical bonuses, and equipment penalties. High-value feature but secondary to basic rolling.

**Independent Test**: Can be fully tested by parsing expressions like `2d6+5`, `3d8-2`, `1d20+10` and verifying the arithmetic combines correctly with the rolled values.

**Acceptance Scenarios**:

1. **Given** expression `1d20+5`, **When** rolling, **Then** result includes 1d20 roll plus total of 5, and final total is their sum
2. **Given** expression `2d6-1`, **When** rolling, **Then** result shows two individual d6 rolled, minus 1 subtracted from total
3. **Given** expression `1d4+1d6+3`, **When** rolling, **Then** parses as three components (1d4, 1d6, fixed 3), rolls first two separately, and sums all

---

### User Story 3 - Advantage and Disadvantage (Priority: P3)

In some game systems (D&D 5e), players can roll twice and take the better result (advantage) or worse result (disadvantage) for certain situations. The engine must support this mechanic.

**Why this priority**: Useful for advanced game mechanics but not essential for basic gameplay. Players can achieve similar effects by rolling twice and selecting manually. Nice-to-have rather than blocking.

**Independent Test**: Can be fully tested by rolling with advantage flag 100 times, comparing two results each time, and verifying the higher value is selected; similarly for disadvantage with lower value.

**Acceptance Scenarios**:

1. **Given** rolling `1d20` with advantage, **When** completing the roll, **Then** internally rolls twice and result shows both rolls plus higher value as the final result
2. **Given** rolling `2d6` with disadvantage, **When** completing the roll, **Then** internally rolls 2d6 twice and result shows both sets plus lower total as the final result
3. **Given** comparison of 1000 advantage rolls vs 1000 normal rolls, **When** checking distributions, **Then** average of advantage rolls is statistically higher

---

### Edge Cases

- What happens when notation requests zero dice (e.g., `0d6`)?
- How does the engine handle a die size of zero or negative (e.g., `1d0`, `2d-5`)?
- What happens when the expression text contains whitespace (e.g., `2d6 + 5`)?
- How does the engine handle expressions with invalid characters or malformed syntax (e.g., `2d`, `d6x5`)?
- What is the maximum supported complexity (e.g., `100d10+50`, or `10d6+10d8-5+3d4`)?
- How does the engine handle floating-point notation or scientific notation in expressions?

## Requirements _(mandatory)_

### Functional Requirements

- **FR-001**: System MUST parse standard dice notation in the format `NdM` where N is the number of dice (positive integer) and M is the number of sides per die (positive integer ≥ 2)
- **FR-002**: System MUST return individual roll results for each die rolled, plus the total sum
- **FR-003**: System MUST parse complex expressions combining multiple dice rolls and arithmetic operations (addition/subtraction) in a single expression string (e.g., `2d6+1d4+3`, `3d8-1`)
- **FR-004**: System MUST support advantage rolls (roll twice, return both results with the higher value highlighted as the effective result)
- **FR-005**: System MUST support disadvantage rolls (roll twice, return both results with the lower value highlighted as the effective result)
- **FR-006**: System MUST use cryptographically secure random number generation for all dice rolls
- **FR-007**: System MUST validate input expressions and reject malformed or invalid notation with clear error messages
- **FR-008**: System MUST handle whitespace in expressions (e.g., `2d6 + 5` and `2d6+5` are equivalent)

### Key Entities

- **DiceExpression**: Represents a parsed dice rolling expression. Contains the original string and parsed components (list of dice rolls and modifiers). Immutable after creation.
- **DiceResult**: Represents the outcome of a single roll. Contains:
  - Individual roll values for each die
  - Total sum
  - Metadata: the expression that was rolled, timestamp (optional)
  - For advantage/disadvantage: both roll sets and the selected result
- **DiceComponent**: Represents one part of an expression—either a dice roll (NdM) or a fixed modifier (+N or -N)

## Success Criteria _(mandatory)_

### Measurable Outcomes

- **SC-001**: All valid standard dice notation (NdM where N,M are positive integers) parses without error, 100% success rate
- **SC-002**: Complex expressions up to 10 separate components (e.g., `1d6+2d8+1d4-5+3`) parse and execute correctly, 100% test coverage
- **SC-003**: Cryptographic randomness passes NIST randomness tests (entropy verification), no detectable bias
- **SC-004**: Roll computation completes in under 1 millisecond for expressions up to 100 dice total, 100% of cases
- **SC-005**: Advantage/disadvantage mechanism correctly identifies and returns the higher/lower of two complete rolls in 100% of test cases
- **SC-006**: Invalid or malformed expressions (e.g., `0d6`, `2d0`, `abc`) are rejected with descriptive error messages in 100% of cases
- **SC-007**: Core engine unit test coverage ≥ 95% (dice parsing, rolling, modifiers, advantage/disadvantage logic)

## Assumptions

- **Dice notation convention**: Standard RPG notation where `NdM` means roll N dice with M sides each, sides numbered 1 to M (not 0 to M-1)
- **Arithmetic evaluation**: Left-to-right evaluation of addition/subtraction; no operator precedence needed (multiplication/division not supported in MVP)
- **Random number library availability**: Cryptographically secure RNG available in target language (e.g., `secrets` in Python, `crypto/rand` in Go, `System.Security.Cryptography` in C#)
- **Performance target**: Sub-1ms is achievable in any modern language without requiring SIMD or specialized computation
- **No persistence**: DiceResult objects are ephemeral; no database storage required in this feature
- **No API specification**: Engine is a library/module for use within game code; no REST API requirement for dice rolling itself (though integration with Text Adventure Game REST API may occur later)
- **Persistence (optional)**: DiceResult objects are ephemeral by default; however, persistence may be provided by the API or infrastructure layer as an optional feature (see implementation plan and tasks for Phase 6). If persistence is enabled, storage will follow standard patterns (e.g., PostgreSQL via EF Core) and be documented in the contracts and quickstart.
- **API exposure**: The engine core is transport-agnostic and usable as a library/module, but an accompanying REST API is provided by the implementation and specified in `contracts/dice-roll-api.openapi.yaml`. Implementations MAY expose the engine via HTTP; the core parsing/rolling logic remains decoupled from transport.
