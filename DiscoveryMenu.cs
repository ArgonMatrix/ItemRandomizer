using System;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using HarmonyLib;
using StardewValley.GameData.Objects;
using StardewValley.Menus;
using Microsoft.Xna.Framework.Graphics;
using StardewValley.BellsAndWhistles;

namespace ItemRandomizer
{
    internal class DiscoveryMenu : IClickableMenu
    {
        // Variables
        public Texture2D arrowTexture;
        public Dictionary<int, ClickableTextureComponent> tabs = new();
        public List<ClickableComponent> discoveryEntries = new();
        public ClickableTextureComponent backButton;
        public ClickableTextureComponent forwardButton;
        public ClickableTextureComponent filterCheckbox;
        public string titleText = "Randomized Items Discovered";
        private string hoverText = "";
        protected int activeTabIndex = 0;
        public const int allItemsIndex = 0;
        public const int basicResourcesIndex = 1;
        public const int cropsAndForageIndex = 2;
        public const int seedsIndex = 3;
        public const int fishIndex = 4;
        public const int mineralsIndex = 5;
        public const int artifactsIndex = 6;
        public const int cookingIndex = 7;
        public const int craftingIndex = 8;
        public const int artisanGoodsIndex = 9;
        public const int booksIndex = 10;
        public const int ringsIndex = 11;
        public const int machinesIndex = 12;
        public const int weaponsIndex = 13;
        public const int clothesIndex = 14;
        public const int furnitureIndex = 15;
        public const int miscIndex = 16;
        public const int menuBorderWidth = 12;
        public const int tabWidth = 64;
        public const int tabHeight = 64;
        public const int discoveryWidth = 236;
        public const int discoveryHeight = 96;
        public const int discoveryItemYBuffer = 16;
        public const int discoveryOriginalItemXBuffer = 16;
        public const int discoveryRandomItemXBuffer = discoveryWidth - 80;
        public const int columnsPerPage = 5;
        public const int rowsPerPage = 6;
        public const int discoveriesPerPage = columnsPerPage * rowsPerPage;
        public const int pageButtonBuffer = 12;
        public const int filterBoxWidth = 348;
        public const int filterBoxHeight = 88;
        public const int filterCheckboxXBuffer = 24;
        public const int filterCheckboxYBuffer = 28;
        public const int filterTextXBuffer = 44;
        public const int filterTextYBuffer = 2;
        public const int randomItemSearchMode = 0;
        public const int originalItemSearchMode = 1;
        protected List<List<RandomizerDiscovery>> pages;
        protected int currentPage = 0;
        protected int searchMode = randomItemSearchMode;
        public string allItemsName = "All Items";
        public string basicResourcesName = "Building and Crafting Materials";
        public string cropsAndForageName = "Farm and Forage";
        public string seedsName = "Seeds";
        public string fishName = "Fish, Bait, and Tackle";
        public string mineralsName = "Minerals";
        public string artifactsName = "Artifacts";
        public string cookingName = "Cooked Dishes";
        public string craftingName = "Crafted Items";
        public string artisanGoodsName = "Artisan Goods";
        public string booksName = "Books";
        public string ringsName = "Rings";
        public string machinesName = "Processing & Refining Equipment";
        public string weaponsName = "Weapons";
        public string clothesName = "Clothing";
        public string furnitureName = "Furniture";
        public string miscName = "Misc.";

