using System;
using System.Collections.Generic;
using System.Linq;
using CastleBuilder.Models;
using CastleBuilder.Rendering;
using CastleBuilder.Services;
using CastleBuilder.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CastleBuilder.UI;

public class UISystem
{
    private readonly InventoryService _inventory;
    private readonly PlacementService _placement;
    private readonly BuildingCatalog _catalog;
    private readonly SaveLoadService _saveLoad;
    private readonly MapService _map;
    private readonly BuildingManager _buildingManager;
    private readonly AudioManager _audio;
    private readonly SpriteGenerator _sprites;
    private readonly DialogueService _dialogue;
    private readonly QuestService _quests;
    private readonly CastlePlotRegion _plot;
    private readonly CharacterService _character;
    private readonly WorldMapService _worldMap;
    private readonly EconomyService _economy;

    private SpriteFont _font = null!;
    private Texture2D _pixel = null!;
    private readonly List<UIButton> _buildButtons = new();
    private UIButton _saveButton = null!;
    private UIButton _loadButton = null!;
    private MouseState _previousMouse;
    private float _uiTime;
    private bool _inventoryVisible;
    private bool _shopVisible;
    private bool _worldMapVisible;
    private string _hoveredActionId = string.Empty;
    private int? _clickedDialogueChoice;
    private ShopAction? _shopAction;
    private int? _barterOfferAction;
    private string? _travelCityAction;
    private readonly Queue<UiToast> _toastQueue = new();
    private readonly ResourceFloatSystem _resourceFloats = new();
    private UiToast? _activeToast;
    private float _activeToastTime;
    private string _dialogueNodeId = "";
    private float _dialogueRevealChars;
    private int _hoveredDialogueChoice = -1;
    private int _lastDialogueRevealCharCount;
    private float _dialogueBlipCooldown;
    private int _lastVirtualWidth = 1920;
    private int _lastVirtualHeight = 1080;
    private bool _consumeToggleInventoryClick;
    private bool _consumeToggleMapClick;
    private bool _consumeToggleBuildClick;
    private bool _consumeToggleQuestClick;
    private bool _questLogVisible = true;
    private int _shopScrollOffset;
    private string _shopCategory = "All";
    private int _previousMouseWheel;
    private const int MaxToasts = 8;

    public Point HoveredTile { get; set; }
    public bool MouseOverUI { get; private set; }
    public string InteractionPrompt { get; set; } = "";
    public string StatusMessage { get; set; } = "";
    public string ObjectiveHint { get; set; } = "";
    public string ObjectiveDistanceHint { get; set; } = "";
    public bool CharacterSetupScene { get; set; }
    public bool CharacterSetupVisible { get; set; }
    public int CharacterSetupSelection { get; set; } = 1;
    public bool ShopVisible => _shopVisible;
    public bool WorldMapVisible => _worldMapVisible;
    public bool OverworldMode { get; set; }
    public CityDef? OverworldNearbyCity { get; set; }
    public int DialogueBlipVariant { get; set; } = 1;

    public UISystem(
        InventoryService inventory,
        PlacementService placement,
        BuildingCatalog catalog,
        SaveLoadService saveLoad,
        MapService map,
        BuildingManager buildingManager,
        AudioManager audio,
        SpriteGenerator sprites,
        DialogueService dialogue,
        QuestService quests,
        CastlePlotRegion plot,
        CharacterService character,
        WorldMapService worldMap,
        EconomyService economy)
    {
        _inventory = inventory;
        _placement = placement;
        _catalog = catalog;
        _saveLoad = saveLoad;
        _map = map;
        _buildingManager = buildingManager;
        _audio = audio;
        _sprites = sprites;
        _dialogue = dialogue;
        _quests = quests;
        _plot = plot;
        _character = character;
        _worldMap = worldMap;
        _economy = economy;
    }

    public void LoadContent(GraphicsDevice graphicsDevice, SpriteFont font)
    {
        _font = font;
        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        RebuildButtons();
    }

    public void ToggleInventory()
    {
        _inventoryVisible = !_inventoryVisible;
        _audio.PlayClick();
    }

    public void SetShopVisible(bool visible)
    {
        _shopVisible = visible;
    }

    public void ToggleWorldMap()
    {
        _worldMapVisible = !_worldMapVisible;
        _audio.PlayClick();
    }

    public void ToggleQuestLog()
    {
        _questLogVisible = !_questLogVisible;
        _audio.PlayClick();
    }

    public void CloseWorldMap()
    {
        _worldMapVisible = false;
    }

    public int? ConsumeDialogueChoiceClick()
    {
        int? v = _clickedDialogueChoice;
        _clickedDialogueChoice = null;
        return v;
    }

    public ShopAction? ConsumeShopAction()
    {
        var action = _shopAction;
        _shopAction = null;
        return action;
    }

    public int? ConsumeBarterOfferAction()
    {
        int? action = _barterOfferAction;
        _barterOfferAction = null;
        return action;
    }

    public string? ConsumeTravelCityAction()
    {
        string? action = _travelCityAction;
        _travelCityAction = null;
        return action;
    }

    public bool ConsumeToggleInventoryClick()
    {
        bool v = _consumeToggleInventoryClick;
        _consumeToggleInventoryClick = false;
        return v;
    }

    public bool ConsumeToggleMapClick()
    {
        bool v = _consumeToggleMapClick;
        _consumeToggleMapClick = false;
        return v;
    }

    public bool ConsumeToggleBuildClick()
    {
        bool v = _consumeToggleBuildClick;
        _consumeToggleBuildClick = false;
        return v;
    }

    public bool ConsumeToggleQuestClick()
    {
        bool v = _consumeToggleQuestClick;
        _consumeToggleQuestClick = false;
        return v;
    }

    public void SpawnResourceFloat(string itemId, int amount)
    {
        if (amount <= 0) return;
        var x = itemId.ToLowerInvariant() switch
        {
            "wood" => 560f + 20f,
            "stone" => 640f + 20f,
            "food" => 720f + 20f,
            "gold" => 26f,
            _ => 560f
        };
        var y = 18f;
        _resourceFloats.Spawn($"+{amount} {itemId}", new Vector2(x, y), new Color(170, 235, 170));
    }

    public void RefreshBuildButtons()
    {
        RebuildButtons();
    }

    public void PushToast(string text, Color? color = null, float duration = 2.2f)
    {
        if (_toastQueue.Count >= MaxToasts)
            _toastQueue.Dequeue();
        _toastQueue.Enqueue(new UiToast(text, color ?? new Color(244, 222, 140), duration));
    }

    public void Update(MouseState mouse, GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _uiTime += dt;
        UpdateToast(dt);
        UpdateDialogueReveal(dt);
        _resourceFloats.Update(dt);
        MouseOverUI = false;
        _hoveredActionId = string.Empty;
        Vector2 mousePos = new(mouse.X, mouse.Y);

        if (mousePos.Y < 26) MouseOverUI = true;

        bool clicked = mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;
        if (clicked) HandleClicks(mousePos);
        if (_shopVisible)
        {
            int delta = mouse.ScrollWheelValue - _previousMouseWheel;
            if (delta != 0)
                _shopScrollOffset = Math.Clamp(_shopScrollOffset - Math.Sign(delta), 0, Math.Max(0, GetShopItemsByCategory().Count - 10));
        }

        _hoveredDialogueChoice = -1;
        if (_dialogue.IsOpen && _dialogue.CurrentNode != null)
        {
            var panel = GetDialoguePanelRect(_lastVirtualWidth, _lastVirtualHeight);
            for (int i = 0; i < _dialogue.AvailableChoices.Count; i++)
            {
                if (GetDialogueChoiceRect(panel, i, _dialogue.AvailableChoices.Count).Contains(mousePos))
                {
                    _hoveredDialogueChoice = i;
                    break;
                }
            }
        }

        _previousMouse = mouse;
        _previousMouseWheel = mouse.ScrollWheelValue;
    }

