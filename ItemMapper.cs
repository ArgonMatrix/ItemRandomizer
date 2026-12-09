using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using HarmonyLib;
using StardewValley.Menus;
using StardewValley.Internal;
using StardewValley.GameData.Shops;
using StardewValley.ItemTypeDefinitions;
using StardewValley.GameData.Objects;
using Object = StardewValley.Object;
using StardewValley.GameData.BigCraftables;
using StardewValley.GameData.Weapons;
using StardewValley.GameData.Pants;
using StardewValley.GameData.Shirts;
using System.Globalization;
using StardewValley.Extensions;
using StardewValley.Inventories;
using StardewValley.Locations;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace ItemRandomizer
{
    internal class ItemMapper
    {
        // Debug
        private static IMonitor Monitor;
        public static void InitializeDebug(IMonitor monitor)
        {
            Monitor = monitor;
        }

        // Config
        private static ModConfig Config;
        public static void InitializeConfig(ModConfig config)
        {
            Config = config;
        }
        // Get the player's custom whitelist
        public static void LoadConfigWhitelist()
        {
            if (!String.IsNullOrWhiteSpace(Config.Whitelist))
            {
                configWhitelist = Config.Whitelist.Split(",").ToList();
                TextInfo ti = CultureInfo.CurrentCulture.TextInfo;
                for (int i = 0; i < configWhitelist.Count; i++)
                {
                    configWhitelist[i] = ti.ToTitleCase(ti.ToLower(configWhitelist[i].Trim()));
                }
            }
        }

        // Control Variables
        public static List<string> modifiedShopIds = new();
        public static List<string> modifiedAssets = new();
        public static List<PlacedItemInfo> itemsPlacedByPlayer = new();
        public static List<Vector2> currentDebrisOrigins = new();
        public static List<string> placedItemDebrisIds = new();
        private static Dictionary<string, string> mappedObjects = new();
        private static Dictionary<string, string> mappedBooks = new();
        private static Dictionary<string, string> mappedBigCraftables = new();
        private static Dictionary<string, string> mappedWeapons = new();
        private static Dictionary<string, string> mappedFurniture = new();
        private static Dictionary<string, string> mappedBoots = new();
        private static Dictionary<string, string> mappedPants = new();
        private static Dictionary<string, string> mappedShirts = new();
        private static Dictionary<string, string> mappedHats = new();
        public static List<string> whitelistedItemTypes = new() { "Litter", "Quest", "interactive" };
        public static List<string> whitelistedObjectIds = new() { "30", "73", "79", "94", "102", "159", "160", "163", "326", "434", "449", "460", "461", "528", "590", "682", "747", "748", "775", "801", "803", "808", "842", "858", "880", "892", "922", "923", "924", "925", "927", "928", "929", "930", "CalicoEgg", "TroutDerbyTag", "GoldCoin", "PetLicense", "SeedSpot" };
        public static List<string> whitelistedBigCraftableIds = new() { "0", "1", "2", "3", "4", "5", "6", "7", "22", "23", "26", "27", "28", "29", "31", "35", "36", "55", "56", "64", "65", "66", "67", "68", "69", "70", "72", "73", "74", "75", "76", "78", "79", "80", "81", "82", "84", "85", "86", "87", "88", "89", "94", "95", "96", "98", "99", "101", "106", "107", "111", "112", "116", "117", "118", "119", "120", "121", "122", "123", "124", "125", "128", "141", "159", "160", "164", "174", "175", "219", "221", "246", "247", "262", "263", "278", "280" };
        public static List<string> whitelistedWeapons = new() { "34", "47", "53", "66" };
        public static List<string> whitelistedFurniture = new();
        public static List<string> whitelistedBoots = new();
        public static List<string> whitelistedPants = new();
        public static List<string> whitelistedShirts = new();
        public static List<string> whitelistedHats = new() { "71", "SteelPanHat", "GoldPanHat", "IridiumPanHat" };
        public static List<string> configWhitelist = new();
        private static List<string> validItemQueries = new() { "DISH_OF_THE_DAY", "ALL_ITEMS", "RANDOM_ITEMS", "MONSTER_SLAYER_REWARDS" };
        private static List<string> flavoredItemIds = new() { "(O)340", "(O)342", "(O)344", "(O)348", "(O)350", "(O)447", "(O)812", "(O)SpecificBait", "(O)DriedFruit", "(O)DriedMushrooms", "(O)SmokedFish" };
        private static List<string> unqualifiedBookIds = new() { "PurpleBook", "SkillBook_0", "SkillBook_1", "SkillBook_2", "SkillBook_3", "SkillBook_4", "Book_Trash", "Book_Crabbing", "Book_Bombs", "Book_Roe", "Book_WildSeeds", "Book_Woodcutting", "Book_Defense", "Book_Friendship", "Book_Void", "Book_Speed", "Book_Marlon", "Book_PriceCatalogue", "Book_QueenOfSauce", "Book_Diamonds", "Book_Mystery", "Book_AnimalCatalogue", "Book_Speed2", "Book_Artifact", "Book_Horse", "Book_Grass" };
        private static List<string> gingerIslandObjectIds = new() { "69", "91", "289", "820", "821", "822", "823", "824", "825", "826", "827", "828", "829", "830", "831", "832", "833", "834", "835", "836", "837", "838", "848", "851", "852", "857", "860", "861", "862", "863", "872", "873", "886", "889", "890", "891", "896", "898", "899", "900", "901", "902", "903", "904", "905", "906", "907", "908", "909", "910", "911", "913", "915", "917", "918", "919", "920", "BlueGrassStarter" };
        private static List<string> gingerIslandBigCraftableIds = new() { "231", "254", "256", "264", "265", "275", "MiniForge" };
        private static List<string> uncookableCookingItemNames = new() { "Magic Rock Candy", "Piña Colada", "Life Elixir", "Oil of Garlic" };
        private static List<string> uncraftableCraftingItemNames = new() { "Acorn", "Maple Seed", "Pine Cone", "Energy Tonic", "Muscle Remedy", "Coffee", "Mahogany Seed", "Mushroom Tree Seed", "Fireworks (Red)", "Fireworks (Purple)", "Fireworks (Green)", "Galaxy Soul", "Horse Flute", "Mossy Seed" };
        private static List<string> craftableSeeds = new() { "Spring Seeds", "Summer Seeds", "Fall Seeds", "Winter Seeds", "Ancient Seeds", "Fiber Seeds", "Mystic Tree Seed", "Tea Sapling" };
        private static List<string> seedsWithoutType = new() { "Acorn", "Maple Seed", "Pine Cone", "Cherry Sapling", "Apricot Sapling", "Orange Sapling", "Peach Sapling", "Pomegranate Sapling", "Apple Sapling", "Mahogany Seed", "Banana Sapling", "Mango Sapling", "Mushroom Tree Seed", "Mossy Seed" };
        private static List<string> forageThatCountsAsCrops = new() { "Cactus Fruit", "Grape" };
        private static List<string> forageWithoutContextTag = new() { "Salmonberry" }; 
        private static int minSellPriceForItemWithoutValue = 1000;
        private static int maxSellPriceForItemWithoutValue = 25000;

        // Hash Values for FNV-1a Hash
        private static readonly uint FNV_OffsetBasis = 2166136261;
        private static readonly uint FNV_Prime = 16777619;

        // Harmony Patches
        public static void Apply(Harmony harmony)
        {
            // Patching Farmer.addItemToInventory
            harmony.Patch(
                original: AccessTools.Method(typeof(Farmer), "addItemToInventory", new[] { typeof(Item) }),
                prefix: new HarmonyMethod(typeof(ItemMapper), nameof(addItemToInventory_Prefix)));

            // Patching ItemGrabMenu Constructors
            harmony.Patch(
                original: AccessTools.Constructor(typeof(ItemGrabMenu), new[] { typeof(IList<Item>), typeof(bool), typeof(bool), typeof(InventoryMenu.highlightThisItem), typeof(ItemGrabMenu.behaviorOnItemSelect), typeof(string), typeof(ItemGrabMenu.behaviorOnItemSelect), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(int), typeof(Item), typeof(int), typeof(object), typeof(ItemExitBehavior), typeof(bool) }),
                prefix: new HarmonyMethod(typeof(ItemMapper), nameof(ItemGrabMenu_Prefix)));
            harmony.Patch(
                original: AccessTools.Constructor(typeof(ItemGrabMenu), new[] { typeof(IList<Item>), typeof(object) }),
                prefix: new HarmonyMethod(typeof(ItemMapper), nameof(ItemGrabMenu_Prefix)));

            // Patching ShopBuilder.GetShopStock
            harmony.Patch(
                original: AccessTools.Method(typeof(ShopBuilder), "GetShopStock", new[] { typeof(string), typeof(ShopData) }),
                prefix: new HarmonyMethod(typeof(ItemMapper), nameof(GetShopStock_Prefix)));

            // Patching CraftingRecipe.createItem
            harmony.Patch(
                original: AccessTools.Method(typeof(CraftingRecipe), "createItem"),
                postfix: new HarmonyMethod(typeof(ItemMapper), nameof(createItem_Postfix)));

            // Patching ItemQueryResolver.TryResolve
            harmony.Patch(
                original: AccessTools.Method(typeof(ItemQueryResolver), "TryResolve", new[] { typeof(string), typeof(ItemQueryContext), typeof(ItemQuerySearchMode), typeof(string), typeof(int?), typeof(bool), typeof(HashSet<string>), typeof(Action<string, string>) }),
                postfix: new HarmonyMethod(typeof(ItemMapper), nameof(TryResolve_Postfix)));

            // Patching All Debris Constructors
            foreach (var constructor in AccessTools.GetDeclaredConstructors(typeof(Debris)))
            {
                harmony.Patch(
                    original: constructor,
                    prefix: new HarmonyMethod(typeof(ItemMapper), nameof(Debris_Prefix)));
            }
        }

        // Prefix the Farmer addItemToInventory method
        private static bool addItemToInventory_Prefix(ref Item item)
        {
            if (item != null)
            {
                // Skip this item if it's the item the player is trying to buy from a shop
                if (Game1.activeClickableMenu is ShopMenu)
                {
                    ShopMenu menu = (ShopMenu)Game1.activeClickableMenu;
                    if (menu.heldItem.QualifiedItemId == item.QualifiedItemId)
                        return true;
                }

                // Skip this if its ID matches a placed item in the current debris stack
                if (placedItemDebrisIds.Contains(item.QualifiedItemId))
                {
                    placedItemDebrisIds.Remove(item.QualifiedItemId);
                    return true;
                }

                // Attempt to give mapped item
                if (IsItemMapped(item, out string mappedId))
                {
                    item = GenerateItemWithSameProperties(item, mappedId);
                }
            }

            return true;
        }

        // Prefix the ItemGrabMenu constructor
        private static bool ItemGrabMenu_Prefix(ref IList<Item> inventory, ref object context)
        {
            if (inventory == null)
                return true;

            // Handle specific contexts
            switch (context)
            {
                // Chests
                case Chest:
                    return true;
                // Museum Rewards
                case LibraryMuseum:
                    foreach (Item item in inventory)
                    {
                        item.HasBeenInInventory = true;
                    }
                    return true;
            }

            IList<Item> mappedItemList = new List<Item>(inventory);
            for (int i = 0; i < mappedItemList.Count; i++)
            {
                Item item = mappedItemList[i];
                if (item != null && IsItemMapped(item, out string mappedId))
                {
                    mappedItemList[i] = GenerateItemWithSameProperties(item, mappedId);
                    mappedItemList[i].HasBeenInInventory = true;
                }
            }
            inventory = mappedItemList;

            return true;
        }

        // Prefix the ShopBuilder GetShopStock method
        private static bool GetShopStock_Prefix(ref string shopId, ref ShopData shop)
        {
            // Return if this shop has been modified already
            if (modifiedShopIds.Contains(shopId))
                return true;

            foreach (ShopItemData item in shop.Items)
            {
                // Remap random shop IDs if necessary
                if (item.RandomItemId != null)
                    item.RandomItemId = MapRandomIdsForShop(item.RandomItemId);

                // Specific check for Willy's targeted bait
                if (shopId == "FishShop" && item.Id.StartsWith("FLAVORED_ITEM"))
                {
                    item.ItemId = "(O)SpecificBait";
                    item.RandomItemId = null;
                }

                // Verify that this is a valid item to replace
                if (IsShopItemMapped(item, out string mappedId))
                {
                    item.ItemId = mappedId;

                    // Changed ItemId into a flavored item query if necessary
                    if (flavoredItemIds.Contains(mappedId))
                    {
                        string randomFlavor = GetRandomFlavor().QualifiedItemId;
                        string flavoredItem = "";

                        switch (mappedId)
                        {
                            case "(O)340":
                                flavoredItem = "Honey";
                                break;
                            case "(O)342":
                                flavoredItem = "Pickle";
                                break;
                            case "(O)344":
                                flavoredItem = "Jelly";
                                break;
                            case "(O)348":
                                flavoredItem = "Wine";
                                break;
                            case "(O)350":
                                flavoredItem = "Juice";
                                break;
                            case "(O)447":
                                flavoredItem = "AgedRoe (O)812";
                                break;
                            case "(O)812":
                                flavoredItem = "Roe";
                                break;
                            case "(O)SpecificBait":
                                flavoredItem = "Bait";
                                break;
                            case "(O)DriedFruit":
                                flavoredItem = "DriedFruit";
                                break;
                            case "(O)DriedMushrooms":
                                flavoredItem = "DriedMushroom";
                                break;
                            case "(O)SmokedFish":
                                flavoredItem = "SmokedFish";
                                break;
                            default:
                                flavoredItem = "Wine";
                                break;
                        }

                        item.ItemId = $"FLAVORED_ITEM {flavoredItem} {randomFlavor}";
                    }

                    // Randomize item's sell price between two values (rounding to the nearest 100) if it has no sell price by default
                    if (ItemRegistry.Create(mappedId).salePrice() <= 1 && item.TradeItemId == null)
                    {
                        Random r = Utility.CreateRandom(Game1.uniqueIDForThisGame, HashString(mappedId));
                        item.Price = (int)Math.Round(r.Next(minSellPriceForItemWithoutValue, maxSellPriceForItemWithoutValue) / 1000d, 0) * 1000;
                    }
                }

            }

            modifiedShopIds.Add(shopId);
            return true;
        }

        // Helper function for GetShopStock_Prefix
        private static List<string> MapRandomIdsForShop(List<string> randomIds)
        {
            List<string> mappedRandomIds = new();
            foreach (string id in randomIds)
            {
                if (!ItemRegistry.IsQualifiedItemId(id))
                {
                    mappedRandomIds.Add(id);
                    continue;
                }
                if (IsItemMapped(ItemRegistry.Create(id), out string mappedId))
                    mappedRandomIds.Add(mappedId);
            }

            return mappedRandomIds;
        }

        // Postfix the ItemQueryResolver TryResolve method
        private static void TryResolve_Postfix(ref string query, ref ItemQueryResult[] __result)
        {
            string itemQuery = query;
            if (validItemQueries.Any(validQuery => itemQuery.StartsWith(validQuery)))
            {
                for (int i = 0; i < __result.Count(); i++)
                {
                    if (IsItemMapped((Item)__result[i].Item, out string mappedId))
                        __result[i].Item = ItemRegistry.Create(mappedId);
                }
            }
        }

        // Postfix the CraftingRecipe createItem method
        private static void createItem_Postfix(ref Item __result)
        {
            if (__result == null)
                return;

            if (IsItemMapped(__result, out string mappedId))
            {
                __result = GenerateItemWithSameProperties(__result, mappedId);
                __result.HasBeenInInventory = true;
            }
        }

        // Prefix all Debris constructors
        private static bool Debris_Prefix(object[] __args, MethodBase __originalMethod)
        {
            // Get the index of the debrisOrigin parameter
            ParameterInfo[] parameters = __originalMethod.GetParameters();
            int index = Array.FindIndex(parameters, p => p.Name == "debrisOrigin");

            // Pass the debrisOrigin vector to a variable where it can be accessed to check when a player breaks an item they placed
            if (index >= 0)
            {
                object debrisOrigin = __args[index];
                if (debrisOrigin is Vector2 debrisVector)
                {
                    float x = (float)Math.Floor(debrisVector.X / 64f);
                    float y = (float)Math.Floor(debrisVector.Y / 64f);
                    currentDebrisOrigins.Add(new Vector2() { X = x, Y = y });
                }
            }

            return true;
        }

        // Map all items to each other within their respective types
        public static void MapItems()
        {
            // (O) Items + Books
            if (Config.RandomizeObjects)
            {
                List<string> objectKeys = new();
                List<string> bookKeys = new();
                foreach (KeyValuePair<string, ObjectData> obj in Game1.objectData)
                {
                    if (!IsItemValidToRandomize(obj.Value))
                        continue;

                    if (IsItemNameWhitelisted(obj.Value.Name))
                        continue;

                    if (!Config.IncludeGingerIsland && gingerIslandObjectIds.Contains(obj.Key))
                        continue;

                    if (!whitelistedItemTypes.Contains(obj.Value.Type) && !whitelistedObjectIds.Contains(obj.Key) && !unqualifiedBookIds.Contains(obj.Key)) 
                        objectKeys.Add(obj.Key);
                    else if (unqualifiedBookIds.Contains(obj.Key))
                        bookKeys.Add(obj.Key);
                }
                MapSpecificCollection("(O)", objectKeys, mappedObjects);
                if (Config.RandomizeBooks)
                    MapSpecificCollection("(O)", bookKeys, mappedBooks);
            }

            // (BC) Items
            if (Config.RandomizeBigCraftables)
            {
                List<string> bigCraftableKeys = new();
                foreach (KeyValuePair<string, BigCraftableData> bc in Game1.bigCraftableData)
                {
                    if (IsItemNameWhitelisted(bc.Value.Name))
                        continue;

                    if (!Config.IncludeGingerIsland && gingerIslandBigCraftableIds.Contains(bc.Key))
                        continue;

                    if (!whitelistedBigCraftableIds.Contains(bc.Key))
                        bigCraftableKeys.Add(bc.Key);
                }
                MapSpecificCollection("(BC)", bigCraftableKeys, mappedBigCraftables);
            }

            // (W) Items
            if (Config.RandomizeWeapons)
            {
                List<string> weaponKeys = new();
                foreach (KeyValuePair<string, WeaponData> weapon in Game1.weaponData)
                {
                    if (IsItemNameWhitelisted(weapon.Value.Name))
                        continue;

                    if (!whitelistedWeapons.Contains(weapon.Key))
                        weaponKeys.Add(weapon.Key);
                }
                MapSpecificCollection("(W)", weaponKeys, mappedWeapons);
            }

            // (F) Items
            if (Config.RandomizeFurniture)
            {
                List<string> furnitureKeys = new();
                Dictionary<string, string> furnitureData = DataLoader.Furniture(Game1.content);
                if (furnitureData != null)
                {
                    foreach (KeyValuePair<string, string> furniture in furnitureData)
                    {
                        string[] data = furniture.Value.Split("/");
                        if (IsItemNameWhitelisted(data[0]))
                            continue;

                        if (!whitelistedFurniture.Contains(furniture.Key))
                            furnitureKeys.Add(furniture.Key);
                    }
                    MapSpecificCollection("(F)", furnitureKeys, mappedFurniture);
                }
            }

            // (B) Items
            if (Config.RandomizeBoots)
            {
                List<string> bootsKeys = new();
                Dictionary<string, string> bootsData = DataLoader.Boots(Game1.content);
                if (bootsData != null)
                {
                    foreach (KeyValuePair<string, string> boots in bootsData)
                    {
                        string[] data = boots.Value.Split("/");
                        if (IsItemNameWhitelisted(data[0]))
                            continue;

                        if (!whitelistedBoots.Contains(boots.Key))
                            bootsKeys.Add(boots.Key);
                    }
                    MapSpecificCollection("(B)", bootsKeys, mappedBoots);
                }
            }

            // (P) Items
            if (Config.RandomizePants)
            {
                List<string> pantsKeys = new();
                foreach (KeyValuePair<string, PantsData> pants in Game1.pantsData)
                {
                    if (IsItemNameWhitelisted(pants.Value.Name))
                        continue;

                    if (!whitelistedPants.Contains(pants.Key))
                        pantsKeys.Add(pants.Key);
                }
                MapSpecificCollection("(P)", pantsKeys, mappedPants);
            }

            // (S) Items
            if (Config.RandomizeShirts)
            {
                List<string> shirtKeys = new();
                foreach (KeyValuePair<string, ShirtData> shirt in Game1.shirtData)
                {
                    if (IsItemNameWhitelisted(shirt.Value.Name))
                        continue;

                    if (!whitelistedShirts.Contains(shirt.Key))
                        shirtKeys.Add(shirt.Key);
                }
                MapSpecificCollection("(S)", shirtKeys, mappedShirts);
            }

            // (H) Items
            if (Config.RandomizeHats)
            {
                List<string> hatKeys = new();
                Dictionary<string, string> hatData = DataLoader.Hats(Game1.content);
                foreach (KeyValuePair<string, string> hat in hatData)
                {
                    string[] data = hat.Value.Split("/");
                    if (IsItemNameWhitelisted(data[0]))
                        continue;

                    if (!whitelistedHats.Contains(hat.Key))
                        hatKeys.Add(hat.Key);
                }
                MapSpecificCollection("(H)", hatKeys, mappedHats);
            }
        }

        // Map Specific Item Collection
        public static void MapSpecificCollection(string itemTypePrefix, List<string> keysToMap, Dictionary<string, string> mappedCollection)
        {
            List<string> shuffledKeys = new(keysToMap);
            ShuffleList(shuffledKeys, Utility.CreateRandom(Game1.uniqueIDForThisGame));
            mappedCollection.Clear();
            for (int i = 0; i < keysToMap.Count; i++)
            {
                mappedCollection[$"{itemTypePrefix}{keysToMap[i]}"] = $"{itemTypePrefix}{shuffledKeys[i]}";
            }
        }

        // Shuffle a given list with a given seed
        public static void ShuffleList(List<string> list, Random seed)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                var k = seed.Next(i + 1);
                var value = list[k];
                list[k] = list[i];
                list[i] = value;
            }
        }

        // Creates an item with a given ID, copying the stack size and quality of an original item where possible
        public static Item GenerateItemWithSameProperties(Item original, string replacementId)
        {
            // Copy the original item's stack size & quality
            int originalStackSize = original.Stack;
            int originalQuality = original.Quality;
            Item replacement = ItemRegistry.Create(replacementId);

            // Check if it's a flavored item, and produce a randomly flavored version if necessary
            if (flavoredItemIds.Contains(replacementId))
            {
                ObjectDataDefinition objectData = ItemRegistry.GetObjectTypeDefinition();
                Item flavoredItem = ItemRegistry.Create(replacementId);
                Object randomFlavor = GetRandomFlavor();

                // Create the flavored item
                switch (replacementId)
                {
                    case "(O)340":
                        flavoredItem = objectData.CreateFlavoredHoney(randomFlavor);
                        break;
                    case "(O)342":
                        flavoredItem = objectData.CreateFlavoredPickle(randomFlavor);
                        break;
                    case "(O)344":
                        flavoredItem = objectData.CreateFlavoredJelly(randomFlavor);
                        break;
                    case "(O)348":
                        flavoredItem = objectData.CreateFlavoredWine(randomFlavor);
                        break;
                    case "(O)350":
                        flavoredItem = objectData.CreateFlavoredJuice(randomFlavor);
                        break;
                    case "(O)447":
                        flavoredItem = objectData.CreateFlavoredAgedRoe(randomFlavor);
                        break;
                    case "(O)812":
                        flavoredItem = objectData.CreateFlavoredRoe(randomFlavor);
                        break;
                    case "(O)SpecificBait":
                        flavoredItem = objectData.CreateFlavoredBait(randomFlavor);
                        break;
                    case "(O)DriedFruit":
                        flavoredItem = objectData.CreateFlavoredDriedFruit(randomFlavor);
                        break;
                    case "(O)DriedMushrooms":
                        flavoredItem = objectData.CreateFlavoredDriedMushroom(randomFlavor);
                        break;
                    case "(O)SmokedFish":
                        flavoredItem = objectData.CreateFlavoredSmokedFish(randomFlavor);
                        break;
                    default:
                        break;
                }

                replacement = flavoredItem;
            }

            // Copy the stack size and quality where possible, then return the item
            replacement.Stack = Math.Min(originalStackSize, replacement.maximumStackSize());
            replacement.Quality = originalQuality;
            replacement.FixQuality();

            return replacement;
        }

        // Get a random flavor for flavored items
        public static Object GetRandomFlavor()
        {
            string randomFlavorId = "";

            // Rings can't become flavors, so reroll the flavor ID if it's a ring
            do
            {
                randomFlavorId = mappedObjects.Keys.ToList()[Game1.random.Next(mappedObjects.Count)];
            }
            while (Game1.objectData[randomFlavorId.Substring(3)].Type == "Ring");

            // Failsafe
            if (!ItemRegistry.IsQualifiedItemId(randomFlavorId))
                randomFlavorId = "(O)90";

            return ItemRegistry.Create<Object>(randomFlavorId);
        }

        // Checks if an item is mapped and provides the Qualified ID it's mapped to if applicable
        public static bool IsItemMapped(Item originalItem, out string mappedId, bool isShopItem = false)
        {
            // Check if this item is applicable at all
            mappedId = "";
            if (originalItem == null)
                return false;

            if (originalItem.HasBeenInInventory || originalItem.IsRecipe)
                return false;

            // Check collection based on Item Type ID
            switch (originalItem.GetItemTypeId())
            {
                case "(O)":
                    if (mappedObjects.TryGetValue(originalItem.QualifiedItemId, out string objectId))
                    {
                        mappedId = objectId;
                        return true;
                    }
                    else if (mappedBooks.TryGetValue(originalItem.QualifiedItemId, out string bookId))
                    {
                        mappedId = bookId;
                        return true;
                    }
                        break;
                case "(BC)":
                    if (mappedBigCraftables.TryGetValue(originalItem.QualifiedItemId, out string bigCraftableId))
                    {
                        mappedId = bigCraftableId;
                        return true;
                    }
                    break;
                case "(W)":
                    if (mappedWeapons.TryGetValue(originalItem.QualifiedItemId, out string weaponId))
                    {
                        mappedId = weaponId;
                        return true;
                    }
                    break;
                case "(F)":
                    if (mappedFurniture.TryGetValue(originalItem.QualifiedItemId, out string furnitureId))
                    {
                        mappedId = furnitureId;
                        return true;
                    }
                    break;
                case "(B)":
                    if (mappedBoots.TryGetValue(originalItem.QualifiedItemId, out string bootsId))
                    {
                        mappedId = bootsId;
                        return true;
                    }
                    break;
                case "(P)":
                    if (mappedPants.TryGetValue(originalItem.QualifiedItemId, out string pantsId))
                    {
                        mappedId = pantsId;
                        return true;
                    }
                    break;
                case "(S)":
                    if (mappedShirts.TryGetValue(originalItem.QualifiedItemId, out string shirtId))
                    {
                        mappedId = shirtId;
                        return true;
                    }
                    break;
                case "(H)":
                    if (mappedHats.TryGetValue(originalItem.QualifiedItemId, out string hatId))
                    {
                        mappedId = hatId;
                        return true;
                    }
                    break;
                default:
                    return false;
            }

            // Fallback
            return false;
        }

        // Checks if an item in a shop is mapped and provides the Qualified ID it's mapped to
        public static bool IsShopItemMapped(ShopItemData originalShopItem, out string mappedId)
        {
            // Verifies that this item is valid to check
            mappedId = "";
            if (originalShopItem == null)
                return false;

            if (!ItemRegistry.IsQualifiedItemId(originalShopItem.ItemId) || originalShopItem.IsRecipe)
                return false;

            // Create a copy of the item to check its mapping
            Item shopItem = ItemRegistry.Create(originalShopItem.ItemId);
            if (IsItemMapped(shopItem, out string newShopItemId, true))
            {
                mappedId = newShopItemId;
                return true;
            }

            // Fallback
            return false;
        }

        // Whether to exclude this item based on config settings
        public static bool IsItemValidToRandomize(ObjectData objectData)
        {
            switch (objectData.Category)
            {
                // Uncategorized Items
                case 0:
                    // Items in the fishing collection that aren't fish
                    if (objectData.ContextTags != null && objectData.ContextTags.Contains("fish_nonfish"))
                        return Config.IncludeFish;
                    // Include Dinosaur Egg in Animal Produce
                    if (objectData.Name == "Dinosaur Egg")
                        return Config.IncludeAnimalProduce;
                    // Crafted Items
                    if (objectData.Type == "Crafting" && !uncraftableCraftingItemNames.Contains(objectData.Name))
                        return Config.IncludeCrafting;
                    break;
                // Gems & Foraged Minerals
                case -2:
                    return Config.IncludeMinerals;
                // Fish
                case -4:
                    return Config.IncludeFish;
                // Animal Produce
                case -5:
                case -6:
                case -18:
                    return Config.IncludeAnimalProduce;
                case -17:
                    if (objectData.Name == "Truffle")
                        return Config.IncludeAnimalProduce;
                    else if (objectData.Name == "Sweet Gem Berry")
                        return Config.IncludeCrops;
                    break;
                // Cooked Dishes
                case -7:
                    if (!uncookableCookingItemNames.Contains(objectData.Name))
                        return Config.IncludeCooking;
                    break;
                // Crafted Items
                case -8:
                case -24:
                // Seeds
                case -74:
                    if (craftableSeeds.Contains(objectData.Name))
                        return (Config.IncludeSeeds && Config.IncludeCrafting);
                    if (objectData.Type == "Seeds" || seedsWithoutType.Contains(objectData.Name))
                        return Config.IncludeSeeds;
                    if (!uncraftableCraftingItemNames.Contains(objectData.Name))
                        return Config.IncludeCrafting;
                    break;
                // Crops
                case -75:
                case -79:
                case -80:
                    if ((objectData.ContextTags != null && !objectData.ContextTags.Contains("forage_item") && !forageWithoutContextTag.Contains(objectData.Name)) || forageThatCountsAsCrops.Contains(objectData.Name))
                        return Config.IncludeCrops;
                    break;
                // Geode Minerals
                case -12:
                    return Config.IncludeMinerals;
                // Basic Resources
                case -15:
                case -16:
                    return Config.IncludeBasicResources;
                // Forage
                case -81:
                    // Counting sap as a basic resource rather than a forageable
                    if (objectData.Name == "Sap")
                        return Config.IncludeBasicResources;
                    break;
                default:
                    return true;
            }

            // Failsafe
            return true;
        }

        // Checks the player's custom whitelist for an item's name
        public static bool IsItemNameWhitelisted(string itemName)
        {
            // Return false if the whitelist is empty
            if (configWhitelist.Count <= 0)
                return false;

            return configWhitelist.Contains(itemName);
        }

        // Save randomized mappings to the file
        public static void SaveMappings(IModHelper helper)
        {
            helper.Data.WriteSaveData<SaveData>("ArgonMatrix.ItemRandomizer_Mappings", new SaveData
            {
                MappedObjects = mappedObjects,
                MappedBooks = mappedBooks,
                MappedBigCraftables = mappedBigCraftables,
                MappedWeapons = mappedWeapons,
                MappedFurniture = mappedFurniture,
                MappedBoots = mappedBoots,
                MappedPants = mappedPants,
                MappedShirts = mappedShirts,
                MappedHats = mappedHats,
                ConfigWhitelist = configWhitelist,
            });
        }

        // Save other data that may be needed between sessions
        public static void SaveOtherData(IModHelper helper)
        {
            // Check the items placed by the player for unnecessary entries first
            for (int i = itemsPlacedByPlayer.Count - 1; i >= 0; i--)
            {
                PlacedItemInfo info = itemsPlacedByPlayer[i];
                GameLocation location = Game1.getLocationFromName(info.LocationName);
                Object placedObject = location.getObjectAtTile((int)info.Position.X, (int)info.Position.Y);
                if (placedObject != null && placedObject.QualifiedItemId != info.QualifiedItemId)
                {
                    itemsPlacedByPlayer.RemoveAt(i);
                    continue;
                }
                if (info.IsWildTree)
                {
                    if (location.terrainFeatures.TryGetValue(info.Position, out TerrainFeature tf))
                    {
                        if (tf is Tree tree && tree.growthStage.Value > Tree.seedStage)
                        {
                            itemsPlacedByPlayer.RemoveAt(i);
                            continue;
                        }
                    }
                    else
                    {
                        itemsPlacedByPlayer.RemoveAt(i);
                    }
                }
            }

            helper.Data.WriteSaveData<SaveData>("ArgonMatrix.ItemRandomizer_OtherData", new SaveData
            {
                ItemsPlacedByPlayer = itemsPlacedByPlayer
            });
        }

        // Attempt to load randomized mapping and return a bool depending on whether it's successful or not
        public static bool LoadMappings(IModHelper helper)
        {
            var data = helper.Data.ReadSaveData<SaveData>("ArgonMatrix.ItemRandomizer_Mappings");
            if (data == null)
                return false;

            mappedObjects = data.MappedObjects;
            mappedBooks = data.MappedBooks;
            mappedBigCraftables = data.MappedBigCraftables;
            mappedWeapons = data.MappedWeapons;
            mappedFurniture = data.MappedFurniture;
            mappedBoots = data.MappedBoots;
            mappedPants = data.MappedPants;
            mappedShirts = data.MappedShirts;
            mappedHats = data.MappedHats;
            configWhitelist = data.ConfigWhitelist;

            return true;
        }

        // Load other data relevant to this session
        public static void LoadOtherData(IModHelper helper)
        {
            var data = helper.Data.ReadSaveData<SaveData>("ArgonMatrix.ItemRandomizer_OtherData");

            if (data != null && data.ItemsPlacedByPlayer is List<PlacedItemInfo>)
            {
                itemsPlacedByPlayer = data.ItemsPlacedByPlayer;
            }
            else
            {
                itemsPlacedByPlayer = new();
            }
        }

        // Clear relevant data when returning to title
        public static void CleanUp(bool clearMappingsOnly = false)
        {
            modifiedShopIds.Clear();
            modifiedAssets.Clear();
            mappedObjects.Clear();
            mappedBooks.Clear();
            mappedBigCraftables.Clear();
            mappedWeapons.Clear();
            mappedFurniture.Clear();
            mappedBoots.Clear();
            mappedPants.Clear();
            mappedShirts.Clear();
            mappedHats.Clear();
            configWhitelist.Clear();

            if (!clearMappingsOnly)
            {
                itemsPlacedByPlayer.Clear();
                currentDebrisOrigins.Clear();
                placedItemDebrisIds.Clear();
            }
        }

        // Convert a string to a hash value for randomization purposes using FNV-1a Hash algorithm
        private static uint HashString(string itemId)
        {
            uint hash = FNV_OffsetBasis;
            foreach (char c in itemId)
            {
                hash ^= c;
                hash *= FNV_Prime;
            }

            return hash;
        }

        // Generate a spoiler log
        public static void GenerateSpoilerLog(IModHelper helper, IMonitor monitor)
        {
            // Get the path to the Spoiler Logs folder
            string folderPath = Path.Combine(helper.DirectoryPath, "Spoiler Logs");

            // Get the file path for this save's spoiler log
            string filePath = Path.Combine(folderPath, $"log_{Game1.player.Name}_{Game1.uniqueIDForThisGame}.txt");

            // Exit if the log already exists
            if (File.Exists(filePath))
                return;

            try
            {
                // Create the folder if it doesn't exist
                Directory.CreateDirectory(folderPath);

                // Write the spoiler log
                List<string> lines = new()
                {
                    "ITEM RANDOMIZER SPOILER LOG",
                    $"Game Seed: {Game1.uniqueIDForThisGame}",
                    "",
                    "Original Item --> Randomized Item",
                    "---------------------------------"
                };

                // Objects
                if (Config.RandomizeObjects)
                {
                    lines.AddRange(new List<string>
                    {
                    "",
                    "-------",
                    "OBJECTS",
                    "-------"
                    });
                    foreach (KeyValuePair<string, string> mapping in mappedObjects.OrderBy(x => x.Key))
                    {
                        string originalName = ItemRegistry.GetData(mapping.Key)?.DisplayName ?? mapping.Key;
                        string mappedName = ItemRegistry.GetData(mapping.Value)?.DisplayName ?? mapping.Value;
                        lines.Add($"{originalName} (ID: {mapping.Key}) --> {mappedName} (ID: {mapping.Value})");
                    }
                }

                // Books
                if (Config.RandomizeBooks)
                {
                    lines.AddRange(new List<string>
                    {
                    "",
                    "-----",
                    "BOOKS",
                    "-----"
                    });
                    foreach (KeyValuePair<string, string> mapping in mappedBooks.OrderBy(x => x.Key))
                    {
                        string originalName = ItemRegistry.GetData(mapping.Key)?.DisplayName ?? mapping.Key;
                        string mappedName = ItemRegistry.GetData(mapping.Value)?.DisplayName ?? mapping.Value;
                        lines.Add($"{originalName} (ID: {mapping.Key}) --> {mappedName} (ID: {mapping.Value})");
                    }
                }

                // Big Craftables
                if (Config.RandomizeBigCraftables)
                {
                    lines.AddRange(new List<string>
                    {
                    "",
                    "--------------",
                    "BIG CRAFTABLES",
                    "--------------"
                    });
                    foreach (KeyValuePair<string, string> mapping in mappedBigCraftables.OrderBy(x => x.Key))
                    {
                        string originalName = ItemRegistry.GetData(mapping.Key)?.DisplayName ?? mapping.Key;
                        string mappedName = ItemRegistry.GetData(mapping.Value)?.DisplayName ?? mapping.Value;
                        lines.Add($"{originalName} (ID: {mapping.Key}) --> {mappedName} (ID: {mapping.Value})");
                    }
                }

                // Weapons
                if (Config.RandomizeWeapons)
                {
                    lines.AddRange(new List<string>
                    {
                    "",
                    "-------",
                    "WEAPONS",
                    "-------"
                    });
                    foreach (KeyValuePair<string, string> mapping in mappedWeapons.OrderBy(x => x.Key))
                    {
                        string originalName = ItemRegistry.GetData(mapping.Key)?.DisplayName ?? mapping.Key;
                        string mappedName = ItemRegistry.GetData(mapping.Value)?.DisplayName ?? mapping.Value;
                        lines.Add($"{originalName} (ID: {mapping.Key}) --> {mappedName} (ID: {mapping.Value})");
                    }
                }

                // Furniture
                if (Config.RandomizeFurniture)
                {
                    lines.AddRange(new List<string>
                    {
                    "",
                    "---------",
                    "FURNITURE",
                    "---------"
                    });
                    foreach (KeyValuePair<string, string> mapping in mappedFurniture.OrderBy(x => x.Key))
                    {
                        string originalName = ItemRegistry.GetData(mapping.Key)?.DisplayName ?? mapping.Key;
                        string mappedName = ItemRegistry.GetData(mapping.Value)?.DisplayName ?? mapping.Value;
                        lines.Add($"{originalName} (ID: {mapping.Key}) --> {mappedName} (ID: {mapping.Value})");
                    }
                }

                // Boots
                if (Config.RandomizeBoots)
                {
                    lines.AddRange(new List<string>
                    {
                    "",
                    "-----",
                    "BOOTS",
                    "-----"
                    });
                    foreach (KeyValuePair<string, string> mapping in mappedBoots.OrderBy(x => x.Key))
                    {
                        string originalName = ItemRegistry.GetData(mapping.Key)?.DisplayName ?? mapping.Key;
                        string mappedName = ItemRegistry.GetData(mapping.Value)?.DisplayName ?? mapping.Value;
                        lines.Add($"{originalName} (ID: {mapping.Key}) --> {mappedName} (ID: {mapping.Value})");
                    }
                }

                // Pants
                if (Config.RandomizePants)
                {
                    lines.AddRange(new List<string>
                    {
                    "",
                    "-----",
                    "PANTS",
                    "-----"
                    });
                    foreach (KeyValuePair<string, string> mapping in mappedPants.OrderBy(x => x.Key))
                    {
                        string originalName = ItemRegistry.GetData(mapping.Key)?.DisplayName ?? mapping.Key;
                        string mappedName = ItemRegistry.GetData(mapping.Value)?.DisplayName ?? mapping.Value;
                        lines.Add($"{originalName} (ID: {mapping.Key}) --> {mappedName} (ID: {mapping.Value})");
                    }
                }

                // Shirts
                if (Config.RandomizeShirts)
                {
                    lines.AddRange(new List<string>
                    {
                    "",
                    "------",
                    "SHIRTS",
                    "------"
                    });
                    foreach (KeyValuePair<string, string> mapping in mappedShirts.OrderBy(x => x.Key))
                    {
                        string originalName = ItemRegistry.GetData(mapping.Key)?.DisplayName ?? mapping.Key;
                        string mappedName = ItemRegistry.GetData(mapping.Value)?.DisplayName ?? mapping.Value;
                        lines.Add($"{originalName} (ID: {mapping.Key}) --> {mappedName} (ID: {mapping.Value})");
                    }
                }

                // Hats
                if (Config.RandomizeHats)
                {
                    lines.AddRange(new List<string>
                    {
                    "",
                    "----",
                    "HATS",
                    "----"
                    });
                    foreach (KeyValuePair<string, string> mapping in mappedHats.OrderBy(x => x.Key))
                    {
                        string originalName = ItemRegistry.GetData(mapping.Key)?.DisplayName ?? mapping.Key;
                        string mappedName = ItemRegistry.GetData(mapping.Value)?.DisplayName ?? mapping.Value;
                        lines.Add($"{originalName} (ID: {mapping.Key}) --> {mappedName} (ID: {mapping.Value})");
                    }
                }

                // Write the file
                File.WriteAllLines(filePath, lines);
                monitor.Log("Spoiler Log Generated Successfully", LogLevel.Debug);
            }
            catch (Exception exception)
            {
                monitor.Log($"Failed to Generate Spoiler Log: {exception}", LogLevel.Error);
            }
        }
    }
}
