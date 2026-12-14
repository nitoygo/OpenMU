// <copyright file="ItemCrafting.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.DataModel.Configuration.ItemCrafting;

using MUnique.OpenMU.Annotations;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Description of IItemCrafting.
/// </summary>
[Cloneable]
public partial class ItemCrafting
{
    /// <summary>
    /// Gets or sets the number.
    /// </summary>
    /// <remarks>
    /// Referenced by the client with this number. Numbers above 255 can only be sent by
    /// clients which send it as a 16-bit value.
    /// </remarks>
    public short Number { get; set; }

    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    public LocalizedString Name { get; set; }

    /// <summary>
    /// Gets or sets the name of the item crafting handler class.
    /// </summary>
    public string ItemCraftingHandlerClassName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets how many times the crafting can be executed at once, with the items of all runs in the dialog.
    /// </summary>
    /// <remarks>
    /// Only clients which send a run count can execute more than one run.
    /// The <see cref="SimpleCraftingSettings"/> support more than one run, when they don't modify referenced items.
    /// </remarks>
    public byte MaximumRunCount { get; set; } = 1;

    /// <summary>
    /// Gets or sets the simple crafting settings.
    /// </summary>
    [MemberOfAggregate]
    public virtual SimpleCraftingSettings? SimpleCraftingSettings { get; set; }
}