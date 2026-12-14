// <copyright file="IShowCraftingRunCountCheckResultPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.NPC;

/// <summary>
/// Interface of a view whose implementation informs whether a crafting can be executed the requested number of times.
/// </summary>
public interface IShowCraftingRunCountCheckResultPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows whether a crafting can be executed the requested number of times.
    /// </summary>
    /// <param name="isPossible"><c>true</c>, if the crafting can be executed this many times and its result items would fit.</param>
    ValueTask ShowRunCountCheckResultAsync(bool isPossible);
}
