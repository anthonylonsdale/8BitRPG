using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CastleBuilder.Engine;
using CastleBuilder.Models;
using CastleBuilder.Rendering;
using CastleBuilder.Services;
using CastleBuilder.UI;
using CastleBuilder.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CastleBuilder;

public enum GameMode
{
    InTown,
    OnWorldMap
}

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;

    private VirtualScreen _virtualScreen = null!;
    private CameraService _camera = null!;
    private InputService _input = null!;

    private MapService _map = null!;
    private BuildingCatalog _catalog = null!;
    private BuildingManager _buildingManager = null!;
    private EconomyService _economy = null!;
    private SaveLoadService _saveLoad = null!;
    private AudioManager _audioManager = null!;
    private InventoryService _inventory = null!;
    private QuestService _quests = null!;
    private DialogueService _dialogue = null!;
    private ReputationService _reputation = null!;
    private CharacterService _character = null!;
    private WorldMapService _worldMap = null!;
    private NpcService _npcs = null!;
    private LocationService _locations = null!;
    private PlayerService _player = null!;
    private PlacementService _placement = null!;
    private CastlePlotRegion _plot = null!;
    private TownGenerator _townGenerator = null!;

    private SpriteGenerator _spriteGenerator = null!;
    private ParticleSystem _particleSystem = null!;
    private RenderSystem _renderSystem = null!;
    private UISystem _uiSystem = null!;
    private ProceduralAudio _proceduralAudio = null!;
    private OverworldService _overworld = null!;
    private OverworldRenderer _overworldRenderer = null!;
    private GameMode _gameMode = GameMode.InTown;

    private double _simAccumulator;
    private const double SimStep = 1.0 / 60.0;
    private string _statusMessage = "";
    private float _statusMessageTimer;
    private int _setupSelection = 1;
    private bool _isSetupScene = true;
    private const float AutoSaveIntervalSeconds = 20f;
    private float _autoSaveTimer;
    private float _autoSaveToastCooldown;
    private bool _saveDirty;
    private Vector2 _lastSavedPlayerPos;

    private const int MapWidth = 64;
    private const int MapHeight = 64;
    private float _economyTickTimer;
    private const float EconomyTickIntervalSeconds = 5f;
    private bool _hasClickMoveTarget;
    private Vector2 _clickMoveTarget;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
    }

    protected override void Initialize()
    {
        _graphics.PreferredBackBufferWidth = 2560;
        _graphics.PreferredBackBufferHeight = 1440;
        _graphics.ApplyChanges();
        Window.Title = "Castle Builder";

        _virtualScreen = new VirtualScreen(1920, 1080);
        _camera = new CameraService();
        _input = new InputService();

        _map = new MapService();
        _catalog = new BuildingCatalog();
        _economy = new EconomyService();
        _inventory = new InventoryService();
        _quests = new QuestService();
        _dialogue = new DialogueService();
        _reputation = new ReputationService();
        _character = new CharacterService();
        _worldMap = new WorldMapService();
        _npcs = new NpcService();
        _locations = new LocationService();
        _plot = new CastlePlotRegion();

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _virtualScreen.Initialize(GraphicsDevice);

        _catalog.Load(Path.Combine(Content.RootDirectory, "Data", "buildings.json"));
        _inventory.LoadDefinitions(Path.Combine(Content.RootDirectory, "Data", "items.json"));
        _quests.LoadDefinitions(Path.Combine(Content.RootDirectory, "Data", "quests.json"), _inventory);
        _quests.Signal += OnQuestSignal;
        _dialogue.Load(Path.Combine(Content.RootDirectory, "Data", "dialogues.json"));
        _npcs.Load(Path.Combine(Content.RootDirectory, "Data", "npcs.json"));
        _locations.Load(Path.Combine(Content.RootDirectory, "Data", "locations.json"));
        _worldMap.Load(Path.Combine(Content.RootDirectory, "Data", "cities.json"));

        var plotLoc = _locations.Get("castle_plot")!;
        var townLoc = _locations.Get("town_area")!;
        var markerLoc = _locations.Get("castle_plot_excavation_marker")!;
        _plot.Configure(plotLoc, townLoc, markerLoc);

        _buildingManager = new BuildingManager(_catalog);
        _townGenerator = new TownGenerator(_map, _buildingManager, _catalog);
        _player = new PlayerService(_map, _buildingManager, _npcs);
        _placement = new PlacementService(_catalog, _buildingManager, _map, _economy, _inventory, _plot, _character);
        _overworld = new OverworldService();
        _overworld.Generate(_worldMap.Cities.Values);
        _saveLoad = new SaveLoadService("save.json");

        var saveData = _saveLoad.Load();
        if (saveData != null && saveData.GroundTiles != null)
        {
            _worldMap.LoadState(saveData.World.CurrentCityId);
            // Try loading current city from per-city save
            var citySave = saveData.CityMaps?.Find(c =>
                c.CityId.Equals(_worldMap.CurrentCityId, StringComparison.OrdinalIgnoreCase));
            if (citySave?.GroundTiles != null)
            {
                _map.LoadTiles(citySave.GroundTiles, citySave.MapWidth, citySave.MapHeight);
                _buildingManager.LoadBuildings(citySave.Buildings);
            }
            else
            {
                _map.LoadTiles(saveData.GroundTiles, saveData.MapWidth, saveData.MapHeight);
                _buildingManager.LoadBuildings(saveData.Buildings);
            }
            _economy.Resources = new Resources(saveData.Resources.Wood, saveData.Resources.Stone, saveData.Resources.Food, saveData.Resources.Gold);
            _economy.RecalculateFromBuildings(_buildingManager);
            _inventory.LoadState(saveData.Player);
            _player.SpawnAt(saveData.Player.TileX, saveData.Player.TileY);
            _quests.LoadState(saveData.Quests);
            _plot.Load(saveData.World);
            _npcs.ApplySave(saveData.Npcs);
            _reputation.Load(saveData.Reputation);
            _character.Load(saveData.Character);
            _npcs.SetActiveCity(_worldMap.CurrentCityId);
            _gameMode = (GameMode)saveData.World.GameMode;
            _player.Player.OverworldPosition = new Vector2(
                saveData.World.OverworldPlayerX,
                saveData.World.OverworldPlayerY);
        }
        else
        {
            _map.Initialize(MapWidth, MapHeight);
            _worldMap.StartNewGame();
            _townGenerator.Generate(_worldMap.CurrentCityId, MapWidth, MapHeight);
            _economy.RecalculateFromBuildings(_buildingManager);
            _inventory.SetStartingState(120);
            _player.SpawnAt(30.5f, 30.5f);
            _quests.StartNewGame();
            foreach (var npc in _npcs.AllNpcs)
                _reputation.Set(npc.Id, 0);
            _character.StartNewUnconfigured();
            _npcs.SetActiveCity(_worldMap.CurrentCityId);
            PositionNpcsNearBuildings();
        }
        SyncPlotFlagsFromQuest();
        _isSetupScene = !_character.Profile.IsConfigured;

        _spriteGenerator = new SpriteGenerator();
        _spriteGenerator.Generate(GraphicsDevice, _catalog.GetAll());
        _particleSystem = new ParticleSystem();
        _renderSystem = new RenderSystem(_map, _buildingManager, _placement, _spriteGenerator, _particleSystem, _player, _npcs, _plot, _quests, _locations);
        _renderSystem.LoadContent(GraphicsDevice);
        _overworldRenderer = new OverworldRenderer(_overworld, _spriteGenerator);
        _overworldRenderer.LoadContent(GraphicsDevice);
        var uiFont = Content.Load<SpriteFont>("DefaultFont");
        _overworldRenderer.SetFont(uiFont);

        _proceduralAudio = new ProceduralAudio();
        _audioManager = new AudioManager(_proceduralAudio);
        if (_isSetupScene)
            _audioManager.StartSetupTheme();
        else
            _audioManager.StartAmbient();

        _uiSystem = new UISystem(
            _inventory,
            _placement,
            _catalog,
            _saveLoad,
            _map,
            _buildingManager,
            _audioManager,
            _spriteGenerator,
            _dialogue,
            _quests,
            _plot,
            _character,
            _worldMap,
            _economy);
        _uiSystem.LoadContent(GraphicsDevice, uiFont);
        _renderSystem.InitializeCitizens(new Point(MapWidth / 2, MapHeight / 2));

        _camera.JumpTo(_player.GetWorldScreenPosition());
        _lastSavedPlayerPos = _player.Player.TilePosition;
        _saveDirty = false;
    }

    protected override void Update(GameTime gameTime)
    {
        _input.Update();

        Vector2 windowMousePos = new(_input.Mouse.X, _input.Mouse.Y);
        Vector2 virtualMousePos = _virtualScreen.WindowToVirtual(windowMousePos, GraphicsDevice);
        MouseState virtualMouse = new(
            (int)virtualMousePos.X, (int)virtualMousePos.Y,
            _input.Mouse.ScrollWheelValue,
            _input.Mouse.LeftButton, _input.Mouse.MiddleButton, _input.Mouse.RightButton,
            _input.Mouse.XButton1, _input.Mouse.XButton2);

        if (_isSetupScene)
        {
            HandleCharacterSetup();
            _uiSystem.CharacterSetupScene = true;
            _uiSystem.CharacterSetupVisible = true;
            _uiSystem.CharacterSetupSelection = _setupSelection;
            _uiSystem.Update(virtualMouse, gameTime);

            if (_character.Profile.IsConfigured)
            {
                _isSetupScene = false;
                _uiSystem.CharacterSetupScene = false;
                _uiSystem.CharacterSetupVisible = false;
                _audioManager.StartAmbient();
                _camera.JumpTo(_player.GetWorldScreenPosition());
                MarkSaveDirty();
                SaveNow(true);
                SetStatus("Entered the frontier town.");
            }

            base.Update(gameTime);
            return;
        }

        if (_input.CancelPressed)
        {
            if (_gameMode == GameMode.OnWorldMap)
            {
                if (_uiSystem.WorldMapVisible)
                    _uiSystem.CloseWorldMap();
                else
                {
                    // Return to town from overworld
                    var city = _worldMap.CurrentCity;
                    if (city != null)
                        EnterCity(city);
                }
            }
            else if (_dialogue.IsOpen)
                _dialogue.Close();
            else if (_placement.IsActive)
                _placement.Cancel();
            else if (_placement.BuildModeEnabled)
                _placement.SetBuildMode(false);
            else
                Exit();
        }

        _uiSystem.CharacterSetupScene = false;
        _uiSystem.CharacterSetupVisible = false;
        Vector2 worldMousePos = _camera.ScreenToWorld(virtualMousePos, _virtualScreen.VirtualWidth, _virtualScreen.VirtualHeight);
        Point hoveredTile = IsometricHelper.ScreenToTile(worldMousePos);
        _renderSystem.CursorTile = hoveredTile;

        _simAccumulator += gameTime.ElapsedGameTime.TotalSeconds;
        while (_simAccumulator >= SimStep)
        {
            if (_gameMode == GameMode.OnWorldMap)
                FixedOverworldSimStep((float)SimStep);
            else
                FixedSimStep((float)SimStep);
            _simAccumulator -= SimStep;
        }

        if (_gameMode == GameMode.OnWorldMap)
        {
            var owScreenPos = _overworldRenderer.GetPlayerScreenPosition(_player.Player.OverworldPosition);
            _camera.Update(gameTime, _input.Mouse, _input.PreviousMouse, owScreenPos);
            _overworldRenderer.Update(gameTime, _player.Player.OverworldPosition);
            _audioManager.SetTownCrowdMurmur(false);

            var nearbyCity = _overworld.GetNearbyCity(_player.Player.OverworldPosition, 3f);
            var cityAt = _overworld.GetCityAt(_player.Player.OverworldPosition);
            _uiSystem.InteractionPrompt = cityAt != null ? $"E: Enter {cityAt.Name}" : "";
            _uiSystem.OverworldMode = true;
            _uiSystem.OverworldNearbyCity = nearbyCity;

            HandleOverworldInput();
        }
        else
        {
            _camera.Update(gameTime, _input.Mouse, _input.PreviousMouse, _player.GetWorldScreenPosition());
            _renderSystem.ViewZoom = _camera.Zoom;
            _renderSystem.Update(gameTime);
            _audioManager.SetTownCrowdMurmur(true);

            var nearbyNpc = _npcs.GetNearestInteractable(_player.Player.TilePosition, _player.Player.InteractionRadius);
            _uiSystem.InteractionPrompt = nearbyNpc != null
                ? $"E: Talk to {nearbyNpc.Name}"
                : (CanExcavateNow() ? "E: Excavate Site" : "");
            UpdateObjectiveHint();
            _uiSystem.OverworldMode = false;

            HandleDialogueChoiceInput();
            HandleShopActions();
            HandleWorldMapActions();
            HandleGlobalInputs();
            HandleClickToMove(hoveredTile);
            HandlePlacement(hoveredTile);
        }

        if (_statusMessageTimer > 0f)
        {
            _statusMessageTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_statusMessageTimer <= 0f) _statusMessage = "";
        }
        _uiSystem.StatusMessage = _statusMessage;

        _uiSystem.HoveredTile = hoveredTile;
        _uiSystem.Update(virtualMouse, gameTime);

        UpdateAutoSave((float)gameTime.ElapsedGameTime.TotalSeconds);

        base.Update(gameTime);
    }

    private void FixedSimStep(float dt)
    {
        Vector2 moveAxis = _input.MoveAxis;
        if (moveAxis != Vector2.Zero)
        {
            _hasClickMoveTarget = false;
        }
        else if (_hasClickMoveTarget)
        {
            Vector2 toTarget = _clickMoveTarget - _player.Player.TilePosition;
            if (toTarget.LengthSquared() < 0.08f)
            {
                _hasClickMoveTarget = false;
            }
            else
            {
                toTarget.Normalize();
                moveAxis = toTarget;
            }
        }

        _player.UpdateFixed(dt, moveAxis);
        _npcs.UpdateWander(dt, _map, _buildingManager);
        foreach (var entered in _locations.UpdateAndGetEntered(_player.Player.TilePosition))
            _quests.OnEnterLocation(entered);
        _quests.EvaluatePassiveObjectives();
        SyncPlotFlagsFromQuest();

        if (_plot.Contains(_player.Player.TilePosition) && !_plot.IsGranted)
            SetStatus("This land is not yet granted.");

        if (Vector2.DistanceSquared(_player.Player.TilePosition, _lastSavedPlayerPos) >= 1.0f)
            MarkSaveDirty();

        _economyTickTimer += dt;
        if (_economyTickTimer >= EconomyTickIntervalSeconds)
        {
            _economyTickTimer -= EconomyTickIntervalSeconds;
            if (_buildingManager.Buildings.Count > 0)
            {
                var before = _economy.Resources.Clone();
                _economy.Tick();
                SpawnEconomyResourceFloats(before, _economy.Resources);
                MarkSaveDirty();
            }
        }
    }

    private void FixedOverworldSimStep(float dt)
    {
        _player.UpdateFixedOverworld(dt, _input.MoveAxis, _overworld);
    }

    private void HandleOverworldInput()
    {
        if (_input.InteractPressed)
        {
            var cityAt = _overworld.GetCityAt(_player.Player.OverworldPosition);
            if (cityAt != null)
                EnterCity(cityAt);
        }

        if (_input.ToggleWorldMapPressed || _uiSystem.ConsumeToggleMapClick())
        {
            // Tab opens fast travel panel
            _uiSystem.ToggleWorldMap();
        }

        if (_input.CancelPressed)
            _uiSystem.CloseWorldMap();

        // Handle fast travel from world map panel while on overworld
        string? travelCityId = _uiSystem.ConsumeTravelCityAction();
        if (!string.IsNullOrWhiteSpace(travelCityId))
        {
            var city = _worldMap.GetCity(travelCityId);
            if (city != null && _inventory.SpendMoney(city.TravelCost))
            {
                _player.Player.OverworldPosition = new Vector2(city.WorldX, city.WorldY);
                _player.Player.Velocity = Vector2.Zero;
                _audioManager.PlayTravel();
                _character.GainSkillXp("Trade", 6);
                MarkSaveDirty();
                _uiSystem.CloseWorldMap();
                var owScreenPos = _overworldRenderer.GetPlayerScreenPosition(_player.Player.OverworldPosition);
                _camera.JumpTo(owScreenPos);
                _uiSystem.PushToast($"Traveled to {city.Name}", new Color(196, 220, 244), 2f);
            }
            else if (city != null)
            {
                _audioManager.PlayError();
                SetStatus($"Need {city.TravelCost} gold to travel to {city.Name}.");
            }
        }
    }

    private void SwitchToOverworld()
    {
        if (_gameMode == GameMode.OnWorldMap) return;
        _gameMode = GameMode.OnWorldMap;
        _dialogue.Close();
        _uiSystem.SetShopVisible(false);
        _uiSystem.CloseWorldMap();
        _placement.SetBuildMode(false);

        // Place player on overworld at current city's world position
        var city = _worldMap.CurrentCity;
        if (city != null)
            _player.Player.OverworldPosition = new Vector2(city.WorldX, city.WorldY);
        _player.Player.Velocity = Vector2.Zero;

        var owScreenPos = _overworldRenderer.GetPlayerScreenPosition(_player.Player.OverworldPosition);
        _camera.JumpTo(owScreenPos);
        MarkSaveDirty();
        SetStatus("Entered the overworld.");
    }

    private void EnterCity(CityDef city)
    {
        _gameMode = GameMode.InTown;
        _uiSystem.CloseWorldMap();

        // Update current city and regenerate
        string prevCityId = _worldMap.CurrentCityId;
        _worldMap.LoadState(city.Id);
        RegenerateTownForCity(city.Id);

        // Spawn at city spawn point
        _player.SpawnAt(city.SpawnTileX + 0.5f, city.SpawnTileY + 0.5f);
        _player.Player.Velocity = Vector2.Zero;
        _camera.JumpTo(_player.GetWorldScreenPosition());

        SyncPlotFlagsFromQuest();
        _audioManager.PlayTravel();
        MarkSaveDirty();
        SetStatus($"Entered {city.Name}.");
        _uiSystem.PushToast($"Arrived: {city.Name}", new Color(196, 220, 244), 2f);
    }

    private void HandleGlobalInputs()
    {
        if (_input.ToggleInventoryPressed || _uiSystem.ConsumeToggleInventoryClick())
            _uiSystem.ToggleInventory();
        if (_input.ToggleWorldMapPressed || _uiSystem.ConsumeToggleMapClick())
            SwitchToOverworld();
        if (_uiSystem.ConsumeToggleBuildClick() && _plot.BuildModeUnlocked)
            _placement.SetBuildMode(!_placement.BuildModeEnabled);
        if (_uiSystem.ConsumeToggleQuestClick())
            _uiSystem.ToggleQuestLog();

        if (_input.GatherPressed)
        {
            if (_locations.IsInside("forest_grove", _player.Player.TilePosition))
            {
                int gain = 3 + _character.GetGatherBonus("wood");
                _inventory.AddItem("wood", gain);
                _uiSystem.SpawnResourceFloat("wood", gain);
                _character.GainSkillXp("Labor", 4);
                _audioManager.PlayClick();
                MarkSaveDirty();
                SetStatus($"Gathered wood (+{gain}).");
            }
            else if (_locations.IsInside("stone_outcrop", _player.Player.TilePosition))
            {
                int gain = 2 + _character.GetGatherBonus("stone");
                _inventory.AddItem("stone", gain);
                _uiSystem.SpawnResourceFloat("stone", gain);
                _character.GainSkillXp("Labor", 4);
                _audioManager.PlayClick();
                MarkSaveDirty();
                SetStatus($"Gathered stone (+{gain}).");
            }
        }

        if (_input.InteractPressed)
        {
            var nearbyNpc = _npcs.GetNearestInteractable(_player.Player.TilePosition, _player.Player.InteractionRadius);
            if (nearbyNpc != null)
            {
                _uiSystem.DialogueBlipVariant = GetDialogueVariantForRole(nearbyNpc.Role);
                _dialogue.StartDialogue(nearbyNpc.Id, nearbyNpc.DialogueId, _quests, _inventory, _reputation);
                _uiSystem.SetShopVisible(false);
            }
            else if (CanExcavateNow())
            {
                PerformExcavation();
            }
        }

        if (_input.ToggleBuildModePressed)
        {
            if (!_plot.BuildModeUnlocked)
            {
                SetStatus("Build mode is locked. Progress the campaign.");
            }
            else if (!_plot.Contains(_player.Player.TilePosition))
            {
                SetStatus("Move inside the castle plot to enter build mode.");
            }
            else
            {
                _placement.SetBuildMode(!_placement.BuildModeEnabled);
                _uiSystem.SetShopVisible(false);
            }
        }

        if (_input.QuickSavePressed)
            SaveNow();
        if (_input.QuickLoadPressed)
            LoadNow();
    }

    private void HandlePlacement(Point hoveredTile)
    {
        if (!_placement.BuildModeEnabled) return;

        _placement.UpdateGhost(hoveredTile);
        if (_input.LeftClickPressed && !_uiSystem.MouseOverUI)
        {
            int before = _buildingManager.Buildings.Count;
            bool ok = _placement.TryPlace();
            if (ok)
            {
                _audioManager.PlayPlace();
                _character.GainSkillXp("Engineering", 5);
                _economy.RecalculateFromBuildings(_buildingManager);
                MarkSaveDirty();
                SaveNow(true);
                if (_buildingManager.Buildings.Count > before)
                    _renderSystem.SpawnPlacementDust(_buildingManager.Buildings[^1]);
            }
            else
            {
                _audioManager.PlayError();
            }
        }

        if (_input.RightClickPressed)
            _placement.Cancel();
    }

    private void HandleClickToMove(Point hoveredTile)
    {
        if (_placement.BuildModeEnabled) return;
        if (_dialogue.IsOpen) return;
        if (_uiSystem.ShopVisible || _uiSystem.WorldMapVisible) return;
        if (_input.LeftClickPressed && !_uiSystem.MouseOverUI && IsWalkableTile(hoveredTile))
        {
            _clickMoveTarget = new Vector2(hoveredTile.X + 0.5f, hoveredTile.Y + 0.5f);
            _hasClickMoveTarget = true;
        }
    }

    private bool IsWalkableTile(Point tile)
    {
        if (!_map.InBounds(tile)) return false;
        if (_map.GroundTiles[tile.X, tile.Y] == MapService.GroundWater) return false;
        if (_buildingManager.IsTileOccupied(tile)) return false;
        return true;
    }

    private void HandleDialogueChoiceInput()
    {
        int? choice = _uiSystem.ConsumeDialogueChoiceClick();
        if (!choice.HasValue && _dialogue.IsOpen)
        {
            for (int i = 0; i < 5; i++)
            {
                if (_input.IsKeyPressed(Keys.D1 + i))
                {
                    choice = i;
                    break;
                }
            }
        }

        if (choice.HasValue)
        {
            var events = _dialogue.Choose(choice.Value, _quests, _inventory, _reputation);
            DispatchDialogueEvents(events);
            _quests.EvaluatePassiveObjectives();
            SyncPlotFlagsFromQuest();
        }
    }

    private void HandleShopActions()
    {
        var action = _uiSystem.ConsumeShopAction();
        if (action == null) return;

        ShopTransactionResult result = action.Buy
            ? _inventory.TryBuy(action.ItemId, 1)
            : _inventory.TrySell(action.ItemId, 1);
        if (result != ShopTransactionResult.Success)
        {
            _audioManager.PlayError();
            SetStatus(result switch
            {
                ShopTransactionResult.NotEnoughMoney => "Not enough gold.",
                ShopTransactionResult.NotEnoughItems => "You do not have that item.",
                ShopTransactionResult.InventoryFull => "Inventory capacity reached.",
                ShopTransactionResult.UnknownItem => "This item cannot be traded.",
                _ => "Trade failed."
            });
        }
        else
        {
            _audioManager.PlayClick();
            _character.GainSkillXp("Trade", 2);
            MarkSaveDirty();
        }
    }

    private void HandleWorldMapActions()
    {
        int? barterOffer = _uiSystem.ConsumeBarterOfferAction();
        if (barterOffer.HasValue)
        {
            var barterResult = _worldMap.TryExecuteBarter(barterOffer.Value, _inventory);
            if (barterResult == BarterResult.Success)
            {
                _audioManager.PlayBarter();
                _character.GainSkillXp("Trade", 4);
                MarkSaveDirty();
                _uiSystem.PushToast("Barter complete.", new Color(196, 226, 186), 1.6f);
                SaveNow(true);
            }
            else
            {
                _audioManager.PlayError();
                SetStatus(barterResult switch
                {
                    BarterResult.NotEnoughItems => "Missing goods for this barter.",
                    BarterResult.InventoryFull => "Inventory capacity reached.",
                    _ => "Barter failed."
                });
            }
        }

        string? travelCityId = _uiSystem.ConsumeTravelCityAction();
        if (string.IsNullOrWhiteSpace(travelCityId)) return;

        if (_worldMap.TryTravel(travelCityId, _inventory, _player))
        {
            RegenerateTownForCity(_worldMap.CurrentCityId);
            _camera.JumpTo(_player.GetWorldScreenPosition());
            _audioManager.PlayTravel();
            _character.GainSkillXp("Trade", 6);
            MarkSaveDirty();
            SyncPlotFlagsFromQuest();
            _uiSystem.CloseWorldMap();
            var city = _worldMap.CurrentCity;
            SetStatus(city != null ? $"Traveled to {city.Name}." : "Traveled.");
            _uiSystem.PushToast(city != null ? $"Arrived: {city.Name}" : "Arrived", new Color(196, 220, 244), 2f);
            SaveNow(true);
        }
        else
        {
            _audioManager.PlayError();
            var city = _worldMap.GetCity(travelCityId);
            if (city != null && _inventory.Money < city.TravelCost)
                SetStatus($"Need {city.TravelCost} gold to travel to {city.Name}.");
            else
                SetStatus("Cannot travel there right now.");
        }
    }

    private void DispatchDialogueEvents(System.Collections.Generic.IEnumerable<DialogueEventDef> events)
    {
        foreach (var evt in events)
        {
            switch (evt.Type)
            {
                case "talk_npc":
                    if (!string.IsNullOrWhiteSpace(evt.NpcId))
                        _quests.OnTalkToNpc(evt.NpcId);
                    break;
                case "start_quest":
                    if (!string.IsNullOrWhiteSpace(evt.QuestId))
                    {
                        var result = _quests.StartQuest(evt.QuestId);
                        if (result == QuestStartResult.AlreadyActive)
                        {
                            SetStatus("Quest already accepted.");
                            _uiSystem.PushToast("Quest already accepted.", new Color(245, 190, 120), 1.8f);
                        }
                        else if (result == QuestStartResult.AlreadyCompleted)
                        {
                            SetStatus("Quest already completed.");
                            _uiSystem.PushToast("Quest already completed.", new Color(180, 220, 180), 1.8f);
                        }
                    }
                    break;
                case "give_item":
                    if (!string.IsNullOrWhiteSpace(evt.ItemId))
                    {
                        _inventory.AddItem(evt.ItemId, evt.Quantity);
                        MarkSaveDirty();
                    }
                    break;
                case "set_flag":
                    if (!string.IsNullOrWhiteSpace(evt.Flag))
                    {
                        _quests.SetFlag(evt.Flag);
                        MarkSaveDirty();
                    }
                    break;
                case "rep_change":
                    if (!string.IsNullOrWhiteSpace(evt.NpcId))
                    {
                        _reputation.Add(evt.NpcId, (evt.Reputation == 0 ? 1 : evt.Reputation) + _character.GetReputationBonus());
                        MarkSaveDirty();
                    }
                    break;
                case "deliver_item":
                    if (!string.IsNullOrWhiteSpace(evt.NpcId) && !string.IsNullOrWhiteSpace(evt.ItemId))
                    {
                        _quests.TryDeliverItem(evt.NpcId, evt.ItemId, evt.Quantity);
                        MarkSaveDirty();
                    }
                    break;
                case "open_shop":
                    _uiSystem.SetShopVisible(true);
                    _dialogue.Close();
                    break;
            }
        }
    }

    private bool CanExcavateNow()
    {
        if (_plot.IsExcavated) return false;
        if (!_plot.IsGranted) return false;
        if (!_locations.IsInside("castle_plot_excavation_marker", _player.Player.TilePosition)) return false;
        return true;
    }

    private void PerformExcavation()
    {
        int cx = _plot.ExcavationMarker.X;
        int cy = _plot.ExcavationMarker.Y;
        for (int x = cx - 4; x <= cx + 4; x++)
        {
            for (int y = cy - 4; y <= cy + 4; y++)
            {
                if (!_map.InBounds(x, y)) continue;
                float nx = (x - cx) / 4f;
                float ny = (y - cy) / 4f;
                if (nx * nx + ny * ny <= 1.1f)
                {
                    _map.GroundTiles[x, y] = MapService.GroundDirt;
                    _map.DecorationLayer[x, y] = 0;
                    _map.GroundVariant[x, y] = 0;
                }
            }
        }

        _quests.OnPerformAction("excavate_site");
        _quests.EvaluatePassiveObjectives();
        SyncPlotFlagsFromQuest();
        _audioManager.PlayPlace();
        MarkSaveDirty();
        SetStatus("Excavation complete.");
    }

    private void SyncPlotFlagsFromQuest()
    {
        if (_quests.HasFlag("plot_granted")) _plot.GrantPlot();
        if (_quests.HasFlag("plot_excavated")) _plot.MarkExcavated();
        if (_quests.HasFlag("build_mode_unlocked")) _plot.UnlockBuildMode();
        float baseBuy = _quests.HasFlag("vendor_discount") ? 1.15f : 1.35f;
        float buy = baseBuy * _character.GetBuyMultiplierModifier();
        float sell = _character.GetSellMultiplier();
        _worldMap.ApplyCityPriceModifiers(_inventory, buy, sell);
    }

    private void SaveNow(bool auto = false)
    {
        var cityMaps = new List<CitySaveData> { CreateCitySaveData(_worldMap.CurrentCityId) };
        _saveLoad.Save(_map, _buildingManager, _economy, _player, _inventory, _quests, _npcs, _plot, _reputation, _character, _worldMap, cityMaps,
            (int)_gameMode, _player.Player.OverworldPosition.X, _player.Player.OverworldPosition.Y);
        _saveDirty = false;
        _autoSaveTimer = 0f;
        _lastSavedPlayerPos = _player.Player.TilePosition;
        if (auto)
        {
            if (_autoSaveToastCooldown <= 0f)
            {
                _uiSystem.PushToast("Autosaved", new Color(180, 220, 255), 1.6f);
                _autoSaveToastCooldown = 8f;
            }
        }
        else
        {
            SetStatus("Game saved.");
        }
    }

    private void LoadNow()
    {
        var data = _saveLoad.Load();
        if (data == null)
        {
            SetStatus("No save found.");
            return;
        }

        _worldMap.LoadState(data.World.CurrentCityId);
        var citySave = data.CityMaps?.Find(c =>
            c.CityId.Equals(_worldMap.CurrentCityId, StringComparison.OrdinalIgnoreCase));
        if (citySave?.GroundTiles != null)
        {
            _map.LoadTiles(citySave.GroundTiles, citySave.MapWidth, citySave.MapHeight);
            _buildingManager.LoadBuildings(citySave.Buildings);
        }
        else if (data.GroundTiles != null)
        {
            _map.LoadTiles(data.GroundTiles, data.MapWidth, data.MapHeight);
            _buildingManager.LoadBuildings(data.Buildings);
        }
        _economy.Resources = new Resources(data.Resources.Wood, data.Resources.Stone, data.Resources.Food, data.Resources.Gold);
        _economy.RecalculateFromBuildings(_buildingManager);
        _inventory.LoadState(data.Player);
        _player.SpawnAt(data.Player.TileX, data.Player.TileY);
        _quests.LoadState(data.Quests);
        _plot.Load(data.World);
        _npcs.ApplySave(data.Npcs);
        _reputation.Load(data.Reputation);
        _character.Load(data.Character);
        _npcs.SetActiveCity(_worldMap.CurrentCityId);
        _gameMode = (GameMode)data.World.GameMode;
        _player.Player.OverworldPosition = new Vector2(data.World.OverworldPlayerX, data.World.OverworldPlayerY);
        SyncPlotFlagsFromQuest();
        _placement.SetBuildMode(false);
        _dialogue.Close();
        _uiSystem.SetShopVisible(false);
        _saveDirty = false;
        _autoSaveTimer = 0f;
        _lastSavedPlayerPos = _player.Player.TilePosition;
        SetStatus("Game loaded.");
    }

    private void SetStatus(string message)
    {
        _statusMessage = message;
        _statusMessageTimer = 2.4f;
    }

    private void UpdateObjectiveHint()
    {
        _uiSystem.ObjectiveHint = "";
        _uiSystem.ObjectiveDistanceHint = "";

        var activeQuest = _quests.GetQuestLog().FirstOrDefault(q => !q.Completed);

        var locationTargets = _quests.GetActiveLocationTargets();
        float bestDist = float.MaxValue;
        string? bestLabel = null;
        foreach (var target in locationTargets)
        {
            var loc = _locations.Get(target);
            if (loc == null) continue;
            var center = new Vector2(loc.X + loc.Width * 0.5f, loc.Y + loc.Height * 0.5f);
            float d = Vector2.Distance(center, _player.Player.TilePosition);
            if (d < bestDist)
            {
                bestDist = d;
                bestLabel = $"Reach {loc.Name}";
            }
        }

        var npcTargets = _quests.GetActiveNpcTargets();
        foreach (var npcId in npcTargets)
        {
            var npc = _npcs.GetById(npcId);
            if (npc == null) continue;
            float d = Vector2.Distance(npc.TilePosition, _player.Player.TilePosition);
            if (d < bestDist)
            {
                bestDist = d;
                bestLabel = $"Talk to {npc.Name}";
            }
        }

        if (bestLabel != null)
        {
            string prefix = activeQuest != null ? $"[{activeQuest.Title}] " : "";
            _uiSystem.ObjectiveHint = prefix + bestLabel;
            _uiSystem.ObjectiveDistanceHint = $"Distance: {bestDist:0.0} tiles";
        }
    }

    private static int GetDialogueVariantForRole(string role)
    {
        return role.ToLowerInvariant() switch
        {
            "steward" => 0,
            "foreman" => 0,
            "vendor" => 2,
            "builder" => 1,
            "citizen" => 3,
            _ => 1
        };
    }

    private void SpawnEconomyResourceFloats(Resources before, Resources after)
    {
        if (after.Wood > before.Wood)
            _uiSystem.SpawnResourceFloat("wood", after.Wood - before.Wood);
        if (after.Stone > before.Stone)
            _uiSystem.SpawnResourceFloat("stone", after.Stone - before.Stone);
        if (after.Food > before.Food)
            _uiSystem.SpawnResourceFloat("food", after.Food - before.Food);
        if (after.Gold > before.Gold)
            _uiSystem.SpawnResourceFloat("gold", after.Gold - before.Gold);
    }

    private void OnQuestSignal(QuestSignal signal)
    {
        switch (signal.Type)
        {
            case QuestSignalType.Accepted:
                _audioManager.PlayQuestAccepted();
                _character.GainSkillXp("Stewardship", 5);
                MarkSaveDirty();
                SetStatus($"Quest accepted: {signal.QuestId}");
                _uiSystem.PushToast($"Quest Accepted: {signal.QuestId}", new Color(244, 220, 140), 2.4f);
                break;
            case QuestSignalType.ObjectiveProgress:
                _audioManager.PlayQuestProgress();
                break;
            case QuestSignalType.Completed:
                _audioManager.PlayQuestComplete();
                _character.GainSkillXp("Stewardship", 12);
                MarkSaveDirty();
                SaveNow(true);
                SetStatus($"Quest completed: {signal.QuestId}");
                _uiSystem.PushToast($"Quest Complete: {signal.QuestId}", new Color(170, 240, 170), 2.8f);
                break;
        }
    }

    private void HandleCharacterSetup()
    {
        if (_input.IsKeyPressed(Keys.D1)) _setupSelection = 1;
        if (_input.IsKeyPressed(Keys.D2)) _setupSelection = 2;
        if (_input.IsKeyPressed(Keys.D3)) _setupSelection = 3;

        if (_input.IsKeyPressed(Keys.Enter) || _input.InteractPressed)
        {
            string archetype = _setupSelection switch
            {
                2 => "Merchant",
                3 => "Forester",
                _ => "Builder"
            };
            _character.Configure(archetype);
            SyncPlotFlagsFromQuest();
            MarkSaveDirty();
            _uiSystem.PushToast($"Character Created: {_character.Profile.Name} ({_character.Profile.Archetype})", new Color(200, 230, 255), 3f);
            SetStatus("Character setup complete.");
        }
    }

    private void MarkSaveDirty()
    {
        _saveDirty = true;
    }

    private void UpdateAutoSave(float dt)
    {
        _autoSaveTimer += dt;
        _autoSaveToastCooldown = Math.Max(0f, _autoSaveToastCooldown - dt);
        if (!_saveDirty) return;
        if (_autoSaveTimer < AutoSaveIntervalSeconds) return;
        SaveNow(true);
    }

    protected override void UnloadContent()
    {
        _quests.Signal -= OnQuestSignal;
        _audioManager?.StopAmbient();
        _audioManager?.StopSetupTheme();
        _proceduralAudio?.Dispose();
        _spriteGenerator?.Dispose();
        base.UnloadContent();
    }

    protected override void Draw(GameTime gameTime)
    {
        _virtualScreen.BeginRender(GraphicsDevice);

        if (!_isSetupScene)
        {
            var transform = _camera.GetTransformMatrix(_virtualScreen.VirtualWidth, _virtualScreen.VirtualHeight);
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, transform);
            if (_gameMode == GameMode.OnWorldMap)
            {
                var nearbyCity = _overworld.GetNearbyCity(_player.Player.OverworldPosition, 3f);
                _overworldRenderer.Draw(_spriteBatch, _player.Player.OverworldPosition, _worldMap.Cities.Values, _worldMap.CurrentCityId, nearbyCity);
            }
            else
            {
                _renderSystem.Draw(_spriteBatch);
            }
            _spriteBatch.End();
        }

        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _uiSystem.Draw(_spriteBatch, _virtualScreen.VirtualWidth, _virtualScreen.VirtualHeight);
        _spriteBatch.End();

        _virtualScreen.EndRender(GraphicsDevice, _spriteBatch);
        base.Draw(gameTime);
    }

    private void RegenerateTownForCity(string cityId)
    {
        _map.Initialize(MapWidth, MapHeight);
        _buildingManager.Clear();
        _townGenerator.Generate(cityId, MapWidth, MapHeight);
        _economy.RecalculateFromBuildings(_buildingManager);
        _npcs.SetActiveCity(cityId);
        PositionNpcsNearBuildings();
        _renderSystem.InitializeCitizens(new Point(MapWidth / 2, MapHeight / 2));
    }

    private void PositionNpcsNearBuildings()
    {
        var positions = _townGenerator.GetBuildingPositions();
        int cx = MapWidth / 2;
        int cy = MapHeight / 2;

        foreach (var npc in _npcs.Npcs)
        {
            Point target;
            switch (npc.Role.ToLowerInvariant())
            {
                case "steward":
                    target = positions.TryGetValue("keep", out var keepPos) ? keepPos : new Point(cx, cy);
                    npc.TilePosition = new Vector2(target.X + 2, target.Y + 2);
                    break;
                case "vendor":
                    target = positions.TryGetValue("market", out var marketPos) ? marketPos : new Point(cx + 4, cy);
                    npc.TilePosition = new Vector2(target.X + 2, target.Y - 1);
                    break;
                case "foreman":
                    target = positions.TryGetValue("lumbermill", out var lumberPos) ? lumberPos : new Point(cx - 6, cy);
                    npc.TilePosition = new Vector2(target.X + 2, target.Y + 2);
                    break;
                case "builder":
                    target = positions.TryGetValue("barracks", out var barracksPos) ? barracksPos : new Point(cx - 8, cy - 8);
                    npc.TilePosition = new Vector2(target.X + 1, target.Y + 1);
                    break;
                default:
                    npc.TilePosition = new Vector2(cx + 1, cy + 1);
                    break;
            }
        }
    }

    private CitySaveData CreateCitySaveData(string cityId)
    {
        return new CitySaveData
        {
            CityId = cityId,
            MapWidth = _map.Width,
            MapHeight = _map.Height,
            GroundTiles = _map.SaveTiles(),
            Buildings = _buildingManager.Buildings.Select(b => new PlacedBuilding
            {
                DefinitionId = b.DefinitionId,
                TileX = b.TileX,
                TileY = b.TileY
            }).ToList()
        };
    }
}
