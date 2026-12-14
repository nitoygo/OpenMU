// <copyright file="ShowCraftingRunCountCheckResultPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.NPC;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.NPC;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The default implementation of the <see cref="IShowCraftingRunCountCheckResultPlugIn"/> which is forwarding everything to the game client with specific data packets.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.ShowCraftingRunCountCheckResultPlugIn_Name), Description = nameof(PlugInResources.ShowCraftingRunCountCheckResultPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("1E2A729E-D0F0-4824-AC19-37BE0A0EA95D")]
public class ShowCraftingRunCountCheckResultPlugIn : IShowCraftingRunCountCheckResultPlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShowCraftingRunCountCheckResultPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public ShowCraftingRunCountCheckResultPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowRunCountCheckResultAsync(bool isPossible)
    {
        await this._player.Connection.SendCraftingRunCountCheckResultAsync(isPossible).ConfigureAwait(false);
    }
}
