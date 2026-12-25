using System;
using System.Linq;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Core.Stock;
using Xunit;

namespace InfiniteBackroomsManager.Tests;

public class StockTests
{
    [Fact]
    public void The_first_line_of_the_manual_that_applies_decides()
    {
        var manual = Manual.Create(4, null);

        Assert.Equal(new[] { Category.Living, Category.Damp, Category.Humming, Category.Ordinary }, manual.Priority);
        Assert.Equal(Category.Living, manual.Classify(Symptoms.Hums | Symptoms.Breathes));
        Assert.Equal(Category.Damp, manual.Classify(Symptoms.Hums | Symptoms.Drips));
        Assert.Equal(Category.Ordinary, manual.Classify(Symptoms.None));
    }

    [Fact]
    public void A_shuffled_manual_keeps_ordinary_last()
    {
        for (var seed = 0; seed < 30; seed++)
        {
            var manual = Manual.Create(5, new Random(seed));

            Assert.Equal(Category.Ordinary, manual.Priority[^1]);
            Assert.Equal(5, manual.Priority.Distinct().Count());
        }
    }

    [Fact]
    public void Created_objects_always_agree_with_the_manual()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var manual = Manual.Create(5, new Random(seed));
            var factory = new ItemFactory(manual, 1f, new Random(seed));
            foreach (var category in manual.Priority)
            {
                var item = factory.Create(category);

                Assert.Equal(category, item.TrueCategory);
                Assert.Equal(category, manual.Classify(item.Symptoms));
            }
        }
    }

    [Fact]
    public void The_audit_tells_every_kind_of_discrepancy_apart()
    {
        var inventory = new Inventory(new[] { Category.Ordinary, Category.Damp });
        StockItem Item(int id, Category truth, Category? label)
        {
            var item = new StockItem(id, ObjectKind.Mug, Manual.SymptomOf(truth), truth) { Label = label };
            if (label is not null)
            {
                inventory.Register(item);
            }

            return item;
        }

        var damp = inventory.ShelfOf(Category.Damp)!;
        damp.Put(Item(1, Category.Damp, Category.Damp));
        damp.Put(Item(2, Category.Ordinary, Category.Damp));
        damp.Put(Item(3, Category.Damp, null));
        var chewed = Item(4, Category.Damp, Category.Damp);
        chewed.IsDamaged = true;
        damp.Put(chewed);
        Item(5, Category.Damp, Category.Damp);
        var held = Item(6, Category.Ordinary, Category.Ordinary);

        var report = inventory.Audit(new[] { held });

        Assert.Equal(new AuditReport(Correct: 1, Misfiled: 1, Unregistered: 1, Damaged: 1, Missing: 1), report);
        Assert.Equal(4, report.Discrepancies);
    }

    [Fact]
    public void A_hand_takes_what_does_not_belong_first()
    {
        var shelf = new Shelf(Category.Damp);
        StockItem Item(int id, Category? label) => new(id, ObjectKind.Lamp, Symptoms.Drips, Category.Damp) { Label = label };
        shelf.Put(Item(1, Category.Damp));
        shelf.Put(Item(2, null));
        shelf.Put(Item(3, Category.Living));

        Assert.Equal(3, shelf.NextToTake()!.Id);
        shelf.Remove(shelf.NextToTake()!);
        Assert.Equal(2, shelf.NextToTake()!.Id);
    }

    [Fact]
    public void Only_what_exists_is_ordered()
    {
        var rules = ShiftRules.Default with { FirstOrderSeconds = 0f, OrderIntervalSeconds = 0f, OrderSeconds = 100f };
        var book = new OrderBook(rules, new EventBus(), new Random(1));
        book.Update(0.1f, Array.Empty<Category>());
        Assert.Empty(book.Open);

        for (var i = 0; i < 5; i++)
        {
            book.Update(0.1f, new[] { Category.Damp, Category.Living });
        }

        Assert.Equal(new[] { Category.Living, Category.Damp }.Order(), book.Open.Select(order => order.Category).Order());
    }

    [Fact]
    public void An_expired_order_is_a_complaint()
    {
        var rules = ShiftRules.Default with { FirstOrderSeconds = 0f, OrderSeconds = 1f };
        var book = new OrderBook(rules, new EventBus(), new Random(1));
        book.Update(0.1f, new[] { Category.Damp });

        book.Update(1.1f, new[] { Category.Damp });

        Assert.Empty(book.Open);
        Assert.Equal(1, book.Complaints);
    }
}