    public void Draw(SpriteBatch spriteBatch, int virtualWidth, int virtualHeight)
    {
        _lastVirtualWidth = virtualWidth;
        _lastVirtualHeight = virtualHeight;
        if (CharacterSetupScene)
        {
            DrawCharacterSetupScene(spriteBatch, virtualWidth, virtualHeight);
            DrawToast(spriteBatch, virtualWidth, virtualHeight);
            return;
        }

        if (OverworldMode)
        {
            DrawOverworldHud(spriteBatch, virtualWidth, virtualHeight);
            if (_worldMapVisible)
                DrawWorldMapPanel(spriteBatch, virtualWidth, virtualHeight);
            DrawPrompt(spriteBatch, virtualWidth, virtualHeight);
            DrawStatus(spriteBatch, virtualWidth, virtualHeight);
            DrawToast(spriteBatch, virtualWidth, virtualHeight);
            return;
        }

        DrawAtmosphereOverlay(spriteBatch, virtualWidth, virtualHeight);
        DrawTopBar(spriteBatch, virtualWidth);
        DrawObjectiveHud(spriteBatch, virtualWidth);
        if (_placement.BuildModeEnabled)
            DrawBuildPanel(spriteBatch);
        if (_inventoryVisible && !_dialogue.IsOpen)
            DrawInventoryPanel(spriteBatch, virtualWidth, virtualHeight);
        if (_dialogue.IsOpen)
            DrawDialoguePanel(spriteBatch, virtualWidth, virtualHeight);
        if (_shopVisible && !_dialogue.IsOpen)
            DrawShopPanel(spriteBatch, virtualWidth, virtualHeight);
        if (_worldMapVisible && !_dialogue.IsOpen)
            DrawWorldMapPanel(spriteBatch, virtualWidth, virtualHeight);
        if (_questLogVisible)
            DrawQuestLog(spriteBatch, virtualWidth);
        if (CharacterSetupVisible)
            DrawCharacterSetup(spriteBatch, virtualWidth, virtualHeight);
        DrawControlsHint(spriteBatch, virtualWidth, virtualHeight);
        DrawPrompt(spriteBatch, virtualWidth, virtualHeight);
        DrawStatus(spriteBatch, virtualWidth, virtualHeight);
        DrawToast(spriteBatch, virtualWidth, virtualHeight);
    }

    private void HandleClicks(Vector2 mousePos)
    {
        if (GetNavButtonRect(0, _lastVirtualWidth).Contains(mousePos))
        {
            _consumeToggleInventoryClick = true;
            _audio.PlayClick();
            return;
        }
        if (GetNavButtonRect(1, _lastVirtualWidth).Contains(mousePos))
        {
            _consumeToggleMapClick = true;
            _audio.PlayClick();
            return;
        }
        if (GetNavButtonRect(2, _lastVirtualWidth).Contains(mousePos))
        {
            _consumeToggleBuildClick = true;
            _audio.PlayClick();
            return;
        }
        if (GetNavButtonRect(3, _lastVirtualWidth).Contains(mousePos))
        {
            _consumeToggleQuestClick = true;
            _audio.PlayClick();
            return;
        }

        if (_inventoryVisible && GetInventoryCloseRect(_lastVirtualWidth).Contains(mousePos))
        {
            _inventoryVisible = false;
            _audio.PlayClick();
            return;
        }
        if (_shopVisible && GetShopCloseRect(_lastVirtualWidth).Contains(mousePos))
        {
            _shopVisible = false;
            _audio.PlayClick();
            return;
        }
        if (_worldMapVisible && GetWorldMapCloseRect(_lastVirtualWidth, _lastVirtualHeight).Contains(mousePos))
        {
            _worldMapVisible = false;
            _audio.PlayClick();
            return;
        }
        if (_placement.BuildModeEnabled && GetBuildCloseRect().Contains(mousePos))
        {
            _consumeToggleBuildClick = true;
            _audio.PlayClick();
            return;
        }
        if (_questLogVisible && GetQuestCloseRect().Contains(mousePos))
        {
            _questLogVisible = false;
            _audio.PlayClick();
            return;
        }

        if (_placement.BuildModeEnabled)
        {
            foreach (var btn in _buildButtons)
            {
                if (btn.Bounds.Contains(mousePos))
                {
                    _placement.SelectBuilding(btn.ActionId);
                    _audio.PlayClick();
                    return;
                }
            }

            if (_saveButton.Bounds.Contains(mousePos))
            {
                _audio.PlayClick();
                return;
            }
            if (_loadButton.Bounds.Contains(mousePos))
            {
                _audio.PlayClick();
                return;
            }
        }

        if (_dialogue.IsOpen && _dialogue.CurrentNode != null)
        {
            var panel = GetDialoguePanelRect(_lastVirtualWidth, _lastVirtualHeight);
            for (int i = 0; i < _dialogue.AvailableChoices.Count; i++)
            {
                var rect = GetDialogueChoiceRect(panel, i, _dialogue.AvailableChoices.Count);
                if (rect.Contains(mousePos))
                {
                    _clickedDialogueChoice = i;
                    _audio.PlayClick();
                    return;
                }
            }
        }

        if (_shopVisible)
        {
            int panelW = 370;
            int px = _lastVirtualWidth - panelW - 8;
            int py = 200;
            int panelH = 340;
            var tabs = new[] { "All", "Materials", "Food", "Luxury", "Trade" };
            for (int i = 0; i < tabs.Length; i++)
            {
                var tabRect = new Rectangle(px + 8 + i * 70, py + 22, 66, 14);
                if (tabRect.Contains(mousePos))
                {
                    _shopCategory = tabs[i];
                    _shopScrollOffset = 0;
                    _audio.PlayClick();
                    return;
                }
            }

            var shopItems = GetShopItemsByCategory();
            int row = 0;
            foreach (var item in shopItems.Skip(_shopScrollOffset).Take(10))
            {
                int rowY = py + 50 + row * 20;
                var buyRect = new Rectangle(px + 170, rowY, 26, 16);
                var sellRect = new Rectangle(px + 200, rowY, 26, 16);
                if (buyRect.Contains(mousePos))
                {
                    if (_inventory.CanBuy(item.Id))
                    {
                        _shopAction = new ShopAction(item.Id, true);
                        _audio.PlayClick();
                    }
                    else
                    {
                        _audio.PlayError();
                    }
                    return;
                }
                if (sellRect.Contains(mousePos))
                {
                    if (_inventory.CanSell(item.Id))
                    {
                        _shopAction = new ShopAction(item.Id, false);
                        _audio.PlayClick();
                    }
                    else
                    {
                        _audio.PlayError();
                    }
                    return;
                }
                row++;
            }

            int barterY = py + panelH - 80;
            var offers = _worldMap.GetCurrentBarterOffers();
            for (int i = 0; i < Math.Min(offers.Count, 5); i++)
            {
                int y = barterY + 18 + i * 18;
                var tradeRect = new Rectangle(px + panelW - 44, y, 36, 14);
                if (tradeRect.Contains(mousePos))
                {
                    if (_inventory.HasItem(offers[i].GiveItemId, offers[i].GiveQuantity))
                    {
                        _barterOfferAction = i;
                        _audio.PlayClick();
                    }
                    else
                    {
                        _audio.PlayError();
                    }
                    return;
                }
            }
        }

        if (_worldMapVisible)
        {
            int index = 0;
            foreach (var city in _worldMap.GetCitiesOrdered())
            {
                var rect = GetWorldMapCityButtonRect(index, _lastVirtualWidth, _lastVirtualHeight);
                if (rect.Contains(mousePos))
                {
                    _travelCityAction = city.Id;
                    _audio.PlayClick();
                    return;
                }
                index++;
            }
        }
    }

