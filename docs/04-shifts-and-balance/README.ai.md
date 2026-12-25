Shifts (`ShiftCatalog`; stars to open, orders/stock, new idea): First Day 0, 2/4, basics; The Humming Hall 1, 4/4, fourth category and range 2; Lost and Found 2, 5/6, Borrower; Revised Manual 3, 5/4, two symptoms and shuffled manual; Power Saving 5, 6/4, blackouts; The Tidy Neighbor 7, 6/7, Rearranger; Moving Walls 9, 6/3, corridor shifts, 60% honest signs, range 3; Lunch Break 11, 7/7, Gnawer and repairs; Carbon Copy 13, 7/8, copies and fifth category; The Grand Audit 15, 8/8, everything, up to two entities.

Stars (`ShiftResult`): passed (orders, not fired); correct objects >= StockTarget; zero discrepancies. `CareerProgress` keeps the best per shift and unlocks by total; a test guarantees that two stars per earlier shift are enough.

Manual: ordered category list, Ordinary last; an object belongs to the first category whose symptom it shows. `ItemFactory` picks the category first and may add one misleading symptom from lower in the list (`SecondSymptomChance`), so there is always exactly one right answer.

Orders (`OrderBook`): only categories that exist undamaged somewhere and are not already ordered as often as they exist; at most 3 open; an expired one is a complaint; 3 complaints end the shift. A mislabeled delivery is returned without its label.

Points: max(0, 100 deliveries + 40 correct - 40 discrepancies - 60 complaints); example 6, 7, 2, 1 gives 740.

Quick shift (`QuickShiftSettings.ToRules`): 2 to 6 minutes, 3 to 5 categories, range 1 to 3, visitors None/Few/Normal/Crowded, tricky objects, phenomena; orders required = 65% of (duration - 10) / 20; stock target = categories + 2; no stars.

Balance: `BalanceSimulator` with `ManagerBot`. Profiles (think seconds, mislabel, wrong door, notice): weak 1.5, 40%, 35%, 35%; medium 0.7, 15%, 12%, 75%; strong 0.3, 2%, 2%, 100%. Pass rate (average stars) in 200 shifts, weak / medium / strong: First Day 100% (2.37) / 100% (2.92) / 100% (2.98); The Humming Hall 99% (2.25) / 100% (2.68) / 100% (2.84); Lost and Found 98% (1.02) / 99% (1.86) / 99% (2.83); Revised Manual 80% (0.91) / 98% (1.63) / 97% (2.44); Power Saving 74% (0.79) / 95% (1.36) / 99% (2.38); The Tidy Neighbor 86% (1.18) / 95% (1.89) / 99% (2.85); Moving Walls 74% (0.82) / 95% (1.64) / 98% (2.35); Lunch Break 66% (0.70) / 94% (1.52) / 99% (2.86); Carbon Copy 56% (0.58) / 84% (1.43) / 91% (2.42); The Grand Audit 33% (0.33) / 73% (0.99) / 90% (2.19). Bots know object locations and see in the dark, so Power Saving and Moving Walls are harder for people. An early version of the bot oscillated between equally distant rooms; ties are now broken by object age. `BalanceTests` guards the curve with 24-shift checks. No human playtest data exists yet.

Debug builds: F9 passes, F10 fires, both through the normal end.
