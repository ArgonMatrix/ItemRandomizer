using StardewModdingAPI.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ItemRandomizer
{
    internal class ModConfig
    {
        public bool RandomizeObjects { get; set; } = true;
        public bool RandomizeBooks { get; set; } = true;
        public bool RandomizeBigCraftables { get; set; } = true;
        public bool RandomizeWeapons { get; set; } = true;
        public bool RandomizeFurniture { get; set; } = true;
        public bool RandomizeBoots { get; set; } = true;
        public bool RandomizePants { get; set; } = true;
        public bool RandomizeShirts { get; set; } = true;
        public bool RandomizeHats { get; set; } = true;
        public bool IncludeBasicResources { get; set; } = true;
        public bool IncludeCrops { get; set; } = true;
        public bool IncludeSeeds { get; set; } = true;
        public bool IncludeFish { get; set; } = true;
        public bool IncludeMinerals { get; set; } = true;
        public bool IncludeAnimalProduce { get; set; } = true;
        public bool IncludeCooking { get; set; } = true;
        public bool IncludeCrafting { get; set; } = true;
        public bool IncludeGingerIsland { get; set; } = true;
        public string Whitelist { get; set; } = "";
        public bool GenerateSpoilerLog { get; set; } = true;
        public bool ReRandomizeOnLoad { get; set; } = false;
    }
}
