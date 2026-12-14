# C1 88 - CraftingRunCountCheckRequest (by client)

## Is sent when

The player wants to execute a crafting more than once at the chaos machine.

## Causes the following actions on the server side

The server checks if the crafting can be executed this many times, and if the resulting items would fit. It answers with a CraftingRunCountCheckResult.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   6   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0x88  | Packet header - packet type identifier |
| 3 | 1 | Byte |  | RunCount; How many times the crafting should be executed. |
| 4 | 2 | ShortLittleEndian |  | MixNumber; The number of the crafting. |