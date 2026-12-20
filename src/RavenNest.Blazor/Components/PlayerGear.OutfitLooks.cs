using RavenNest.Blazor.Services;
using RavenNest.Models;
using System;
using System.Linq;

namespace RavenNest.Blazor.Components
{
    /// <summary>
    ///     Looks (skins) kept per outfit (Admiral_Ner on Discord, 2026-12-20): each slot of an outfit can keep a look,
    ///     or the piece's own look, so one set of gear can look different in every outfit. A look stays on the outfit's
    ///     piece when the outfit comes off; a look chosen while the outfit is off waits in the bag and goes onto the
    ///     piece when the outfit goes on (OutfitManager.WearLooks). An outfit remembers the looks its pieces wore when
    ///     it comes off, as it remembers the pieces.
    /// </summary>
    public partial class PlayerGear
    {
        // the skin dialog chooses the look a skill's outfit keeps for the slot, not a skin for the piece now
        private bool skinForOutfit;

        /// <summary>The slot of the outfit looked at on a skill's tab that the piece is, when it is that slot's piece.</summary>
        private OutfitSlot OutfitEntryOf(Entry e)
        {
            if (e == null || !OutfitView || !IsOutfitSlot(e.Slot) || Shown(e.Slot) != e) return null;
            return ShownOutfit?.Get(Wire(e.Slot));
        }

        /// <summary>
        ///     The look a piece is shown with: on a skill's tab the one its outfit keeps for the slot, elsewhere the one it
        ///     wears. Null for its own look.
        /// </summary>
        private Guid? ShownLook(Entry e)
        {
            if (e == null) return null;
            var entry = OutfitEntryOf(e);
            if (entry != null && entry.LookKept) return entry.Look == Guid.Empty ? null : entry.Look;
            return e.Stack.TransmogrificationId;
        }

        /// <summary>The look shown is not the one the piece wears now (the outfit keeps another).</summary>
        private bool LookDiffers(Entry e) => e != null && ShownLook(e) != e.Stack.TransmogrificationId;

        /// <summary>What the outfit looked at keeps as the slot's look, in words.</summary>
        private string OutfitLookText(Entry e)
        {
            var entry = OutfitEntryOf(e);
            if (entry == null) return null;
            var skill = GearRules.SkillName(OutfitSkill);
            if (!entry.LookKept)
            {
                var now = e.Stack.TransmogrificationId != null ? ItemService.GetItem(e.Stack.TransmogrificationId.Value)?.Name : null;
                return "Your " + skill + " outfit keeps no look here yet: the piece wears what it has" + (now != null ? " (" + now + ")" : " (its own look)")
                    + ". It keeps the look the piece has when the outfit next comes off.";
            }
            if (entry.Look == Guid.Empty) return "In your " + skill + " outfit it wears its own look.";
            var look = ItemService.GetItem(entry.Look);
            var waits = !OutfitIsOn && e.Stack.TransmogrificationId != entry.Look;
            return "In your " + skill + " outfit it looks like " + (look?.Name ?? "a skin that is gone") + "."
                + (waits ? " The skin waits in the bag until the outfit goes on." : "");
        }

        private void OpenOutfitLook(Entry e)
        {
            OpenSkins(e);
            skinForOutfit = true;
        }

        /// <summary>The skin dialog's choice, kept as the look of the slot in the outfit looked at.</summary>
        private void KeepOutfitLook()
        {
            var target = PickedEntry;
            var choice = skinChoice;
            if (target == null || choice == null) return;
            var skill = OutfitSkill;
            var change = Server.SetOutfitLook(player.Id, skill, target.Slot, choice.Item.Id, true, choice.StashItem);
            if (change == null || change.Refused != null || !change.Ok)
            {
                skinError = change?.Refused ?? "That look does not fit this piece, so nothing was changed.";
                if (change?.Outfits != null) outfits = change.Outfits;
                return;
            }
            CloseDialog();
            notice = null;
            TakeOutfit(change, "The look was not kept. Try again in a moment.");
            Say(target.Name + " looks like " + choice.Item.Name + " in your " + GearRules.SkillName(skill) + " outfit"
                + (skill == WornOutfitSkill ? ", and does now." : ". The skin waits in the bag until the outfit goes on."));
        }

        /// <summary>The slot of the outfit looked at wears the piece's own look.</summary>
        private void OwnOutfitLook(Entry e)
        {
            var skill = OutfitSkill;
            notice = null;
            if (!TakeOutfit(Server.SetOutfitLook(player.Id, skill, e.Slot, Guid.Empty, true, null), "The look was not changed. Try again in a moment.")) return;
            Say(e.Name + " wears its own look in your " + GearRules.SkillName(skill) + " outfit.");
        }

        /// <summary>
        ///     The kinds of look item the character's outfits keep and still need from the bag (the outfit's piece does not
        ///     wear it already): such an item is an outfit's skin waiting, and "Pick all" leaves it out as it does the
        ///     outfits' pieces.
        /// </summary>
        private System.Collections.Generic.HashSet<Guid> LooksKeptInOutfits()
        {
            var kinds = new System.Collections.Generic.HashSet<Guid>();
            if (outfits == null) return kinds;
            foreach (var outfit in outfits.Outfits)
            {
                if (outfit == null) continue;
                foreach (var slot in outfit.Slots.Where(x => x != null && x.LookKept && x.Look != Guid.Empty))
                {
                    var piece = entries.FirstOrDefault(x => x.Stack.Id == slot.Item);
                    if (piece == null || piece.Stack.TransmogrificationId != slot.Look) kinds.Add(slot.Look);
                }
            }
            return kinds;
        }
    }
}