        // Constructor
        public DiscoveryMenu(IModHelper helper) : base(0, 0, 1204, 600)
        {
            // Sound when opened
            Game1.playSound("bigSelect");

            // Paginate discoveries
            PaginateDiscoveries();

            // Load textures
            Texture2D tabIcons = helper.ModContent.Load<Texture2D>("Assets/TabIcons.png");
            arrowTexture = helper.ModContent.Load<Texture2D>("Assets/Arrow.png");

            // Center the menu in the viewport
            Vector2 center = Utility.getTopLeftPositionForCenteringOnScreen(base.width, base.height);
            base.xPositionOnScreen = (int)center.X;
            base.yPositionOnScreen = (int)center.Y;

            // Add tabs
            // All Items
            tabs.Add(allItemsIndex, new ClickableTextureComponent(
                allItemsName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth, base.yPositionOnScreen - tabHeight + menuBorderWidth, tabWidth, tabHeight),
                "",
                allItemsName,
                tabIcons,
                new Rectangle(16, 0, 16, 16),
                4f));
            // Basic Resources
            tabs.Add(basicResourcesIndex, new ClickableTextureComponent(
                basicResourcesName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + basicResourcesIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                basicResourcesName,
                tabIcons,
                new Rectangle(32, 0, 16, 16),
                4f));
            // Farm & Forage
            tabs.Add(cropsAndForageIndex, new ClickableTextureComponent(
                cropsAndForageName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + cropsAndForageIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                cropsAndForageName,
                tabIcons,
                new Rectangle(48, 0, 16, 16),
                4f));
            // Seeds
            tabs.Add(seedsIndex, new ClickableTextureComponent(
                seedsName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + seedsIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                seedsName,
                tabIcons,
                new Rectangle(64, 0, 16, 16),
                4f));
            // Fish
            tabs.Add(fishIndex, new ClickableTextureComponent(
                fishName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + fishIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                fishName,
                tabIcons,
                new Rectangle(80, 0, 16, 16),
                4f));
            // Minerals
            tabs.Add(mineralsIndex, new ClickableTextureComponent(
                mineralsName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + mineralsIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                mineralsName,
                tabIcons,
                new Rectangle(96, 0, 16, 16),
                4f));
            // Artifacts
            tabs.Add(artifactsIndex, new ClickableTextureComponent(
                artifactsName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + artifactsIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                artifactsName,
                tabIcons,
                new Rectangle(112, 0, 16, 16),
                4f));
            // Cooking
            tabs.Add(cookingIndex, new ClickableTextureComponent(
                cookingName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + cookingIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                cookingName,
                tabIcons,
                new Rectangle(128, 0, 16, 16),
                4f));
            // Crafting
            tabs.Add(craftingIndex, new ClickableTextureComponent(
                craftingName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + craftingIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                craftingName,
                tabIcons,
                new Rectangle(144, 0, 16, 16),
                4f));
            // Artisan Goods
            tabs.Add(artisanGoodsIndex, new ClickableTextureComponent(
                artisanGoodsName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + artisanGoodsIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                artisanGoodsName,
                tabIcons,
                new Rectangle(0, 16, 16, 16),
                4f));
            // Books
            tabs.Add(booksIndex, new ClickableTextureComponent(
                booksName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + booksIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                booksName,
                tabIcons,
                new Rectangle(16, 16, 16, 16),
                4f));
            // Rings
            tabs.Add(ringsIndex, new ClickableTextureComponent(
                ringsName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + ringsIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                ringsName,
                tabIcons,
                new Rectangle(32, 16, 16, 16),
                4f));
            // Machines
            tabs.Add(machinesIndex, new ClickableTextureComponent(
                machinesName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + machinesIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                machinesName,
                tabIcons,
                new Rectangle(48, 16, 16, 16),
                4f));
            // Weapons
            tabs.Add(weaponsIndex, new ClickableTextureComponent(
                weaponsName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + weaponsIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                weaponsName,
                tabIcons,
                new Rectangle(64, 16, 16, 16),
                4f));
            // Clothes
            tabs.Add(clothesIndex, new ClickableTextureComponent(
                clothesName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + clothesIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                clothesName,
                tabIcons,
                new Rectangle(80, 16, 16, 16),
                4f));
            // Furniture
            tabs.Add(furnitureIndex, new ClickableTextureComponent(
                furnitureName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + furnitureIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                furnitureName,
                tabIcons,
                new Rectangle(96, 16, 16, 16),
                4f));
            // Miscellaneous
            tabs.Add(miscIndex, new ClickableTextureComponent(
                miscName,
                new Rectangle(base.xPositionOnScreen + menuBorderWidth + miscIndex * tabWidth, base.yPositionOnScreen - tabHeight, tabWidth, tabHeight),
                "",
                miscName,
                tabIcons,
                new Rectangle(112, 16, 16, 16),
                4f));

            // Build discoveries framework
            for (int i = 0; i < discoveriesPerPage; i++)
            {
                int entryX = menuBorderWidth + ((i % columnsPerPage) * discoveryWidth);
                int entryY = menuBorderWidth + ((i / columnsPerPage) * discoveryHeight);
                discoveryEntries.Add(new ClickableComponent(
                    new Rectangle(base.xPositionOnScreen + entryX, base.yPositionOnScreen + entryY, discoveryWidth, discoveryHeight),
                    i.ToString() ?? ""
                ));
            }

            // Checkbox for search mode filter
            filterCheckbox = new ClickableTextureComponent(
                new Rectangle(base.xPositionOnScreen + base.width - filterBoxWidth + filterCheckboxXBuffer, base.yPositionOnScreen + base.height + pageButtonBuffer + filterCheckboxYBuffer, 36, 36),
                Game1.mouseCursors,
                new Rectangle(227, 425, 9, 9),
                4f);

