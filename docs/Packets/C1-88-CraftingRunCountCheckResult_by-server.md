# C1 88 - CraftingRunCountCheckResult (by server)

## Is sent when

After the client sent a CraftingRunCountCheckRequest. It has the same code as the ItemCraftingPreviewExtended, but a different length.

## Causes the following actions on the client side

If the crafting can be executed this many times, the client asks the player to confirm it, and then sends the ChaosMachineMixRequestExtended with the run count.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   4   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0x88  | Packet header - packet type identifier |
| 3 | 1 | Boolean |  | IsPossible; True (1), if the crafting can be executed this many times and the resulting items would fit; Otherwise, false (0). |