using System;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using HarmonyLib;
using StardewValley.GameData.Museum;
using Object = StardewValley.Object;
using StardewValley.TerrainFeatures;
using StardewValley.Extensions;
using Microsoft.Xna.Framework.Input;
using StardewValley.GameData.Bundles;
using StardewValley.GameData.Shops;
using StardewValley.Menus;
using StardewValley.GameData.Machines;

namespace ItemRandomizer
{
    // Save Data
    internal sealed class SaveData
    {
        public Dictionary<string, string> MappedObjects { get; set; } = new();
        public Dictionary<string, string> MappedBooks { get; set; } = new();
        public Dictionary<string, string> MappedBigCraftables { get; set; } = new();
        public Dictionary<string, string> MappedWeapons { get; set; } = new();
        public Dictionary<string, string> MappedFurniture { get; set; } = new();
        public Dictionary<string, string> MappedBoots { get; set; } = new();
        public Dictionary<string, string> MappedPants { get; set; } = new();
        public Dictionary<string, string> MappedShirts { get; set; } = new();
        public Dictionary<string, string> MappedHats { get; set; } = new();
        public Dictionary<string, string> ReverseMappedObjects { get; set; } = new();
        public Dictionary<string, string> ReverseMappedBooks { get; set; } = new();
        public Dictionary<string, string> ReverseMappedBigCraftables { get; set; } = new();
        public Dictionary<string, string> ReverseMappedWeapons { get; set; } = new();
        public Dictionary<string, string> ReverseMappedFurniture { get; set; } = new();
        public Dictionary<string, string> ReverseMappedBoots { get; set; } = new();
        public Dictionary<string, string> ReverseMappedPants { get; set; } = new();
        public Dictionary<string, string> ReverseMappedShirts { get; set; } = new();
        public Dictionary<string, string> ReverseMappedHats { get; set; } = new();
        public List<string> ConfigWhitelist { get; set; } = new();
        public List<string> PotentialFlavors { get; set; } = new();
        public List<PlacedItemInfo> ItemsPlacedByPlayer { get; set; } = new();
        public Dictionary<string, RandomizerDiscovery> Discoveries { get; set; } = new();
        public bool AreBundlesRandomized { get; set; } = false;
    }

    // Information to identify what kind of item has been placed and where
    internal sealed class PlacedItemInfo
    {
        public string? LocationName { get; set; }
        public Vector2 Position { get; set; }
        public string? QualifiedItemId { get; set; }
        public bool IsTerrainFeature { get; set; } = false;
        public bool IsWildTree { get; set; } = false;
    }

    /// <summary>The mod entry point.</summary>
    internal sealed class ModEntry : Mod
    {
        // Load config
        internal ModConfig Config;

        // Debug
        internal KeybindList debugKey = KeybindList.Parse("Q");
        internal bool enableDebug = false;

        /*********
        ** Public methods
        *********/
        /// <summary>The mod entry point, called after the mod is first loaded.</summary>
        /// <param name="helper">Provides simplified APIs for writing mods.</param>
        public override void Entry(IModHelper helper)
        {
            // Debug
            ItemMapper.InitializeDebug(this.Monitor);

            // Config
            Config = helper.ReadConfig<ModConfig>();
            ItemMapper.InitializeConfig(Config);

            // Game logic
            helper.Events.GameLoop.SaveCreating += OnSaveCreating;
            helper.Events.GameLoop.ReturnedToTitle += OnReturnToTitle;
            helper.Events.GameLoop.GameLaunched += OnGameLaunched;
            helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
            helper.Events.GameLoop.Saving += OnSaving;
            helper.Events.GameLoop.DayStarted += OnDayStarted;

            // Replacing/editing assets
            helper.Events.Content.AssetRequested += OnAssetRequested;

            // Player changes
            helper.Events.Player.InventoryChanged += OnInventoryChanged;

            // World changes
            helper.Events.World.ObjectListChanged += OnObjectListChanged;
            helper.Events.World.TerrainFeatureListChanged += OnTerrainFeatureListChanged;
            helper.Events.World.DebrisListChanged += OnDebrisListChanged;

            // Input
            helper.Events.Input.ButtonPressed += OnButtonPressed;

            // Harmony
            var harmony = new Harmony(this.ModManifest.UniqueID);
            ItemMapper.Apply(harmony);
        }