            // Arrows for navigating pages
            backButton = new ClickableTextureComponent(
                new Rectangle(base.xPositionOnScreen, base.yPositionOnScreen + base.height + pageButtonBuffer, 48, 44),
                Game1.mouseCursors,
                new Rectangle(352, 495, 12, 11),
                4f);
            forwardButton = new ClickableTextureComponent(
                new Rectangle(base.xPositionOnScreen + 80, base.yPositionOnScreen + base.height + pageButtonBuffer, 48, 44),
                Game1.mouseCursors,
                new Rectangle(365, 495, 12, 11),
                4f);
        }

        // Paginate discoveries (modeled after Quest Log pagination)
        protected virtual void PaginateDiscoveries()
        {
            // Clear pages and get current discoveries
            pages = new();
            List<RandomizerDiscovery> discoveries = new();
            if (ItemMapper.discoveries.Count > 0)
            {
                if (searchMode == randomItemSearchMode)
                    discoveries = ItemMapper.discoveries.Values.Where(d => d.RandomItemTabIndex == activeTabIndex || activeTabIndex == allItemsIndex).ToList();
                else if (searchMode == originalItemSearchMode)
                    discoveries = ItemMapper.discoveries.Values.Where(d => d.OriginalItemTabIndex == activeTabIndex || activeTabIndex == allItemsIndex).ToList();
                else
                    discoveries = ItemMapper.discoveries.Values.ToList();
                discoveries.Reverse();
            }

            // Populate pages with all the discoveries
            int startIndex = 0;
            while (startIndex < discoveries.Count)
            {
                List<RandomizerDiscovery> page = new();
                for (int i = 0; i < discoveriesPerPage; i++)
                {
                    if (startIndex >= discoveries.Count)
                        break;
                    page.Add(discoveries[startIndex]);
                    startIndex++;
                }
                pages.Add(page);
            }
            if (pages.Count == 0)
                pages.Add(new List<RandomizerDiscovery>());
            currentPage = Utility.Clamp(currentPage, 0, pages.Count - 1);
        }

        // Perform hover action
        public override void performHoverAction(int x, int y)
        {
            // Clear any existing hover text
            hoverText = "";

            // If hovering a tab, set the hover text to its value
            foreach (ClickableTextureComponent tab in tabs.Values)
            {
                if (tab.containsPoint(x, y))
                    hoverText = tab.hoverText;
            }

            // Hovering over a discovery
            for (int i = 0; i < discoveryEntries.Count; i++)
            {
                if (pages.Count > 0 && pages[currentPage].Count > i && discoveryEntries[i].containsPoint(x, y))
                {
                    if (!discoveryEntries[i].containsPoint(Game1.getOldMouseX(), Game1.getOldMouseY()))
                        Game1.playSound("Cowboy_gunshot");

                    Rectangle originalItem = new(discoveryEntries[i].bounds.X + discoveryOriginalItemXBuffer, discoveryEntries[i].bounds.Y + discoveryItemYBuffer, 64, 64);
                    Rectangle randomItem = new(discoveryEntries[i].bounds.X + discoveryRandomItemXBuffer, discoveryEntries[i].bounds.Y + discoveryItemYBuffer, 64, 64);
                    if (originalItem.Contains(x, y))
                        hoverText = pages[currentPage][i].OriginalItemName;
                    if (randomItem.Contains(x, y))
                        hoverText = pages[currentPage][i].RandomItemName;
                }
            }

            // Hovering over the filter text
            Rectangle filterText = new(
                filterCheckbox.bounds.X + filterTextXBuffer,
                filterCheckbox.bounds.Y + filterTextYBuffer,
                filterBoxWidth - filterCheckboxXBuffer - filterCheckbox.bounds.Width,
                filterCheckbox.bounds.Height);
            if (filterText.Contains(x, y))
                hoverText = "Filters category tabs by the original\nitem instead of the random item";

            // Scale the page buttons
            backButton.tryHover(x, y, 0.2f);
            forwardButton.tryHover(x, y, 0.2f);
        }

        // Receive left click
        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            // Base logic
            base.receiveLeftClick(x, y, playSound);
            if (Game1.activeClickableMenu == null)
                return;

            // Switch tabs
            foreach ((int tabIndex, ClickableComponent tab) in tabs)
            {
                if (tab.containsPoint(x, y) && tabIndex != activeTabIndex)
                {
                    Game1.playSound("smallSelect");
                    activeTabIndex = tabIndex;
                    PaginateDiscoveries();
                    tab.bounds.Y = base.yPositionOnScreen - tabHeight + menuBorderWidth;
                    currentPage = 0;
                    break;
                }
            }

