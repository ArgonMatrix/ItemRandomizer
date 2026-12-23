using StardewValley;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Object = StardewValley.Object;

namespace ItemRandomizer
{
    internal class RandomizerDiscovery
    {
        public string OriginalItemId { get; set; }
        public string RandomizedItemId { get; set; }
        public string OriginalItemName { get; set; }
        public string RandomItemName { get; set; }
        public int OriginalItemTabIndex { get; set; } = DiscoveryMenu.miscIndex;
        public int RandomItemTabIndex { get; set; } = DiscoveryMenu.miscIndex;

        private static List<string> BCMachineIds = new() { "9", "12", "13", "15", "16", "17", "19", "20", "21", "24", "25", "90", "104", "114", "154", "156", "158", "163", "182", "211", "231", "264", "265", "MushroomLog", "BaitMaker", "Dehydrator", "HeavyFurnace", "FishSmoker", "DeluxeWormBin" };
        private static List<string> BCCraftingIds = new() { "8", "37", "38", "39", "62", "71", "83", "108", "130", "143", "144", "145", "146", "147", "148", "149", "150", "151", "152", "153", "209", "232", "238", "239", "254", "275", "TextSign", "StatueOfBlessings", "StatueOfTheDwarfKing", "Anvil", "MiniForge", "BigChest", "BigStoneChest" };
        private static List<string> BCFurnitureIds = new() { "0", "1", "2", "3", "4", "5", "6", "7", "28", "32", "33", "34", "35", "36", "40", "41", "42", "43", "44", "45", "46", "47", "48", "52", "53", "54", "55", "107", "112", "184", "188", "192", "196", "200", "204" };

        // Return the index for an item's discovery tab based on the item information
        public static int GetTabIndex(Item item)
        {
            // Objects
            if (item is Object obj)
            {
                switch (obj.Category)
                {
                    // Basic Resources
                    case -15:
                    case -16:
                        return DiscoveryMenu.basicResourcesIndex;
                    // Farm & Forage
                    case -5:
                    case -6:
                    case -17:
                    case -18:
                    case -75:
                    case -79:
                    case -80:
                    case -81:
                        return DiscoveryMenu.cropsAndForageIndex;
                    // Seeds
                    case -74:
                        return DiscoveryMenu.seedsIndex;
                    // Fish, Bait, and Tackle
                    case -4:
                    case -21:
                    case -22:
                        return DiscoveryMenu.fishIndex;
                    // Minerals
                    case -2:
                    case -12:
                        return DiscoveryMenu.mineralsIndex;
                    // Cooking
                    case -7:
                        return DiscoveryMenu.cookingIndex;
                    // Crafting
                    case -8:
                    case -19:
                        return DiscoveryMenu.craftingIndex;
                    // Artisan Goods
                    case -26:
                    case -27:
                        return DiscoveryMenu.artisanGoodsIndex;
                    // Books
                    case -102:
                        return DiscoveryMenu.booksIndex;
                    // Rings
                    case -96:
                        return DiscoveryMenu.ringsIndex;
                    // Artifacts & Exceptions
                    case 0:
                        if (obj.Type == "Fish")
                            return DiscoveryMenu.fishIndex;
                        else if (obj.Type == "Arch")
                            return DiscoveryMenu.artifactsIndex;
                        else if (obj.Type == "Ring")
                            return DiscoveryMenu.ringsIndex;
                        else
                            return DiscoveryMenu.miscIndex;
                    default:
                        return DiscoveryMenu.miscIndex;
                }
            }

            // Other Items Types
            switch (item.TypeDefinitionId)
            {
                // Big Craftables
                case "(BC)":
                    string searchableId = item.QualifiedItemId.Substring(4);
                    if (BCMachineIds.Contains(searchableId))
                        return DiscoveryMenu.machinesIndex;
                    else if (BCCraftingIds.Contains(searchableId))
                        return DiscoveryMenu.craftingIndex;
                    else if (BCFurnitureIds.Contains(searchableId))
                        return DiscoveryMenu.furnitureIndex;
                    else
                        return DiscoveryMenu.miscIndex;
                // Weapons
                case "(W)":
                    return DiscoveryMenu.weaponsIndex;
                // Clothing
                case "(B)":
                case "(P)":
                case "(S)":
                case "(H)":
                    return DiscoveryMenu.clothesIndex;
                // Furniture
                case "(F)":
                    return DiscoveryMenu.furnitureIndex;
                // If all else fails
                default:
                    return DiscoveryMenu.miscIndex;
            }
        }
    }
}