    private void DrawTopBar(SpriteBatch spriteBatch, int width)
    {
        DrawVerticalGradient(spriteBatch, new Rectangle(0, 0, width, 28), new Color(40, 34, 26, 236), new Color(18, 16, 12, 236));
        DrawBorder(spriteBatch, new Rectangle(0, 0, width, 28), new Color(134, 116, 86));

        var goldBox = new Rectangle(6, 4, 120, 20);
        DrawVerticalGradient(spriteBatch, goldBox, new Color(66, 54, 30, 220), new Color(34, 26, 14, 220));
        DrawBorder(spriteBatch, goldBox, new Color(170, 146, 92));
        DrawItemIcon(spriteBatch, "gold", new Rectangle(goldBox.X + 4, goldBox.Y + 6, 12, 12), new Color(220, 180, 90));
        spriteBatch.DrawString(_font, _inventory.Money.ToString(), new Vector2(goldBox.X + 20, goldBox.Y + 4), new Color(250, 232, 170));

        var nameBox = new Rectangle(132, 4, 250, 20);
        DrawVerticalGradient(spriteBatch, nameBox, new Color(44, 52, 62, 220), new Color(18, 24, 32, 220));
        DrawBorder(spriteBatch, nameBox, new Color(106, 130, 154));
        spriteBatch.DrawString(_font, $"{_character.Profile.Name} [{_character.Profile.Archetype}]", new Vector2(nameBox.X + 6, nameBox.Y + 4), new Color(205, 228, 248));
        string mode = _placement.BuildModeEnabled ? "Build Mode (B)" : _plot.BuildModeUnlocked ? "Explore (B=build)" : "Explore";
        spriteBatch.DrawString(_font, mode, new Vector2(390, 6), new Color(210, 220, 205));

        // Resource chips
        int resX = 560;
        DrawResourceChip(spriteBatch, resX, 5, "wood", _economy.Resources.Wood, new Color(118, 78, 40));
        DrawResourceChip(spriteBatch, resX + 80, 5, "stone", _economy.Resources.Stone, new Color(142, 142, 148));
        DrawResourceChip(spriteBatch, resX + 160, 5, "food", _economy.Resources.Food, new Color(184, 132, 74));
        string skills = $"Stw{_character.GetSkillLevel("Stewardship")} Trd{_character.GetSkillLevel("Trade")} Lbr{_character.GetSkillLevel("Labor")} Eng{_character.GetSkillLevel("Engineering")}";
        spriteBatch.DrawString(_font, skills, new Vector2(820, 6), new Color(170, 205, 230));

        if (_economy.GoldPerTick > 0 || _economy.FoodPerTick > 0 || _economy.WoodPerTick > 0 || _economy.StonePerTick > 0)
        {
            string prod = $"+{_economy.WoodPerTick}W +{_economy.StonePerTick}S +{_economy.FoodPerTick}F +{_economy.GoldPerTick}G /tick";
            spriteBatch.DrawString(_font, prod, new Vector2(1150, 6), new Color(155, 195, 145));
        }

        string cityLabel = _worldMap.CurrentCity?.Name ?? "Unknown";
        spriteBatch.DrawString(_font, $"City: {cityLabel}", new Vector2(1420, 6), new Color(214, 198, 154));

        DrawNavButton(spriteBatch, GetNavButtonRect(0, width), "Inv", _inventoryVisible);
        DrawNavButton(spriteBatch, GetNavButtonRect(1, width), "Map", _worldMapVisible || OverworldMode);
        DrawNavButton(spriteBatch, GetNavButtonRect(2, width), "Build", _placement.BuildModeEnabled);
        DrawNavButton(spriteBatch, GetNavButtonRect(3, width), "Quest", _questLogVisible);
        _resourceFloats.Draw(spriteBatch, _font);
    }

    private void DrawBuildPanel(SpriteBatch spriteBatch)
    {
        var panel = new Rectangle(4, 30, 220, Math.Max(150, 64 + _buildButtons.Count * 24));
        DrawVerticalGradient(spriteBatch, panel, new Color(24, 30, 34, 220), new Color(15, 18, 20, 220));
        DrawBorder(spriteBatch, panel, new Color(98, 118, 130));
        spriteBatch.DrawString(_font, "Build", new Vector2(10, 34), new Color(205, 220, 230));
        DrawCloseButton(spriteBatch, GetBuildCloseRect());

        foreach (var btn in _buildButtons)
        {
            bool selected = _placement.IsActive && _placement.SelectedBuildingId == btn.ActionId;
            DrawButton(spriteBatch, btn, selected);

            // Show cost next to button
            var def = _catalog.Get(btn.ActionId);
            if (def != null)
            {
                float mult = _character.GetBuildMaterialMultiplier();
                int w = (int)(def.Cost.Wood * mult);
                int s = (int)(def.Cost.Stone * mult);
                int g = (int)(def.Cost.Gold * mult);
                string cost = $"{w}W {s}S {g}G";
                bool canAfford = _economy.Resources.Wood >= w && _economy.Resources.Stone >= s && _economy.Resources.Gold >= g;
                spriteBatch.DrawString(_font, cost, new Vector2(btn.Bounds.Right + 4, btn.Bounds.Y + 4),
                    canAfford ? new Color(160, 185, 160) : new Color(185, 130, 130));
            }
        }
    }

    private void DrawInventoryPanel(SpriteBatch spriteBatch, int virtualWidth, int virtualHeight)
    {
        int panelW = 330;
        int panelH = 260;
        int px = virtualWidth - panelW - 8;
        int py = 28;
        var panel = new Rectangle(px, py, panelW, panelH);
        DrawVerticalGradient(spriteBatch, panel, new Color(30, 28, 24, 225), new Color(14, 14, 12, 225));
        DrawBorder(spriteBatch, panel, new Color(135, 118, 90));
        spriteBatch.DrawString(_font, "Inventory", new Vector2(px + 6, py + 4), new Color(228, 212, 170));
        spriteBatch.DrawString(_font, $"Gold: {_inventory.Money}", new Vector2(px + 200, py + 4), new Color(236, 214, 132));
        DrawCloseButton(spriteBatch, GetInventoryCloseRect(virtualWidth));

        int y = py + 24;
        int totalItems = 0;
        int distinct = 0;
        foreach (var stack in _inventory.EnumerateStacks())
        {
            distinct++;
            totalItems += stack.Quantity;
            DrawItemIcon(spriteBatch, stack.Def.Id, new Rectangle(px + 8, y + 2, 10, 10), new Color(170, 180, 186));
            spriteBatch.DrawString(_font, $"{stack.Def.Name}: {stack.Quantity}", new Vector2(px + 22, y), new Color(218, 220, 210));
            y += 14;
            if (y > py + panelH - 14) break;
        }

        if (distinct == 0)
            spriteBatch.DrawString(_font, "No items in inventory.", new Vector2(px + 8, py + 28), new Color(170, 170, 170));

        spriteBatch.DrawString(_font, $"Stacks: {distinct}  Total: {totalItems}", new Vector2(px + 8, panel.Bottom - 18), new Color(170, 176, 184));
    }

    private void DrawDialoguePanel(SpriteBatch spriteBatch, int virtualWidth, int virtualHeight)
    {
        if (_dialogue.CurrentNode == null) return;
        var panel = GetDialoguePanelRect(virtualWidth, virtualHeight);
        DrawVerticalGradient(spriteBatch, panel, new Color(26, 24, 22, 240), new Color(10, 10, 10, 238));
        DrawBorder(spriteBatch, panel, new Color(146, 124, 96));

        var headerRect = new Rectangle(panel.X + 8, panel.Y + 8, panel.Width - 16, 28);
        DrawVerticalGradient(spriteBatch, headerRect, new Color(62, 46, 33, 220), new Color(33, 24, 18, 220));
        DrawBorder(spriteBatch, headerRect, new Color(168, 142, 108));
        spriteBatch.Draw(_pixel, new Rectangle(headerRect.X + 8, headerRect.Y + 8, 8, 8), new Color(235, 212, 150));
        DrawBorder(spriteBatch, new Rectangle(headerRect.X + 8, headerRect.Y + 8, 8, 8), new Color(85, 68, 40));
        spriteBatch.DrawString(_font, _dialogue.CurrentNode.Speaker, new Vector2(headerRect.X + 22, headerRect.Y + 7), new Color(242, 226, 188));

        int logY = panel.Y + 44;
        var transcript = _dialogue.Transcript;
        int start = Math.Max(0, transcript.Count - 6);
        for (int i = start; i < transcript.Count; i++)
        {
            var line = transcript[i];
            Color c = line.IsPlayer ? new Color(190, 224, 255) : new Color(220, 222, 215);
            var lineRect = new Rectangle(panel.X + 8, logY - 2, panel.Width - 16, 18);
            var lineFill = line.IsPlayer ? new Color(28, 46, 60, 145) : new Color(34, 32, 30, 145);
            spriteBatch.Draw(_pixel, lineRect, lineFill);
            string prefix = $"{line.Speaker}: ";
            string body = line.Text;
            if (i == transcript.Count - 1 && !line.IsPlayer)
            {
                int charCount = Math.Clamp((int)_dialogueRevealChars, 0, body.Length);
                body = body[..charCount];
            }
            spriteBatch.DrawString(_font, prefix + body, new Vector2(panel.X + 12, logY), c);
            logY += 18;
        }

        int choicesStartY = panel.Bottom - 22 - _dialogue.AvailableChoices.Count * 28;
        for (int i = 0; i < _dialogue.AvailableChoices.Count; i++)
        {
            var rect = GetDialogueChoiceRect(panel, i, _dialogue.AvailableChoices.Count);
            bool hovered = _hoveredDialogueChoice == i;
            float pulse = 0.12f * (0.5f + 0.5f * MathF.Sin(_uiTime * 9f + i * 0.8f));
            Color fill = hovered ? new Color(58, 74, 85, 220) : new Color(26, 34, 40, 210);
            if (hovered) fill = Color.Lerp(fill, Color.White, pulse);
            DrawVerticalGradient(spriteBatch, rect, fill, new Color(fill.R / 2, fill.G / 2, fill.B / 2, fill.A));
            DrawBorder(spriteBatch, rect, hovered ? new Color(182, 220, 240) : new Color(86, 112, 128));

            var keyRect = new Rectangle(rect.X + 4, rect.Y + 4, 16, 16);
            DrawVerticalGradient(spriteBatch, keyRect, new Color(84, 96, 108, 230), new Color(56, 64, 74, 230));
            DrawBorder(spriteBatch, keyRect, new Color(172, 188, 204));
            spriteBatch.DrawString(_font, (i + 1).ToString(), new Vector2(keyRect.X + 4, keyRect.Y + 2), new Color(242, 246, 250));

            string text = $"{i + 1}. {_dialogue.AvailableChoices[i].Text}";
            spriteBatch.DrawString(_font, text, new Vector2(rect.X + 26, rect.Y + 4), hovered ? new Color(225, 240, 252) : new Color(180, 210, 235));
        }

        spriteBatch.DrawString(_font, "Click or press number keys", new Vector2(panel.Right - 210, choicesStartY - 16), new Color(138, 160, 175));
    }