        /*********
        ** Private methods
        *********/

        // On button pressed
        private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
        {
            // Exit if no file is loaded
            if (!Context.IsWorldReady)
                return;

            // Item Discovery Menu
            if (e.Button == Config.DiscoveryMenuKey)
            {
                // Close the menu if it's open
                if (Game1.activeClickableMenu is DiscoveryMenu)
                {
                    Game1.activeClickableMenu.exitThisMenu();
                    return;
                }

                // Return if a different menu is already open
                if (Game1.activeClickableMenu != null)
                    return;

                // Open the menu
                Game1.activeClickableMenu = new DiscoveryMenu(this.Helper);
            }
        }

        // Initialize
        private void OnSaveCreating(object? sender, SaveCreatingEventArgs e)
        {
            Randomize();

            // Add starting chests if necessary
            if (Config.StartingChests > 0)
            {
                Item chests = ItemRegistry.Create("(BC)130", Config.StartingChests);
                chests.HasBeenInInventory = true;
                if (!Game1.player.addItemToInventoryBool(chests))
                    Monitor.Log("Could not add starting chests to inventory.", LogLevel.Error);
            }
        }

        // Load randomized mappings & generate a spoiler log if needed
        private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
        {
            if (!ItemMapper.LoadMappings(this.Helper) || Config.ReRandomizeOnLoad)
                Randomize();

            if (Config.GenerateSpoilerLog)
                ItemMapper.GenerateSpoilerLog(this.Helper, this.Monitor);

            ItemMapper.LoadOtherData(this.Helper);

            // Reload shop item data for this save
            Helper.GameContent.InvalidateCache("Data/Shops");

            // Randomize the Community Center bundles
            if (!ItemMapper.areBundlesRandomized)
            {
                var allBundleData = Game1.netWorldState.Value.BundleData;
                foreach ((string bundleId, string bundleData) in allBundleData)
                {
                    // Get the bundle reward as an item ID
                    string[] splitBundleData = bundleData.Split('/');
                    if (splitBundleData.Length < 2 || String.IsNullOrWhiteSpace(splitBundleData[1]))
                        continue;
                    string[] rewardData = splitBundleData[1].Split(' ');
                    string rewardType = "(O)";
                    switch (rewardData[0])
                    {
                        case "BO":
                            rewardType = "(BC)";
                            break;
                        case "F":
                            rewardType = "(F)";
                            break;
                        case "H":
                            rewardType = "(H)";
                            break;
                        case "C":
                            rewardType = ItemRegistry.Create(rewardData[1]).GetItemTypeId();
                            break;
                        default:
                            break;
                    }
                    string rewardId = $"{rewardType}{rewardData[1]}";

                    // Check for a valid mapping
                    if (ItemMapper.IsItemMapped(ItemRegistry.Create(rewardId), out string mappedRewardId))
                    {
                        // Rebuild the bundle data in the correct format with the remapped ID
                        Item mappedRewardItem = ItemRegistry.Create(mappedRewardId);
                        string mappedRewardType = "O";
                        switch (mappedRewardItem.GetItemTypeId())
                        {
                            case "(BC)":
                                mappedRewardType = "BO";
                                break;
                            case "(F)":
                                mappedRewardType = "F";
                                break;
                            case "(H)":
                                mappedRewardType = "H";
                                break;
                            case "(S)":
                            case "(P)":
                                mappedRewardType = "C";
                                break;
                            default:
                                if (mappedRewardItem is Object mappedObject && mappedObject.Type == "Ring")
                                    mappedRewardType = "R";
                                break;
                        }
                        string mappedIdSubstring = mappedRewardId.Substring(mappedRewardId.IndexOf(')') + 1);
                        string mappedRewardString = $"{mappedRewardType} {mappedIdSubstring} {rewardData[2]}";
                        string mappedBundleData = splitBundleData[0];
                        for (int i = 1; i < splitBundleData.Length; i++)
                        {
                            if (i == 1)
                                mappedBundleData += $"/{mappedRewardString}";
                            else
                                mappedBundleData += $"/{splitBundleData[i]}";
                        }

                        // Replace the original bundle data
                        allBundleData[bundleId] = mappedBundleData;
                    }
                }

                // Mark bundles as randomized
                ItemMapper.areBundlesRandomized = true;
            }
        }

