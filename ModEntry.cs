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
        public List<string> ConfigWhitelist { get; set; } = new();
        public List<PlacedItemInfo> ItemsPlacedByPlayer { get; set; } = new();
    }

    // Information to identify what kind of item has been placed and where
    internal sealed class PlacedItemInfo
    {
        public string? LocationName { get; set; }
        public Vector2 Position { get; set; }
        public string? QualifiedItemId { get; set; }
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

            // Replacing/editing assets
            helper.Events.Content.AssetRequested += OnAssetRequested;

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

        // Debug Key
        private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
        {
            // Exit if no file is loaded
            if (!Context.IsWorldReady || !enableDebug)
                return;

            // Exit if a different button is being pressed
            if (!debugKey.JustPressed())
                return;
        }

        // Initialize
        private void OnSaveCreating(object? sender, SaveCreatingEventArgs e)
        {
            Randomize();
        }

        // Load randomized mappings
        private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
        {
            if (!ItemMapper.LoadMappings(this.Helper) || Config.ReRandomizeOnLoad)
                Randomize();

            ItemMapper.LoadOtherData(this.Helper);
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
        }

        // Handle when objects are added by the player
        private void OnObjectListChanged(object? sender, ObjectListChangedEventArgs e)
        {
            // Skip if the object being added isn't in the same location as the player
            if (!e.IsCurrentLocation)
                return;

            foreach ((Vector2 coord, Object obj) in e.Added)
            {
                // Skip if this item is whitelisted
                if (ItemMapper.whitelistedBigCraftableIds.Contains(obj.ItemId) || ItemMapper.whitelistedObjectIds.Contains(obj.ItemId) || ItemMapper.whitelistedItemTypes.Contains(obj.Type))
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
                PlacedItemInfo info = new() { LocationName = e.Location.NameOrUniqueName, Position = coord };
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
                if (debris != null && ItemMapper.currentDebrisOrigins.Count > 0)
                {
                    string qualifiedDebrisId = ItemRegistry.QualifyItemId(debris.itemId.ToString());

                    for (int i = ItemMapper.itemsPlacedByPlayer.Count - 1; i >= 0; i--)
                    {
                        PlacedItemInfo info = ItemMapper.itemsPlacedByPlayer[i];
                        // If there's a match, update the info accordingly
                        if (info.LocationName == e.Location.NameOrUniqueName && ItemMapper.currentDebrisOrigins.Contains(info.Position))
                        {
                            if (info.QualifiedItemId == qualifiedDebrisId)
                            {
                                ItemMapper.placedItemDebrisIds.Add(info.QualifiedItemId);
                                ItemMapper.itemsPlacedByPlayer.RemoveAt(i);
                            }
                        }
                    }
                }
            }

            // Clear debris origins once finished
            ItemMapper.currentDebrisOrigins.Clear();
        }

        // Randomize all valid items and generate a spoiler log when the save is created
        private void Randomize()
        {
            ItemMapper.LoadConfigWhitelist();
            ItemMapper.CleanUp(clearMappingsOnly: true);
            ItemMapper.MapItems();
            if (Config.GenerateSpoilerLog)
                ItemMapper.GenerateSpoilerLog(this.Helper, this.Monitor);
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

            // Header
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

            // Header
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "Category Toggles"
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
            
            // Include Animal Products
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Animal Products",
                tooltip: () => "Includes all items produces by farm animals. Includes truffles and dinosaur eggs.",
                getValue: () => this.Config.IncludeAnimalProduce,
                setValue: value => this.Config.IncludeAnimalProduce = value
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
            
            // Include Ginger Island
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Ginger Island",
                tooltip: () => "Includes all items normally only obtainable after reaching Ginger Island, including some Big Craftables like ostrich incubators and deconstructors",
                getValue: () => this.Config.IncludeGingerIsland,
                setValue: value => this.Config.IncludeGingerIsland = value
                );

            // Header
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "Whitelisted Items"
                );
            configMenu.AddParagraph(
                mod: this.ModManifest,
                text: () => "A comma-separated list of specific items you want to exclude from randomization. Can be any category of item."
                );

            // Whitelist
            configMenu.AddTextOption(
                mod: this.ModManifest,
                name: () => "Whitelist",
                tooltip: () => "Type a list of items names to exclude, such as \"Wood, Stone, Furnace, Prismatic Shard\" (without the quote marks). If multiple items share a name (like \"Shirt\"), all items with that name will be excluded.",
                getValue: () => this.Config.Whitelist,
                setValue: value => this.Config.Whitelist = value);

            // Header
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "Misc. Settings"
                );

            // Generate Spoiler Log
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Generate Spoiler Log",
                tooltip: () => "Creates a text file detailing the full list of randomized items. You can find any logs you've generated in the \"Spoiler Logs\" folder, which is in the mod folder. A log will generate during the randomization process unless a log already exists for that farm.",
                getValue: () => this.Config.GenerateSpoilerLog,
                setValue: value => this.Config.GenerateSpoilerLog = value
                );

            //Re-Randomize On Load
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Re-Randomize On Load",
                tooltip: () => "Redo the randomization process when you next load your farm. Use this if you want to randomize an existing farm with new config settings.",
                getValue: () => this.Config.ReRandomizeOnLoad,
                setValue: value => this.Config.ReRandomizeOnLoad = value
                );
        }
    }
}