    private void DrawShopPanel(SpriteBatch spriteBatch, int virtualWidth, int virtualHeight)
    {
        int panelW = 370;
        int panelH = 340;
        int px = virtualWidth - panelW - 8;
        int py = 200;
        var panel = new Rectangle(px, py, panelW, panelH);
        DrawVerticalGradient(spriteBatch, panel, new Color(28, 26, 20, 225), new Color(16, 14, 10, 225));
        DrawBorder(spriteBatch, panel, new Color(138, 120, 76));
        DrawCloseButton(spriteBatch, GetShopCloseRect(virtualWidth));

        string cityName = _worldMap.CurrentCity?.Name ?? "Market";
        DrawItemIcon(spriteBatch, "gold", new Rectangle(panel.X + 8, panel.Y + 8, 10, 10), new Color(220, 180, 90));
        spriteBatch.DrawString(_font, $"Market - {cityName}", new Vector2(panel.X + 22, panel.Y + 6), new Color(236, 210, 140));

        var city = _worldMap.CurrentCity;
        if (city != null)
            spriteBatch.DrawString(_font, $"Buy x{city.BuyMultiplier:0.00}  Sell x{city.SellMultiplier:0.00}", new Vector2(panel.X + 200, panel.Y + 6), new Color(180, 170, 140));

        var tabs = new[] { "All", "Materials", "Food", "Luxury", "Trade" };
        for (int i = 0; i < tabs.Length; i++)
        {
            var tabRect = new Rectangle(panel.X + 8 + i * 70, panel.Y + 22, 66, 14);
            bool active = _shopCategory.Equals(tabs[i], StringComparison.OrdinalIgnoreCase);
            DrawVerticalGradient(spriteBatch, tabRect, active ? new Color(90, 78, 58, 220) : new Color(44, 38, 28, 210), new Color(24, 20, 14, 210));
            DrawBorder(spriteBatch, tabRect, active ? new Color(196, 168, 116) : new Color(116, 96, 66));
            spriteBatch.DrawString(_font, tabs[i][..Math.Min(5, tabs[i].Length)], new Vector2(tabRect.X + 6, tabRect.Y + 2), active ? new Color(240, 220, 180) : new Color(184, 170, 148));
        }

        spriteBatch.DrawString(_font, "Item          Qty   Buy  Sell", new Vector2(panel.X + 8, panel.Y + 38), new Color(160, 160, 155));

        var shopItems = GetShopItemsByCategory();
        _shopScrollOffset = Math.Clamp(_shopScrollOffset, 0, Math.Max(0, shopItems.Count - 10));
        int row = 0;
        foreach (var item in shopItems.Skip(_shopScrollOffset).Take(10))
        {
            int y = panel.Y + 50 + row * 20;
            int qty = _inventory.Inventory.GetCount(item.Id);
            DrawItemIcon(spriteBatch, item.Id, new Rectangle(panel.X + 8, y + 2, 10, 10), new Color(170, 180, 186));
            spriteBatch.DrawString(_font, $"{item.Name}", new Vector2(panel.X + 22, y), new Color(215, 220, 210));
            spriteBatch.DrawString(_font, $"{qty}", new Vector2(panel.X + 110, y), new Color(200, 210, 200));
            bool canBuy = _inventory.CanBuy(item.Id);
            bool canSell = _inventory.CanSell(item.Id);
            DrawMiniButton(spriteBatch, new Rectangle(panel.X + 170, y, 26, 16), "Buy", canBuy);
            DrawMiniButton(spriteBatch, new Rectangle(panel.X + 200, y, 26, 16), "Sell", canSell);
            spriteBatch.DrawString(_font, $"{_inventory.GetBuyPrice(item.Id)}g/{_inventory.GetSellPrice(item.Id)}g", new Vector2(panel.X + 232, y), new Color(220, 190, 120));
            row++;
        }
        if (shopItems.Count > 10)
        {
            int trackX = panel.Right - 8;
            int trackY = panel.Y + 50;
            int trackH = 200;
            spriteBatch.Draw(_pixel, new Rectangle(trackX, trackY, 3, trackH), new Color(60, 54, 44, 200));
            float t = _shopScrollOffset / (float)Math.Max(1, shopItems.Count - 10);
            int thumbY = trackY + (int)((trackH - 24) * t);
            spriteBatch.Draw(_pixel, new Rectangle(trackX - 1, thumbY, 5, 24), new Color(198, 172, 118, 220));
        }

        int barterY = panel.Y + panelH - 80;
        var barterHeader = new Rectangle(panel.X + 4, barterY - 2, panelW - 8, 16);
        DrawVerticalGradient(spriteBatch, barterHeader, new Color(56, 44, 28, 200), new Color(28, 22, 14, 200));
        DrawBorder(spriteBatch, barterHeader, new Color(155, 130, 86));
        spriteBatch.DrawString(_font, $"Barter Offers ({cityName})", new Vector2(panel.X + 8, barterY), new Color(230, 216, 170));

        var offers = _worldMap.GetCurrentBarterOffers();
        if (offers.Count == 0)
        {
            spriteBatch.DrawString(_font, "No barter offers in this city.", new Vector2(panel.X + 8, barterY + 18), new Color(150, 150, 150));
        }
        for (int i = 0; i < Math.Min(offers.Count, 5); i++)
        {
            var offer = offers[i];
            int y = barterY + 18 + i * 18;
            string giveName = _inventory.ItemDefs.TryGetValue(offer.GiveItemId, out var giveDef) ? giveDef.Name : offer.GiveItemId;
            string recvName = _inventory.ItemDefs.TryGetValue(offer.ReceiveItemId, out var recvDef) ? recvDef.Name : offer.ReceiveItemId;
            bool canTrade = _inventory.HasItem(offer.GiveItemId, offer.GiveQuantity);
            Color textColor = canTrade ? new Color(210, 220, 215) : new Color(140, 140, 140);
            spriteBatch.DrawString(_font, $"{offer.GiveQuantity} {giveName} -> {offer.ReceiveQuantity} {recvName}", new Vector2(panel.X + 8, y), textColor);
            var tradeRect = new Rectangle(panel.Right - 44, y, 36, 14);
            DrawMiniButton(spriteBatch, tradeRect, "Trade", canTrade);
        }
    }