        // Clean up when exiting to title
        private void OnReturnToTitle(object? sender, ReturnedToTitleEventArgs e)
        {
            ItemMapper.CleanUp();
        }

        // Save certain data between sessions
        private void OnSaving(object? sender, SavingEventArgs e)
        {
            ItemMapper.SaveOtherData(this.Helper);
        }

        // Update the list of player-placed items at the start of the day
        private void OnDayStarted(object? sender, DayStartedEventArgs e)
        {
            ItemMapper.UpdatePlacedItems();
        }

        // Edit/replace assets
        private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            // Edit Museum Rewards
            if (e.NameWithoutLocale.IsEquivalentTo("Data/MuseumRewards") && !ItemMapper.modifiedAssets.Contains("Data/MuseumRewards"))
            {
                e.Edit(asset =>
                {
                    var data = asset.AsDictionary<string, MuseumRewards>().Data;
                    foreach ((string rewardId, MuseumRewards rewardData) in data)
                    {
                        // Skip rewards that are null or recipes
                        if (rewardData.RewardItemId == null || rewardData.RewardItemIsRecipe)
                            continue;

                        // Remap rewards when necessary
                        if (ItemMapper.IsItemMapped(ItemRegistry.Create(rewardData.RewardItemId), out string mappedId))
                            rewardData.RewardItemId = mappedId;
                    }

                    ItemMapper.modifiedAssets.Add("Data/MuseumRewards");
                });
            }

            // Edit Shop Data
            if (e.NameWithoutLocale.IsEquivalentTo("Data/Shops"))
            {
                e.Edit(asset =>
                {
                    var data = asset.AsDictionary<string, ShopData>().Data;
                    foreach ((string shopId, ShopData shopData) in data)
                    {
                        foreach(ShopItemData item in shopData.Items)
                        {
                            // Remap random shop IDs if necessary
                            if (item.RandomItemId != null)
                                item.RandomItemId = ItemMapper.MapRandomIdsForShop(item.RandomItemId);

                            // Specific check for Willy's targeted bait
                            if (shopId == "FishShop" && item.Id.StartsWith("FLAVORED_ITEM"))
                            {
                                item.ItemId = "(O)SpecificBait";
                                item.RandomItemId = null;
                            }

                            // Verify that this is a valid item to replace
                            if (ItemMapper.IsShopItemMapped(item, out string mappedId))
                            {
                                item.ItemId = mappedId;

                                // Changed ItemId into a flavored item query if necessary
                                if (Filter.flavoredItemIds.Contains(mappedId))
                                {
                                    string randomFlavor = ItemMapper.GetRandomFlavor().QualifiedItemId;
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
                                    Random r = Utility.CreateRandom(Game1.uniqueIDForThisGame, ItemMapper.HashString(mappedId));
                                    item.Price = (int)Math.Round(r.Next(ItemMapper.minSellPriceForItemWithoutValue, ItemMapper.maxSellPriceForItemWithoutValue) / 1000d, 0) * 1000;
                                    if (shopData.Currency != 0)
                                        item.Price = Math.Clamp(item.Price, ItemMapper.minSellPriceForItemWithoutValue, 9999);
                                }
                            }
                        }
                    }
                });
            }

            // Edit Machine Data
            if (e.NameWithoutLocale.IsEquivalentTo("Data/Machines"))
            {
                e.Edit(asset =>
                {
                    var data = asset.AsDictionary<string, MachineData>().Data;
                    ItemMapper.CrystalariumPatch(data);
                });
            }
        }

