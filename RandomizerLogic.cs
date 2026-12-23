using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ItemRandomizer
{
    // Class for tracking attributes that an item's source item must satisfy
    internal class SourceRestrictions
    {
        public bool IsRestrictive { get; set; } = false;
        public bool MustComeBeforeDesert { get; set; } = false;
        public bool MustComeBeforeIsland { get; set; } = false;
        public bool MustHaveVariableQuality { get; set; } = false;
        public HashSet<string> BannedItems { get; set; } = new();
        public HashSet<string> BannedMachines { get; set; } = new();
        public int MaximumRarity { get; set; } = 5;
    }

    // Class for defining attributes of an item important to the randomization process
    internal class ItemAttributes
    {
        public string? Name { get; set; }
        public int Rarity { get; set; } = 0;
        public bool ObtainableBeforeDesert { get; set; } = true;
        public bool ObtainableBeforeIsland { get; set; } = true;
        public bool CanBeGoldQuality { get; set; } = false;
        public string[]? PrerequisiteItems { get; set; }
        public string[]? PrerequisiteMachines { get; set; }
    }
}
