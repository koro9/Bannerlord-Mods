# Military Intelligence · 军事情报

**Legacy standalone version.** [Royal Authority](../RoyalAuthority/README.en.md) includes Military Intelligence starting with v0.3.0. Disable the standalone module in the launcher when using the integrated version.

[简体中文](README.md) · Beta v0.1.0 · Mount & Blade II Bannerlord v1.5.7.125802 · Windows single player, release branch

## Features

Open the encyclopedia on the campaign map with **N** by default. Select **军事情报** on the right edge. Select a category along the top and search in the upper right. Choose a row in the left list to see the details on the right. A gold marker identifies the selected row. **返回百科** returns to the underlying encyclopedia. The in-game interface is in Simplified Chinese.

| Section | Contents |
| --- | --- |
| 王国兵力 · Kingdoms | Troop counts, wounded field troops, garrisons, militia, lord parties, armies and the game’s strength rating |
| 军团动向 · Armies | Search by kingdom or commander. Read army size, assembled troops, party count, cohesion and commander location |
| 城镇与城堡 · Fiefs | All towns and castles, including hostile, neutral and independent holdings. Sort by loyalty, security, garrison, militia, prosperity or food and inspect daily food change |
| 贵族 · Nobles and 流浪者与同伴 · Wanderers and companions | Search by name, clan, kingdom, party or place. See stays, travel with a party and captivity |

To find lightly defended castles, open **城镇与城堡**. Use the controls below the details to choose **只看城堡** (castles), **驻军** (garrison) and **从低到高** (ascending). Check the militia count as well. Selecting a section or reopening the ledger refreshes its data.

## Installation

> **Encyclopedia tab fix**　In the original v0.1.0 ZIP, the tab may appear without responding to clicks. The fix on the main branch requires an updated `MilitaryIntel.dll`. The new layout also requires `GUI/Prefabs/MilitaryIntelPanel.xml` from the same build as the DLL.

> **v0.1.0 launcher fix**　If the original ZIP shows missing characters or negative dependency versions, close the launcher, back up `Modules/MilitaryIntel/SubModule.xml` and replace it with the [corrected manifest](SubModule.xml). The launcher displays **Military Intelligence**. The in-game interface remains in Simplified Chinese.

1. Exit the game. Copy the complete `Modules/MilitaryIntel` folder from the release ZIP into the game's `Modules` folder, including `GUI` and `bin`.
2. Enable it after Native, SandBoxCore and Sandbox in the single-player launcher. No third-party prerequisites or Dynasty Branches required.
3. Open the encyclopedia on a copy of a regular save. Check the original pages, search, return button and map controls after closing. If the tab is missing, check the game build and installation path.

## Important notes

- The tab exists only while the campaign map encyclopedia is open. No map markers, camera movement, tracking, standalone map hotkeys, scouting updates or visibility changes. This can reveal enemy information early.
- Headcount includes active lord parties (including the main party if affiliated), town and castle garrisons and militia. Wounded troops count. Prisoners, caravans and villagers are excluded. Armies are counted once through their parties. Strength is a separate rating. Assembled troops include the commander’s party and attached parties.
- Field distances are straight-line map units from the nearest town or castle. Army locations refer to the commander. The list uses living, enabled heroes made available by the game, excluding the player and templates. Uncertain positions show the last record or unknown.
- The mod registers no saved fields and requires no new campaign by design. **Windows gameplay, existing saves, combinations with other mods and removal remain unverified.** Keep your original save and dependencies. Test saving and reloading under a separate name. Exit before disabling and test removal on a copy. The tab stays disabled on a detected version mismatch.