        // On inventory changed
        private void OnInventoryChanged(object? sender, InventoryChangedEventArgs e)
        {
            // Check if the item came from a shop
            if (e.Added.Count() > 0 && Game1.activeClickableMenu != null && Game1.activeClickableMenu is ShopMenu shopMenu)
            {
                foreach(Item itemAdded in e.Added)
                {
                    if (itemAdded == null)
                        continue;
                    foreach (ShopItemData shopItem in shopMenu.ShopData.Items)
                    {
                        if (shopItem == null)
                            continue;
                        if (itemAdded.QualifiedItemId == shopItem.ItemId || (shopItem.RandomItemId != null && shopItem.RandomItemId.Contains(itemAdded.QualifiedItemId)))
                        {
                            ItemMapper.AddDiscovery(itemAdded, isShopItem: true);
                            break;
                        }
                    }
                }
            }
        }

        // Handle when objects are added by the player
        private void OnObjectListChanged(object? sender, ObjectListChangedEventArgs e)
        {
            // Skip if the object being added isn't in the same location as the player
            if (!e.IsCurrentLocation)
                return;

            // Items added
            foreach ((Vector2 coord, Object obj) in e.Added)
            {
                // Skip if this item is whitelisted
                if (Filter.whitelistedBigCraftableIds.Contains(obj.ItemId) || Filter.whitelistedObjectIds.Contains(obj.ItemId) || Filter.whitelistedItemTypes.Contains(obj.Type))
                    continue;

                // Add item to list of items placed by player if it's valid
                PlacedItemInfo info = new() { LocationName = e.Location.NameOrUniqueName, Position = coord, QualifiedItemId = obj.QualifiedItemId };
                if (obj.HasTypeBigCraftable() || obj.Type == "Crafting")
                {
                    ItemMapper.itemsPlacedByPlayer.Add(info);
                }
            }
        }