    private void DrawWorldMapPanel(SpriteBatch spriteBatch, int virtualWidth, int virtualHeight)
    {
        var panel = new Rectangle(virtualWidth / 2 - 300, virtualHeight / 2 - 210, 600, 420);
        DrawVerticalGradient(spriteBatch, panel, new Color(36, 28, 20, 238), new Color(16, 12, 10, 238));
        DrawBorder(spriteBatch, panel, new Color(164, 130, 86));
        DrawCloseButton(spriteBatch, GetWorldMapCloseRect(virtualWidth, virtualHeight));
        spriteBatch.DrawString(_font, "World Map (M)", new Vector2(panel.X + 10, panel.Y + 8), new Color(240, 216, 174));
        spriteBatch.DrawString(_font, "Travel to trade hubs for different prices and barter offers", new Vector2(panel.X + 10, panel.Y + 24), new Color(194, 176, 146));
        spriteBatch.DrawString(_font, $"Gold: {_inventory.Money}", new Vector2(panel.X + 440, panel.Y + 8), new Color(236, 214, 132));

        int index = 0;
        foreach (var city in _worldMap.GetCitiesOrdered())
        {
            var rect = GetWorldMapCityButtonRect(index, virtualWidth, virtualHeight);
            bool current = _worldMap.CurrentCity != null && city.Id.Equals(_worldMap.CurrentCity.Id, StringComparison.OrdinalIgnoreCase);
            bool canTravel = !current && _inventory.Money >= city.TravelCost;
            Color fill = current ? new Color(92, 82, 58, 220) : new Color(54, 44, 34, 215);
            DrawVerticalGradient(spriteBatch, rect, fill, new Color(fill.R / 2, fill.G / 2, fill.B / 2, fill.A));
            DrawBorder(spriteBatch, rect, current ? new Color(236, 208, 148) : new Color(132, 110, 82));

            int nodeX = rect.X - 14;
            int nodeY = rect.Y + 14;
            spriteBatch.Draw(_pixel, new Rectangle(nodeX, nodeY, 8, 8), current ? new Color(242, 214, 150) : new Color(138, 126, 114));
            DrawBorder(spriteBatch, new Rectangle(nodeX, nodeY, 8, 8), new Color(70, 62, 54));
            if (index > 0)
                spriteBatch.Draw(_pixel, new Rectangle(nodeX + 3, nodeY - 22, 1, 22), new Color(102, 92, 78, 180));

            spriteBatch.DrawString(_font, city.Name, new Vector2(rect.X + 8, rect.Y + 4), current ? new Color(250, 232, 188) : new Color(214, 200, 170));
            string travelLabel = current ? "Current City" : canTravel ? $"Travel: {city.TravelCost}g" : $"Need: {city.TravelCost}g";
            Color travelColor = current ? new Color(160, 190, 160) : canTravel ? new Color(190, 220, 180) : new Color(220, 160, 160);
            spriteBatch.DrawString(_font, travelLabel, new Vector2(rect.X + 180, rect.Y + 4), travelColor);
            spriteBatch.DrawString(_font, $"Buy x{city.BuyMultiplier:0.00}  Sell x{city.SellMultiplier:0.00}", new Vector2(rect.X + 340, rect.Y + 4), new Color(182, 196, 206));

            // Barter preview
            if (city.BarterOffers.Count > 0)
            {
                string barterPreview = string.Join(" | ", city.BarterOffers.Take(2).Select(o =>
                {
                    string gName = _inventory.ItemDefs.TryGetValue(o.GiveItemId, out var gd) ? gd.Name : o.GiveItemId;
                    string rName = _inventory.ItemDefs.TryGetValue(o.ReceiveItemId, out var rd) ? rd.Name : o.ReceiveItemId;
                    return $"{o.GiveQuantity}{gName[..Math.Min(3, gName.Length)]}->{o.ReceiveQuantity}{rName[..Math.Min(3, rName.Length)]}";
                }));
                spriteBatch.DrawString(_font, barterPreview, new Vector2(rect.X + 8, rect.Y + 18), new Color(155, 165, 170));
            }

            index++;
            if (index >= 8) break;
        }
    }

    private void DrawQuestLog(SpriteBatch spriteBatch, int virtualWidth)
    {
        if (_dialogue.IsOpen) return;
        var panel = new Rectangle(8, _lastVirtualHeight - 310, 470, 300);
        DrawVerticalGradient(spriteBatch, panel, new Color(20, 22, 25, 220), new Color(12, 14, 16, 220));
        DrawBorder(spriteBatch, panel, new Color(95, 110, 124));
        DrawCloseButton(spriteBatch, GetQuestCloseRect());
        spriteBatch.Draw(_pixel, new Rectangle(panel.X + 6, panel.Y + 6, 10, 10), new Color(92, 144, 188));
        DrawBorder(spriteBatch, new Rectangle(panel.X + 6, panel.Y + 6, 10, 10), new Color(180, 214, 242));
        spriteBatch.DrawString(_font, "Quests", new Vector2(panel.X + 20, panel.Y + 4), new Color(205, 220, 235));
        int y = panel.Y + 20;
        foreach (var quest in _quests.GetQuestLog().Take(6))
        {
            bool done = quest.Completed;
            spriteBatch.Draw(_pixel, new Rectangle(panel.X + 6, y + 2, 8, 8), done ? new Color(120, 180, 120) : new Color(100, 118, 132));
            DrawBorder(spriteBatch, new Rectangle(panel.X + 6, y + 2, 8, 8), done ? new Color(182, 230, 182) : new Color(150, 166, 178));
            Color c = done ? new Color(130, 180, 130) : new Color(215, 220, 214);
            spriteBatch.DrawString(_font, quest.Title, new Vector2(panel.X + 18, y), c);
            y += 13;
            foreach (var objective in quest.Objectives.Take(2))
            {
                spriteBatch.Draw(_pixel, new Rectangle(panel.X + 18, y + 4, 4, 4), new Color(138, 156, 174));
                spriteBatch.DrawString(_font, objective, new Vector2(panel.X + 26, y), new Color(170, 176, 184));
                y += 12;
            }
            y += 4;
            if (y > panel.Bottom - 12) break;
        }
    }

    private void DrawCharacterSetup(SpriteBatch spriteBatch, int virtualWidth, int virtualHeight)
    {
        var panel = new Rectangle(virtualWidth / 2 - 260, virtualHeight / 2 - 150, 520, 300);
        DrawVerticalGradient(spriteBatch, panel, new Color(46, 34, 24, 242), new Color(20, 14, 10, 242));
        DrawBorder(spriteBatch, panel, new Color(156, 126, 92));
        spriteBatch.DrawString(_font, "Character Setup", new Vector2(panel.X + 12, panel.Y + 10), new Color(240, 220, 184));
        spriteBatch.DrawString(_font, "Choose archetype: 1 Builder, 2 Merchant, 3 Forester", new Vector2(panel.X + 12, panel.Y + 34), new Color(216, 192, 154));
        DrawSetupOption(spriteBatch, panel.X + 20, panel.Y + 70, "Builder: Engineering + Stewardship", CharacterSetupSelection == 1);
        DrawSetupOption(spriteBatch, panel.X + 20, panel.Y + 104, "Merchant: Trade + Stewardship", CharacterSetupSelection == 2);
        DrawSetupOption(spriteBatch, panel.X + 20, panel.Y + 138, "Forester: Labor + Engineering", CharacterSetupSelection == 3);
        spriteBatch.DrawString(_font, "Press Enter or E to confirm", new Vector2(panel.X + 12, panel.Bottom - 30), new Color(230, 208, 170));
    }

