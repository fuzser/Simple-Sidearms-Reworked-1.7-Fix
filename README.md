# Simple Sidearms - Reworked — RimWorld 1.7 Fix

An independent RimWorld 1.7 compatibility fix by WorldLeader for **Simple Sidearms - Reworked** by Dreadarm, based on **Simple Sidearms** by PeteTimesSix.

## Fix

The RimWorld 1.7 build restores the inventory-unload, draft-state, and caravan-transfer Harmony patch targets lost during source reconstruction, preventing the mod from failing during startup.

Automatic dropped-weapon retrieval now applies the same per-weapon-limit exemption to every remembered missing sidearm that the upstream implementation already applies to remembered primary choices. This fixes the case where the primary weapon is recovered but remembered secondary weapons never receive a retrieval job.

Total slot or weight limits, physical carrying capacity, equip restrictions, reachability, forbidden and reservation checks, fire, incapacitation, and the combat/out-of-combat settings continue to apply.

## Installation

1. Install Harmony.
2. Disable the original Simple Sidearms, Simple Sidearms - Reworked, and any other edition.
3. Enable this fork after Harmony.

Existing remembered loadouts are retained, but back up saves before switching editions.

## Credits

- [Simple Sidearms](https://steamcommunity.com/sharedfiles/filedetails/?id=927155256) by PeteTimesSix
- [Simple Sidearms - Reworked](https://steamcommunity.com/sharedfiles/filedetails/?id=3812754153) by Dreadarm
- Original contributors and translators retain credit. See `UPSTREAM-LICENSE.txt`.

---

# Simple Sidearms - Reworked — RimWorld 1.7 修复版

这是 WorldLeader 为 Dreadarm 重制的 **Simple Sidearms - Reworked** 制作的独立 RimWorld 1.7 兼容性修复；原始 **Simple Sidearms** 由 PeteTimesSix 制作。

## 修复内容

RimWorld 1.7 构建恢复了源码重建时丢失的物品卸载、征召状态和商队转移 Harmony 补丁目标，防止模组在启动期间加载失败。

自动找回掉落武器时，现在会让每一件已记忆且遗失的副武器享有与上游已记忆主武器选择相同的“单件武器限制”豁免。此修复解决了主武器能够找回，但已记忆的副武器始终不会获得找回任务的问题。

武器总槽位或总重量限制、实际负重、装备限制、可达性、禁用和预留检查、燃烧状态、角色行动能力，以及战斗内/战斗外设置仍然有效。

## 安装

1. 安装 Harmony。
2. 禁用原版 Simple Sidearms、Simple Sidearms - Reworked 和其他所有版本。
3. 在 Harmony 之后启用此修复版。

已有的记忆配装会保留，但切换版本前请备份存档。

## 署名

- PeteTimesSix 制作的 [Simple Sidearms](https://steamcommunity.com/sharedfiles/filedetails/?id=927155256)
- Dreadarm 制作的 [Simple Sidearms - Reworked](https://steamcommunity.com/sharedfiles/filedetails/?id=3812754153)
- 原贡献者和翻译者保留署名。详见 `UPSTREAM-LICENSE.txt`。