        // Handle when flooring, trees, or fruit trees are added by the player
        private void OnTerrainFeatureListChanged(object? sender, TerrainFeatureListChangedEventArgs e)
        {
            // Skip if the terrain feature being added isn't in the same location as the player
            if (!e.IsCurrentLocation)
                return;

            // Skip checking if the new terrain features include things the player can't place
            foreach ((Vector2 coord, TerrainFeature tf) in e.Added)
            {
                if (tf is Grass || tf is HoeDirt || (tf is LargeTerrainFeature && tf is not Bush) || tf is ResourceClump)
                    return;
            }

            // When the player adds an item
            foreach((Vector2 coord, TerrainFeature tf) in e.Added)
            {
                PlacedItemInfo info = new() { LocationName = e.Location.NameOrUniqueName, Position = coord, IsTerrainFeature = true };
                // Flooring
                if (tf is Flooring flooring)
                {
                    switch (flooring.whichFloor.ToString())
                    {
                        // Wood Floor
                        case Flooring.wood:
                            info.QualifiedItemId = "(O)328";
                            break;
                        // Stone Floor
                        case Flooring.stone:
                            info.QualifiedItemId = "(O)329";
                            break;
                        // Weathered Floor
                        case Flooring.ghost:
                            info.QualifiedItemId = "(O)331";
                            break;
                        // Crystal Floor
                        case Flooring.iceTile:
                            info.QualifiedItemId = "(O)333";
                            break;
                        // Straw Floor
                        case Flooring.straw:
                            info.QualifiedItemId = "(O)401";
                            break;
                        // Gravel Path
                        case Flooring.gravel:
                            info.QualifiedItemId = "(O)407";
                            break;
                        // Wood Path
                        case Flooring.boardwalk:
                            info.QualifiedItemId = "(O)405";
                            break;
                        // Crystal Path
                        case Flooring.colored_cobblestone:
                            info.QualifiedItemId = "(O)409";
                            break;
                        // Cobblestone Path
                        case Flooring.cobblestone:
                            info.QualifiedItemId = "(O)411";
                            break;
                        // Stepping Stone Path
                        case Flooring.steppingStone:
                            info.QualifiedItemId = "(O)415";
                            break;
                        // Brick Floor
                        case Flooring.brick:
                            info.QualifiedItemId = "(O)293";
                            break;
                        // Rustic Plank Floor
                        case Flooring.plankFlooring:
                            info.QualifiedItemId = "(O)840";
                            break;
                        // Stone Walkway Floor
                        case Flooring.townFlooring:
                            info.QualifiedItemId = "(O)841";
                            break;
                        default:
                            break;
                    }
                }
                // Trees
                else if (tf is Tree tree)
                {
                    info.IsWildTree = true;
                    switch (tree.treeType.ToString())
                    {
                        // Acorn
                        case Tree.bushyTree:
                            info.QualifiedItemId = "(O)309";
                            break;
                        // Maple Seed
                        case Tree.leafyTree:
                            info.QualifiedItemId = "(O)310";
                            break;
                        // Pine Cone
                        case Tree.pineTree:
                            info.QualifiedItemId = "(O)311";
                            break;
                        // Mushroom Tree Seed
                        case Tree.mushroomTree:
                            info.QualifiedItemId = "(O)891";
                            break;
                        // Mahogany Seed
                        case Tree.mahoganyTree:
                            info.QualifiedItemId = "(O)292";
                            break;
                        // Mystic Tree Seed
                        case Tree.mysticTree:
                            info.QualifiedItemId = "(O)MysticTreeSeed";
                            break;
                        // Mossy Seed
                        case Tree.greenRainTreeFern:
                        case Tree.greenRainTreeBushy:
                        case Tree.greenRainTreeLeafy:
                            info.QualifiedItemId = "(O)MossySeed";
                            break;
                        default:
                            break;
                    }
                }
                // Fruit Trees
                else if (tf is FruitTree fruitTree)
                {
                    info.QualifiedItemId = ItemRegistry.QualifyItemId(fruitTree.treeId.ToString());
                }
                // Tea Saplings
                else if(tf is Bush bush && bush.size.Value == Bush.greenTeaBush)
                {
                    info.QualifiedItemId = "(O)251";
                }

                // Add info to list of items placed by the player if necessary
                if (!String.IsNullOrEmpty(info.QualifiedItemId))
                {
                    ItemMapper.itemsPlacedByPlayer.Add(info);
                }
            }
        }

        // Check debris for items placed by the player
        private void OnDebrisListChanged(object? sender, DebrisListChangedEventArgs e)
        {
            foreach (Debris debris in e.Added)
            {
                if (debris != null)
                {
                    if (!String.IsNullOrWhiteSpace(debris.itemId.Value))
                    {
                        for (int i = ItemMapper.itemsPlacedByPlayer.Count - 1; i >= 0; i--)
                        {
                            PlacedItemInfo info = ItemMapper.itemsPlacedByPlayer[i];
                            string debrisId = ItemRegistry.QualifyItemId(debris.itemId.Value);
                            if (info.LocationName != e.Location.NameOrUniqueName || info.QualifiedItemId != debrisId)
                                continue;

                            if ((!info.IsTerrainFeature && !e.Location.Objects.TryGetValue(info.Position, out Object obj)) || (info.IsTerrainFeature && !e.Location.terrainFeatures.TryGetValue(info.Position, out TerrainFeature tf)))
                            {
                                ItemMapper.placedItemDebrisIds.Add(debrisId);
                                ItemMapper.itemsPlacedByPlayer.RemoveAt(i);
                            }
                        }
                    }
                }
            }
        }

        // Randomize all valid items
        private void Randomize()
        {
            ItemMapper.InitializeConfig(Config);
            ItemMapper.LoadConfigWhitelist();
            ItemMapper.CleanUp(clearMappingsOnly: true);
            ItemMapper.MapItems(this.Helper);
            ItemMapper.SaveMappings(this.Helper);
        }

