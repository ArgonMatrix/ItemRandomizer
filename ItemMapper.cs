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
using System.Text.Json;
using System.Text.Json.Serialization;
using StardewValley.Network;
using StardewValley.GameData.Machines;
using StardewValley.Characters;
using Force.DeepCloner;
using static StardewValley.Menus.CharacterCustomization;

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

        // Keys for Mod Data
        private const string markRandomizedKey = "ArgonMatrix.ItemRandomizer.IsRandomized";
        private const string crystalariumOutputKey = "ArgonMatrix.ItemRandomizer.IsCrystalariumOutput";
        private const string relocatedObjectKey = "ArgonMatrix.ItemRandomizer.HasBeenRelocated";

        // Tracking Variables
        public static List<string> modifiedShopIds = new();
        public static List<string> modifiedAssets = new();
        public static List<PlacedItemInfo> itemsPlacedByPlayer = new();
        public static List<string> placedItemDebrisIds = new();

        // Randomized mappings for each category (and their reverse lookup dictionaries)
        private static Dictionary<string, string> mappedObjects = new();
        private static Dictionary<string, string> mappedBooks = new();
        private static Dictionary<string, string> mappedBigCraftables = new();
        private static Dictionary<string, string> mappedWeapons = new();
        private static Dictionary<string, string> mappedFurniture = new();
        private static Dictionary<string, string> mappedBoots = new();
        private static Dictionary<string, string> mappedPants = new();
        private static Dictionary<string, string> mappedShirts = new();
        private static Dictionary<string, string> mappedHats = new();
        private static Dictionary<string, string> reverseMappedObjects = new();
        private static Dictionary<string, string> reverseMappedBooks = new();
        private static Dictionary<string, string> reverseMappedBigCraftables = new();
        private static Dictionary<string, string> reverseMappedWeapons = new();
        private static Dictionary<string, string> reverseMappedFurniture = new();
        private static Dictionary<string, string> reverseMappedBoots = new();
        private static Dictionary<string, string> reverseMappedPants = new();
        private static Dictionary<string, string> reverseMappedShirts = new();
        private static Dictionary<string, string> reverseMappedHats = new();

        // Other data saved to the player's file
        public static Dictionary<string, RandomizerDiscovery> discoveries = new();
        public static List<string> configWhitelist = new();
        private static List<string> potentialFlavors = new();
        public static bool areBundlesRandomized = false;

        // Collections used to determine logical validity when creating the random mappings
        private static Dictionary<string, List<string>> craftingIdsWithIngredients = new();
        private static Dictionary<string, List<string>> cookingIdsWithIngredients = new();
        private static Dictionary<string, SourceRestrictions> bundleDonations = new();
        private static Dictionary<string, ItemAttributes> itemAttributes = new();
        private static HashSet<string> restrictedMuseumDonations = new();

        // Important constants
        public static int minSellPriceForItemWithoutValue = 1000;
        public static int maxSellPriceForItemWithoutValue = 25000;
        

        // Hash Values for FNV-1a Hash
        private static readonly uint FNV_OffsetBasis = 2166136261;
        private static readonly uint FNV_Prime = 16777619;

        // Harmony Patches
        public static void Apply(Harmony harmony)
        {
            MethodBase originalMethod = AccessTools.Method(typeof(Farmer), "addItemToInventoryBool", new[] { typeof(Item), typeof(bool) });
            // Patching Farmer.addItemToInventoryBool
            if (originalMethod == null)
                Monitor.Log("Could not find Farmer.addItemToInventoryBool", LogLevel.Error);
            else
            {
                harmony.Patch(
                    original: originalMethod,
                    prefix: new HarmonyMethod(typeof(ItemMapper), nameof(addItemToInventory_Prefix)));
            }

            // Patching Farmer.couldInventoryAcceptThisItem methods
            harmony.Patch(
                original: AccessTools.Method(typeof(Farmer), "couldInventoryAcceptThisItem", new[] { typeof(Item) }),
                prefix: new HarmonyMethod(typeof(ItemMapper), nameof(couldInventoryAcceptThisItem_Prefix)));
            harmony.Patch(
                original: AccessTools.Method(typeof(Farmer), "couldInventoryAcceptThisItem", new[] { typeof(string), typeof(int), typeof(int) }),
                prefix: new HarmonyMethod(typeof(ItemMapper), nameof(couldInventoryAcceptThisItemId_Prefix)));

            // Patching ItemGrabMenu Constructors
            harmony.Patch(
                original: AccessTools.Constructor(typeof(ItemGrabMenu), new[] { typeof(IList<Item>), typeof(bool), typeof(bool), typeof(InventoryMenu.highlightThisItem), typeof(ItemGrabMenu.behaviorOnItemSelect), typeof(string), typeof(ItemGrabMenu.behaviorOnItemSelect), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(int), typeof(Item), typeof(int), typeof(object), typeof(ItemExitBehavior), typeof(bool) }),
                prefix: new HarmonyMethod(typeof(ItemMapper), nameof(ItemGrabMenu_Prefix)));
            harmony.Patch(
                original: AccessTools.Constructor(typeof(ItemGrabMenu), new[] { typeof(IList<Item>), typeof(object) }),
                prefix: new HarmonyMethod(typeof(ItemMapper), nameof(ItemGrabMenu_Prefix)));

            // Patching CraftingRecipe.createItem
            harmony.Patch(
                original: AccessTools.Method(typeof(CraftingRecipe), "createItem"),
                postfix: new HarmonyMethod(typeof(ItemMapper), nameof(createItem_Postfix)));

            // Patching ItemQueryResolver.TryResolve
            harmony.Patch(
                original: AccessTools.Method(typeof(ItemQueryResolver), "TryResolve", new[] { typeof(string), typeof(ItemQueryContext), typeof(ItemQuerySearchMode), typeof(string), typeof(int?), typeof(bool), typeof(HashSet<string>), typeof(Action<string, string>) }),
                postfix: new HarmonyMethod(typeof(ItemMapper), nameof(TryResolve_Postfix)));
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
                    if (menu.heldItem?.QualifiedItemId == item.QualifiedItemId)
                    {
                        AddDiscovery(item, isShopItem: true);
                        return true;
                    }
                }

                // Skip this if its ID matches a placed item in the current debris stack
                if (placedItemDebrisIds.Contains(item.QualifiedItemId))
                {
                    placedItemDebrisIds.Remove(item.QualifiedItemId);
                    AddDiscovery(item, isPlacedItem: true);
                    return true;
                }

                // Special case for Crab Pots
                if (item.QualifiedItemId == "(O)710")
                {
                    AddDiscovery(item, isPlacedItem: true);
                    return true;
                }
                
                // Attempt to log this item as discovered
                AddDiscovery(item);
                
                // Skip this item if it's already been randomized
                if (HasBeenRandomized(item))
                    return true;
                
                // Attempt to give mapped item
                if (IsItemMapped(item, out string mappedId))
                {
                    item = GenerateItemWithSameProperties(item, mappedId);
                    MarkAsRandomized(item);
                }
            }

            return true;
        }

        // Prefix the first Farmer couldInventoryAcceptThisItem method
        private static bool couldInventoryAcceptThisItem_Prefix(ref Item item)
        {
            if (IsItemMapped(item, out string mappedId))
                item = GenerateItemWithSameProperties(item, mappedId);
            return true;
        }

        // Prefix the second Farmer couldInventoryAcceptThisItem method
        private static bool couldInventoryAcceptThisItemId_Prefix(ref string id)
        {
            if (IsItemMapped(ItemRegistry.Create(id), out string mappedId))
                id = mappedId;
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
                        MarkAsRandomized(item);
                    }
                    return true;
                // Community Center Bundles
                case JunimoNoteMenu:
                    foreach (Item item in inventory)
                    {
                        MarkAsRandomized(item);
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
                    MarkAsRandomized(mappedItemList[i]);
                }
            }
            inventory = mappedItemList;

            return true;
        }

        // Helper function for remapping shopdata
        public static List<string> MapRandomIdsForShop(List<string> randomIds)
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
            if (Filter.validItemQueries.Any(validQuery => itemQuery.StartsWith(validQuery)))
            {
                for (int i = 0; i < __result.Count(); i++)
                {
                    if (IsItemMapped((Item)__result[i].Item, out string mappedId))
                    {
                        __result[i].Item = ItemRegistry.Create(mappedId);
                        MarkAsRandomized((Item)__result[i].Item);
                    }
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
                MarkAsRandomized(__result);
            }
        }

        // Map all items to each other within their respective types
        public static void MapItems(IModHelper helper)
        {
            // Progress message
            Monitor.Log("Randomization in progress. Please wait...", LogLevel.Debug);

            // Load the current cooking/crafting data in the appropriate format
            FormatRecipeData(isCookingData: true);
            FormatRecipeData(isCookingData: false);

            // Load the relevant data for the Community Center bundles
            FormatBundleDonations();

            // Load custom item data to check against Community Center bundles
            string fileName = "Objects.json";
            string folderPath = Path.Combine(helper.DirectoryPath, "Item Data");
            string filePath = Path.Combine(folderPath, fileName);
            if (File.Exists(filePath))
            {
                try
                {
                    itemAttributes = JsonSerializer.Deserialize<Dictionary<string, ItemAttributes>>(File.ReadAllText(filePath));
                }
                catch (Exception e)
                {
                    Monitor.Log($"Could not parse data in {filePath}: {e}", LogLevel.Error);
                }
            }
            else
            {
                Monitor.Log($"Could not locate important file \"{filePath}\". Randomization may not follow logical expectations as a result.", LogLevel.Error);
            }

            // (BC) Items
            if (Config.RandomizeBigCraftables)
            {
                Dictionary<string, SourceRestrictions> bigCraftables = new();
                foreach ((string unqualifiedId, BigCraftableData data) in Game1.bigCraftableData)
                {
                    string qualifiedId = $"(BC){unqualifiedId}";
                    if (!IsItemValidFromConfig(ItemRegistry.Create(qualifiedId)))
                        continue;

                    if (IsItemNameWhitelisted(data.Name))
                        continue;

                    if (!Config.IncludeGingerIsland && Filter.gingerIslandBigCraftableIds.Contains(unqualifiedId))
                        continue;

                    if (!Filter.whitelistedBigCraftableIds.Contains(unqualifiedId))
                    {
                        bigCraftables[qualifiedId] = new();
                    }
                }
                if (MapCollection(bigCraftables))
                {
                    reverseMappedBigCraftables = ReverseDictionary(mappedBigCraftables);
                    Monitor.Log("Big Craftables successfully randomized.", LogLevel.Debug);
                }
                else
                    Monitor.Log("Could not randomize Big Craftables. Check your config settings and try again.", LogLevel.Error);
            }

            // (O) Items + Books
            if (Config.RandomizeObjects)
            {
                Dictionary<string, SourceRestrictions> objects = new();
                Dictionary<string, SourceRestrictions> books = new();
                foreach ((string unqualifiedId, ObjectData data) in Game1.objectData)
                {
                    string qualifiedId = $"(O){unqualifiedId}";
                    if (!IsItemValidFromConfig(ItemRegistry.Create(qualifiedId)))
                        continue;

                    if (IsItemNameWhitelisted(data.Name))
                        continue;

                    if (!Config.IncludeGingerIsland && Filter.gingerIslandObjectIds.Contains(unqualifiedId))
                        continue;

                    if (!Filter.whitelistedItemTypes.Contains(data.Type) && !Filter.whitelistedObjectIds.Contains(unqualifiedId) && !Filter.unqualifiedBookIds.Contains(unqualifiedId))
                    {
                        SourceRestrictions restrictions = new();

                        // Get the restrictions for a Community Center item
                        if (Config.GuaranteeCC && bundleDonations.TryGetValue(unqualifiedId, out SourceRestrictions? bundleItemRestrictions))
                            restrictions = bundleItemRestrictions;
                        // Add restrictions for reasonable resources
                        if (Config.ReasonableResources && Filter.reasonableResources.Contains(unqualifiedId))
                        {
                            restrictions.IsRestrictive = true;
                            restrictions.MaximumRarity = 1;
                        }
                        // Add restrictions for boat materials to Ginger Island
                        if (Filter.boatMaterials.Contains(unqualifiedId))
                        {
                            restrictions.IsRestrictive = true;
                            restrictions.MustComeBeforeIsland = true;
                        }
                        // Add restrictions for Dwarf Scrolls
                        if (Filter.dwarfScrolls.Contains(unqualifiedId))
                        {
                            restrictions.IsRestrictive = true;
                            restrictions.BannedMachines.AddRange(Filter.homiBigCraftables);
                        }
                        // Add restrictions for minerals & artifacts
                        Item currentObject = ItemRegistry.Create(qualifiedId);
                        if (restrictedMuseumDonations.Count < 60 && (Filter.museumCategories.Contains(currentObject.Category) || (currentObject is Object obj && obj.Type == "Arch")))
                        {
                            restrictions.IsRestrictive = true;
                            restrictions.BannedItems.AddRange(Filter.sewerObjects);
                            restrictions.BannedMachines.AddRange(Filter.sewerBigCraftables);
                        }

                        // Put the restrictions in the dictionary
                        objects[qualifiedId] = restrictions;
                    }
                    else if (Filter.unqualifiedBookIds.Contains(unqualifiedId))
                        books[qualifiedId] = new();
                }
                // Randomize objects
                if (MapCollection(objects))
                {
                    reverseMappedObjects = ReverseDictionary(mappedObjects);
                    Monitor.Log("Objects successfully randomized.", LogLevel.Debug);
                }
                else
                    Monitor.Log("Could not randomize Objects. Check your config settings and try again.", LogLevel.Error);

                if (Config.RandomizeBooks)
                {
                    if (MapCollection(books))
                    {
                        reverseMappedBooks = ReverseDictionary(mappedBooks);
                        Monitor.Log("Books successfully randomized.", LogLevel.Debug);
                    }
                    else
                        Monitor.Log("Could not randomize Books. Check your config settings and try again.", LogLevel.Error);
                }
            }

            // (W) Items
            if (Config.RandomizeWeapons)
            {
                Dictionary<string, SourceRestrictions> weapons = new();
                foreach ((string unqualifiedId, WeaponData data) in Game1.weaponData)
                {
                    string qualifiedId = $"(W){unqualifiedId}";
                    if (IsItemNameWhitelisted(data.Name))
                        continue;

                    if (!Filter.whitelistedWeapons.Contains(unqualifiedId))
                        weapons[qualifiedId] = new();
                }
                if (MapCollection(weapons))
                {
                    reverseMappedWeapons = ReverseDictionary(mappedWeapons);
                    Monitor.Log("Weapons successfully randomized.", LogLevel.Debug);
                }
                else
                    Monitor.Log("Could not randomize Weapons. Check your config settings and try again.", LogLevel.Error);
            }

            // (F) Items
            if (Config.RandomizeFurniture)
            {
                Dictionary<string, SourceRestrictions> furniture = new();
                Dictionary<string, string> furnitureData = DataLoader.Furniture(Game1.content);
                if (furnitureData != null)
                {
                    foreach ((string unqualifiedId, string rawData) in furnitureData)
                    {
                        string qualifiedId = $"(F){unqualifiedId}";
                        string[] data = rawData.Split("/");
                        if (IsItemNameWhitelisted(data[0]))
                            continue;

                        if (!Filter.whitelistedFurniture.Contains(unqualifiedId))
                            furniture[qualifiedId] = new();
                    }
                    if (MapCollection(furniture))
                    {
                        reverseMappedFurniture = ReverseDictionary(mappedFurniture);
                        Monitor.Log("Furniture successfully randomized.", LogLevel.Debug);
                    }
                    else
                        Monitor.Log("Could not randomize Furniture. Check your config settings and try again.", LogLevel.Error);
                }
            }

            // (B) Items
            if (Config.RandomizeBoots)
            {
                Dictionary<string, SourceRestrictions> boots = new();
                Dictionary<string, string> bootsData = DataLoader.Boots(Game1.content);
                if (bootsData != null)
                {
                    foreach ((string unqualifiedId, string rawData) in bootsData)
                    {
                        string qualifiedId = $"(B){unqualifiedId}";
                        string[] data = rawData.Split("/");
                        if (IsItemNameWhitelisted(data[0]))
                            continue;

                        if (!Filter.whitelistedBoots.Contains(unqualifiedId))
                            boots[qualifiedId] = new();
                    }
                    if (MapCollection(boots))
                    {
                        reverseMappedBoots = ReverseDictionary(mappedBoots);
                        Monitor.Log("Boots successfully randomized.", LogLevel.Debug);
                    }
                    else
                        Monitor.Log("Could not randomize Boots. Check your config settings and try again.", LogLevel.Error);
                }
            }

            // (P) Items
            if (Config.RandomizePants)
            {
                Dictionary<string, SourceRestrictions> pants = new();
                foreach ((string unqualifiedId, PantsData data) in Game1.pantsData)
                {
                    string qualifiedId = $"(P){unqualifiedId}";
                    if (IsItemNameWhitelisted(data.Name))
                        continue;

                    if (!Filter.whitelistedPants.Contains(unqualifiedId))
                        pants[qualifiedId] = new();
                }
                if (MapCollection(pants))
                {
                    reverseMappedPants = ReverseDictionary(mappedPants);
                    Monitor.Log("Pants successfully randomized.", LogLevel.Debug);
                }
                else
                    Monitor.Log("Could not randomize Pants. Check your config settings and try again.", LogLevel.Error);
            }

            // (S) Items
            if (Config.RandomizeShirts)
            {
                Dictionary<string, SourceRestrictions> shirts = new();
                foreach ((string unqualifiedId, ShirtData data) in Game1.shirtData)
                {
                    string qualifiedId = $"(S){unqualifiedId}";
                    if (IsItemNameWhitelisted(data.Name))
                        continue;

                    if (!Filter.whitelistedShirts.Contains(unqualifiedId))
                        shirts[qualifiedId] = new();
                }
                if (MapCollection(shirts))
                {
                    reverseMappedShirts = ReverseDictionary(mappedShirts);
                    Monitor.Log("Shirts successfully randomized.", LogLevel.Debug);
                }
                else
                    Monitor.Log("Could not randomize Shirts. Check your config settings and try again.", LogLevel.Error);
            }

            // (H) Items
            if (Config.RandomizeHats)
            {
                Dictionary<string, SourceRestrictions> hats = new();
                Dictionary<string, string> hatData = DataLoader.Hats(Game1.content);
                foreach ((string unqualifiedId, string rawData) in hatData)
                {
                    string qualifiedId = $"(H){unqualifiedId}";
                    string[] data = rawData.Split("/");
                    if (IsItemNameWhitelisted(data[0]))
                        continue;

                    if (!Filter.whitelistedHats.Contains(unqualifiedId))
                        hats[qualifiedId] = new();
                }
                if (MapCollection(hats))
                {
                    reverseMappedHats = ReverseDictionary(mappedHats);
                    Monitor.Log("Hats successfully randomized.", LogLevel.Debug);
                }
                else
                    Monitor.Log("Could not randomize Hats. Check your config settings and try again.", LogLevel.Error);
            }

            // Populate potential random flavors (excluding rings, which cannot be valid flavors)
            PopulateRandomFlavors();
        }

        // Get the cooking & crafting data in the correct format to search
        public static void FormatRecipeData(bool isCookingData)
        {
            // Clear the dictionaries to be safe
            if (isCookingData)
                cookingIdsWithIngredients.Clear();
            else
                craftingIdsWithIngredients.Clear();

            // Load the current cooking/crafting data
            Dictionary<string, string> recipeData = new();
            if (isCookingData)
                recipeData = DataLoader.CookingRecipes(Game1.content);
            else
                recipeData = DataLoader.CraftingRecipes(Game1.content);

            foreach ((string name, string data) in recipeData)
            {
                // Get the data in the correct format
                List<string> separatedData = data.Split("/").ToList();
                string unqualifiedId = separatedData[2];
                string qualifiedId = "";
                if (!isCookingData && separatedData[3] == "true")
                    qualifiedId = $"(BC){unqualifiedId}";
                else
                    qualifiedId = $"(O){unqualifiedId}";
                List<string> ingredientData = separatedData[0].Split(" ").ToList();

                if (qualifiedId.Contains(' '))
                    qualifiedId = qualifiedId.Split(" ").ToList()[0];

                // Get a list of ingredient IDs, skipping the quantity values
                List<string> ingredients = new();
                for (int i = 0; i * 2 < ingredientData.Count; i++)
                {
                    // Check if the ingredient is a negative number, indicating a category value
                    if (int.TryParse(ingredientData[i * 2], out int number) && number <= 0)
                        ingredients.Add(ingredientData[i * 2]);
                    // Otherwise qualify the ID and add it to the ingredient list
                    else
                        ingredients.Add(ItemRegistry.QualifyItemId(ingredientData[i * 2]));
                }

                // Write the data to the correct dictionary
                if (isCookingData)
                    cookingIdsWithIngredients[qualifiedId] = ingredients;
                else
                    craftingIdsWithIngredients[qualifiedId] = ingredients;
            }
        }

        // Get the data for Community Center donations in a searchable format
        public static void FormatBundleDonations()
        {
            // Clear ccItemsByBundle to be safe
            bundleDonations.Clear();

            // Determine 4 random early bundles to ensure are completable before Calico Desert
            HashSet<string> earlyBundleIds = new();
            int rngIterator = 0;
            Random r = Utility.CreateRandom(Game1.uniqueIDForThisGame, rngIterator);
            for (int i = 0; i < 4; i++)
            {
                HashSet<string> bundleCandidates = Filter.earlyBundles[i];
                while (earlyBundleIds.Count == i)
                {
                    rngIterator++;
                    r = Utility.CreateRandom(Game1.uniqueIDForThisGame, rngIterator);
                    earlyBundleIds.Add(bundleCandidates.ElementAt(r.Next(bundleCandidates.Count)));
                }
            }

            // Get the current bundle info
            var bundleData = Game1.netWorldState.Value.BundleData;
            foreach ((string bundleId, string bundleInfo) in bundleData)
            {
                // Skip invalid bundles
                if (bundleId.Contains("Vault"))
                    continue;
                string[] splitBundleInfo = bundleInfo.Split('/');
                if (splitBundleInfo.Length < 3)
                    continue;

                // Add each donation to the list with their specific restrictions
                string[] splitDonationInfo = splitBundleInfo[2].Split(' ');
                bool mustComeBeforeDesert = earlyBundleIds.Contains(bundleId);
                for (int i = 0; i + 2 < splitDonationInfo.Length; i += 3)
                {
                    string donationId = splitDonationInfo[i];
                    bool mustHaveVariableQuality = int.Parse(splitDonationInfo[i + 2]) > 0;

                    // If the donation has already been tracked, combine their requirements
                    if (bundleDonations.TryGetValue(donationId, out SourceRestrictions? donoRestrictions))
                    {
                        bundleDonations[donationId] = new()
                        {
                            IsRestrictive = true,
                            MustComeBeforeDesert = donoRestrictions.MustComeBeforeDesert || mustComeBeforeDesert,
                            MustComeBeforeIsland = true,
                            MustHaveVariableQuality = donoRestrictions.MustHaveVariableQuality || mustHaveVariableQuality
                        };
                    }
                    // Otherwise, create a new entry for this donation
                    else
                    {
                        bundleDonations[donationId] = new()
                        {
                            IsRestrictive = true,
                            MustComeBeforeDesert = mustComeBeforeDesert,
                            MustComeBeforeIsland = true,
                            MustHaveVariableQuality = mustHaveVariableQuality
                        };
                    }
                }
            }
        }

        // Populate the data for random flavors if it doesn't exist
        public static void PopulateRandomFlavors()
        {
            if (mappedObjects.Count > 0)
            {
                potentialFlavors = mappedObjects.Keys.Where(k => ItemRegistry.Create(k).Category != -96).ToList();
                if (!Config.RandomFlavors)
                {
                    string seededFlavor = potentialFlavors[Utility.CreateRandom(Game1.uniqueIDForThisGame).Next(potentialFlavors.Count)];
                    potentialFlavors = new() { seededFlavor };
                }
            }
        }

        // Attempt to map a specific item collection within the randomizer rules and return true or false depending on if it succeeded or not
        public static bool MapCollection(Dictionary<string, SourceRestrictions> idsWithRestrictions)
        {
            // If no items are passed in, return immediately
            if (idsWithRestrictions.Count == 0)
                return true;

            // Populate each item's list of banned source items
            foreach((string destination, SourceRestrictions sourceRestrictions) in idsWithRestrictions)
            {
                if (itemAttributes.TryGetValue(destination, out ItemAttributes? destAttributes))
                {
                    if (destAttributes.PrerequisiteItems != null)
                    {
                        foreach (string prereq in destAttributes.PrerequisiteItems)
                        {
                            if (idsWithRestrictions.TryGetValue(prereq, out SourceRestrictions? prereqRestrictions))
                            {
                                prereqRestrictions.IsRestrictive = true;
                                prereqRestrictions.BannedItems.Add(destination);
                            }
                        }
                    }
                }
                else if (craftingIdsWithIngredients.TryGetValue(destination, out List<string>? materials))
                {
                    foreach (string material in materials)
                    {
                        if (idsWithRestrictions.TryGetValue(material, out SourceRestrictions? materialRestrictions))
                        {
                            materialRestrictions.IsRestrictive = true;
                            materialRestrictions.BannedItems.Add(destination);
                        }
                    }
                }
                else if (cookingIdsWithIngredients.TryGetValue(destination, out List<string>? ingredients))
                {
                    foreach (string ingredient in ingredients)
                    {
                        if (idsWithRestrictions.TryGetValue(ingredient, out SourceRestrictions? ingredientRestrictions))
                        {
                            ingredientRestrictions.IsRestrictive = true;
                            ingredientRestrictions.BannedItems.Add(destination);
                        }
                    }
                }
            }

            // Populate the list of banned machines for all appropriate crafting materials
            foreach ((string craftable, List<string> materials) in craftingIdsWithIngredients)
            {
                if (!craftable.StartsWith("(BC)"))
                    continue;

                foreach (string material in materials)
                {
                    if (idsWithRestrictions.TryGetValue(material, out SourceRestrictions? matRestrictions))
                    {
                        matRestrictions.IsRestrictive = true;
                        matRestrictions.BannedMachines.Add(craftable);
                    }
                }
            }

            // Get a list of valid source items for each destination item based on their individual restrictions
            Dictionary<string, List<string>> itemsWithSources = new();
            foreach ((string destination, SourceRestrictions restrictions) in idsWithRestrictions)
            {
                itemsWithSources[destination] = new();
                foreach (string potentialSource in idsWithRestrictions.Keys)
                {
                    // If the item isn't restrictive, add the source and continue without checking
                    if (!restrictions.IsRestrictive)
                    {
                        itemsWithSources[destination].Add(potentialSource);
                        continue;
                    }

                    // Validate the potential source
                    if (!ValidateSource(potentialSource, restrictions))
                        continue;

                    // Add the item as a potential source if it passed all checks
                    itemsWithSources[destination].Add(potentialSource);
                }
            }

            // Shuffle each item's list of valid sources using deterministic RNG
            foreach (string destination in itemsWithSources.Keys)
            {
                Random r = Utility.CreateRandom(Game1.uniqueIDForThisGame, HashString(destination));
                ShuffleList(itemsWithSources[destination], r);
            }

            // Attempt to create a new mapping within the given restrictions
            Dictionary<string, string> mapAttempt = new();
            if (!AttemptMapping(itemsWithSources, idsWithRestrictions, mapAttempt))
            {
                Monitor.Log("No valid mapping could be found.", LogLevel.Error);
                return false;
            }
            else
            {
                // Validate the mapping
                Dictionary<string, string> reverseLookup = ReverseDictionary(mapAttempt);
                foreach ((string destination, SourceRestrictions restrictions) in idsWithRestrictions)
                {
                    // The mapping failed if not all items are mapped
                    if (!reverseLookup.TryGetValue(destination, out string? source))
                    {
                        Monitor.Log($"{ItemRegistry.Create(destination).Name} is not mapped.", LogLevel.Error);
                        return false;
                    }

                    // No need to check the source if there are no restrictions
                    if (!restrictions.IsRestrictive)
                        continue;

                    // Validate the source against all restrictions
                    if (!ValidateSource(source, restrictions))
                        return false;
                }

                // Update the correct collection
                Item testItem = ItemRegistry.Create(idsWithRestrictions.Keys.First());
                string itemType = testItem.TypeDefinitionId;
                switch (itemType)
                {
                    case "(O)":
                        if (testItem.HasContextTag("book_item"))
                            mappedBooks = new(mapAttempt);
                        else
                            mappedObjects = new(mapAttempt);
                        break;
                    case "(BC)":
                        mappedBigCraftables = new(mapAttempt);
                        break;
                    case "(W)":
                        mappedWeapons = new(mapAttempt);
                        break;
                    case "(F)":
                        mappedFurniture = new(mapAttempt);
                        break;
                    case "(B)":
                        mappedBoots = new(mapAttempt);
                        break;
                    case "(P)":
                        mappedPants = new(mapAttempt);
                        break;
                    case "(S)":
                        mappedShirts = new(mapAttempt);
                        break;
                    case "(H)":
                        mappedHats = new(mapAttempt);
                        break;
                    default:
                        return false;
                }
                return true;
            }
        }

        // Validate a potential source item against a set of restrictions
        private static bool ValidateSource(string candidate, SourceRestrictions restrictions, bool validateQuality = true)
        {
            // Check the ban list first
            if (restrictions.BannedItems.Contains(candidate))
                return false;

            // Check any known item attributes
            if (itemAttributes.TryGetValue(candidate, out ItemAttributes? sourceAttributes))
            {
                if (restrictions.MustComeBeforeDesert && !sourceAttributes.ObtainableBeforeDesert)
                    return false;
                if (restrictions.MustComeBeforeIsland && !sourceAttributes.ObtainableBeforeIsland)
                    return false;
                if (validateQuality && restrictions.MustHaveVariableQuality && !sourceAttributes.CanBeGoldQuality)
                    return false;
                if (restrictions.MaximumRarity < sourceAttributes.Rarity)
                    return false;
                if (sourceAttributes.PrerequisiteMachines != null)
                {
                    foreach(string machine in sourceAttributes.PrerequisiteMachines)
                    {
                        if (restrictions.BannedMachines.Contains(machine))
                            return false;
                    }
                }
            }
            // If no item attributes are known, do some cursory checks
            else
            {
                if (validateQuality && restrictions.MustHaveVariableQuality && !Filter.qualityCategories.Contains(ItemRegistry.Create(candidate).Category))
                    return false;
                if (restrictions.MaximumRarity < 5)
                    return false;
            }

            // Return true if all checks passed
            return true;
        }

        // Attempt to create a 1-to-1 mapping of items in a collection within a set of restrictions
        private static bool AttemptMapping(Dictionary<string, List<string>> itemsWithSources, Dictionary<string, SourceRestrictions> currentRestrictions, Dictionary<string, string> mapAttempt)
        {
            // Return if the mapping is complete
            if (itemsWithSources.Count == mapAttempt.Count)
                return true;

            // Get the next unmapped item with the fewest valid sources
            string destination = itemsWithSources.Where(pair => !mapAttempt.ContainsValue(pair.Key))
                                                 .OrderBy(pair => pair.Value.Count)
                                                 .First().Key;
            List<string> sourceCandidates = itemsWithSources[destination];

            foreach (string candidate in sourceCandidates)
            {
                // Match the current candidate to the destination for this attempt if it isn't already mapped
                if (mapAttempt.ContainsKey(candidate))
                    continue;
                mapAttempt[candidate] = destination;

                bool isMapValid = true;
                if (currentRestrictions.TryGetValue(destination, out SourceRestrictions? restrictions) && restrictions.IsRestrictive)
                {
                    // Get the prerequisites to check, if any
                    List<string> prereqs = new();
                    if (itemAttributes.TryGetValue(candidate, out ItemAttributes? sourceAttributes) && sourceAttributes.PrerequisiteItems != null)
                        prereqs = sourceAttributes.PrerequisiteItems.ToList();
                    else if (craftingIdsWithIngredients.TryGetValue(candidate, out List<string>? materials))
                        prereqs = materials;
                    else if (cookingIdsWithIngredients.TryGetValue(candidate, out List<string>? ingredients))
                        prereqs = ingredients;

                    // Recursively pass the destination's restrictions down to each prerequisite, unmapping if necessary
                    foreach (string prereq in prereqs)
                    {
                        if (!PassRestrictions(prereq, restrictions, currentRestrictions, itemsWithSources, mapAttempt, new()))
                        {
                            isMapValid = false;
                            break;
                        }
                    }
                }

                // If the mapping is valid, try to go deeper
                if (isMapValid && AttemptMapping(itemsWithSources, currentRestrictions, mapAttempt))
                    return true;

                // Otherwise, undo the mapping and try the next candidate
                mapAttempt.Remove(candidate);
            }

            // If all checks failed, the mapping is not possible
            return false;
        }

        // Update a given item's source restrictions with restrictions from a given destination, returning whether this results in a valid mapping or not
        private static bool PassRestrictions(string item, SourceRestrictions newRestrictions, Dictionary<string, SourceRestrictions> restrictionSet, Dictionary<string, List<string>> itemsWithSources, Dictionary<string, string> mapAttempt, HashSet<string> recursionPath)
        {
            // Skip an item that has already been processed to prevent infinite recursion
            if (!recursionPath.Add(item))
                return true;

            // Skip an item that isn't contained in the restriction set
            if (!restrictionSet.ContainsKey(item))
                return true;

            // Update the item's restrictions, respecting both sets
            if (restrictionSet.TryGetValue(item, out SourceRestrictions? oldRestrictions) && oldRestrictions.IsRestrictive)
            {
                restrictionSet[item].MustComeBeforeDesert |= newRestrictions.MustComeBeforeDesert;
                restrictionSet[item].MustComeBeforeIsland |= newRestrictions.MustComeBeforeIsland;
                restrictionSet[item].BannedItems.AddRange(newRestrictions.BannedItems);
                restrictionSet[item].BannedMachines.AddRange(newRestrictions.BannedMachines);
                restrictionSet[item].MaximumRarity = Math.Min(oldRestrictions.MaximumRarity, newRestrictions.MaximumRarity);
            }
            else
                restrictionSet[item] = newRestrictions;

            // Check if the item is already mapped and unassign the existing source if necessary
            List<string> prereqs = new();
            if (mapAttempt.ContainsValue(item))
            {
                Dictionary<string, string> reverseLookup = ReverseDictionary(mapAttempt);
                if (reverseLookup.TryGetValue(item, out string? source))
                {
                    if (!ValidateSource(source, restrictionSet[item], validateQuality: false))
                        mapAttempt.Remove(source);

                    // Also check any prerequisite machines for conflicts
                    if (itemAttributes.TryGetValue(source, out ItemAttributes? sourceAttributes) && sourceAttributes.PrerequisiteMachines != null)
                    {
                        foreach (string machine in sourceAttributes.PrerequisiteMachines)
                        {
                            if (!reverseMappedBigCraftables.TryGetValue(machine, out string? sourceBC))
                                continue;
                            // Include any crafting materials for the source Big Craftable as prerequisites to receive new restrictions
                            if (craftingIdsWithIngredients.TryGetValue(sourceBC, out List<string>? craftingMats))
                                prereqs.AddRange(craftingMats);

                            string unqualifiedBC = sourceBC.Substring(4);
                            if ((restrictionSet[item].MustComeBeforeDesert && Filter.desertBigCraftableIds.Contains(unqualifiedBC)) ||
                                (restrictionSet[item].MustComeBeforeIsland && Filter.gingerIslandBigCraftableIds.Contains(unqualifiedBC)))
                            {
                                mapAttempt.Remove(source);
                            }
                        }
                    }
                }
            }

            // Update the item's list of valid sources using the new restrictions
            if (itemsWithSources.ContainsKey(item))
            {
                for (int i = itemsWithSources[item].Count - 1; i >= 0; i--)
                {
                    if (!ValidateSource(itemsWithSources[item][i], restrictionSet[item], validateQuality: false))
                        itemsWithSources[item].RemoveAt(i);
                }

                // If this process reduces an item's potential sources to 0, it's not a valid mapping
                if (itemsWithSources[item].Count == 0)
                    return false;
            }

            // If the item has any prerequisites, recursively update the restrictions for those items as well
            if (itemAttributes.TryGetValue(item, out ItemAttributes? attributes) && attributes.PrerequisiteItems != null)
                prereqs.AddRange(attributes.PrerequisiteItems.ToList());
            else if (craftingIdsWithIngredients.TryGetValue(item, out List<string>? materials))
                prereqs.AddRange(materials);
            else if (cookingIdsWithIngredients.TryGetValue(item, out List<string>? ingredients))
                prereqs.AddRange(ingredients);
            foreach (string prereq in prereqs)
            {
                if (!PassRestrictions(prereq, newRestrictions, restrictionSet, itemsWithSources, mapAttempt, recursionPath))
                    return false;
            }

            // Return true if all went well
            return true;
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

        // Reverse a given dictionary and return a copy
        public static Dictionary<string, string> ReverseDictionary(Dictionary<string, string> originalDictionary)
        {
            Dictionary<string, string> reversedDictionary = new();
            foreach ((string originalId, string mappedId) in originalDictionary)
                reversedDictionary[mappedId] = originalId;

            return reversedDictionary;
        }
        
        // Returns the reverse item ID of a given item (what maps to the given item), or an empty string if it's not reversible
        public static string GetReverseId (Item item)
        {
            string reverseId = "";
            // Check collection based on Item Type ID
            switch (item.GetItemTypeId())
            {
                case "(O)":
                    if (reverseMappedObjects.TryGetValue(item.QualifiedItemId, out string objectId))
                        reverseId = objectId;
                    else if (reverseMappedBooks.TryGetValue(item.QualifiedItemId, out string bookId))
                        reverseId = bookId;
                    break;
                case "(BC)":
                    if (reverseMappedBigCraftables.TryGetValue(item.QualifiedItemId, out string bigCraftableId))
                        reverseId = bigCraftableId;
                    break;
                case "(W)":
                    if (reverseMappedWeapons.TryGetValue(item.QualifiedItemId, out string weaponId))
                        reverseId = weaponId;
                    break;
                case "(F)":
                    if (reverseMappedFurniture.TryGetValue(item.QualifiedItemId, out string furnitureId))
                        reverseId = furnitureId;
                    break;
                case "(B)":
                    if (reverseMappedBoots.TryGetValue(item.QualifiedItemId, out string bootsId))
                        reverseId = bootsId;
                    break;
                case "(P)":
                    if (reverseMappedPants.TryGetValue(item.QualifiedItemId, out string pantsId))
                        reverseId = pantsId;
                    break;
                case "(S)":
                    if (reverseMappedShirts.TryGetValue(item.QualifiedItemId, out string shirtId))
                        reverseId = shirtId;
                    break;
                case "(H)":
                    if (reverseMappedHats.TryGetValue(item.QualifiedItemId, out string hatId))
                        reverseId = hatId;
                    break;
            }

            return reverseId;
        }

        // Creates an item with a given ID, copying the stack size and quality of an original item where possible
        public static Item GenerateItemWithSameProperties(Item original, string replacementId)
        {
            // Copy the original item's stack size & quality
            int originalStackSize = original.Stack;
            int originalQuality = original.Quality;
            Item replacement = ItemRegistry.Create(replacementId);

            // Check if it's a flavored item, and produce a randomly flavored version if necessary
            if (Filter.flavoredItemIds.Contains(replacementId))
            {
                ObjectDataDefinition objectData = ItemRegistry.GetObjectTypeDefinition();
                Item flavoredItem = ItemRegistry.Create(replacementId);
                Object randomFlavor = GetRandomFlavor();

                // Check if the raccoon bundles are active and populate the items/flavors accordingly
                List<string> raccoonItems = new(); // These values aren't item IDs. They're the arguments used for FLAVORED_ITEM queries
                List<string> raccoonFlavors = new(); // These are item IDs
                if (Game1.netWorldState.Value.SeasonOfCurrentRacconBundle != -1)
                {
                    foreach (BundleIngredientDescription ingredient in Raccoon.GetBundle().ingredients)
                    {
                        if (ingredient.id != null)
                            raccoonItems.Add(ingredient.id);
                        if (ingredient.preservesId != null)
                            raccoonFlavors.Add(ItemRegistry.ManuallyQualifyItemId(ingredient.preservesId, "(O)"));
                    }
                }

                // Create the flavored item (accounting for the current raccoon bundle and other special cases)
                switch (replacementId)
                {
                    case "(O)340":
                        flavoredItem = objectData.CreateFlavoredHoney(randomFlavor);
                        break;
                    case "(O)342":
                        if (raccoonItems.Contains("Pickle"))
                            randomFlavor = ItemRegistry.Create<Object>(raccoonFlavors[Game1.random.Next(raccoonFlavors.Count)]);
                        flavoredItem = objectData.CreateFlavoredPickle(randomFlavor);
                        break;
                    case "(O)344":
                        if (raccoonItems.Contains("Jelly"))
                            randomFlavor = ItemRegistry.Create<Object>(raccoonFlavors[Game1.random.Next(raccoonFlavors.Count)]);
                        flavoredItem = objectData.CreateFlavoredJelly(randomFlavor);
                        break;
                    case "(O)348":
                        flavoredItem = objectData.CreateFlavoredWine(randomFlavor);
                        break;
                    case "(O)350":
                        if (raccoonItems.Contains("Juice"))
                            randomFlavor = ItemRegistry.Create<Object>(raccoonFlavors[Game1.random.Next(raccoonFlavors.Count)]);
                        // Always give Potato Juice if Pam's special order is currently active
                        flavoredItem = objectData.CreateFlavoredJuice(Game1.player.team.SpecialOrderActive("Pam") ? ItemRegistry.Create<Object>("(O)192") : randomFlavor);
                        break;
                    case "(O)447":
                        flavoredItem = objectData.CreateFlavoredAgedRoe(randomFlavor);
                        break;
                    case "(O)812":
                        // 25% chance to make Sturgeon Roe so the player isn't stuck trying to get caviar
                        flavoredItem = objectData.CreateFlavoredRoe(new Random().Next(0, 100) < 25 ? ItemRegistry.Create<Object>("(O)698") : randomFlavor);
                        break;
                    case "(O)SpecificBait":
                        flavoredItem = objectData.CreateFlavoredBait(randomFlavor);
                        break;
                    case "(O)DriedFruit":
                        if (raccoonItems.Contains("DriedFruit"))
                            randomFlavor = ItemRegistry.Create<Object>(raccoonFlavors[Game1.random.Next(raccoonFlavors.Count)]);
                        flavoredItem = objectData.CreateFlavoredDriedFruit(randomFlavor);
                        break;
                    case "(O)DriedMushrooms":
                        if (raccoonItems.Contains("DriedMushroom"))
                            randomFlavor = ItemRegistry.Create<Object>(raccoonFlavors[Game1.random.Next(raccoonFlavors.Count)]);
                        flavoredItem = objectData.CreateFlavoredDriedMushroom(randomFlavor);
                        break;
                    case "(O)SmokedFish":
                        if (raccoonItems.Contains("SmokedFish"))
                            randomFlavor = ItemRegistry.Create<Object>(raccoonFlavors[Game1.random.Next(raccoonFlavors.Count)]);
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
            // Set a failsafe value for flavor
            string randomFlavorId = "(O)80";

            // Get a random flavor
            if (potentialFlavors.Count > 0)
            {
                if (potentialFlavors.Count == 1)
                    randomFlavorId = potentialFlavors[0];
                else
                {
                    randomFlavorId = potentialFlavors[Game1.random.Next(potentialFlavors.Count)];
                }
            }

            // Return a random flavor object
            return ItemRegistry.Create<Object>(randomFlavorId);
        }

        // Checks if an item is mapped and provides the Qualified ID it's mapped to if applicable
        public static bool IsItemMapped(Item originalItem, out string mappedId, bool isShopItem = false, bool isDiscoveryCheck = false)
        {
            // Check if this item is applicable at all
            mappedId = "";
            if (originalItem == null)
                return false;
            if (originalItem.IsRecipe)
                return false;
            if (HasBeenRandomized(originalItem) && !isDiscoveryCheck)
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
        public static bool IsItemValidFromConfig(Item item)
        {
            // Objects
            if (item is Object obj && item.GetItemTypeId() == "(O)")
            {
                switch (obj.Category)
                {
                    // Uncategorized Items
                    case 0:
                        // Items in the fishing collection that aren't fish
                        if (obj.HasContextTag("fish_nonfish"))
                            return Config.IncludeFish;
                        // Include Dinosaur Egg in Animal Produce
                        if (obj.Name == "Dinosaur Egg")
                            return Config.IncludeAnimalProduce && Config.IncludeArtifacts;
                        // Crafted Items
                        if (obj.Type == "Crafting" && !Filter.uncraftableCraftingItemNames.Contains(obj.Name))
                            return Config.IncludeCrafting;
                        // Rings
                        if (obj.Type == "Ring")
                            return Config.IncludeRings;
                        // Artifacts
                        if (obj.Type == "Arch")
                            return Config.IncludeArtifacts;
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
                        if (obj.Name == "Truffle")
                            return Config.IncludeAnimalProduce;
                        else if (obj.Name == "Sweet Gem Berry")
                            return Config.IncludeCrops;
                        break;
                    // Cooked Dishes
                    case -7:
                        if (!Filter.uncookableCookingItemNames.Contains(obj.Name))
                            return Config.IncludeCooking;
                        break;
                    // Crafted Items
                    case -8:
                    case -24:
                    // Seeds
                    case -74:
                        if (Filter.craftableSeeds.Contains(obj.Name))
                            return (Config.IncludeSeeds && Config.IncludeCrafting);
                        if (obj.Type == "Seeds" || Filter.seedsWithoutType.Contains(obj.Name))
                            return Config.IncludeSeeds;
                        if (!Filter.uncraftableCraftingItemNames.Contains(obj.Name))
                            return Config.IncludeCrafting;
                        break;
                    // Crops
                    case -75:
                    case -79:
                    case -80:
                        if ((!obj.HasContextTag("forage_item") && !Filter.forageWithoutContextTag.Contains(obj.Name)) || Filter.forageThatCountsAsCrops.Contains(obj.Name))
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
                        if (obj.Name == "Sap")
                            return Config.IncludeBasicResources;
                        break;
                    // Fishing Tackle
                    case -22:
                        return Config.IncludeTackle;
                    // Monster Loot
                    case -28:
                        return Config.IncludeMonsterLoot;
                    default:
                        return true;
                }
            }

            // Other Item Types
            switch (item.GetItemTypeId())
            {
                case "(BC)":
                    string itemId = item.QualifiedItemId.Substring(4);
                    if (Filter.uncraftableMachines.Contains(itemId))
                        return Config.IncludeUncraftableMachines;
                    if (Filter.rarecrows.Contains(itemId))
                        return Config.IncludeRarecrows;
                    if (Filter.festivalBigCraftables.Contains(itemId))
                        return Config.IncludeFestivalBigCraftables;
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

        // Mark a given item as having already been randomized
        public static void MarkAsRandomized(Item item)
        {
            item.modData[markRandomizedKey] = "true";
        }

        // Check if an item has already been randomized
        public static bool HasBeenRandomized(Item item)
        {
            bool wasPreviouslyRandomized = item.modData.TryGetValue(markRandomizedKey, out string value) && value == "true";
            bool hasBeenInInventory = item.HasBeenInInventory;
            bool isCrystalariumOutput = item.modData.TryGetValue(crystalariumOutputKey, out string isMineral) && isMineral == "true";
            return wasPreviouslyRandomized || (item.HasBeenInInventory && !isCrystalariumOutput);
        }

        // Add a tag in the mod data to mark items from a crystalarium
        public static void CrystalariumPatch(IDictionary<string, MachineData> data)
        {
            if (data.TryGetValue("(BC)21", out MachineData? crystalariumData))
            {
                foreach (MachineOutputRule rule in crystalariumData.OutputRules)
                {
                    foreach (MachineItemOutput item in rule.OutputItem)
                    {
                        if (item.ModData == null)
                            item.ModData = new();
                        item.ModData[crystalariumOutputKey] = "true";
                    }
                }
            }
        }

        // Try to add an item to the discovery menu
        public static void AddDiscovery(Item item, bool isShopItem = false, bool isPlacedItem = false)
        {
            // Check if the item has a random mapping
            if (IsItemMapped(item, out string randomId, isDiscoveryCheck: true))
            {
                // Get the default data for a new discovery
                string discoveryId = item.QualifiedItemId;
                string originalDiscItemId = item.QualifiedItemId;
                string randomDiscItemId = randomId;
                string originalDiscItemName = item.DisplayName;
                string randomDiscItemName = ItemRegistry.Create(randomId).DisplayName;

                // Change to a reverse discovery if this item has already been randomized, comes from a shop, or was a placed item
                if (HasBeenRandomized(item) || isShopItem || isPlacedItem)
                {
                    discoveryId = GetReverseId(item);
                    originalDiscItemId = discoveryId;
                    randomDiscItemId = item.QualifiedItemId;
                    originalDiscItemName = ItemRegistry.Create(originalDiscItemId).DisplayName;
                    randomDiscItemName = item.DisplayName;
                }

                // Add the discovery if it doesn't exist
                if (!discoveries.ContainsKey(discoveryId))
                {
                    RandomizerDiscovery discovery = new RandomizerDiscovery { OriginalItemId = originalDiscItemId, RandomizedItemId = randomDiscItemId, OriginalItemName = originalDiscItemName, RandomItemName = randomDiscItemName };
                    discovery.OriginalItemTabIndex = RandomizerDiscovery.GetTabIndex(ItemRegistry.Create(originalDiscItemId));
                    discovery.RandomItemTabIndex = RandomizerDiscovery.GetTabIndex(ItemRegistry.Create(randomDiscItemId));
                    discoveries[discoveryId] = discovery;
                }
            }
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
                ReverseMappedObjects = reverseMappedObjects,
                ReverseMappedBooks = reverseMappedBooks,
                ReverseMappedBigCraftables = reverseMappedBigCraftables,
                ReverseMappedWeapons = reverseMappedWeapons,
                ReverseMappedFurniture = reverseMappedFurniture,
                ReverseMappedBoots = reverseMappedBoots,
                ReverseMappedPants = reverseMappedPants,
                ReverseMappedShirts = reverseMappedShirts,
                ReverseMappedHats = reverseMappedHats,
                ConfigWhitelist = configWhitelist,
                PotentialFlavors = potentialFlavors
            });
        }

        // Save other data that may be needed between sessions
        public static void SaveOtherData(IModHelper helper)
        {
            // Write the save data
            helper.Data.WriteSaveData<SaveData>("ArgonMatrix.ItemRandomizer_OtherData", new SaveData
            {
                ItemsPlacedByPlayer = itemsPlacedByPlayer,
                Discoveries = discoveries,
                AreBundlesRandomized = areBundlesRandomized
            });
        }

        // Update the player's list of placed items
        public static void UpdatePlacedItems()
        {
            for (int i = itemsPlacedByPlayer.Count - 1; i >= 0; i--)
            {
                // Get the relevant data for this placed item
                PlacedItemInfo info = itemsPlacedByPlayer[i];
                GameLocation location = Game1.getLocationFromName(info.LocationName);
                Object placedObject = location.getObjectAtTile((int)info.Position.X, (int)info.Position.Y);

                // If the placed object exists but has changed ID, upate the ID
                if (placedObject != null && placedObject.QualifiedItemId != info.QualifiedItemId)
                {
                    Monitor.Log($"{placedObject.QualifiedItemId}", LogLevel.Debug);
                    itemsPlacedByPlayer[i].QualifiedItemId = placedObject.QualifiedItemId;
                    continue;
                }

                // If the placed object no longer exists in this location...
                if (placedObject == null && !location.terrainFeatures.TryGetValue(info.Position, out TerrainFeature feature))
                {
                    // Check the location's object list for a match
                    bool wasRelocated = false;
                    foreach ((Vector2 localObjectPosition, Object localObject) in location.objects.Pairs)
                    {
                        if (localObject.QualifiedItemId == info.QualifiedItemId && !localObject.modData.TryGetValue(relocatedObjectKey, out string value))
                        {
                            itemsPlacedByPlayer[i].Position = localObjectPosition;
                            localObject.modData[relocatedObjectKey] = "true";
                            wasRelocated = true;
                            break;
                        }
                    }

                    // Remove the placed object if it wasn't relocated
                    if (!wasRelocated)
                    {
                        itemsPlacedByPlayer.RemoveAt(i);
                        continue;
                    }
                }

                // If the object is a wild tree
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
            reverseMappedObjects = data.ReverseMappedObjects.Count == mappedObjects.Count ? data.ReverseMappedObjects : ReverseDictionary(mappedObjects);
            reverseMappedBooks = data.ReverseMappedBooks.Count == mappedBooks.Count ? data.ReverseMappedBooks : ReverseDictionary(mappedBooks);
            reverseMappedBigCraftables = data.ReverseMappedBigCraftables.Count == mappedBigCraftables.Count ? data.ReverseMappedBigCraftables : ReverseDictionary(mappedBigCraftables);
            reverseMappedWeapons = data.ReverseMappedWeapons.Count == mappedWeapons.Count ? data.ReverseMappedWeapons : ReverseDictionary(mappedWeapons);
            reverseMappedFurniture = data.ReverseMappedFurniture.Count == mappedFurniture.Count ? data.ReverseMappedFurniture : ReverseDictionary(mappedFurniture);
            reverseMappedBoots = data.ReverseMappedBoots.Count == mappedBoots.Count ? data.ReverseMappedBoots : ReverseDictionary(mappedBoots);
            reverseMappedPants = data.ReverseMappedPants.Count == mappedPants.Count ? data.ReverseMappedPants : ReverseDictionary(mappedPants);
            reverseMappedShirts = data.ReverseMappedShirts.Count == mappedShirts.Count ? data.ReverseMappedShirts : ReverseDictionary(mappedShirts);
            reverseMappedHats = data.ReverseMappedHats.Count == mappedHats.Count ? data.ReverseMappedHats : ReverseDictionary(mappedHats);
            configWhitelist = data.ConfigWhitelist;
            potentialFlavors = data.PotentialFlavors;
            if (potentialFlavors.Count == 0)
                PopulateRandomFlavors();

            return true;
        }

        // Load other data relevant to this session
        public static void LoadOtherData(IModHelper helper)
        {
            var data = helper.Data.ReadSaveData<SaveData>("ArgonMatrix.ItemRandomizer_OtherData");

            if (data != null)
            {
                itemsPlacedByPlayer = data.ItemsPlacedByPlayer is not null ? data.ItemsPlacedByPlayer : new();
                discoveries = data.Discoveries is not null ? data.Discoveries : new();
                areBundlesRandomized = data.AreBundlesRandomized;
            }
            else
            {
                itemsPlacedByPlayer = new();
                discoveries = new();
                areBundlesRandomized = false;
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
            reverseMappedObjects.Clear();
            reverseMappedBooks.Clear();
            reverseMappedBigCraftables.Clear();
            reverseMappedWeapons.Clear();
            reverseMappedFurniture.Clear();
            reverseMappedBoots.Clear();
            reverseMappedPants.Clear();
            reverseMappedShirts.Clear();
            reverseMappedHats.Clear();
            potentialFlavors.Clear();
            discoveries.Clear();

            if (!clearMappingsOnly)
            {
                itemsPlacedByPlayer.Clear();
                placedItemDebrisIds.Clear();
                configWhitelist.Clear();
                areBundlesRandomized = false;
            }
        }

        // Convert a string to a hash value for randomization purposes using FNV-1a Hash algorithm
        public static uint HashString(string itemId)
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
