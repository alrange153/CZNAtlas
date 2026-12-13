using System;
using System.Linq;
using System.Windows;

partial class Atlas
{
    // Startup routes --selftest to a unique temporary profile before InitData.
    void SmokeTest()
    {
        if (catalog.heroes.Length < 3 || shown.Count != 8)
            throw new InvalidOperationException("Expected three heroes and eight starting cards.");

        foreach (var h in catalog.heroes)
        {
            if (h.main.Length != 8 || h.main.Any(key => cards[key].who != h.id))
                throw new InvalidOperationException("Invalid starting cards for " + h.id);
        }

        var roster = catalog.heroes.Take(3).Select(h => h.id).ToList();
        CommitTeam(true, roster, "Smoke test");
        SelectHero(roster[0]);
        if (card.forms.Length > 1)
            Variant(card.forms.Last());

        var effect = Options().FirstOrDefault();
        if (effect != null)
            divine = effect.id;

        Add();
        Add();
        if (deck.Total() != 2 || deck.xs.Count != 1)
            throw new InvalidOperationException("Quantity merge failed.");

        var item = gear.Values.First();
        SetGear(roster[0], item.slot, item.id);
        var snapshot = ReadBackup(statePath).decks.Last();
        if (!snapshot.team.SequenceEqual(roster) || !snapshot.items.ContainsValue(item.id) ||
            snapshot.xs.First().s != divine || snapshot.xs.First().id != form.id)
            throw new InvalidOperationException("Save round trip failed.");

        Undo();
        if (deck.items.Count != 0 || deck.Total() != 2)
            throw new InvalidOperationException("Undo failed.");

        Browse();
        if (shown.Count != catalog.entries.Length)
            throw new InvalidOperationException("Catalog count mismatch.");

        query.Text = card.id;
        if (!shown.Contains(card))
            throw new InvalidOperationException("Search by card ID failed.");
        query.Clear();
        Back();
        ToggleStar();
        ShowPage(true);
        int beforeImport = state.decks.Count;
        ImportFrom(statePath);
        if (state.decks.Count != beforeImport * 2 || state.stars.Count != 1 ||
            !state.stars.Contains(card.id) || state.decks.Last().Total() != 2)
            throw new InvalidOperationException("Backup append or favorite merge failed.");
        Undo();
        if (state.decks.Count != beforeImport || deck.Total() != 2)
            throw new InvalidOperationException("Undo after import failed.");
        ShowPage(false);
        shell.Measure(new Size(1080, 720));
        shell.Arrange(new Rect(0, 0, 1080, 720));
        shell.UpdateLayout();
    }
}