        // Generic Mod Config Menu
        private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
        {
            // Get API
            var configMenu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
            if (configMenu is null)
                return;

            // Register Mod
            configMenu.Register(
                mod: this.ModManifest,
                reset: () => this.Config = new ModConfig(),
                save: () => this.Helper.WriteConfig(this.Config)
                );

            // First Page
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "Basic Randomization Options"
                );
            configMenu.AddParagraph(
                mod: this.ModManifest,
                text: () => "Decide which kinds of items to randomize! Each category only randomizes within itself (e.g. Objects can't randomize into Big Craftables)."
                );

            // Object Randomization
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Randomize Objects",
                tooltip: () => "Includes most \"basic\" items in the game like crops, minerals, fish, rings, and more. Doesn't include unobtainable items or items that can normally be obtained only once or only after Perfection, like legendary fish and golden eggs.",
                getValue: () => this.Config.RandomizeObjects,
                setValue: value => this.Config.RandomizeObjects = value
                );

            // Book Randomization
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Randomize Books",
                tooltip: () => "Includes all power books and skill books.",
                getValue: () => this.Config.RandomizeBooks,
                setValue: value => this.Config.RandomizeBooks = value
                );

            // Big Craftable Randomization
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Randomize Big Craftables",
                tooltip: () => "Includes items that can be placed like machines, rarecrows, and chests. Doesn't include unobtainable items or items that can normally be obtained only once, like the Statue of Perfection.",
                getValue: () => this.Config.RandomizeBigCraftables,
                setValue: value => this.Config.RandomizeBigCraftables = value
                );

            // Weapon Randomization
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Randomize Weapons",
                tooltip: () => "Includes all swords, daggers, clubs, and slingshots. Does not include scythes.",
                getValue: () => this.Config.RandomizeWeapons,
                setValue: value => this.Config.RandomizeWeapons = value
                );

            // Furniture Randomization
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Randomize Furniture",
                tooltip: () => "Includes all furniture like chairs, beds, dressers, and tables.",
                getValue: () => this.Config.RandomizeFurniture,
                setValue: value => this.Config.RandomizeFurniture = value
                );

            // Boots Randomization
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Randomize Footwear",
                tooltip: () => "Includes all items that can be worn on your feet.",
                getValue: () => this.Config.RandomizeBoots,
                setValue: value => this.Config.RandomizeBoots = value
                );

            // Pants Randomization
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Randomize Pants",
                tooltip: () => "Includes all items that can be worn on your legs.",
                getValue: () => this.Config.RandomizePants,
                setValue: value => this.Config.RandomizePants = value
                );

            // Shirt Randomization
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Randomize Shirts",
                tooltip: () => "Includes all items that can be worn on your torso.",
                getValue: () => this.Config.RandomizeShirts,
                setValue: value => this.Config.RandomizeShirts = value
                );

            // Hat Randomization
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Randomize Hats",
                tooltip: () => "Includes all items that can be worn on your head. Does not include pans.",
                getValue: () => this.Config.RandomizeHats,
                setValue: value => this.Config.RandomizeHats = value
                );

            // Next Section
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "Special Rules"
                );
            configMenu.AddParagraph(
                mod: this.ModManifest,
                text: () => "Rules that affect the randomization process in unique ways, allowing you to balance the experience to your liking."
                );

            // Include Ginger Island
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Include Ginger Island",
                tooltip: () => "Include all items normally only obtainable after reaching Ginger Island, including some Big Craftables like ostrich incubators and deconstructors.",
                getValue: () => this.Config.IncludeGingerIsland,
                setValue: value => this.Config.IncludeGingerIsland = value
                );
            
            // Guarantee Community Center
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Guarantee CC",
                tooltip: () => "If checked, the randomizer will ensure all items required for the Community Center are accessible before Community Center completion. It will also ensure valid sources for any donations that require a certain level of quality, such as in the Quality Crops Bundle.",
                getValue: () => this.Config.GuaranteeCC,
                setValue: value => this.Config.GuaranteeCC = value
                );

            // Reasonable Resources
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Reasonable Resources",
                tooltip: () => "If checked, ensures that items required in large quantities for building & crafting (wood, stone, etc.) can be reasonably obtained and will not be mapped to anything too rare or difficult to acquire.",
                getValue: () => this.Config.ReasonableResources,
                setValue: value => this.Config.ReasonableResources = value
                );

            // Randomize Flavors
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Randomize Every Flavor",
                tooltip: () => "For flavored items, randomize the flavor every time the item is found. If disabled, each flavored item will have the same flavor whenever it's found.",
                getValue: () => this.Config.RandomFlavors,
                setValue: value => this.Config.RandomFlavors = value
                );
            configMenu.AddParagraph(
                mod: this.ModManifest,
                text: () => "NOTE: Regardless of flavor settings, some special cases apply. During Pam's \"The Strong Stuff\" Special Order, juice will always be potato-flavored. If the Raccoon Family wants a specific flavored item, the flavors will match the items they're requesting. Roe has a flat 25% chance to be sturgeon roe to ensure caviar is obtainable."
                );

            // Next Section
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "Object Category Toggles"
                );
            configMenu.AddParagraph(
                mod: this.ModManifest,
                text: () => "Allows you to control which categories of items are included when randomizing basic objects. If an item exists in multiple categories, all of those categories must be included for that item to be randomized."
                );

            // Include Basic Resources
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Basic Resources",
                tooltip: () => "Includes resources like wood, stone, and ores that are often needed in large quantities for crafting.",
                getValue: () => this.Config.IncludeBasicResources,
                setValue: value => this.Config.IncludeBasicResources = value
                );
            
            // Include Crops
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Crops",
                tooltip: () => "Includes anything grown from seeds except for forageables from seasonal seeds. Also includes fruit tree fruit.",
                getValue: () => this.Config.IncludeCrops,
                setValue: value => this.Config.IncludeCrops = value
                );
            
            // Include Seeds
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Seeds",
                tooltip: () => "Includes anything that can be planted in the ground, including tree seeds, fruit tree saplings, and tea saplings.",
                getValue: () => this.Config.IncludeSeeds,
                setValue: value => this.Config.IncludeSeeds = value
                );

            // Include Fish
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Fish",
                tooltip: () => "Includes all fish as well as algae, seaweed, and jellies.",
                getValue: () => this.Config.IncludeFish,
                setValue: value => this.Config.IncludeFish = value
                );

            // Include Minerals
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Minerals",
                tooltip: () => "Includes gems, foraged minerals like quartz, and minerals from geodes.",
                getValue: () => this.Config.IncludeMinerals,
                setValue: value => this.Config.IncludeMinerals = value
                );
            
            // Include Artifacts
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Artifacts",
                tooltip: () => "Includes all artifacts that can be donated to the museum.",
                getValue: () => this.Config.IncludeArtifacts,
                setValue: value => this.Config.IncludeArtifacts = value
                );
            
            // Include Animal Products
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Animal Products",
                tooltip: () => "Includes all items produces by farm animals. Includes truffles and dinosaur eggs.",
                getValue: () => this.Config.IncludeAnimalProduce,
                setValue: value => this.Config.IncludeAnimalProduce = value
                );
            
            // Include Animal Products
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Monster Loot",
                tooltip: () => "Includes slime, bug meat, bat wings, solar essence, and void essence.",
                getValue: () => this.Config.IncludeMonsterLoot,
                setValue: value => this.Config.IncludeMonsterLoot = value
                );
            
            // Include Cooking
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Cooked Dishes",
                tooltip: () => "Includes all dishes that can be cooked by the player.",
                getValue: () => this.Config.IncludeCooking,
                setValue: value => this.Config.IncludeCooking = value
                );
            
            // Include Crafting
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Crafted Items",
                tooltip: () => "Includes all items that can be crafted by the player. Doesn't include Big Craftables.",
                getValue: () => this.Config.IncludeCrafting,
                setValue: value => this.Config.IncludeCrafting = value
                );
            
            // Include Crafting
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Fishing Tackle",
                tooltip: () => "Includes all fishing tackle.",
                getValue: () => this.Config.IncludeTackle,
                setValue: value => this.Config.IncludeTackle = value
                );
            
            // Include Rings
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Rings",
                tooltip: () => "Includes all items that can be worn in the ring slot.",
                getValue: () => this.Config.IncludeRings,
                setValue: value => this.Config.IncludeRings = value
                );

            // Next Section
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "Big Craftable Category Toggles"
                );
            configMenu.AddParagraph(
                mod: this.ModManifest,
                text: () => "Allows you to control which categories of items are included when randomizing big craftables, which are generally categorized as items that can be placed in the world like machines and certain furniture."
                );

            // Include Uncraftable Big Craftables
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Uncraftable Machines",
                tooltip: () => "Includes machines that don't have crafting recipes, like wood chippers and deconstructors.",
                getValue: () => this.Config.IncludeUncraftableMachines,
                setValue: value => this.Config.IncludeUncraftableMachines = value
                );

            // Include Rarecrows
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Rarecrows",
                tooltip: () => "Includes all 8 Rarecrows. Does not include the Deluxe Scarecrow.",
                getValue: () => this.Config.IncludeRarecrows,
                setValue: value => this.Config.IncludeRarecrows = value
                );
            
            // Include Festival Big Craftables
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Festival Items",
                tooltip: () => "Includes furniture-style items that are only available from festivals, such as the Grave Stone and Lawn Flamingo.",
                getValue: () => this.Config.IncludeFestivalBigCraftables,
                setValue: value => this.Config.IncludeFestivalBigCraftables = value
                );

            // Next Section
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "Protected Items"
                );
            configMenu.AddParagraph(
                mod: this.ModManifest,
                text: () => "A comma-separated list of specific items you want to exclude from randomization. Can be any category of item."
                );

            // Whitelist
            configMenu.AddTextOption(
                mod: this.ModManifest,
                name: () => "Protected Items",
                tooltip: () => "Type a list of items names to exclude from randomization, such as \"Wood, Stone, Furnace, Prismatic Shard\" (without the quote marks). If multiple items share a name (like \"Shirt\"), all items with that name will be excluded.",
                getValue: () => this.Config.Whitelist,
                setValue: value => this.Config.Whitelist = value);

            // Next Section
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "Quality of Life"
                );
            configMenu.AddParagraph(
                mod: this.ModManifest,
                text: () => "Various settings you can use to improve your quality of life, making the randomizer more manageable."
                );

            // Starting Chests
            configMenu.AddNumberOption(
                mod: this.ModManifest,
                name: () => "Starting Chests",
                tooltip: () => "Start with a certain number of standard Chests to make inventory management easier.",
                getValue: () => this.Config.StartingChests,
                setValue: value => this.Config.StartingChests = value,
                min: 0,
                max: 10,
                interval: 1
                );

            // Next Section
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "Misc. Settings"
                );

            // Discovery Menu Keybind
            configMenu.AddKeybind(
                mod: this.ModManifest,
                name: () => "Discovery Menu Keybind",
                tooltip: () => "The key you use to open the Discovery Menu, which tracks the randomized items you've discovered so far.",
                getValue: () => this.Config.DiscoveryMenuKey,
                setValue: value => this.Config.DiscoveryMenuKey = value);

            // Generate Spoiler Log
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Generate Spoiler Log",
                tooltip: () => "Creates a text file detailing the full list of randomized items. You can find any logs you've generated in the \"Spoiler Logs\" folder, which is in the mod folder. A log will generate when the save is loaded unless a log already exists for that farm.",
                getValue: () => this.Config.GenerateSpoilerLog,
                setValue: value => this.Config.GenerateSpoilerLog = value
                );

            //Re-Randomize On Load
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Re-Randomize On Load",
                tooltip: () => "Redo the randomization process when you next load your farm. Use this if you want to randomize an existing farm with new config settings. NOTE: This will remove all items from your discovery menu.",
                getValue: () => this.Config.ReRandomizeOnLoad,
                setValue: value => this.Config.ReRandomizeOnLoad = value
                );
        }
    }
}