            // Shift tabs based on selection
            foreach((int tabIndex, ClickableComponent tab) in tabs)
            {
                if (tabIndex != activeTabIndex)
                    tab.bounds.Y = base.yPositionOnScreen - tabHeight;
            }

            // Change search mode
            if (filterCheckbox.containsPoint(x, y))
            {
                Game1.playSound("drumkit6");
                switch (searchMode)
                {
                    case randomItemSearchMode:
                        searchMode = originalItemSearchMode;
                        filterCheckbox.sourceRect.X += 9;
                        break;
                    case originalItemSearchMode:
                        searchMode = randomItemSearchMode;
                        filterCheckbox.sourceRect.X -= 9;
                        break;
                }
                PaginateDiscoveries();
            }

            // Move the page forward
            if (currentPage < pages.Count - 1 && forwardButton.containsPoint(x, y))
            {
                currentPage++;
                Game1.playSound("shwip");
                return;
            }
            if (currentPage > 0 && backButton.containsPoint(x, y))
            {
                currentPage--;
                Game1.playSound("shwip");
                return;
            }
        }

        // Draw function
        public override void draw(SpriteBatch b)
        {
            // Darken background if necessary
            if (!Game1.options.showClearBackgrounds)
                b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.75f);

            // Draw the title scroll
            SpriteText.drawStringWithScrollCenteredAt(b, titleText, base.xPositionOnScreen + base.width / 2, base.yPositionOnScreen - 144);

            // Draw the background
            IClickableMenu.drawTextureBox(b, base.xPositionOnScreen, base.yPositionOnScreen, base.width, base.height, Color.White);

            // Draw the tabs
            foreach (ClickableTextureComponent tab in tabs.Values)
            {
                tab.draw(b);
            }

            // Draw the discoveries
            for (int i = 0; i < discoveryEntries.Count; i++)
            {
                if (pages.Count > 0 && pages[currentPage].Count > i)
                {
                    // Get relevant drawing data
                    Item originalItem = ItemRegistry.Create(pages[currentPage][i].OriginalItemId);
                    Item randomizedItem = ItemRegistry.Create(pages[currentPage][i].RandomizedItemId);
                    int entryX = discoveryEntries[i].bounds.X;
                    int entryY = discoveryEntries[i].bounds.Y;

                    // Draw the box
                    IClickableMenu.drawTextureBox(
                        b,
                        Game1.mouseCursors,
                        new Rectangle(384, 396, 15, 15),
                        entryX,
                        entryY,
                        discoveryEntries[i].bounds.Width,
                        discoveryEntries[i].bounds.Height,
                        discoveryEntries[i].containsPoint(Game1.getOldMouseX(), Game1.getOldMouseY()) ? Color.Wheat : Color.White,
                        4f,
                        false);

                    // Draw the original item
                    if (originalItem != null)
                        originalItem.drawInMenu(
                            b,
                            new Vector2(entryX + discoveryOriginalItemXBuffer, entryY + discoveryItemYBuffer),
                            1f);

                    // Draw its randomized equivalent
                    if (randomizedItem != null)
                        randomizedItem.drawInMenu(
                            b,
                            new Vector2(entryX + discoveryRandomItemXBuffer, entryY + discoveryItemYBuffer),
                            1f);

                    // Draw the arrow between the two
                    Utility.drawWithShadow(
                        b,
                        arrowTexture,
                        new Vector2(entryX + discoveryEntries[i].bounds.Width / 2 - 18, entryY + discoveryEntries[i].bounds.Height / 2 - 10),
                        new Rectangle(0, 0, 9, 5),
                        Color.White,
                        0f,
                        Vector2.Zero,
                        4f);
                }
            }

            // Draw the page buttons
            if (currentPage < pages.Count - 1)
                forwardButton.draw(b);
            if (currentPage > 0)
                backButton.draw(b);

            // Draw the filter option
            IClickableMenu.drawTextureBox(
                b,
                Game1.mouseCursors,
                new Rectangle(384, 373, 18, 18),
                base.xPositionOnScreen + base.width - filterBoxWidth,
                base.yPositionOnScreen + base.height + pageButtonBuffer,
                filterBoxWidth,
                filterBoxHeight,
                Color.White,
                4f);
            filterCheckbox.draw(b);
            Utility.drawTextWithShadow(
                b,
                "Filter by Original Item",
                Game1.smallFont,
                new Vector2(filterCheckbox.bounds.X + filterTextXBuffer, filterCheckbox.bounds.Y + filterTextYBuffer),
                Game1.textColor);

            // Draw the hover text, if any
            if (hoverText != "")
                IClickableMenu.drawHoverText(b, hoverText, Game1.smallFont);

            // Base drawing functions
            base.draw(b);
            base.drawMouse(b);
        }
    }
}
