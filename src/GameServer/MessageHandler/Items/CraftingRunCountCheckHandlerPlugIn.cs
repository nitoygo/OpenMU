// <copyright file="CraftingRunCountCheckHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.Items;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handler for the request which checks if a crafting can be executed more than once.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.CraftingRunCountCheckHandlerPlugIn_Name), Description = nameof(PlugInResources.CraftingRunCountCheckHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("D334DD0A-2270-43BF-B78E-7D3E5D318ED1")]
internal class CraftingRunCountCheckHandlerPlugIn : IPacketHandlerPlugIn
{
    private readonly ItemCraftAction _craftAction = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => CraftingRunCountCheckRequest.Code;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < CraftingRunCountCheckRequest.Length)
        {
            return;
        }

        CraftingRunCountCheckRequest message = packet;
        await this._craftAction.CheckRunCountAsync(player, (short)message.MixNumber, message.RunCount).ConfigureAwait(false);
    }
}