    private void DrawCharacterSetupScene(SpriteBatch spriteBatch, int virtualWidth, int virtualHeight)
    {
        DrawVerticalGradient(spriteBatch, new Rectangle(0, 0, virtualWidth, virtualHeight), new Color(26, 24, 34), new Color(8, 8, 12));
        DrawVerticalGradient(spriteBatch, new Rectangle(0, 0, virtualWidth, virtualHeight / 2), new Color(68, 52, 40, 30), Color.Transparent);

        // moon glow
        int moonX = virtualWidth - 240;
        int moonY = 130;
        for (int i = 0; i < 7; i++)
        {
            int s = 50 + i * 18;
            int a = Math.Max(0, 90 - i * 12);
            spriteBatch.Draw(_pixel, new Rectangle(moonX - s / 2, moonY - s / 2, s, s), new Color(170, 200, 228, a));
        }
        spriteBatch.Draw(_pixel, new Rectangle(moonX - 22, moonY - 22, 44, 44), new Color(214, 228, 236, 220));
        DrawBorder(spriteBatch, new Rectangle(moonX - 22, moonY - 22, 44, 44), new Color(120, 150, 168, 200));

        // drifting stars
        for (int i = 0; i < 80; i++)
        {
            int sx = (int)((i * 137 + 41) % virtualWidth);
            int sy = (int)((i * 61 + 17) % (virtualHeight / 2));
            float twinkle = 0.45f + 0.55f * (0.5f + 0.5f * MathF.Sin(_uiTime * 2.6f + i));
            byte alpha = (byte)(35 + 95 * twinkle);
            int size = (i % 7 == 0) ? 2 : 1;
            spriteBatch.Draw(_pixel, new Rectangle(sx, sy, size, size), new Color((byte)220, (byte)235, (byte)245, alpha));
        }

        // distant hills
        for (int i = 0; i < 8; i++)
        {
            int x = i * (virtualWidth / 8) - 20;
            int peak = 50 + (i % 3) * 20;
            spriteBatch.Draw(_pixel, new Rectangle(x, virtualHeight - 320 + peak, 260, 200), new Color(22, 20, 28, 170));
        }

        // medieval fortress silhouette
        int fortY = virtualHeight - 310;
        int fortX = virtualWidth / 2 - 240;
        spriteBatch.Draw(_pixel, new Rectangle(fortX, fortY, 480, 26), new Color(34, 36, 42, 215));
        DrawBorder(spriteBatch, new Rectangle(fortX, fortY, 480, 26), new Color(58, 62, 70, 220));
        for (int i = 0; i < 17; i++)
        {
            int bx = fortX + 8 + i * 28;
            spriteBatch.Draw(_pixel, new Rectangle(bx, fortY - 8, 12, 8), new Color(40, 42, 50, 220));
        }

        // towers + gatehouse
        spriteBatch.Draw(_pixel, new Rectangle(fortX - 30, fortY - 64, 38, 64), new Color(28, 30, 36, 220));
        spriteBatch.Draw(_pixel, new Rectangle(fortX + 472, fortY - 64, 38, 64), new Color(28, 30, 36, 220));
        spriteBatch.Draw(_pixel, new Rectangle(fortX + 188, fortY - 74, 104, 74), new Color(30, 32, 38, 225));
        DrawBorder(spriteBatch, new Rectangle(fortX + 220, fortY - 26, 40, 26), new Color(72, 74, 84, 220));
        spriteBatch.Draw(_pixel, new Rectangle(fortX + 224, fortY - 24, 32, 24), new Color(18, 18, 22, 220));

        // banners
        int bannerWave = (int)(MathF.Sin(_uiTime * 3f) * 2f);
        spriteBatch.Draw(_pixel, new Rectangle(fortX + 210, fortY - 102, 2, 28), new Color(110, 112, 120));
        spriteBatch.Draw(_pixel, new Rectangle(fortX + 212, fortY - 100, 16 + bannerWave, 8), new Color(132, 36, 36, 210));
        spriteBatch.Draw(_pixel, new Rectangle(fortX + 268, fortY - 102, 2, 28), new Color(110, 112, 120));
        spriteBatch.Draw(_pixel, new Rectangle(fortX + 270, fortY - 100, 16 + bannerWave, 8), new Color(146, 112, 40, 210));

        // tree line
        for (int i = 0; i < 20; i++)
        {
            int tx = 80 + i * 95;
            int ty = virtualHeight - 245 + (i % 3) * 8;
            spriteBatch.Draw(_pixel, new Rectangle(tx, ty, 8, 28), new Color(46, 34, 24, 200));
            spriteBatch.Draw(_pixel, new Rectangle(tx - 10, ty - 20, 28, 20), new Color(22, 36, 26, 205));
            spriteBatch.Draw(_pixel, new Rectangle(tx - 6, ty - 34, 20, 14), new Color(26, 44, 30, 205));
        }

        // campfire + glow
        int fireX = virtualWidth / 2 - 24;
        int fireY = virtualHeight - 210;
        float firePulse = 0.78f + 0.22f * (0.5f + 0.5f * MathF.Sin(_uiTime * 10f));
        for (int i = 0; i < 4; i++)
        {
            int s = 34 + i * 16;
            byte a = (byte)(32 + (3 - i) * 20 * firePulse);
            spriteBatch.Draw(_pixel, new Rectangle(fireX - s / 2, fireY - s / 2, s, s), new Color((byte)180, (byte)110, (byte)44, a));
        }
        spriteBatch.Draw(_pixel, new Rectangle(fireX - 3, fireY - 8, 6, 8), new Color(242, 176, 70, 220));
        spriteBatch.Draw(_pixel, new Rectangle(fireX - 2, fireY - 13, 4, 5), new Color(255, 212, 110, 220));
        spriteBatch.Draw(_pixel, new Rectangle(fireX - 8, fireY - 1, 16, 2), new Color(74, 58, 42, 220));

        // stylized backdrop silhouette band
        for (int i = 0; i < 14; i++)
        {
            int x = i * (virtualWidth / 14);
            int h = 90 + (i % 3) * 28;
            spriteBatch.Draw(_pixel, new Rectangle(x, virtualHeight - 184 - h, 24, h), new Color(18, 20, 24, 190));
            spriteBatch.Draw(_pixel, new Rectangle(x - 6, virtualHeight - 186 - h, 36, 4), new Color(28, 32, 38, 190));
            spriteBatch.Draw(_pixel, new Rectangle(x + 8, virtualHeight - 168 - h / 2, 8, 8), new Color(112, 86, 58, 110));
        }

        // foreground fog strips
        for (int i = 0; i < 4; i++)
        {
            int y = virtualHeight - 210 + i * 22;
            float shift = MathF.Sin(_uiTime * (0.65f + i * 0.2f) + i) * 45f;
            spriteBatch.Draw(_pixel, new Rectangle((int)(-60 + shift), y, virtualWidth + 120, 26), new Color(130, 124, 110, 24));
        }

        var titleRect = new Rectangle(virtualWidth / 2 - 360, 70, 720, 86);
        DrawVerticalGradient(spriteBatch, titleRect, new Color(64, 46, 30, 236), new Color(30, 20, 14, 236));
        DrawBorder(spriteBatch, titleRect, new Color(170, 138, 98));
        spriteBatch.DrawString(_font, "Founding of the March", new Vector2(titleRect.X + 18, titleRect.Y + 14), new Color(244, 226, 184));
        spriteBatch.DrawString(_font, "Choose your origin before entering the frontier town", new Vector2(titleRect.X + 18, titleRect.Y + 40), new Color(212, 188, 148));
        spriteBatch.DrawString(_font, "A new holding awaits your judgment and ambition", new Vector2(titleRect.X + 18, titleRect.Y + 56), new Color(180, 156, 122));

        DrawCharacterSetup(spriteBatch, virtualWidth, virtualHeight);
    }

    private void DrawSetupOption(SpriteBatch spriteBatch, int x, int y, string text, bool selected)
    {
        var rect = new Rectangle(x, y, 470, 26);
        spriteBatch.Draw(_pixel, rect, selected ? new Color(94, 66, 36, 224) : new Color(44, 34, 26, 224));
        DrawBorder(spriteBatch, rect, selected ? new Color(218, 180, 120) : new Color(112, 88, 66));
        spriteBatch.DrawString(_font, text, new Vector2(x + 8, y + 5), new Color(232, 212, 182));
    }

    private void DrawObjectiveHud(SpriteBatch spriteBatch, int virtualWidth)
    {
        if (string.IsNullOrWhiteSpace(ObjectiveHint)) return;
        var panel = new Rectangle(virtualWidth / 2 - 260, 28, 520, 44);
        DrawVerticalGradient(spriteBatch, panel, new Color(22, 30, 34, 225), new Color(10, 16, 20, 225));
        DrawBorder(spriteBatch, panel, new Color(92, 130, 145));

        // Quest marker icon
        float pulse = 0.8f + 0.2f * (0.5f + 0.5f * MathF.Sin(_uiTime * 5f));
        spriteBatch.Draw(_pixel, new Rectangle(panel.X + 8, panel.Y + 8, 6, 6), new Color(255, 220, 110, (int)(220 * pulse)));
        DrawBorder(spriteBatch, new Rectangle(panel.X + 8, panel.Y + 8, 6, 6), new Color(120, 100, 60));

        spriteBatch.DrawString(_font, ObjectiveHint, new Vector2(panel.X + 20, panel.Y + 6), new Color(210, 230, 240));
        if (!string.IsNullOrWhiteSpace(ObjectiveDistanceHint))
            spriteBatch.DrawString(_font, ObjectiveDistanceHint, new Vector2(panel.X + 20, panel.Y + 22), new Color(180, 205, 220));
    }

    private void DrawOverworldHud(SpriteBatch spriteBatch, int virtualWidth, int virtualHeight)
    {
        // Top bar with gold and compass
        DrawVerticalGradient(spriteBatch, new Rectangle(0, 0, virtualWidth, 28), new Color(30, 28, 22, 230), new Color(14, 12, 8, 230));
        DrawBorder(spriteBatch, new Rectangle(0, 0, virtualWidth, 28), new Color(120, 105, 75));

        var goldBox = new Rectangle(6, 4, 120, 20);
        DrawVerticalGradient(spriteBatch, goldBox, new Color(66, 54, 30, 220), new Color(34, 26, 14, 220));
        DrawBorder(spriteBatch, goldBox, new Color(170, 146, 92));
        DrawItemIcon(spriteBatch, "gold", new Rectangle(goldBox.X + 4, goldBox.Y + 6, 12, 12), new Color(220, 180, 90));
        spriteBatch.DrawString(_font, _inventory.Money.ToString(), new Vector2(goldBox.X + 20, goldBox.Y + 4), new Color(250, 232, 170));

        spriteBatch.DrawString(_font, "OVERWORLD", new Vector2(140, 6), new Color(200, 190, 160));

        // City distance indicators
        int cityX = 320;
        foreach (var city in _worldMap.GetCitiesOrdered())
        {
            bool isCurrent = _worldMap.CurrentCity != null && city.Id.Equals(_worldMap.CurrentCity.Id, StringComparison.OrdinalIgnoreCase);
            Color c = isCurrent ? new Color(240, 220, 160) : new Color(180, 175, 160);
            spriteBatch.DrawString(_font, city.Name, new Vector2(cityX, 6), c);
            cityX += 140;
        }

        // Controls hint at bottom
        int y = virtualHeight - 18;
        spriteBatch.Draw(_pixel, new Rectangle(0, y, virtualWidth, 18), new Color(10, 10, 10, 140));
        int x = 8;
        DrawKeyHint(spriteBatch, ref x, y + 2, "WASD", "Move");
        DrawKeyHint(spriteBatch, ref x, y + 2, "E", "Enter City");
        DrawKeyHint(spriteBatch, ref x, y + 2, "M", "Fast Travel");
        DrawKeyHint(spriteBatch, ref x, y + 2, "Esc", "Close");
    }

