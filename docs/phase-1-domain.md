# Phase 1 – Design & domain

**Status:** ✅ Done (8 Dec 2026)
**Goal:** write the business rules of the locker system in the Domain layer, protected by unit tests.
**Result:** 77 tests passing across 2 test projects, CI green on every PR.

---

## What I built

| Step | What | Tests added |
|---|---|---|
| 1.2 | `LockerSize` enum and `PriceList` (daily rates, guard clauses) | 7 |
| 1.3 | `Locker` entity and its status rules (state machine) | 10 |
| 1.4 | `ChargeCalculator`: first 24 h up front, extra days on pickup, grace period | 17 |
| 1.5 | `Rental` entity: payments, amount owed, finish rules | 11 |
| 1.6 | `Pin` value object, `IPinHasher` interface, 3-wrong-tries block | 18 |
| 1.7 | `Pbkdf2PinHasher` in Infrastructure, with its own test project | 14 |

## Domain model

How the classes fit together. Arrows show "uses" or "knows about".
The dotted arrow with a hollow head means "implements an interface".

```mermaid
classDiagram
    class Locker {
        +int Number
        +LockerSize Size
        +LockerStatus Status
        +Occupy()
        +Release()
        +Block()
        +Unblock()
        +Disable()
        +Enable()
    }
    class Rental {
        +Guid Id
        +int LockerNumber
        +LockerSize Size
        +DateTimeOffset StartedAt
        +decimal AmountPaid
        +DateTimeOffset EndedAt
        +string PinHash
        +int FailedPinAttempts
        +AmountOwed(now, calculator) decimal
        +RecordPayment(amount)
        +Finish(now, calculator)
        +CheckPin(pin, hasher) PinCheckResult
        +ResetPinBlock()
    }
    class ChargeCalculator {
        +UpfrontCharge(size) decimal
        +DaysToCharge(storedFor) int
        +TotalCharge(size, storedFor) decimal
        +AmountOwed(size, storedFor, alreadyPaid) decimal
    }
    class PriceList {
        +GetDailyRate(size) decimal
        +Default$ PriceList
    }
    class Pin {
        +string Value
    }
    class IPinHasher {
        <<interface>>
        +Hash(pin) string
        +Verify(pin, storedHash) bool
    }
    class Pbkdf2PinHasher {
        Infrastructure layer
    }

    Rental "*" --> "1" Locker : LockerNumber
    Rental ..> ChargeCalculator : uses
    Rental ..> IPinHasher : uses
    Rental ..> Pin : checks
    ChargeCalculator --> PriceList : uses
    IPinHasher <|.. Pbkdf2PinHasher : implements
```

## Locker status rules (state machine)

A locker can only move between statuses along these arrows. Anything else throws an error.

```mermaid
stateDiagram-v2
    [*] --> Available
    Available --> Occupied : Occupy, rented or allocated
    Occupied --> Available : Release, rental finished
    Occupied --> Blocked : Block, 3 wrong PINs
    Blocked --> Occupied : Unblock, staff reset
    Available --> Disabled : Disable, maintenance
    Disabled --> Available : Enable, fixed
```

## Business rules now in code

- **Sizes and price per 24 h (AUD):** Small 12, Medium 16, Large 20, Oversize 25
- **Pricing:** first day paid up front; at pickup, every extra *started* day is charged
- **Formula:** days = round up ((time stored − grace) ÷ 24 h), minimum 1
- **Grace period:** applied once at pickup, between 0 and 24 h, set by the manager
- **Finishing:** a rental can't finish while money is owed
- **Keep my locker:** pay what's owed, don't finish; the clock keeps running
- **PIN:** exactly 6 digits, stored only as a PBKDF2 hash (never plain text)
- **3 wrong PINs** block the rental, even the correct PIN is refused until staff reset it
- **A correct PIN** clears earlier wrong attempts

---

## Concepts I learned

| Concept | In one sentence |
|---|---|
| **enum** | A fixed list of named options; the compiler rejects anything else. |
| **decimal for money** | `double` can't store 0.1 exactly; `decimal` can, so money is always exact. |
| **Encapsulation** | A class protects its own data: private fields, `private set`, and rules checked inside methods. |
| **Guard clause** | A check at the start of a method that throws if the input is invalid. |
| **Entity** | An object with an identity that changes over time (locker 214, a rental's `Guid`). |
| **Value object** | An object defined only by its value; two PINs `482913` are equal (C# `record`). |
| **State machine** | A fixed set of statuses and the allowed moves between them. |
| **DRY** | Don't Repeat Yourself: one `ChangeStatus` method instead of six copies of the same check. |
| **Pure function** | Same input, same output; business rules take `now` as a parameter instead of reading the clock. |
| **TimeSpan / DateTimeOffset** | A length of time / a moment in time *with* its UTC offset (Adelaide +10:30). |
| **Nullable (`?`)** | A value that may be empty: `EndedAt` is `null` while the rental is active. |
| **Interface** | A contract listing *what* something can do, not *how*. |
| **Dependency Inversion (SOLID "D")** | Domain defines `IPinHasher`; Infrastructure implements it. Dependencies point inward. |
| **Single Responsibility (SOLID "S")** | `Rental` reports "Blocked"; it doesn't change the `Locker` itself. |
| **Dependency Injection (first taste)** | Classes receive what they need (`PriceList`, `IPinHasher`) instead of creating it. |
| **Test double (fake)** | A simple stand-in used only in tests, like `FakePinHasher`. |
| **Hash vs encryption** | Hashing is one-way; encryption can be reversed with a key. |
| **Salt** | Random bytes added before hashing, so the same PIN never gives the same hash. |
| **Iterations / slow hash** | Re-hashing many times (600,000) makes guessing expensive for attackers. |
| **Timing attack** | Learning a secret from how long a comparison takes; prevented with `FixedTimeEquals`. |
| **Transitive references** | Tests → Infrastructure → Application → Domain, so a test project can use all three. |

## Testing habits

- **Arrange, Act, Assert:** set up, do the action, check the result.
- **`[Fact]`** is one test; **`[Theory]` + `[InlineData]`** runs the same test with several values.
- **Test names are sentences** that say the rule, like `Three_wrong_pins_block_the_rental`.
- **Edge cases:** test both sides of every boundary (25 h 00 min vs 25 h 01 min).
- **One test, one story.**
- **Helpers** (`CreateMediumRental`, `CreateBlockedRental`) go at the bottom of the class.

## Mistakes I made (and what they taught me)

1. **A test that passed for the wrong reason.** My surfboard test used `TimeSpan.FromDays(4)`
   instead of 3 days 2 hours. It was green, but it never tested the real story.
   → *A test's input must match what its name says.*
2. **Checking the wrong moment.** My "Keep my locker" test checked day 2 instead of day 6,
   and finished a rental the customer wanted to keep.
   → *Read the story again before writing the asserts.*
3. **Mixing up a hasher and a hash.** `hash.Verify(...)` doesn't work: a hash is just text;
   `Verify` belongs to the hasher (the tool).
   → *Name variables after what they are: `oldHasher`, `newHasher`, `hashStoredLastYear`.*

**The habit that fixes all three: make every new test fail on purpose once.**
Change the expected value, watch it go red, change it back. If it stays green, the test
isn't checking what I think.

---


