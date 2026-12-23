using StardewValley.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ItemRandomizer
{
    // Class to hold various sets of data used to filter different aspects of randomization
    internal static class Filter
    {
        // Whitelists (items excluded from randomization)
        public static readonly HashSet<string> whitelistedItemTypes = new() 
        { 
            "Litter", // "Items" typically used as debris features, like sticks and rocks
            "Quest", // Items needed for quests
            "interactive" // Items like the Pot of Gold
        }; 
        public static readonly HashSet<string> whitelistedObjectIds = new() 
        { 
            "30", // Lumber (unobtainable)
            "73", // Golden Walnut
            "79", // Secret Note
            "94", // Spirit Torch (unobtainable)
            "102", // Lost Book
            "159", // Crimsonfish
            "160", // Angler
            "163", // Legend
            "326", // Dwarvish Translation Guide
            "341", // Tea Set
            "434", // Stardrop
            "449", // Stone Base (unobtainable)
            "460", // Mermaid's Pendant
            "461", // Decorative Pot (unobtainable)
            "528", // Jukebox Ring (unobtainable)
            "590", // Artifact Spot (unobtainable)
            "682", // Mutant Carp
            "747", // Rotten Plant
            "748", // Rotten Plant
            "775", // Glacierfish
            "801", // Wedding Ring
            "803", // Iridium Milk
            "808", // Void Ghost Pendant
            "842", // Journal Scrap
            "858", // Qi Gem
            "880", // Combined Ring
            "892", // Warp Totem: Qi's Arena (unobtainable)
            "911", // Horse Flute
            "922", // Supply Crate (unobtainable)
            "923", // Supply Crate (unobtainable)
            "924", // Supply Crate (unobtainable)
            "925", // Slime Crate (unobtainable)
            "927", // Camping Stove (unobtainable)
            "928", // Golden Egg
            "929", // Hedge (unobtainable)
            "930", // Hearts dropped by enemies during the Qi's Hungry Challenge quest
            "CalicoEgg", 
            "TroutDerbyTag", 
            "GoldCoin", // Dropped by monsters when a Parrot Egg is equipped
            "PetLicense", 
            "SeedSpot" 
        };
        public static readonly HashSet<string> whitelistedBigCraftableIds = new() 
        { 
            "0", // 0-7 are unobtainable versions of the House Plant
            "1", 
            "2", 
            "3", 
            "4", 
            "5", 
            "6", 
            "7", 
            "22", // Table Piece L (unobtainable)
            "23", // Table Piece R (unobtainable)
            "26", // Wood Chair (unobtainable)
            "27", // Wood Chair (unobtainable)
            "28", // Skeleton Model (unobtainable)
            "29", // Obelisk (unobtainable)
            "31", // Chicken Statue (unobtainable)
            "55", // Stone Junimo
            "56", // Slime Ball (unobtainable)
            "64", // Bookcase (unobtainable)
            "65", // Fancy Table (unobtainable)
            "66", // Ancient Table (unobtainable)
            "67", // Ancient Stool (unobtainable)
            "68", // Grandfather Clock (unobtainable)
            "69", // Teddy Timer (unobtainable)
            "70", // Dead Tree (unobtainable)
            "72", // Tall Torch (unobtainable)
            "73", // Ritual Mask (unobtainable)
            "74", // Bonfire (unobtainable)
            "75", // Bongo (unobtainable)
            "76", // Decorative Spears (unobtainable)
            "78", // Boulder (unobtainable)
            "79", // Door (unobtainable)
            "80", // Door (unobtainable)
            "81", // Locked Door (unobtainable)
            "82", // Locked Door (unobtainable)
            "84", // Wicked Statue (active)
            "85", // Sloth Skeleton L
            "86", // Sloth Skeleton M
            "87", // Sloth Skeleton R
            "88", // Standing Geode
            "89", // Obsidian Vase
            "94", // Singing Stone
            "95", // Stone Owl (random event version)
            "96", // Strange Capsule
            "98", // Empty Capsule
            "99", // Feed Hopper (unobtainable)
            "101", // Incubator (unobtainable)
            "106", // Camera (unobtainable)
            "111", // Decorative Pitcher (unobtainable)
            "116", // 116-125 are various styles of Crates & Barrels found in the mines
            "117", 
            "118", 
            "119", 
            "120", 
            "121", 
            "122", 
            "123", 
            "124", 
            "125", 
            "128", // Mushroom Box (unobtainable)
            "141", // Prairie King Arcade System
            "155", // ??HMTGF??
            "159", // Junimo Kart Arcade System
            "160", // Statue of Perfection
            "161", // ??Pinky Lemon??
            "162", // ??Foroguemon??
            "164", // Solid Gold Lewis
            "174", // Barrel (unobtainable)
            "175", // Crate (unobtainable)
            "219", // Cursed P.K. Arcade System (unobtainable)
            "221", // Item Pedestal (unobtainable)
            "246", // Coffee Maker
            "247", // Sewing Machine
            "248", // Mini-Shipping Bin
            "262", // Barrel (unobtainable)
            "263", // Crate (unobtainable)
            "278", // Campfire (unobtainable)
            "280" // Statue of True Perfection
        }; 
        public static readonly HashSet<string> whitelistedWeapons = new() 
        { 
            "34", // Galaxy Slingshot (unobtainable)
            "47", // Scythe
            "53", // Golden Scythe
            "66" // Iridium Scythe
        }; 
        public static readonly HashSet<string> whitelistedFurniture = new();
        public static readonly HashSet<string> whitelistedBoots = new();
        public static readonly HashSet<string> whitelistedPants = new();
        public static readonly HashSet<string> whitelistedShirts = new();
        public static readonly HashSet<string> whitelistedHats = new() 
        { 
            "71", // Copper Pan Hat
            "SteelPanHat", 
            "GoldPanHat", 
            "IridiumPanHat" 
        };

        // Item queries which should have their results randomized
        public static readonly HashSet<string> validItemQueries = new() 
        { 
            "DISH_OF_THE_DAY", 
            "ALL_ITEMS", 
            "RANDOM_ITEMS", 
            "MONSTER_SLAYER_REWARDS" 
        };

        // IDs for items that can have a flavor applied to them
        public static readonly HashSet<string> flavoredItemIds = new() 
        { 
            "(O)340", // Honey
            "(O)342", // Pickles
            "(O)344", // Jelly
            "(O)348", // Wine
            "(O)350", // Juice
            "(O)447", // Aged Roe
            "(O)812", // Roe
            "(O)SpecificBait", 
            "(O)DriedFruit", 
            "(O)DriedMushrooms", 
            "(O)SmokedFish" 
        };

        // Unqualified item IDs for all the power & skill books
        public static readonly HashSet<string> unqualifiedBookIds = new() 
        { 
            "PurpleBook", // Book Of Stars
            "SkillBook_0", // Stardew Valley Almanac
            "SkillBook_1", // Bait And Bobber
            "SkillBook_2", // Woodcutter's Weekly
            "SkillBook_3", // Mining Monthly
            "SkillBook_4", // Combat Quarterly
            "Book_Trash", 
            "Book_Crabbing", 
            "Book_Bombs", 
            "Book_Roe", 
            "Book_WildSeeds", 
            "Book_Woodcutting", 
            "Book_Defense", 
            "Book_Friendship", 
            "Book_Void", 
            "Book_Speed", 
            "Book_Marlon", 
            "Book_PriceCatalogue", 
            "Book_QueenOfSauce", 
            "Book_Diamonds", 
            "Book_Mystery", 
            "Book_AnimalCatalogue", 
            "Book_Speed2", 
            "Book_Artifact", 
            "Book_Horse", 
            "Book_Grass" 
        };

        // Items only available after unlocking Ginger Island
        public static readonly HashSet<string> gingerIslandObjectIds = new() 
        { 
            "69", // Banana Sapling
            "91", // Banana
            "289", // Ostrich Egg
            "795", // Void Salmon
            "796", // Slimejack
            "809", // Movie Ticket
            "820", // Fossilized Skull
            "821", // Fossilized Spine
            "822", // Fossilized Tail
            "823", // Fossilized Leg
            "824", // Fossilized Ribs
            "825", // Snake Skull
            "826", // Snake Vertebrae
            "827", // Mummified Bat
            "828", // Mummified Frog
            "829", // Ginger
            "830", // Taro Root
            "831", // Taro Tuber
            "832", // Pineapple
            "833", // Pineapple Seeds
            "834", // Mango
            "835", // Mango Sapling
            "836", // Stingray
            "837", // Lionfish
            "838", // Blue Discus
            "848", // Cinder Shard
            "851", // Magma Cap
            "852", // Dragon Tooth
            "857", // Tiger Slime Egg
            "860", // Hot Java Ring
            "861", // Protection Ring
            "862", // Soul Sapper Ring
            "863", // Phoenix Ring
            "872", // Fairy Dust
            "873", // Piña Colada
            "886", // Warp Totem: Island
            "889", // Qi Fruit
            "890", // Qi Bean
            "891", // Mushroom Tree Seed
            "896", // Galaxy Soul
            "898", // Son of Crimsonfish
            "899", // Ms. Angler
            "900", // Legend II
            "901", // Radioactive Carp
            "902", // Glacierfish Jr.
            "903", // Ginger Ale
            "904", // Banana Pudding
            "905", // Mango Sticky Rice
            "906", // Poi
            "907", // Tropical Curry
            "908", // Magic Bait
            "909", // Radioactive Ore
            "910", // Radioactive Bar
            "913", // Enricher
            "915", // Pressure Nozzle
            "917", // Qi Seasoning
            "918", // Hyper Speed-Gro
            "919", // Deluxe Fertilizer
            "920", // Deluxe Retaining Soil
            "BlueGrassStarter" 
        };
        public static readonly HashSet<string> gingerIslandBigCraftableIds = new() 
        { 
            "231", // Solar Panel
            "254", // Ostrich Incubator
            "256", // Junimo Chest
            "264", // Heavy Tapper
            "265", // Deconstructor
            "275", // Hopper
            "MiniForge" 
        };

        // Items only available after unlocking Calico Desert
        public static readonly HashSet<string> desertObjectIds = new() 
        { 
            "74", // Prismatic Shard
            "88", // Coconut
            "90", // Cactus Fruit
            "124", // Golden Mask
            "125", // Golden Relic
            "164", // Sandfish
            "165", // Scorpion Carp
            "218", // Tom Kha Soup
            "252", // Rhubarb
            "261", // Warp Totem: Desert
            "268", // Starfruit
            "275", // Artifact Trove
            "279", // Magic Rock Candy
            "284", // Beet
            "337", // Iridium Bar
            "386", // Iridium Ore
            "478", // Rhubarb Seeds
            "486", // Starfruit Seeds
            "494", // Beet Seeds
            "527", // Iridium Band
            "645", // Iridium Sprinkler
            "802", // Cactus Seeds
            "811", // Napalm Ring
            "856", // Curiosity Lure
            "893", // Fireworks (Red)
            "894", // Fireworks (Purple)
            "895" // Fireworks (Green)
        };
        public static readonly HashSet<string> desertBigCraftableIds = new()
        {
            "126", // Alien Rarecrow
            "127", // Statue of Endless Fortune
            "272" // Auto-Petter
        };

        // Items in the cooking/crafting categories that don't have recipes
        public static readonly HashSet<string> uncookableCookingItemNames = new() 
        { 
            "Magic Rock Candy", 
            "Piña Colada", 
            "Life Elixir", 
            "Oil of Garlic" 
        };
        public static readonly HashSet<string> uncraftableCraftingItemNames = new() 
        { 
            "Acorn", 
            "Maple Seed", 
            "Pine Cone", 
            "Energy Tonic", 
            "Muscle Remedy", 
            "Coffee", 
            "Mahogany Seed", 
            "Mushroom Tree Seed", 
            "Fireworks (Red)", 
            "Fireworks (Purple)", 
            "Fireworks (Green)", 
            "Galaxy Soul", 
            "Mossy Seed" 
        };

        // Items categorized as seeds that have crafting recipes
        public static readonly HashSet<string> craftableSeeds = new() 
        { 
            "Spring Seeds", 
            "Summer Seeds", 
            "Fall Seeds", 
            "Winter Seeds", 
            "Ancient Seeds", 
            "Fiber Seeds", 
            "Mystic Tree Seed", 
            "Tea Sapling" 
        };

        // Items categorized as seeds that are missing the "Seed" type
        public static readonly HashSet<string> seedsWithoutType = new() 
        { 
            "Acorn", 
            "Maple Seed", 
            "Pine Cone", 
            "Cherry Sapling", 
            "Apricot Sapling", 
            "Orange Sapling", 
            "Peach Sapling", 
            "Pomegranate Sapling", 
            "Apple Sapling", 
            "Mahogany Seed", 
            "Banana Sapling", 
            "Mango Sapling", 
            "Mushroom Tree Seed", 
            "Mossy Seed" 
        };

        // Forageable items that can be grown as crops from their own unique seeds
        public static readonly HashSet<string> forageThatCountsAsCrops = new() 
        { 
            "Cactus Fruit", 
            "Grape" 
        };

        // Forageable items that are missing the "forage_item" context tag
        public static readonly HashSet<string> forageWithoutContextTag = new() 
        { 
            "Salmonberry"
        };

        // Machines that don't have a crafting recipe
        public static readonly HashSet<string> uncraftableMachines = new() 
        { 
            "104", // Heater
            "127", // Statue Of Endless Fortune
            "165", // Auto-Grabber
            "208", // Workbench
            "211", // Wood Chipper
            "214", // Telephone
            "216", // Mini-Fridge
            "256", // Junimo Chest
            "265", // Deconstructor
            "272" // Auto-Petter
        };

        // Rarecrow IDs
        public static readonly HashSet<string> rarecrows = new()
        {
            "110",
            "113",
            "126",
            "136",
            "137",
            "138",
            "139",
            "140"
        };

        // Materials to fix the boat to Ginger Island
        public static readonly HashSet<string> boatMaterials = new()
        {
            "709", // Hardwood
            "787", // Battery Pack
            "337" // Iridium Bar
        };

        // Festival Big Craftables
        public static readonly HashSet<string> festivalBigCraftables = new()
        {
            "33", // Suit Of Armor
            "36", // Lawn Flamingo
            "40", // Big Green Cane
            "41", // Green Canes
            "42", // Mixed Cane
            "43", // Red Canes
            "44", // Big Red Cane
            "47", // Grave Stone
            "48", // Seasonal Decor
            "52", // Stone Frog
            "53", // Stone Parrot
            "54", // Stone Owl
            "107", // Plush Bunny
            "112" // Dried Sunflowers
        };

        // Candidates for early bundles to ensure as completable before Calico Desert
        public static readonly Dictionary<int, HashSet<string>> earlyBundles = new()
        {
            { 0, new() { 
                "Crafts Room/13", 
                "Crafts Room/14", 
                "Crafts Room/15", 
                "Crafts Room/16", 
                "Crafts Room/17", 
                "Crafts Room/19" 
            } },
            { 1, new() {
                "Crafts Room/13",
                "Crafts Room/14",
                "Crafts Room/15",
                "Crafts Room/16",
                "Crafts Room/17",
                "Crafts Room/19",
                "Pantry/0",
                "Pantry/1",
                "Pantry/2",
                "Pantry/3",
                "Pantry/4",
                "Pantry/5",
                "Fish Tank/6",
                "Fish Tank/7",
                "Fish Tank/8",
                "Fish Tank/9",
                "Fish Tank/10",
                "Fish Tank/11"
            } },
            { 2, new() {
                "Crafts Room/13",
                "Crafts Room/14",
                "Crafts Room/15",
                "Crafts Room/16",
                "Crafts Room/17",
                "Crafts Room/19",
                "Pantry/0",
                "Pantry/1",
                "Pantry/2",
                "Pantry/3",
                "Pantry/4",
                "Pantry/5",
                "Fish Tank/6",
                "Fish Tank/7",
                "Fish Tank/8",
                "Fish Tank/9",
                "Fish Tank/10",
                "Fish Tank/11",
                "Boiler Room/20",
                "Boiler Room/21",
                "Boiler Room/22"
            } },
            { 3, new() {
                "Crafts Room/13",
                "Crafts Room/14",
                "Crafts Room/15",
                "Crafts Room/16",
                "Crafts Room/17",
                "Crafts Room/19",
                "Pantry/0",
                "Pantry/1",
                "Pantry/2",
                "Pantry/3",
                "Pantry/4",
                "Pantry/5",
                "Fish Tank/6",
                "Fish Tank/7",
                "Fish Tank/8",
                "Fish Tank/9",
                "Fish Tank/10",
                "Fish Tank/11",
                "Boiler Room/20",
                "Boiler Room/21",
                "Boiler Room/22",
                "Bulletin Board/31",
                "Bulletin Board/32",
                "Bulletin Board/33",
                "Bulletin Board/34",
                "Bulletin Board/35"
            } }
        };

        // Item categories that can generally have variable quality
        public static readonly HashSet<int> qualityCategories = new()
        {
            -4, // Fish
            -5, // Eggs
            -6, // Milk
            -18, // Animal Produce
            -75, // Vegetables
            -79, // Fruit
            -80, // Flowers
            -81 // Forage
        };

        // Item categories that can be donated to the museum
        public static readonly HashSet<int> museumCategories = new()
        {
            -2,
            -12
        };

        // Resources to ensure are obtainable in high quantities if "Reasonable Resources" is checked in the config
        public static readonly HashSet<string> reasonableResources = new()
        {
            "92", // Sap
            "330", // Clay
            "334", // Copper Bar
            "335", // Iron Bar
            "336", // Gold Bar
            "378", // Copper Ore
            "380", // Iron Ore
            "382", // Coal
            "384", // Gold Ore
            "388", // Wood
            "390", // Stone
            "709", // Hardwood
            "771", // Fiber
            "881", // Bone Fragment
            "Moss"
        };

        // All Dwarf Scrolls
        public static readonly HashSet<string> dwarfScrolls = new()
        {
            "(O)96",
            "(O)97",
            "(O)98",
            "(O)99"
        };

        // Big Craftables only available after obtaining a Dwarvish Translation Guide
        public static readonly HashSet<string> homiBigCraftables = new()
        {
            "(BC)32", // Stone Cairn
            "(BC)138", // Rarecrow
            "(BC)BigStoneChest"
        };

        // Objects only available after unlocking the sewer
        public static readonly HashSet<string> sewerObjects = new()
        {
            "(O)333", // Crystal Floor
            "(O)796", // Slimejack
            "(O)ButterflyPowder"
        };

        // Big Craftables only available after unlocking the sewer
        public static readonly HashSet<string> sewerBigCraftables = new()
        {
            "(BC)34", // Sign of the Vessel
            "(BC)39", // Dark Sign
            "(BC)83" // Wicked Statue
        };
    }
}
