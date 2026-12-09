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