    private void DrawControlsHint(SpriteBatch spriteBatch, int virtualWidth, int virtualHeight)
    {
        if (_dialogue.IsOpen || CharacterSetupScene) return;
        int y = virtualHeight - 18;
        var bg = new Rectangle(0, y, virtualWidth, 18);
        spriteBatch.Draw(_pixel, bg, new Color(10, 10, 10, 140));

        int x = 8;
        DrawKeyHint(spriteBatch, ref x, y + 2, "WASD", "Move");
        DrawKeyHint(spriteBatch, ref x, y + 2, "E", "Interact");
        DrawKeyHint(spriteBatch, ref x, y + 2, "G", "Gather");
        DrawKeyHint(spriteBatch, ref x, y + 2, "I", "Inventory");
        DrawKeyHint(spriteBatch, ref x, y + 2, "M", "World Map");
        if (_plot.BuildModeUnlocked)
            DrawKeyHint(spriteBatch, ref x, y + 2, "B", "Build");
        DrawKeyHint(spriteBatch, ref x, y + 2, "F5", "Save");
        DrawKeyHint(spriteBatch, ref x, y + 2, "F9", "Load");
        DrawKeyHint(spriteBatch, ref x, y + 2, "Esc", "Back");
    }

    private void DrawKeyHint(SpriteBatch spriteBatch, ref int x, int y, string key, string label)
    {
        var keySize = _font.MeasureString(key);
        int keyW = Math.Max(16, (int)keySize.X + 6);
        var keyRect = new Rectangle(x, y, keyW, 14);
        spriteBatch.Draw(_pixel, keyRect, new Color(60, 58, 52, 200));
        DrawBorder(spriteBatch, keyRect, new Color(110, 106, 96));
        spriteBatch.DrawString(_font, key, new Vector2(x + 3, y + 1), new Color(230, 225, 210));
        spriteBatch.DrawString(_font, label, new Vector2(x + keyW + 4, y + 1), new Color(170, 168, 158));
        var labelSize = _font.MeasureString(label);
        x += keyW + (int)labelSize.X + 14;
    }

    private void DrawPrompt(SpriteBatch spriteBatch, int virtualWidth, int virtualHeight)
    {
        if (string.IsNullOrWhiteSpace(InteractionPrompt)) return;
        var size = _font.MeasureString(InteractionPrompt);
        float pulse = 0.78f + 0.22f * (0.5f + 0.5f * MathF.Sin(_uiTime * 8f));
        var rect = new Rectangle((int)(virtualWidth / 2 - size.X / 2) - 24, virtualHeight - 52, (int)size.X + 48, 30);
        DrawVerticalGradient(spriteBatch, rect, new Color(28, 24, 20, 220), new Color(12, 10, 8, 220));
        DrawBorder(spriteBatch, rect, Color.Lerp(new Color(170, 150, 118), new Color(242, 216, 162), 0.45f * pulse));

        var keyRect = new Rectangle(rect.X + 8, rect.Y + 6, 18, 18);
        DrawVerticalGradient(spriteBatch, keyRect, new Color(84, 78, 66, 230), new Color(44, 40, 34, 230));
        DrawBorder(spriteBatch, keyRect, new Color(210, 190, 152));
        spriteBatch.DrawString(_font, "E", new Vector2(keyRect.X + 5, keyRect.Y + 2), new Color(245, 235, 210));

        spriteBatch.DrawString(_font, InteractionPrompt, new Vector2(rect.X + 32, rect.Y + 8), new Color(235, 230, 214));
    }

    private void DrawResourceChip(SpriteBatch spriteBatch, int x, int y, string itemId, int amount, Color accent)
    {
        var rect = new Rectangle(x, y, 74, 18);
        DrawVerticalGradient(spriteBatch, rect, new Color(38, 34, 28, 210), new Color(22, 20, 16, 210));
        DrawBorder(spriteBatch, rect, new Color(90, 80, 64));
        DrawItemIcon(spriteBatch, itemId, new Rectangle(x + 3, y + 4, 10, 10), accent);
        spriteBatch.DrawString(_font, amount.ToString(), new Vector2(x + 16, y + 2), new Color(220, 215, 200));
    }

    private void DrawControlChip(SpriteBatch spriteBatch, Rectangle rect, string key, string label)
    {
        DrawVerticalGradient(spriteBatch, rect, new Color(56, 64, 72, 220), new Color(30, 34, 40, 220));
        DrawBorder(spriteBatch, rect, new Color(128, 140, 152));
        var keyRect = new Rectangle(rect.X + 3, rect.Y + 2, 16, 14);
        DrawVerticalGradient(spriteBatch, keyRect, new Color(86, 94, 104, 220), new Color(50, 56, 62, 220));
        DrawBorder(spriteBatch, keyRect, new Color(176, 188, 198));
        spriteBatch.DrawString(_font, key, new Vector2(keyRect.X + 5, keyRect.Y + 1), new Color(244, 248, 252));
        spriteBatch.DrawString(_font, label, new Vector2(rect.X + 24, rect.Y + 3), new Color(206, 218, 228));
    }

    private void DrawNavButton(SpriteBatch spriteBatch, Rectangle rect, string label, bool active)
    {
        bool hovered = rect.Contains(_previousMouse.X, _previousMouse.Y);
        Color fill = active ? new Color(94, 96, 64, 225) : new Color(48, 52, 58, 220);
        if (hovered)
            fill = Color.Lerp(fill, Color.White, 0.12f + 0.08f * MathF.Sin(_uiTime * 8f));
        DrawVerticalGradient(spriteBatch, rect, fill, new Color(fill.R / 2, fill.G / 2, fill.B / 2, fill.A));
        DrawBorder(spriteBatch, rect, active ? new Color(240, 218, 126) : new Color(126, 138, 152));
        if (active)
            DrawBorder(spriteBatch, new Rectangle(rect.X - 1, rect.Y - 1, rect.Width + 2, rect.Height + 2), new Color(246, 232, 156, 120));
        spriteBatch.DrawString(_font, label, new Vector2(rect.X + 14, rect.Y + 5), new Color(226, 236, 246));
    }

    private void DrawCloseButton(SpriteBatch spriteBatch, Rectangle rect)
    {
        DrawVerticalGradient(spriteBatch, rect, new Color(98, 58, 58, 230), new Color(60, 28, 28, 230));
        DrawBorder(spriteBatch, rect, new Color(188, 132, 132));
        spriteBatch.DrawString(_font, "X", new Vector2(rect.X + 5, rect.Y + 1), new Color(248, 232, 220));
    }

    private Rectangle GetNavButtonRect(int index, int width)
    {
        int w = 56;
        int h = 22;
        int startX = width - (w + 8) * 4 - 12;
        return new Rectangle(startX + index * (w + 8), 3, w, h);
    }

    private Rectangle GetInventoryCloseRect(int virtualWidth) => new Rectangle(virtualWidth - 26, 32, 16, 16);
    private Rectangle GetShopCloseRect(int virtualWidth) => new Rectangle(virtualWidth - 26, 202, 16, 16);
    private Rectangle GetBuildCloseRect() => new Rectangle(204, 34, 16, 16);
    private Rectangle GetQuestCloseRect() => new Rectangle(456, _lastVirtualHeight - 306, 16, 16);
    private Rectangle GetWorldMapCloseRect(int virtualWidth, int virtualHeight) => new Rectangle(virtualWidth / 2 + 276, virtualHeight / 2 - 206, 16, 16);

    private List<ItemDef> GetShopItemsByCategory()
    {
        return _inventory.ItemDefs.Values
            .Where(d => d.Tags.Contains("material") || d.Tags.Contains("food") || d.Tags.Contains("trade") || d.Tags.Contains("luxury"))
            .Where(d => _shopCategory switch
            {
                "Materials" => d.Tags.Contains("material"),
                "Food" => d.Tags.Contains("food"),
                "Luxury" => d.Tags.Contains("luxury"),
                "Trade" => d.Tags.Contains("trade"),
                _ => true
            })
            .OrderBy(d => d.Name)
            .ToList();
    }

