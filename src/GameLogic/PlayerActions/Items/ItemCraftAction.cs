// <copyright file="ItemCraftAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Items;

using System.Collections.Concurrent;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Views.NPC;

/// <summary>
/// The action to craft items with crafting NPCs.
/// </summary>
public class ItemCraftAction
{
    private readonly ConcurrentDictionary<ItemCrafting, IItemCraftingHandler> _craftingHandlerCache = new();

    /// <summary>
    /// Mixes the items at the currently opened crafting NPC.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="craftingNumber">The <see cref="ItemCrafting.Number"/> which the client sent.</param>
    /// <param name="socketSlot">The socket slot.</param>
    /// <param name="runCount">How many times the crafting should be executed, up to <see cref="ItemCrafting.MaximumRunCount"/>.</param>
    public async ValueTask MixItemsAsync(Player player, short craftingNumber, byte socketSlot, byte runCount = 1)
    {
        var npcStats = player.OpenedNpc?.Definition;

        var crafting = this.FindCrafting(player, npcStats, craftingNumber);
        if (crafting is null || runCount < 1 || runCount > GetMaximumRunCount(crafting))
        {
            await player.InvokeViewPlugInAsync<IShowItemCraftingResultPlugIn>(p => p.ShowResultAsync(CraftingResult.IncorrectMixItems, null)).ConfigureAwait(false);
            return;
        }

        if (!this.ResultItemsFit(player, crafting, runCount))
        {
            // Before anything is paid or consumed. A handler drops a result which still
            // doesn't fit, e.g. one next to an item which stays in the dialog (SimpleItemCraftingHandler).
            await player.InvokeViewPlugInAsync<IShowItemCraftingResultPlugIn>(p => p.ShowResultAsync(CraftingResult.TooManyItems, null)).ConfigureAwait(false);
            return;
        }

        var craftingHandler = this.GetCraftingHandler(crafting);

        (CraftingResult, Item?) result;
        try
        {
            result = runCount == 1
                ? await craftingHandler.DoMixAsync(player, socketSlot).ConfigureAwait(false)
                : await craftingHandler.DoMixAsync(player, socketSlot, runCount).ConfigureAwait(false);
        }
        catch
        {
            result = (CraftingResult.LackingMixItems, null);
        }

        var itemList = player.TemporaryStorage?.Items.ToList() ?? new List<Item>();
        await player.InvokeViewPlugInAsync<IShowItemCraftingResultPlugIn>(p => p.ShowResultAsync(result.Item1, itemList.Count > 1 ? null : result.Item2)).ConfigureAwait(false);
        if (npcStats!.NpcWindow != NpcWindow.CombineLuckyItem)
        {
            // The lucky item dialog gets its result item with the crafting result. The item list would put the
            // items into the chaos machine dialog of the client instead.
            await player.InvokeViewPlugInAsync<IShowMerchantStoreItemListPlugIn>(
                p => p.ShowMerchantStoreItemListAsync(
                    itemList,
                    npcStats.NpcWindow == NpcWindow.PetTrainer && result.Item1 != CraftingResult.Success ? StoreKind.ResurrectionFailed : StoreKind.ChaosMachine))
                .ConfigureAwait(false);
        }

        await this.ShowCraftingPreviewAsync(player).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds the relevant <see cref="ItemCrafting"/> by testing the mix items against every crafting's item requirements.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The relevant <see cref="ItemCrafting"/>.</returns>
    public ItemCrafting? FindAppropriateCraftingByItems(Player player)
    {
        if (player.OpenedNpc?.Definition is { } npc)
        {
            // Wing crafting is similar but has one extra requirement (chaos weapon) than
            // chaos weapon crafting, so we set a descending order so it gets checked first
            foreach (var itemCrafting in npc.ItemCraftings.OrderByDescending(c => c.Number))
            {
                if (this.GetCraftingHandler(itemCrafting).TryGetRequiredItems(player, out _, out _) is null)
                {
                    return itemCrafting;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Shows the crafting which matches the items of the crafting dialog, with its success rate and price,
    /// if the client of the player supports it.
    /// </summary>
    /// <param name="player">The player.</param>
    public async ValueTask ShowCraftingPreviewAsync(Player player)
    {
        if (player.ViewPlugIns.GetPlugIn<IShowItemCraftingPreviewPlugIn>() is not { } previewPlugIn)
        {
            return;
        }

        // Same order as in FindAppropriateCraftingByItems, but the items may also be the ones of more than one run.
        foreach (var crafting in player.OpenedNpc?.Definition?.ItemCraftings.OrderByDescending(c => c.Number) ?? Enumerable.Empty<ItemCrafting>())
        {
            var handler = this.GetCraftingHandler(crafting);
            if (handler.TryGetRequiredItems(player, out _, out _) is null)
            {
                if (handler.GetPreview(player) is var (successRate, price))
                {
                    await previewPlugIn.ShowCraftingPreviewAsync(crafting, successRate, price, 1).ConfigureAwait(false);
                    return;
                }

                break;
            }

            // More than one run only when the items don't match one run, e.g. 4 jewels of a crafting
            // which takes any number of them are one run for 4 results, not 4 runs.
            for (var runCount = GetMaximumRunCount(crafting); runCount > 1; runCount--)
            {
                if (handler.GetPreview(player, runCount) is var (successRateOfRuns, priceOfRuns))
                {
                    await previewPlugIn.ShowCraftingPreviewAsync(crafting, successRateOfRuns, priceOfRuns, runCount).ConfigureAwait(false);
                    return;
                }
            }
        }

        await previewPlugIn.ShowCraftingPreviewAsync(null, 0, 0, 0).ConfigureAwait(false);
    }

    private static byte GetMaximumRunCount(ItemCrafting crafting) => Math.Max((byte)1, crafting.MaximumRunCount);

    private static List<Item> CreateResultItems(IList<ItemDefinition> definitions, int countPerDefinition)
    {
        return Enumerable.Repeat(definitions, countPerDefinition)
            .SelectMany(d => d)
            .Select(d => (Item)new TemporaryItem { Definition = d })
            .ToList();
    }

    /// <summary>
    /// Finds the crafting of the npc with the mix type identifier which the client sent.
    /// </summary>
    /// <remarks>
    /// The client sends the same identifier for some different combinations, e.g. for creating
    /// the Golden Box and the Silver Box. Then, the crafting whose required items are in the dialog is taken.
    /// </remarks>
    private ItemCrafting? FindCrafting(Player player, MonsterDefinition? npc, short craftingNumber)
    {
        var craftings = npc?.ItemCraftings.Where(c => c.Number == craftingNumber).ToList();
        if (craftings is not { Count: > 0 })
        {
            return null;
        }

        if (craftings.Count == 1)
        {
            return craftings[0];
        }

        return craftings.FirstOrDefault(c => this.GetCraftingHandler(c).TryGetRequiredItems(player, out _, out _) is null)
               ?? craftings[0];
    }

    /// <summary>
    /// Determines whether the result items of all runs would fit into the crafting dialog, when every run succeeds and
    /// removes the items whose <see cref="ItemCraftingRequiredItem.SuccessResult"/> removes them.
    /// Only the result items of the <see cref="SimpleCraftingSettings"/> are known in advance.
    /// </summary>
    private bool ResultItemsFit(Player player, ItemCrafting crafting, byte runCount)
    {
        if (player.TemporaryStorage is not { } storage || crafting.SimpleCraftingSettings is not { } settings)
        {
            return player.TemporaryStorage is not null;
        }

        ICollection<Item> removedItems = storage.Items.ToList();
        var resultCountPerDefinition = (int)runCount;
        if (this.GetCraftingHandler(crafting) is BaseItemCraftingHandler handler)
        {
            if (handler.GetRequiredItemsAndPrice(player, runCount) is not (null, var requiredItems, _, _))
            {
                // The handler reports what's wrong with the items.
                return true;
            }

            // Only a successful run creates results, and it removes the items whose success result removes them.
            // A crafting runs more than once only when a failed run removes its items as well (SimpleItemCraftingHandler),
            // so the results of all runs succeeding are the most which have to fit.
            removedItems = new HashSet<Item>(
                requiredItems
                    .Where(link => BaseItemCraftingHandler.RemovesItems(link.ItemRequirement.SuccessResult))
                    .SelectMany(link => link.Items),
                ReferenceEqualityComparer.Instance);

            if (settings.MultipleAllowed && requiredItems.FirstOrDefault(link => link.ItemRequirement.Reference > 0) is { } referencedItems)
            {
                // Each run creates one result per referenced piece of its own run, so all runs together one per referenced piece.
                resultCountPerDefinition = referencedItems.PieceCount;
            }
        }

        var definitions = settings.ResultItems
            .Where(r => r.Reference == 0)
            .Select(r => r.ItemDefinition)
            .OfType<ItemDefinition>()
            .ToList();
        if (settings.ResultItemSelect != ResultItemSelection.All && definitions.Count > 1)
        {
            // One of them is selected randomly, so each of them has to fit; the largest area isn't the worst shape.
            // shortcut: each candidate is checked alone, not a random mix of candidates over more results; check the mixes when such a crafting has more than one result.
            return definitions.All(definition => storage.CanAddItems(CreateResultItems([definition], resultCountPerDefinition), removedItems));
        }

        return storage.CanAddItems(CreateResultItems(definitions, resultCountPerDefinition), removedItems);
    }

    private IItemCraftingHandler GetCraftingHandler(ItemCrafting crafting)
    {
        // This action may be shared between players, e.g. by the message handlers, so the cache must be thread-safe.
        return this._craftingHandlerCache.GetOrAdd(crafting, this.CreateCraftingHandler);
    }

    private IItemCraftingHandler CreateCraftingHandler(ItemCrafting crafting)
    {
        if (!string.IsNullOrWhiteSpace(crafting.ItemCraftingHandlerClassName))
        {
            if (ItemCraftingHandlerFactory.Create(crafting.ItemCraftingHandlerClassName, crafting.SimpleCraftingSettings) is { } handler)
            {
                return handler;
            }

            // Not a handler of this assembly, e.g. an assembly qualified type name of another assembly.
            var type = Type.GetType(crafting.ItemCraftingHandlerClassName);
            if (type != null)
            {
                if (type.BaseType == typeof(SimpleItemCraftingHandler))
                {
                    return (IItemCraftingHandler)Activator.CreateInstance(type, crafting.SimpleCraftingSettings)!;
                }

                return (IItemCraftingHandler)Activator.CreateInstance(type)!;
            }

            throw new ArgumentException($"Item crafting handler '{crafting.ItemCraftingHandlerClassName}' not found.", nameof(crafting));
        }

        if (crafting.SimpleCraftingSettings != null)
        {
            return new SimpleItemCraftingHandler(crafting.SimpleCraftingSettings);
        }

        throw new ArgumentException("No simple crafting settings or item crafting handler name specified.", nameof(crafting));
    }
}