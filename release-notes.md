## 1.1.0
Released 22 December 2026

**Changes**
- The randomization process will now ensure the Community Center is completable. This can be toggled in the config options
- Resources required in large quantities for crafting/building are guaranteed to be more reasonable to acquire. This can be toggled in the config options
- Added a menu to track discovered random items. This menu can be opened with "J" by default, but the hotkey can be changed in the config options
- Items produced by Crystalariums will now be randomized
- Items with random flavors will now come in specific flavors under certain game conditions when a specific flavor may be required
- Added the following items to the list of items to restrict from randomization by default: Tea Set, ??Forguemon??, ??Pinky Lemon??, ??HMTGF??, Horse Flute
- Removed the following items from the list of items to restrict from randomization by default: Basic Log, Lawn Flamingo, Dried Sunflowers, Plush Bunny
- Added config options to exclude to following categories from randomization: Rings, Fishing Tackle, Artifacts, Uncraftable Machines, Rarecrows, and Big Craftables from Festivals
- Added a "Special Rules" section to the config menu for rules that target game balance and specific scenarios
- Added a config option to begin with up to 10 chests at the start of a new farm to aid with inventory management
- Added a config option to disable flavors being randomized every time a flavored item is acquired

**Bug Fixes**
- Fixed randomization failing to function in most contexts when playing on MacOS
- Fixed cookable/craftable items sometimes being randomized into their own ingredients
- Fixed spoiler logs sometimes failing to generate even if "Generate Spoiler Log" was checked in the config options
- Fixed Crab Pots re-randomizing when they were put in the water and picked back up
- Fixed Community Center rewards being able to be claimed infinitely many times
- Fixed Community Center rewards re-randomizing if you saved and reloaded your farm
- Fixed items failing to stack in a full inventory even if their randomized equivalent existed in the inventory
- Fixed shop stock re-randomizing after resetting a day
- Fixed the Stardrop Saloon's Dish of the Day re-randomizing when obtained from a trash can
- Fixed config options not updating appropriately until the game was re-launched
- Fixed items placed in the Farmhouse re-randomizing on pickup after the Farmhouse is upgraded
- Fixed Mossy Seeds and Mystic Tree Seeds re-randomizing when planted and picked back up
- Fixed items sometimes being sold at the Stardew Fair for more Star Tokens than it is possible to acquire

**Optimizations**
- Moved lists & data used for filtering randomization into their own class
- Changed many lists of strings to hash sets for better searchability and consistency
- Changed tracking for items placed by players to be more consistent and reliable

## 1.0.5
Hotfixed 09 December 2026

- Fixed cases where items that the player placed were being kept in memory even after they were removed
- Fixed some items being flagged as having been placed by the player when they weren't
- Fixed unnecessary tracking of invalid debris
- Fixed "Re-Randomize On Load" config option not functioning properly

## 1.0.4
Released 08 December 2026

**Changes**
- The Targeted Bait sold in Willy's shop is now randomized

**Bug Fixes**
- Fixed shops occasionally displaying the incorrect item in their stock
- Fixed Museum Rewards and Fishing Treasures re-randomizing when you added them to your inventory
- Fixed Museum Rewards being able to be collected infinitely
- Fixed an issue where certain items marked as "placeable" wouldn't correctly randomize in certain contexts
- Fixed chests re-organizing themselves when a new item was added or removed from them
- Fixed items bought from shops getting re-randomized when bought in full stacks or while using gamepad controls
- Fixed being able to throw newly crafted items on the ground from the crafting menu to re-randomize them

**Optimizations**
- Switched from patching the InventoryMenu constructor to patching the ItemGrabMenu constructor for more consistency
- Items placed by players are now tracked and checked for when Debris is created to prevent re-randomization more effectively

## 1.0.3
Hotfixed 07 December 2026

- Fixed a bug where certain items in shops weren't randomizing correctly

## 1.0.2
Hotfixed 07 December 2026

- Fixed a bug in the previous hotfix where seeds weren't being correctly randomized in certain contexts

## 1.0.1
Hotfixed 07 December 2026

- Fixed an issue where placeable items were re-randomized every time they were placed down and picked up again

## 1.0.0
Released 06 December 2026

- Initial release