    private void DrawItemIcon(SpriteBatch spriteBatch, string itemId, Rectangle rect, Color fallback)
    {
        if (_sprites.ResourceIcons.TryGetValue(itemId, out var icon))
        {
            spriteBatch.Draw(icon, rect, Color.White);
            return;
        }

        spriteBatch.Draw(_pixel, rect, fallback);
        DrawBorder(spriteBatch, rect, new Color(56, 62, 68));
    }

    private void DrawStatus(SpriteBatch spriteBatch, int virtualWidth, int virtualHeight)
    {
        if (string.IsNullOrWhiteSpace(StatusMessage)) return;
        spriteBatch.DrawString(_font, StatusMessage, new Vector2(virtualWidth / 2f - 170, 30), new Color(245, 210, 120));
    }

    private void DrawToast(SpriteBatch spriteBatch, int virtualWidth, int virtualHeight)
    {
        if (_activeToast == null) return;
        float t = Math.Clamp(_activeToastTime / Math.Max(0.01f, _activeToast.Duration), 0f, 1f);
        float alpha = t > 0.2f ? 1f : t / 0.2f;
        var size = _font.MeasureString(_activeToast.Text);
        var rect = new Rectangle((int)(virtualWidth / 2 - size.X / 2) - 10, 84, (int)size.X + 20, 24);
        spriteBatch.Draw(_pixel, rect, new Color(5, 8, 10, (int)(180 * alpha)));
        DrawBorder(spriteBatch, rect, new Color(140, 150, 160, (int)(220 * alpha)));
        spriteBatch.DrawString(_font, _activeToast.Text, new Vector2(rect.X + 10, rect.Y + 5), _activeToast.Color * alpha);
    }

    private void DrawAtmosphereOverlay(SpriteBatch spriteBatch, int virtualWidth, int virtualHeight)
    {
        DrawVerticalGradient(spriteBatch, new Rectangle(0, 0, virtualWidth, 90), new Color(38, 58, 78, 70), Color.Transparent);
        DrawVerticalGradient(spriteBatch, new Rectangle(0, virtualHeight - 140, virtualWidth, 140), Color.Transparent, new Color(8, 10, 12, 80));
    }

    private void RebuildButtons()
    {
        _buildButtons.Clear();
        int y = 52;
        foreach (var def in _catalog.GetAll().OrderBy(d => d.Category).ThenBy(d => d.Name))
        {
            var color = new Color(def.SpriteColor.R, def.SpriteColor.G, def.SpriteColor.B);
            _buildButtons.Add(new UIButton(def.Name, new Rectangle(8, y, 100, 20), def.Id, color));
            y += 24;
        }

        _saveButton = new UIButton("Save", new Rectangle(8, y + 4, 70, 20), "save", new Color(86, 110, 160));
        _loadButton = new UIButton("Load", new Rectangle(86, y + 4, 70, 20), "load", new Color(160, 95, 90));
    }

    private void DrawButton(SpriteBatch spriteBatch, UIButton button, bool selected)
    {
        bool hovered = _hoveredActionId == button.ActionId;
        Color fill = new Color(40, 45, 44, 220);
        if (hovered) fill = new Color(62, 72, 70, 220);
        if (selected) fill = new Color(84, 95, 64, 220);
        if (hovered)
        {
            float pulse = 0.13f + 0.08f * MathF.Sin(_uiTime * 8f);
            fill = Color.Lerp(fill, Color.White, pulse);
        }

        spriteBatch.Draw(_pixel, button.Bounds, fill);
        DrawBorder(spriteBatch, button.Bounds, hovered ? new Color(220, 225, 190) : new Color(105, 120, 112));
        if (selected)
            DrawBorder(spriteBatch, new Rectangle(button.Bounds.X - 1, button.Bounds.Y - 1, button.Bounds.Width + 2, button.Bounds.Height + 2), new Color(230, 210, 110));
        spriteBatch.Draw(_pixel, new Rectangle(button.Bounds.X + 3, button.Bounds.Y + 4, 6, 12), button.AccentColor);
        spriteBatch.DrawString(_font, button.Label, new Vector2(button.Bounds.X + 13, button.Bounds.Y + 4), new Color(228, 232, 218));
    }

    private void DrawMiniButton(SpriteBatch spriteBatch, Rectangle rect, string text)
    {
        DrawMiniButton(spriteBatch, rect, text, true);
    }

    private void DrawMiniButton(SpriteBatch spriteBatch, Rectangle rect, string text, bool enabled)
    {
        Color fill = enabled ? new Color(52, 58, 60, 220) : new Color(30, 32, 34, 200);
        Color border = enabled ? new Color(120, 130, 132) : new Color(70, 76, 80);
        Color glyph = enabled ? Color.White : new Color(130, 136, 140);
        spriteBatch.Draw(_pixel, rect, fill);
        DrawBorder(spriteBatch, rect, border);
        string glyphText = text switch
        {
            "Buy" => "+",
            "Sell" => "-",
            "Trade" => "T",
            _ => text.Length > 0 ? text[..1] : "?"
        };
        spriteBatch.DrawString(_font, glyphText, new Vector2(rect.X + 9, rect.Y + 1), glyph);
    }

    private void DrawVerticalGradient(SpriteBatch spriteBatch, Rectangle area, Color top, Color bottom)
    {
        for (int i = 0; i < area.Height; i++)
        {
            float t = i / (float)Math.Max(1, area.Height - 1);
            Color line = Color.Lerp(top, bottom, t);
            spriteBatch.Draw(_pixel, new Rectangle(area.X, area.Y + i, area.Width, 1), line);
        }
    }

    private void DrawBorder(SpriteBatch spriteBatch, Rectangle rect, Color color)
    {
        spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Y, rect.Width, 1), color);
        spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Bottom - 1, rect.Width, 1), color);
        spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Y, 1, rect.Height), color);
        spriteBatch.Draw(_pixel, new Rectangle(rect.Right - 1, rect.Y, 1, rect.Height), color);
    }

    private void UpdateToast(float dt)
    {
        if (_activeToast == null && _toastQueue.Count > 0)
        {
            _activeToast = _toastQueue.Dequeue();
            _activeToastTime = _activeToast.Duration;
        }

        if (_activeToast != null)
        {
            _activeToastTime -= dt;
            if (_activeToastTime <= 0f)
            {
                _activeToast = null;
                _activeToastTime = 0f;
            }
        }
    }

    private void UpdateDialogueReveal(float dt)
    {
        _dialogueBlipCooldown = Math.Max(0f, _dialogueBlipCooldown - dt);

        if (_dialogue.CurrentNode == null)
        {
            _dialogueNodeId = "";
            _dialogueRevealChars = 0f;
            _lastDialogueRevealCharCount = 0;
            return;
        }

        if (_dialogueNodeId != _dialogue.CurrentNode.Id)
        {
            _dialogueNodeId = _dialogue.CurrentNode.Id;
            _dialogueRevealChars = 0f;
            _lastDialogueRevealCharCount = 0;
        }
        else
        {
            _dialogueRevealChars += dt * 42f;
            var transcript = _dialogue.Transcript;
            if (transcript.Count > 0)
            {
                var line = transcript[^1];
                if (!line.IsPlayer)
                {
                    int currentChars = Math.Clamp((int)_dialogueRevealChars, 0, line.Text.Length);
                    if (currentChars > _lastDialogueRevealCharCount &&
                        currentChars % 3 == 0 &&
                        _dialogueBlipCooldown <= 0f)
                    {
                        _audio.PlayDialogueBlip(DialogueBlipVariant);
                        _dialogueBlipCooldown = 0.055f;
                    }
                    _lastDialogueRevealCharCount = currentChars;
                }
            }
        }
    }

    private static Rectangle GetDialoguePanelRect(int virtualWidth, int virtualHeight)
    {
        int w = 900;
        int h = 300;
        int x = (virtualWidth - w) / 2;
        int y = virtualHeight - h - 18;
        return new Rectangle(x, y, w, h);
    }

    private static Rectangle GetDialogueChoiceRect(Rectangle panel, int index, int totalChoices)
    {
        int choicesStartY = panel.Bottom - 22;
        choicesStartY -= 28 * Math.Max(1, totalChoices);
        return new Rectangle(panel.X + 12, choicesStartY + index * 28, panel.Width - 24, 22);
    }

    private static Rectangle GetWorldMapCityButtonRect(int index, int virtualWidth, int virtualHeight)
    {
        int panelX = virtualWidth / 2 - 300;
        int panelY = virtualHeight / 2 - 210;
        return new Rectangle(panelX + 18, panelY + 52 + index * 56, 564, 48);
    }
}

public sealed record UIButton(string Label, Rectangle Bounds, string ActionId, Color AccentColor);
public sealed record ShopAction(string ItemId, bool Buy);
public sealed record UiToast(string Text, Color Color, float Duration);
