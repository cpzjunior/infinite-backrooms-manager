| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Shifts, stars and balance

## One idea per shift

| # | Shift | Stars to open | Orders / stock | New idea |
|---|---|---|---|---|
| 1 | First Day | 0 | 2 / 4 | Pick up, catalog, store, deliver |
| 2 | The Humming Hall | 1 | 4 / 4 | A fourth category; objects two rooms away; tape |
| 3 | Lost and Found | 2 | 5 / 6 | The Borrower |
| 4 | Revised Manual | 3 | 5 / 4 | Two symptoms and a shuffled manual |
| 5 | Power Saving | 5 | 6 / 4 | Blackouts |
| 6 | The Tidy Neighbor | 7 | 6 / 7 | The Rearranger |
| 7 | Moving Walls | 9 | 6 / 3 | Corridors that shift, signs that lie, objects three rooms away |
| 8 | Lunch Break | 11 | 7 / 7 | The Gnawer and repairs |
| 9 | Carbon Copy | 13 | 7 / 8 | Impossible copies and a fifth category |
| 10 | The Grand Audit | 15 | 8 / 8 | Everything at once |

Each row is an entry in `ShiftCatalog` that changes only what differs from `ShiftRules.Default`.

## Stars

1. **Orders:** deliver the required number without being fired. Without this one, there are no others.
2. **Stock:** enough objects on the right shelf, labeled and intact.
3. **Clean audit:** not a single discrepancy.

The second and third pull in opposite directions: more objects mean more to protect. The best result of
each shift counts, and shifts open by the **total** of stars. A player who is stuck can go back and polish
an earlier shift. `The_catalog_is_complete_and_can_be_finished` guarantees that two stars per shift are
always enough.

## The manual

An object belongs to the **first** category of the list whose symptom it shows. With the manual
*Damp, Living, Humming, Ordinary*, something that breathes and drips is damp. With *Living* on top, the
very same object is living.

`ItemFactory` works backwards: it picks the category first and then may add a misleading symptom from
**further down** the list. That is why every object has exactly one right answer, and the player always
has all the information needed to find it.

A wrong label is not punished on the spot. It comes back from the counter, or it ruins the audit: the
mistake costs time, not a life.

## Orders

New orders ask only for categories that **exist** somewhere: on a shelf, in your hands or lost in a
corridor. An order that nobody could fill would be a punishment for nothing. At most three are open at the
same time, and each one that expires is a complaint. The third complaint ends the shift.

## The audit

| Finding | Meaning |
|---|---|
| Correct | Right shelf, labeled, intact |
| Misfiled | It does not belong on that shelf (wrong label, or the Rearranger) |
| Unregistered | On a shelf without a label (an impossible copy) |
| Damaged | Chewed and not repaired |
| Missing | In the register, but not on a shelf, not delivered and not in your hands |

**Points** = 100 per delivery + 40 per correct object - 40 per discrepancy - 60 per complaint, never below
zero. Example: 6 deliveries, 7 correct, 2 discrepancies and 1 complaint give 600 + 280 - 80 - 60 = 740.

## Quick shift

`QuickShiftSettings.ToRules` turns the menu into a `ShiftRules`. The number of orders follows the length:
a 3-minute shift receives about (180 - 10) / 20 = 8.5 orders and asks for 65% of them, which rounds to 6.
Quick shifts give no stars.

## Balance by simulation

`ManagerBot` plays through the same `ManagerCommand` as a person. Three profiles differ in how long they
think, how often they misread two symptoms, take a wrong door or overlook an entity. This is the share of
200 shifts passed and, in parentheses, the average stars:

| Shift | Weak | Medium | Strong |
|---|---|---|---|
| First Day | 100% (2.37) | 100% (2.92) | 100% (2.98) |
| The Humming Hall | 99% (2.25) | 100% (2.68) | 100% (2.84) |
| Lost and Found | 98% (1.02) | 99% (1.86) | 99% (2.83) |
| Revised Manual | 80% (0.91) | 98% (1.63) | 97% (2.44) |
| Power Saving | 74% (0.79) | 95% (1.36) | 99% (2.38) |
| The Tidy Neighbor | 86% (1.18) | 95% (1.89) | 99% (2.85) |
| Moving Walls | 74% (0.82) | 95% (1.64) | 98% (2.35) |
| Lunch Break | 66% (0.70) | 94% (1.52) | 99% (2.86) |
| Carbon Copy | 56% (0.58) | 84% (1.43) | 91% (2.42) |
| The Grand Audit | 33% (0.33) | 73% (0.99) | 90% (2.19) |

How to read it:

- The first shift is safe for anybody; the last one still stops a weak player two times out of three.
- Passing is within reach of a medium player everywhere. The **stars** are what separates players.
- The bots know where the objects are and see in the dark. People do not, so Power Saving and Moving
  Walls are harder than the table says. The strong bot is a ceiling, not a target.

One lesson from the first runs: the strong bot idled half of the shift. It kept choosing the closest of two
equally distant rooms, and the answer changed with each step. A simulation is only as good as its bots, so
look at what they do before trusting their numbers.

`BalanceTests` repeats a small version of this with every `dotnet test`. No human playtest data exists yet.

## Debug mode

In Debug builds (the default of `dotnet run`), **F9** passes the shift and **F10** gets you fired. Both go
through the normal end, so the report, the stars and the save are real. To start over, use **Reset career
progress** on the career screen.

Previous: [3. How-to recipes](../03-how-to/README.md) · Next: [5. Audio](../05-audio/README.md)
