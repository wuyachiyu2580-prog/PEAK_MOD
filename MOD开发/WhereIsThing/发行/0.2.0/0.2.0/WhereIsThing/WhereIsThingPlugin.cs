using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ExitGames.Client.Photon;
using HarmonyLib;
using Peak;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WhereIsThing;

[BepInPlugin("com.wuyachiyu.WhereIsThing", "WhereIsThing", "0.2.0")]
[BepInDependency(/*Could not decode attribute arguments.*/)]
public sealed class WhereIsThingPlugin : BaseUnityPlugin, IInRoomCallbacks
{
	private sealed class CondorMarker
	{
		internal readonly string Key;

		internal readonly Func<bool> IsValid;

		internal CondorMarker(Condor bird, WhereIsThingPlugin plugin)
		{
			Key = "scene:Condor:" + ((Object)bird).GetInstanceID();
			IsValid = () => (Object)(object)bird != (Object)null && ((Behaviour)bird).isActiveAndEnabled && plugin._selectedSceneTargetTypes.Contains(ThingSceneTargetType.Condor);
		}
	}

	private sealed class NetworkObjectRecord
	{
		public int LastSeenGeneration;

		public PhotonView View;

		public Item Item;

		public bool PreferPlacedItemLabel;

		public bool NeedsLateClassification;

		public float FirstSeenAt;

		public int NextRetryIndex;

		public readonly List<PlacedTargetRecord> PlacedTargets = new List<PlacedTargetRecord>();

		public readonly HashSet<string> LabelKeys = new HashSet<string>(StringComparer.Ordinal);

		public readonly HashSet<string> DesiredLabelKeys = new HashSet<string>(StringComparer.Ordinal);

		public readonly Dictionary<string, NetworkLabelBinding> LabelBindings = new Dictionary<string, NetworkLabelBinding>(StringComparer.Ordinal);
	}

	private sealed class NetworkLabelBinding
	{
		public Transform Target;

		public object Source;

		public Item Definition;

		public bool ShowOwner;
	}

	private sealed class PlacedTargetRecord
	{
		public string Key;

		public string FallbackName;

		public Component Target;

		public Item Definition;

		public PhotonView View;

		public PhotonView OwnerView;

		public int OwnerActorNumber;

		public ThingSceneTargetType? LegacySceneTargetType;

		public Rope Rope;

		public bool IsRope;

		public RopeAnchor RopeAnchor;

		public ClimbHandle PitonHandle;

		public Func<Vector3> PositionProvider;

		public bool ShowOwner = true;
	}

	private enum PlacedSourceKind
	{
		Rope,
		ChainLauncher,
		ShelfShroom,
		BounceShroom,
		CloudFungus,
		Piton,
		CheckpointFlag,
		ScoutCannon
	}

	private sealed class PlacedPrefabSource
	{
		public PlacedSourceKind Kind;

		public Item SourceItem;

		public string SpawnPrefabName;
	}

	private sealed class ThrownItemEvidence
	{
		public PlacedSourceKind Kind;

		public ushort ItemId;

		public string SpawnPrefabName;

		public int ActorNumber;

		public Vector3 Position;

		public float ThrownAt;

		public int SceneGeneration;

		public bool Matched;
	}

	private sealed class SpikeMarker
	{
		internal readonly string Key;

		internal readonly Func<bool> IsValid;

		internal SpikeMarker(SpikeTrap trap, WhereIsThingPlugin plugin)
		{
			Key = "scene:SpikeTrap:" + ((Object)trap).GetInstanceID();
			IsValid = () => (Object)(object)trap != (Object)null && ((Component)trap).gameObject.activeInHierarchy && plugin._selectedSceneTargetTypes.Contains(ThingSceneTargetType.SpikeTrap);
		}
	}

	private sealed class SporeMarker
	{
		internal readonly string Key;

		internal readonly Func<bool> IsValid;

		internal SporeMarker(WindAffectedStatusEmitter emitter, WhereIsThingPlugin plugin)
		{
			Key = "scene:SporeCloud:" + ((Object)emitter).GetInstanceID();
			float nextCheck = 0f;
			bool matches = true;
			IsValid = () =>
			{
				if ((Object)(object)emitter == (Object)null || !((Component)emitter).gameObject.activeInHierarchy || !plugin._selectedSceneTargetTypes.Contains(ThingSceneTargetType.SporeCloud))
				{
					return false;
				}
				if (Time.unscaledTime >= nextCheck)
				{
					matches = HasRunSetting((Component)(object)emitter, (SETTINGTYPE)1700);
					nextCheck = Time.unscaledTime + 0.25f;
				}
				return matches;
			};
		}
	}

	private sealed class SharedRoomSnapshot
	{
		public Room Room;

		public int Master;

		public object Mode;

		public object Protocol;

		public object Actor;

		public object Payload;

		public bool SameAs(SharedRoomSnapshot other)
		{
			if (Room == other.Room && Master == other.Master && object.Equals(Mode, other.Mode) && object.Equals(Protocol, other.Protocol) && object.Equals(Actor, other.Actor))
			{
				return object.Equals(Payload, other.Payload);
			}
			return false;
		}
	}

	private readonly SceneComponentIndex<Condor> _condors = new SceneComponentIndex<Condor>();

	private static SceneComponentIndex<Condor> _liveCondors;

	private readonly ConditionalWeakTable<Condor, CondorMarker> _condorMarkers = new ConditionalWeakTable<Condor, CondorMarker>();

	private Action<Condor> _visitCondor;

	private Func<string> _condorTitle;

	private bool _condorPassActive;

	public const string PluginGuid = "com.wuyachiyu.WhereIsThing";

	public const string PluginName = "WhereIsThing";

	public const string PluginVersion = "0.2.0";

	private const int PresetSchemaVersion = 6;

	private const int ShareProtocolVersion = 2;

	private const string ShareModePropertyKey = "WIT.ShareMode";

	private const string ShareProtocolPropertyKey = "WIT.Protocol";

	private const string ShareActorPropertyKey = "WIT.Actor";

	private const string ShareHashPropertyKey = "WIT.Hash";

	private const string SharePayloadPropertyKey = "WIT.Payload";

	private readonly Dictionary<string, ThingLabel> _labels = new Dictionary<string, ThingLabel>();

	private readonly List<ThingLabel> _labelUpdateBuffer = new List<ThingLabel>();

	private readonly List<string> _labelKeyRemovalBuffer = new List<string>();

	private readonly List<int> _networkRecordRemovalBuffer = new List<int>();

	private readonly Dictionary<int, string> _ownerNamesByActor = new Dictionary<int, string>();

	private readonly Dictionary<int, NetworkObjectRecord> _networkObjects = new Dictionary<int, NetworkObjectRecord>();

	private readonly Dictionary<string, Item> _itemDefinitionsByPrefabName = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, List<PlacedPrefabSource>> _placedSourcesByPrefabName = new Dictionary<string, List<PlacedPrefabSource>>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<ushort, List<PlacedPrefabSource>> _throwableSourcesByItemId = new Dictionary<ushort, List<PlacedPrefabSource>>();

	private readonly List<ThrownItemEvidence> _thrownItemEvidence = new List<ThrownItemEvidence>(32);

	private readonly List<NetworkObjectRecord> _classificationRetries = new List<NetworkObjectRecord>();

	private readonly List<PeakSequence> _peakSequences = new List<PeakSequence>();

	private static readonly FieldInfo RopeAttachedAnchorField = typeof(Rope).GetField("attachedToAnchor", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo ItemLastThrownCharacterField = typeof(Item).GetField("lastThrownCharacter", BindingFlags.Instance | BindingFlags.NonPublic);

	private readonly List<ThingTargetDefinition> _catalog = new List<ThingTargetDefinition>();

	private readonly List<ThingPresetDefinition> _localPresets = new List<ThingPresetDefinition>();

	private readonly List<ThingPresetDefinition> _sessionPresets = new List<ThingPresetDefinition>();

	private readonly List<ThingPresetDefinition> _builtInPresets = new List<ThingPresetDefinition>();

	private readonly HashSet<ushort> _selectedIds = new HashSet<ushort>();

	private readonly HashSet<ThingLuggageType> _selectedLuggageTypes = new HashSet<ThingLuggageType>();

	private readonly HashSet<ThingSceneTargetType> _selectedSceneTargetTypes = new HashSet<ThingSceneTargetType>();

	private ManualLogSource _log;

	private Canvas _canvas;

	private ThingSelectionWindow _window;

	private ThingPresetPickerWindow _pickerWindow;

	private TMP_FontAsset _font;

	private TMP_FontAsset _labelFont;

	private Material _labelTitleMaterial;

	private Material _labelDetailMaterial;

	private Camera _mainCamera;

	private float _nextCameraCheck;

	private bool _displayActive;

	private float _hideAt;

	private float _nextRefresh;

	private Harmony _harmony;

	private bool _modConfigRefreshScheduled;

	private ThingLocationScope _effectiveScopes;

	private ThingScanMode _effectiveScanMode;

	private float _effectiveDisplayDuration;

	private readonly List<string> _activeLocalPresetIds = new List<string>();

	private bool _labelPlacedFromItemSelection;

	private string _selectedSharedPresetId = string.Empty;

	private string _editingPresetId = string.Empty;

	private string _lastPublishedSharePayload = string.Empty;

	private string _lastPublishedShareHash = string.Empty;

	private float _lastPublishAt = -10f;

	private bool _shareDirty = true;

	private int _sessionSourceActor = -1;

	private bool _sessionValid;

	private float _sessionStaleUntil = -1f;

	private ThingPresetShareMode _lastObservedShareMode;

	private ThingLabelFont _lastObservedLabelFont;

	private float _lastObservedFontSize;

	private ThingNameLanguage _lastObservedNameLanguage;

	private bool _labelFontWarningLogged;

	private ValueIterator<int, PhotonView> _photonViewIterator;

	private bool _photonDiscoveryActive;

	private int _photonDiscoveryGeneration;

	private int _lastPhotonViewCount = -1;

	private float _nextNetworkDiscovery;

	private float _nextNetworkCleanup;

	private int _sceneDiscoveryStep = 21;

	private float _nextSceneDiscovery;

	private int _sceneGeneration;

	private int _classificationRetryCursor;

	private const int NetworkObjectsPerFrame = 128;

	private const int ClassificationRetriesPerFrame = 32;

	private const double DiscoveryBudgetMilliseconds = 0.75;

	private const double ClassificationRetryBudgetMilliseconds = 0.25;

	private const float NetworkDiscoveryInterval = 0.5f;

	private const float FullValidationInterval = 5f;

	private const int CondorStep = 20;

	private const int SceneDiscoveryStepCount = 21;

	private static readonly float[] ClassificationRetryDelays = new float[6] { 0.05f, 0.15f, 0.3f, 0.5f, 1f, 2f };

	private ConfigEntry<bool> _enabled;

	private ConfigEntry<bool> _restrictClientPresets;

	private bool _lastObservedClientRestriction;

	private ConfigEntry<KeyCode> _scanKey;

	private ConfigEntry<KeyCode> _windowKey;

	private ConfigEntry<ThingScanMode> _scanMode;

	private ConfigEntry<float> _displayDuration;

	private ConfigEntry<float> _maxDistance;

	private ConfigEntry<ThingMapScope> _mapScope;

	private readonly ThingSegmentFilter _segmentFilter = new ThingSegmentFilter();

	private int _observedSegmentRevision;

	private ThingMapScope _observedMapScope;

	private ConfigEntry<float> _fontSize;

	private ConfigEntry<ThingLabelFont> _labelFontChoice;

	private ConfigEntry<bool> _showOffscreen;

	private ConfigEntry<bool> _showOwnerNames;

	private ConfigEntry<ThingNameLanguage> _nameLanguage;

	private ConfigEntry<ThingLocationScope> _locationScopes;

	private ConfigEntry<string> _selectedItemIds;

	private ConfigEntry<bool> _selectedLuggage;

	private ConfigEntry<string> _selectedLuggageTypesConfig;

	private ConfigEntry<string> _selectedSceneTargetTypesConfig;

	private ConfigEntry<int> _presetSchemaVersion;

	private ConfigEntry<int> _pickupIdentityVersion;

	private ConfigEntry<string> _localPresetsConfig;

	private ConfigEntry<string> _activeLocalPresetIdConfig;

	private ConfigEntry<string> _activeLocalPresetIdsConfig;

	private ConfigEntry<string> _selectedSharedPresetIdConfig;

	private ConfigEntry<ThingPresetShareMode> _shareModeConfig;

	private const int RunSettingQueryStage = 26;

	private const int PickupQueryStage = 27;

	private const int RegisteredTargetsStage = 28;

	private const int LabelTextStage = 29;

	private const int StatueParentsStage = 30;

	private const int StatueFragmentStage = 31;

	private const int CreateLabelStage = 32;

	private const int NetworkClassifyStage = 33;

	private const int CondorStage = 34;

	private const int CondorQueryStage = 35;

	private const int ZombieProximityStage = 36;

	private const int WarningHudStage = 37;

	private const int CondorWarningStage = 38;

	private const int WarningSoundPrepareStage = 39;

	private const int CondorSoundPlayStage = 40;

	private const int ZombieSoundPlayStage = 41;

	private const int SpikeQueryStage = 42;

	private ConfigEntry<bool> _debugPhaseTiming;

	private ConfigEntry<bool> _phaseTimingOnScan;

	private bool _scanKeyTimingActive;

	private ConfigEntry<int> _debugPhaseTimingSeconds;

	private Action<string> _phaseTimingOutput;

	private readonly BoundedPhaseProfiler _phaseProfiler = new BoundedPhaseProfiler("Update", "NetworkDiscovery", "ClassificationRetries", "NetworkCleanup", "LabelRefresh", "LabelProjection", "Scene00Statues", "Scene01Tumbleweed", "Scene02GloomBell", "Scene03Spider", "Scene04Bees", "Scene05Scoutmaster", "Scene06Spikes", "Scene07Antlion", "Scene08Venus", "Scene09Tornado", "Scene10Napberry", "Scene11Arrows", "Scene12Saw", "Scene13Roller", "Scene14Axe", "Scene15Jellyfish", "Scene16Spores", "Scene17RunSettings", "Scene18RootItems", "Scene19RootFakeItems", "RunSettingObjectQuery", "PickupSceneQuery", "RegisteredTargets", "LabelTextRefresh", "StatueParents", "StatueFragment", "CreateLabel", "NetworkClassify", "Scene20Condor", "CondorSceneQuery", "ZombieProximityCheck", "WarningHudUpdate", "CondorWarningEvent", "WarningSoundPrepare", "CondorSoundPlay", "ZombieSoundPlay", "SpikeSceneQuery");

	private static readonly string[] PhotonPaths = new string[4] { "PhotonGround", "PhotonHeld", "PhotonBackpack", "PhotonPlaced" };

	private int _photonCoverageMask;

	private readonly SceneComponentIndex<DisableBasedOnRunSettings> _hazards = new SceneComponentIndex<DisableBasedOnRunSettings>();

	private static SceneComponentIndex<DisableBasedOnRunSettings> _liveHazards;

	private static readonly ThingSceneTargetType[] HazardTypes = new ThingSceneTargetType[5]
	{
		ThingSceneTargetType.Urch,
		ThingSceneTargetType.ExplodingMushroom,
		ThingSceneTargetType.Geyser,
		ThingSceneTargetType.TrapChest,
		ThingSceneTargetType.SporeCloud
	};

	private int _hazardMask;

	private bool _hazardPassActive;

	private bool _hazardSourcesDone;

	private Action<DisableBasedOnRunSettings> _visitHazard;

	private readonly HashSet<ushort> _rootPlantIds = new HashSet<ushort>();

	private const int RunSettingsStep = 17;

	private readonly HashSet<ushort> _catalogItemIds = new HashSet<ushort>();

	private readonly HashSet<ushort> _amuletIds = new HashSet<ushort>();

	private readonly Item[] _amuletByIndex = new Item[4];

	private readonly SceneComponentIndex<FakeItem> _scenePickups = new SceneComponentIndex<FakeItem>();

	private readonly HashSet<PropSpawner_AmuletStatues> _visitedStatues = new HashSet<PropSpawner_AmuletStatues>();

	private readonly List<PropSpawner_AmuletStatues> _statueParents = new List<PropSpawner_AmuletStatues>();

	private static SceneComponentIndex<FakeItem> _awakePickupIndex;

	private string _pickupPass;

	private readonly SceneComponentIndex<SpikeTrap> _spikes = new SceneComponentIndex<SpikeTrap>();

	private static SceneComponentIndex<SpikeTrap> _liveSpikes;

	private readonly ConditionalWeakTable<SpikeTrap, SpikeMarker> _spikeMarkers = new ConditionalWeakTable<SpikeTrap, SpikeMarker>();

	private Action<SpikeTrap> _visitSpike;

	private Func<string> _spikeTitle;

	private bool _spikePassActive;

	private const int SporeStage = 22;

	private readonly List<DisableBasedOnRunSettings> _sporeRoots = new List<DisableBasedOnRunSettings>();

	private readonly List<WindAffectedStatusEmitter> _sporeEmitters = new List<WindAffectedStatusEmitter>();

	private readonly ConditionalWeakTable<WindAffectedStatusEmitter, SporeMarker> _sporeMarkers = new ConditionalWeakTable<WindAffectedStatusEmitter, SporeMarker>();

	private int _nextSporeRoot;

	private int _nextSporeEmitter;

	private Func<string> _sporeTitle;

	private Room _observedRoom;

	private Room _lastSubmittedRoom;

	private int _lastSubmittedActor;

	private ThingPresetShareMode _lastSubmittedMode;

	private bool _hasSubmittedShare;

	private float _nextCatalogAttempt;

	private bool _selectionDirty = true;

	private readonly HashSet<ushort> _nextItemSelection = new HashSet<ushort>();

	private readonly HashSet<ThingSceneTargetType> _nextSceneSelection = new HashSet<ThingSceneTargetType>();

	private int _diagnosticSelectionGeneration;

	private bool _selectionWasRestricted;

	private bool _selectionUsedShared;

	private bool _scanSettingsObserved;

	private ThingScanMode _observedScanMode;

	private float _observedDisplayDuration;

	private SharedRoomSnapshot _incomingShareSnapshot;

	private ConfigEntry<bool> _threatWarnings;

	private ConfigEntry<int> _zombieWarningDistance;

	private static WhereIsThingPlugin _warningPlugin;

	private ThreatKind _warningSelection;

	private ThreatKind _drawnWarnings;

	private ThreatKind _announcedWarnings;

	private Character _warningPlayer;

	private ZombieManager _zombieManager;

	private bool _zombieNearby;

	private float _nextZombieCheck;

	private float _condorWarningUntil;

	private float _nextWarningFontTry;

	private float _nextWarningSoundTry;

	private GUIManager _warningAudioGui;

	private AudioSource _lavaSound;

	private AudioSource _warningAudio;

	private TextMeshProUGUI _warningText;

	private bool _warningChinese;

	private string PrimaryLocalPresetId
	{
		get
		{
			if (_activeLocalPresetIds.Count != 0)
			{
				return _activeLocalPresetIds[0];
			}
			return string.Empty;
		}
	}

	private static void OnCondorStarted(Condor __instance)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Invalid comparison between Unknown and I4
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Invalid comparison between Unknown and I4
		if (_liveCondors != null && _liveCondors.Seeded && !((Object)(object)__instance == (Object)null) && (((Object)__instance).hideFlags & 0x34) != 52 && (((Object)((Component)__instance).gameObject).hideFlags & 0x34) != 52)
		{
			_liveCondors.Observe(__instance);
		}
	}

	private int BeginCondorTracking()
	{
		Condor[] array = Object.FindObjectsByType<Condor>((FindObjectsInactive)1, (FindObjectsSortMode)0);
		_condors.Seed(null);
		Condor[] array2 = array;
		foreach (Condor item in array2)
		{
			_condors.Observe(item);
		}
		_liveCondors = _condors;
		return array.Length;
	}

	private void CancelCondorPass()
	{
		if (_condorPassActive)
		{
			_phaseProfiler.Coverage.For("Condor")?.Interrupt();
			_condorPassActive = false;
			_condors.RestartPass();
		}
	}

	private void OnCondorSceneChange()
	{
		CancelCondorPass();
		if (_liveCondors == _condors)
		{
			_condors.PruneInvalid();
		}
		else
		{
			_condors.Clear();
		}
	}

	private bool RefreshCondors()
	{
		if (!_selectedSceneTargetTypes.Contains(ThingSceneTargetType.Condor))
		{
			CancelCondorPass();
			_phaseProfiler.Coverage.Begin("Condor", selected: false);
			return true;
		}
		using (_phaseProfiler.Measure(34))
		{
			ScanCoverage.Row row = _phaseProfiler.Coverage.For("Condor");
			if (!_condorPassActive)
			{
				_condorPassActive = true;
				row?.Begin();
				bool flag = _liveCondors != _condors;
				if (!_condors.Seeded | flag)
				{
					if (flag)
					{
						_condors.Clear();
					}
					using (_phaseProfiler.Measure(35))
					{
						_condors.Seed(Object.FindObjectsByType<Condor>((FindObjectsInactive)1, (FindObjectsSortMode)0));
					}
					if (row != null)
					{
						row.Queries++;
						if (flag)
						{
							row.Fallback++;
						}
						else
						{
							row.Initial++;
						}
					}
					return false;
				}
			}
			if (_visitCondor == null)
			{
				_visitCondor = VisitCondor;
				_condorTitle = () => ThingCatalog.GetSceneTargetDisplayName(ThingSceneTargetType.Condor, _nameLanguage.Value);
			}
			if (!_condors.VisitBatch(_visitCondor, 128, 0.75))
			{
				return false;
			}
			row?.End();
			_condorPassActive = false;
			return true;
		}
	}

	private void VisitCondor(Condor bird)
	{
		ScanCoverage.Row row = _phaseProfiler.Coverage.For("Condor");
		if (row != null)
		{
			row.Candidates++;
		}
		if (((Behaviour)bird).isActiveAndEnabled)
		{
			if (!_condorMarkers.TryGetValue(bird, out var value))
			{
				value = new CondorMarker(bird, this);
				_condorMarkers.Add(bird, value);
			}
			Transform target = (((Object)(object)bird.rb != (Object)null) ? ((Component)bird.rb).transform : ((Component)bird).transform);
			LabelOutcome outcome = AddLabel(value.Key, target, _condorTitle, value.IsValid);
			row?.Match(outcome);
		}
	}

	private void Awake()
	{
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Expected Obj, but got Unknown
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Expected Obj, but got Unknown
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Expected Obj, but got Unknown
		//IL_02af: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b9: Expected Obj, but got Unknown
		//IL_02e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ee: Expected Obj, but got Unknown
		//IL_031d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0327: Expected Obj, but got Unknown
		//IL_0356: Unknown result type (might be due to invalid IL or missing references)
		//IL_0360: Expected Obj, but got Unknown
		//IL_038f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0399: Expected Obj, but got Unknown
		//IL_03c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d2: Expected Obj, but got Unknown
		//IL_044f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0459: Expected Obj, but got Unknown
		//IL_0484: Unknown result type (might be due to invalid IL or missing references)
		//IL_048e: Expected Obj, but got Unknown
		//IL_04bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c7: Expected Obj, but got Unknown
		//IL_04f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0500: Expected Obj, but got Unknown
		//IL_05a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ac: Expected Obj, but got Unknown
		//IL_0670: Unknown result type (might be due to invalid IL or missing references)
		//IL_0675: Unknown result type (might be due to invalid IL or missing references)
		//IL_0694: Unknown result type (might be due to invalid IL or missing references)
		//IL_0699: Unknown result type (might be due to invalid IL or missing references)
		_log = ((BaseUnityPlugin)this).Logger;
		_debugPhaseTiming = ((BaseUnityPlugin)this).Config.Bind<bool>("Diagnostics", "PhaseTiming", false, "When scanning is active, record one timing window and then switch off. Start a scan with the scan key.");
		_phaseTimingOnScan = ((BaseUnityPlugin)this).Config.Bind<bool>("Diagnostics", "PhaseTimingOnScan", false, "Start timing on each scan key press. Scanning again saves the current report and starts a new window.");
		_debugPhaseTimingSeconds = ((BaseUnityPlugin)this).Config.Bind<int>("Diagnostics", "PhaseTimingSeconds", 45, new ConfigDescription("Timing window duration, 30 to 60 seconds. P95 is a histogram upper bound; GC deltas are counts, not pause durations.", (AcceptableValueBase)(object)new AcceptableValueRange<int>(30, 60), Array.Empty<object>()));
		_enabled = ((BaseUnityPlugin)this).Config.Bind<bool>("General", "Enabled", true, "Enable WhereIsThing.");
		_threatWarnings = ((BaseUnityPlugin)this).Config.Bind<bool>("General", "ThreatWarnings", false, new ConfigDescription("Show and sound an alert for selected condor dives and nearby mushroom zombies. Toggle in the preset picker.", (AcceptableValueBase)null, new object[1] { "Hidden" }));
		_zombieWarningDistance = ((BaseUnityPlugin)this).Config.Bind<int>("General", "ZombieWarningDistance", 30, new ConfigDescription("Mushroom zombie warning distance in metres. The alert clears when all zombies are more than 5 metres beyond this distance.", (AcceptableValueBase)(object)new AcceptableValueRange<int>(1, 200), Array.Empty<object>()));
		_scanKey = ((BaseUnityPlugin)this).Config.Bind<KeyCode>("General", "ScanKey", (KeyCode)99, "Scan for selected items.");
		_windowKey = ((BaseUnityPlugin)this).Config.Bind<KeyCode>("General", "WindowKey", (KeyCode)99, "Open the item selection window while holding Alt.");
		_scanMode = ((BaseUnityPlugin)this).Config.Bind<ThingScanMode>("General", "ScanMode", ThingScanMode.Persistent, "Persistent labels or labels that expire after a few seconds.");
		_displayDuration = ((BaseUnityPlugin)this).Config.Bind<float>("General", "DisplayDurationSeconds", 8f, "Timed display duration in seconds.");
		_nameLanguage = ((BaseUnityPlugin)this).Config.Bind<ThingNameLanguage>("Display", "NameLanguage", ThingNameLanguage.Game, "Game language, English, or Simplified Chinese.");
		_maxDistance = ((BaseUnityPlugin)this).Config.Bind<float>("Display", "MaxDistance", 500f, "Maximum distance in metres. Set to 0 for unlimited.");
		_mapScope = ((BaseUnityPlugin)this).Config.Bind<ThingMapScope>("Display", "MapScope", ThingMapScope.CurrentSegment, "Current segment including its entry camp, or the whole map. Unlimited distance respects this scope.");
		_fontSize = ((BaseUnityPlugin)this).Config.Bind<float>("Display", "FontSize", 22f, "Distance label font size.");
		_labelFontChoice = ((BaseUnityPlugin)this).Config.Bind<ThingLabelFont>("Display", "LabelFont", ThingLabelFont.GameDefault, "Font used by location labels. Chinese names use an available Chinese-capable game font when needed.");
		_showOffscreen = ((BaseUnityPlugin)this).Config.Bind<bool>("Display", "ShowOffscreenDirection", true, "Show a direction marker for offscreen items.");
		_showOwnerNames = ((BaseUnityPlugin)this).Config.Bind<bool>("Display", "ShowOwnerNames", true, "Show the placer name after supported labels.");
		_presetSchemaVersion = ((BaseUnityPlugin)this).Config.Bind<int>("Presets", "PresetSchemaVersion", 0, new ConfigDescription("Preset schema version for WhereIsThing.", (AcceptableValueBase)null, new object[1] { "Hidden" }));
		_pickupIdentityVersion = ((BaseUnityPlugin)this).Config.Bind<int>("Presets", "PickupIdentityVersion", 0, new ConfigDescription("Pickup selection migration version.", (AcceptableValueBase)null, new object[1] { "Hidden" }));
		_localPresetsConfig = ((BaseUnityPlugin)this).Config.Bind<string>("Presets", "LocalPresets", string.Empty, new ConfigDescription("Serialized local presets managed by WhereIsThing.", (AcceptableValueBase)null, new object[1] { "Hidden" }));
		_activeLocalPresetIdConfig = ((BaseUnityPlugin)this).Config.Bind<string>("Presets", "ActiveLocalPresetId", string.Empty, new ConfigDescription("Currently active local preset ID.", (AcceptableValueBase)null, new object[1] { "Hidden" }));
		_activeLocalPresetIdsConfig = ((BaseUnityPlugin)this).Config.Bind<string>("Presets", "ActiveLocalPresetIds", string.Empty, new ConfigDescription("Currently enabled local preset IDs.", (AcceptableValueBase)null, new object[1] { "Hidden" }));
		_selectedSharedPresetIdConfig = ((BaseUnityPlugin)this).Config.Bind<string>("Presets", "SelectedSharedPresetId", string.Empty, new ConfigDescription("Currently selected shared preset ID.", (AcceptableValueBase)null, new object[1] { "Hidden" }));
		_shareModeConfig = ((BaseUnityPlugin)this).Config.Bind<ThingPresetShareMode>("Presets", "ShareMode", ThingPresetShareMode.PublishedPresets, "Whether the host shares presets with clients.");
		_restrictClientPresets = ((BaseUnityPlugin)this).Config.Bind<bool>("Presets", "RestrictClientPresets", true, "When you join as a client, use the host's shared presets (or fallback presets). Disable to use and edit your own local presets. This is a local preference, not a host-enforced rule.");
		_lastObservedClientRestriction = IsClientPresetRestricted();
		_selectedItemIds = ((BaseUnityPlugin)this).Config.Bind<string>("Selection", "SelectedItemIds", string.Empty, new ConfigDescription("Comma-separated item IDs selected in the window.", (AcceptableValueBase)null, new object[1] { "Hidden" }));
		_selectedLuggage = ((BaseUnityPlugin)this).Config.Bind<bool>("Selection", "SelectedLuggage", false, new ConfigDescription("Track unopened luggage targets.", (AcceptableValueBase)null, new object[1] { "Hidden" }));
		_selectedLuggageTypesConfig = ((BaseUnityPlugin)this).Config.Bind<string>("Selection", "SelectedLuggageTypes", string.Empty, new ConfigDescription("Comma-separated luggage types selected in the window.", (AcceptableValueBase)null, new object[1] { "Hidden" }));
		_selectedSceneTargetTypesConfig = ((BaseUnityPlugin)this).Config.Bind<string>("Selection", "SelectedSceneTargetTypes", string.Empty, new ConfigDescription("Comma-separated scene target types selected in the window.", (AcceptableValueBase)null, new object[1] { "Hidden" }));
		_locationScopes = ((BaseUnityPlugin)this).Config.Bind<ThingLocationScope>("Selection", "LocationScopes", ThingLocationScope.Ground | ThingLocationScope.Backpack | ThingLocationScope.Luggage, "Locations to scan: ground, held, backpack contents, unopened luggage, or selected amulet fragments held by statues.");
		LoadSelection();
		LoadPresetState();
		_selectedSharedPresetId = _selectedSharedPresetIdConfig.Value ?? string.Empty;
		_lastObservedShareMode = _shareModeConfig.Value;
		_lastObservedLabelFont = _labelFontChoice.Value;
		_lastObservedFontSize = _fontSize.Value;
		_lastObservedNameLanguage = _nameLanguage.Value;
		ModConfigLocalization.ApplyLocalizedDescriptions(GetConfigEntries());
		_harmony = new Harmony("com.wuyachiyu.WhereIsThing.ModConfigLocalization");
		try
		{
			ModConfigLocalization.PatchDisplayNames(_harmony);
			_harmony.PatchAll();
		}
		catch (Exception ex)
		{
			_log.LogWarning((object)("ModConfig localization patch skipped: " + ex.Message));
		}
		InstallPickupTracking();
		InstallHazardTracking();
		InstallCondorTracking();
		InstallSpikeTracking();
		InstallWarningHooks();
		LocalizedText.OnLangugageChanged = (Action)Delegate.Combine(LocalizedText.OnLangugageChanged, new Action(OnGameLanguageChanged));
		CreateCanvas();
		SceneManager.sceneLoaded += OnSceneLoaded;
		SceneManager.sceneUnloaded += OnHazardSceneUnloaded;
		PhotonNetwork.AddCallbackTarget((object)this);
		SubscribeToItemThrown();
		_log.LogInfo((object)("WhereIsThing v0.2.0 loaded. Hold Alt and press " + ((object)_windowKey.Value/*cast due to constrained. prefix*/).ToString() + " to manage presets; press " + ((object)_scanKey.Value/*cast due to constrained. prefix*/).ToString() + " to scan."));
	}

	private void Start()
	{
		CacheLavaWarningSound();
		ScheduleModConfigRefresh();
	}

	private void Update()
	{
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0295: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Unknown result type (might be due to invalid IL or missing references)
		//IL_029a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_034b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0351: Unknown result type (might be due to invalid IL or missing references)
		TickPhaseTiming();
		BoundedPhaseProfiler.Scope scope = _phaseProfiler.Measure(0);
		try
		{
			ObserveScanSettings();
			UpdateRoomState();
			UpdateLabelStyleIfChanged();
			UpdatePhaseContext();
			TickThreatWarnings();
			bool flag = (_window != null && _window.IsOpen) || (_pickerWindow != null && _pickerWindow.IsOpen);
			if (Input.GetKeyDown(_windowKey.Value) && IsAltHeld())
			{
				ToggleWindow();
				flag = true;
			}
			else if (_window != null && _window.IsOpen)
			{
				_window.Tick();
				if (Input.GetKeyDown((KeyCode)27))
				{
					_window.Close();
				}
			}
			else if (_pickerWindow != null && _pickerWindow.IsOpen)
			{
				_pickerWindow.Tick();
			}
			if (!_enabled.Value)
			{
				_displayActive = false;
				ClearLabels();
				return;
			}
			if (!flag && Input.GetKeyDown(_scanKey.Value) && !IsAltHeld() && BeginScan() && _phaseTimingOnScan.Value)
			{
				scope.Dispose();
				RestartScanTiming();
				scope = _phaseProfiler.Measure(0);
			}
			if (!_displayActive)
			{
				return;
			}
			if (_effectiveScanMode == ThingScanMode.Timed && Time.unscaledTime >= _hideAt)
			{
				_displayActive = false;
				ClearLabels();
				return;
			}
			if (Time.unscaledTime >= _nextRefresh)
			{
				RefreshLabels();
				_nextRefresh = Time.unscaledTime + 0.5f;
			}
			if ((Object)(object)_canvas == (Object)null || (Object)(object)_labelFont == (Object)null)
			{
				return;
			}
			_segmentFilter.Refresh();
			if (_observedSegmentRevision != _segmentFilter.Revision || _observedMapScope != _mapScope.Value)
			{
				_observedSegmentRevision = _segmentFilter.Revision;
				_observedMapScope = _mapScope.Value;
				_nextRefresh = 0f;
				RestartSceneDiscovery();
			}
			UpdatePhaseContext();
			ProcessPhotonDiscovery();
			ProcessSceneDiscovery();
			using (_phaseProfiler.Measure(5))
			{
				ProjectionProfiler projectionProfiler = (_phaseProfiler.Active ? _phaseProfiler.Projection : null);
				projectionProfiler?.Begin(Time.frameCount, _labels.Count);
				Camera mainCamera = GetMainCamera();
				Vector3 cameraPosition = (((Object)(object)mainCamera == (Object)null) ? Vector3.zero : ((Component)mainCamera).transform.position);
				float value = _maxDistance.Value;
				bool value2 = _showOffscreen.Value;
				int width = Screen.width;
				int height = Screen.height;
				Vector2 screenCenter = new Vector2((float)width * 0.5f, (float)height * 0.5f);
				float edge = (float)Mathf.Min(width, height) * 0.42f;
				_labelUpdateBuffer.Clear();
				_labelUpdateBuffer.AddRange(_labels.Values);
				projectionProfiler?.SetupDone();
				foreach (ThingLabel item in _labelUpdateBuffer)
				{
					bool flag2 = item.IsValid;
					projectionProfiler?.ValidationDone();
					if (flag2)
					{
						flag2 = item.Update(mainCamera, cameraPosition, value, value2, screenCenter, edge, projectionProfiler);
						projectionProfiler?.DisplayDone();
					}
					if (!flag2)
					{
						RemoveLabel(item.Key);
						projectionProfiler?.RemovalDone();
					}
				}
				projectionProfiler?.End();
			}
		}
		finally
		{
			scope.Dispose();
		}
	}

	private void LateUpdate()
	{
		if (_window != null && _window.IsOpen)
		{
			_window.MaintainCursor();
		}
		if (_pickerWindow != null && _pickerWindow.IsOpen)
		{
			_pickerWindow.MaintainCursor();
		}
	}

	private void OnDestroy()
	{
		_phaseProfiler.Stop(Time.realtimeSinceStartup, ReportPhaseTiming, "shutdown");
		if ((Object)(object)_warningPlugin == (Object)(object)this)
		{
			_warningPlugin = null;
		}
		ResetThreatWarnings();
		SceneManager.sceneLoaded -= OnSceneLoaded;
		SceneManager.sceneUnloaded -= OnHazardSceneUnloaded;
		if (_liveHazards == _hazards)
		{
			_liveHazards = null;
		}
		if (_liveCondors == _condors)
		{
			_liveCondors = null;
		}
		if (_liveSpikes == _spikes)
		{
			_liveSpikes = null;
		}
		LocalizedText.OnLangugageChanged = (Action)Delegate.Remove(LocalizedText.OnLangugageChanged, new Action(OnGameLanguageChanged));
		ModConfigLocalization.Shutdown();
		PhotonNetwork.RemoveCallbackTarget((object)this);
		UnsubscribeFromItemThrown();
		if (_awakePickupIndex == _scenePickups)
		{
			_awakePickupIndex = null;
		}
		if (_harmony != null)
		{
			_harmony.UnpatchSelf();
		}
		if (_window != null)
		{
			_window.Dispose();
		}
		if (_pickerWindow != null)
		{
			_pickerWindow.Dispose();
		}
		ClearLabels();
		ClearDiscoveryCaches();
		ReleaseLabelMaterial();
		if ((Object)(object)_canvas != (Object)null)
		{
			Object.Destroy((Object)(object)((Component)_canvas).gameObject);
		}
	}

	private IEnumerator DeferredModConfigRefresh()
	{
		float deadline = Time.realtimeSinceStartup + 10f;
		yield return null;
		while (Time.realtimeSinceStartup < deadline && (Object)(object)GUIManager.instance == (Object)null)
		{
			yield return null;
		}
		yield return null;
		ModConfigLocalization.ApplyLocalizedDescriptions(GetConfigEntries());
		ModConfigLocalization.RefreshVisibleUi();
		_modConfigRefreshScheduled = false;
	}

	private void ScheduleModConfigRefresh()
	{
		if (!_modConfigRefreshScheduled)
		{
			_modConfigRefreshScheduled = true;
			((MonoBehaviour)this).StartCoroutine(DeferredModConfigRefresh());
		}
	}

	private void OnGameLanguageChanged()
	{
		FontHelper.InvalidateCache();
		_font = FontHelper.GetChineseCapable();
		_window?.RefreshLanguage(_font);
		_pickerWindow?.RefreshLanguage(_font);
		_labelFont = null;
		ReleaseLabelMaterial();
		_labelFontWarningLogged = false;
		ApplyLabelStyleToExisting(logResolution: true);
		ScheduleModConfigRefresh();
	}

	private IEnumerable<ConfigEntryBase> GetConfigEntries()
	{
		return new ConfigEntryBase[28]
		{
			(ConfigEntryBase)_debugPhaseTiming,
			(ConfigEntryBase)_phaseTimingOnScan,
			(ConfigEntryBase)_debugPhaseTimingSeconds,
			(ConfigEntryBase)_enabled,
			(ConfigEntryBase)_zombieWarningDistance,
			(ConfigEntryBase)_scanKey,
			(ConfigEntryBase)_windowKey,
			(ConfigEntryBase)_scanMode,
			(ConfigEntryBase)_displayDuration,
			(ConfigEntryBase)_nameLanguage,
			(ConfigEntryBase)_maxDistance,
			(ConfigEntryBase)_mapScope,
			(ConfigEntryBase)_fontSize,
			(ConfigEntryBase)_labelFontChoice,
			(ConfigEntryBase)_showOffscreen,
			(ConfigEntryBase)_presetSchemaVersion,
			(ConfigEntryBase)_pickupIdentityVersion,
			(ConfigEntryBase)_localPresetsConfig,
			(ConfigEntryBase)_activeLocalPresetIdConfig,
			(ConfigEntryBase)_activeLocalPresetIdsConfig,
			(ConfigEntryBase)_selectedSharedPresetIdConfig,
			(ConfigEntryBase)_shareModeConfig,
			(ConfigEntryBase)_restrictClientPresets,
			(ConfigEntryBase)_selectedItemIds,
			(ConfigEntryBase)_selectedLuggage,
			(ConfigEntryBase)_selectedLuggageTypesConfig,
			(ConfigEntryBase)_selectedSceneTargetTypesConfig,
			(ConfigEntryBase)_locationScopes
		};
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		ResetThreatWarnings();
		CacheLavaWarningSound();
		_segmentFilter.Reset();
		if (_window != null)
		{
			_window.Close();
			_window.Dispose();
			_window = null;
		}
		if (_pickerWindow != null)
		{
			_pickerWindow.Close();
			_pickerWindow.Dispose();
			_pickerWindow = null;
		}
		ClearLabels();
		ClearDiscoveryCaches();
		_sceneGeneration++;
		_thrownItemEvidence.Clear();
		((MonoBehaviour)this).StartCoroutine(RefreshSceneEventSubscriptions());
		FontHelper.InvalidateCache();
		_font = null;
		_labelFont = null;
		ReleaseLabelMaterial();
		_mainCamera = null;
		_labelFontWarningLogged = false;
		_nextRefresh = Time.unscaledTime + 1f;
	}

	private void CreateCanvas()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected Obj, but got Unknown
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject("WhereIsThingCanvas");
		Object.DontDestroyOnLoad((Object)(object)val);
		val.layer = 5;
		_canvas = val.AddComponent<Canvas>();
		_canvas.renderMode = (RenderMode)0;
		_canvas.sortingOrder = 20000;
		CanvasScaler val2 = val.AddComponent<CanvasScaler>();
		val2.uiScaleMode = (ScaleMode)1;
		val2.referenceResolution = new Vector2(1920f, 1080f);
		val.AddComponent<GraphicRaycaster>();
	}

	private void ToggleWindow()
	{
		if (_window != null && _window.IsOpen)
		{
			_window.Close();
			return;
		}
		if (_pickerWindow != null && _pickerWindow.IsOpen)
		{
			_pickerWindow.Close();
			return;
		}
		if (!TryLoadCatalog())
		{
			_log.LogWarning((object)"Item database is not ready yet; the selection window will be available after the game HUD loads.");
			return;
		}
		_font = _font ?? FontHelper.GetChineseCapable();
		if ((Object)(object)_font == (Object)null)
		{
			_log.LogWarning((object)"No game TMP font is available yet; cannot create the selection window.");
			return;
		}
		if (_pickerWindow == null)
		{
			_pickerWindow = new ThingPresetPickerWindow(_canvas, _font);
		}
		OpenPresetPicker();
	}

	private bool BeginScan()
	{
		if (!TryLoadCatalog())
		{
			return false;
		}
		RefreshEffectivePresetState(refreshLabels: false, restartTimer: false);
		if (_selectedIds.Count == 0 && _selectedLuggageTypes.Count == 0 && _selectedSceneTargetTypes.Count == 0)
		{
			_displayActive = false;
			ClearLabels();
			return false;
		}
		if (!_displayActive)
		{
			RestartSceneDiscovery();
		}
		_displayActive = true;
		_hideAt = ((_effectiveScanMode == ThingScanMode.Timed) ? (Time.unscaledTime + Mathf.Max(0.5f, _effectiveDisplayDuration)) : float.PositiveInfinity);
		_nextRefresh = 0f;
		return true;
	}

	private void RefreshLabels()
	{
		using (_phaseProfiler.Measure(4))
		{
			_segmentFilter.Refresh();
			RefreshEffectivePresetState(refreshLabels: false, restartTimer: false);
			UpdatePhaseContext();
			if ((Object)(object)_canvas == (Object)null || (_selectedIds.Count == 0 && _selectedLuggageTypes.Count == 0 && _selectedSceneTargetTypes.Count == 0))
			{
				ClearLabels();
			}
			else
			{
				if (!EnsureLabelFont(logResolution: true))
				{
					return;
				}
				StartPhotonDiscoveryCycle();
				using (_phaseProfiler.Measure(28))
				{
					RefreshRegisteredTargets();
				}
				if (_sceneDiscoveryStep >= 21 && !_hazardPassActive && Time.unscaledTime >= _nextSceneDiscovery)
				{
					RestartSceneDiscovery();
				}
				using (_phaseProfiler.Measure(29))
				{
					foreach (ThingLabel value in _labels.Values)
					{
						value.RefreshContent();
					}
					return;
				}
			}
		}
	}

	private string GetOwnerName(int actorNumber, PhotonView fallbackView = null)
	{
		if (_showOwnerNames == null || !_showOwnerNames.Value)
		{
			return string.Empty;
		}
		if (actorNumber <= 0)
		{
			return string.Empty;
		}
		if (_ownerNamesByActor.TryGetValue(actorNumber, out var value))
		{
			return value;
		}
		Player val = ((PhotonNetwork.CurrentRoom == null) ? null : PhotonNetwork.CurrentRoom.GetPlayer(actorNumber, false));
		if (val == null && PhotonNetwork.CurrentRoom == null && (Object)(object)fallbackView != (Object)null)
		{
			val = fallbackView.Owner;
		}
		string text = ((val == null) ? null : val.NickName);
		string text2 = (string.IsNullOrWhiteSpace(text) ? string.Empty : text.Trim());
		if (val != null)
		{
			_ownerNamesByActor[actorNumber] = text2;
		}
		return text2;
	}

	private static bool IsPlayerCreatedView(PhotonView view)
	{
		if ((Object)(object)view != (Object)null && (Object)(object)((Component)view).gameObject != (Object)null && ((Component)view).gameObject.activeInHierarchy && !view.IsRoomView)
		{
			if (view.CreatorActorNr <= 0)
			{
				if (view.Owner != null)
				{
					return view.Owner.ActorNumber > 0;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private static RopeAnchor GetAttachedRopeAnchor(Rope rope)
	{
		if (!((Object)(object)rope == (Object)null) && !(RopeAttachedAnchorField == null))
		{
			object value = RopeAttachedAnchorField.GetValue(rope);
			return (RopeAnchor)((value is RopeAnchor) ? value : null);
		}
		return null;
	}

	private static bool ShouldShowHeldItem(Item item)
	{
		RopeShooter val = (((Object)(object)item == (Object)null) ? null : ((Component)item).GetComponent<RopeShooter>());
		if (!((Object)(object)val == (Object)null))
		{
			return val.HasAmmo;
		}
		return true;
	}

	private static bool IsPitonActive(ClimbHandle handle)
	{
		if ((Object)(object)handle != (Object)null && ((Component)handle).gameObject.activeInHierarchy)
		{
			return ((Component)handle).GetComponentsInChildren<Transform>(true).Any((Transform child) => (Object)(object)child != (Object)(object)((Component)handle).transform && ((Component)child).gameObject.activeInHierarchy);
		}
		return false;
	}

	private static bool HasRunSetting(Component target, SETTINGTYPE setting)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		DisableBasedOnRunSettings val = (((Object)(object)target == (Object)null) ? null : target.GetComponentInParent<DisableBasedOnRunSettings>());
		if ((Object)(object)val != (Object)null)
		{
			return val.disableIfSettingDisabled == setting;
		}
		return false;
	}

	private static bool HasComponentInHierarchy<T>(Component target) where T : Component
	{
		if ((Object)(object)target != (Object)null)
		{
			return (Object)(object)target.GetComponentInChildren<T>(true) != (Object)null;
		}
		return false;
	}

	private static bool HasObjectNameInHierarchy(Component target, params string[] objectNames)
	{
		if ((Object)(object)target == (Object)null || objectNames == null)
		{
			return false;
		}
		Transform val = target.transform;
		while ((Object)(object)val != (Object)null)
		{
			string a = NormalizeObjectName(((Object)((Component)val).gameObject).name);
			string[] array = objectNames;
			foreach (string b in array)
			{
				if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
			val = val.parent;
		}
		Transform[] componentsInChildren = target.GetComponentsInChildren<Transform>(true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			string a2 = NormalizeObjectName(((Object)((Component)componentsInChildren[i]).gameObject).name);
			string[] array = objectNames;
			foreach (string b2 in array)
			{
				if (string.Equals(a2, b2, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static string NormalizeObjectName(string value)
	{
		string text = value ?? string.Empty;
		int num = text.IndexOf("(Clone)", StringComparison.OrdinalIgnoreCase);
		if (num >= 0)
		{
			return text.Substring(0, num).Trim();
		}
		return text.Trim();
	}

	private static Vector3 GetMultipleGroundPointsPosition(Component target)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)target == (Object)null)
		{
			return Vector3.zero;
		}
		Transform val = target.transform.Find("GroundPoints");
		if ((Object)(object)val == (Object)null || val.childCount == 0)
		{
			return target.transform.position;
		}
		Vector3 val2 = Vector3.zero;
		int num = 0;
		for (int i = 0; i < val.childCount; i++)
		{
			Transform child = val.GetChild(i);
			if (!((Object)(object)child == (Object)null))
			{
				val2 += child.position;
				num++;
			}
		}
		if (num != 0)
		{
			return val2 / (float)num;
		}
		return target.transform.position;
	}

	private Camera GetMainCamera()
	{
		if ((Object)(object)_mainCamera == (Object)null || !((Behaviour)_mainCamera).isActiveAndEnabled || Time.unscaledTime >= _nextCameraCheck)
		{
			_mainCamera = Camera.main;
			_nextCameraCheck = Time.unscaledTime + 0.5f;
		}
		return _mainCamera;
	}

	private void RefreshMobLabels()
	{
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		bool flag = _selectedSceneTargetTypes.Contains(ThingSceneTargetType.Beetle);
		bool flag2 = _selectedSceneTargetTypes.Contains(ThingSceneTargetType.Scorpion);
		ScanCoverage.Row row = _phaseProfiler.Coverage.Begin("Beetle", flag);
		ScanCoverage.Row row2 = _phaseProfiler.Coverage.Begin("Scorpion", flag2);
		if (!flag && !flag2)
		{
			return;
		}
		MobManager instance = MobManager.instance;
		if ((Object)(object)instance == (Object)null || instance.mobs == null)
		{
			if (row != null)
			{
				row.Unavailable++;
				row.Interrupt();
			}
			if (row2 != null)
			{
				row2.Unavailable++;
				row2.Interrupt();
			}
			return;
		}
		foreach (Mob mob in instance.mobs)
		{
			if ((Object)(object)mob == (Object)null || !((Component)mob).gameObject.activeInHierarchy || !TryGetMobSceneTargetType(mob, out var sceneTargetType) || !_selectedSceneTargetTypes.Contains(sceneTargetType))
			{
				continue;
			}
			ScanCoverage.Row row3 = ((sceneTargetType == ThingSceneTargetType.Beetle) ? row : row2);
			if (row3 != null)
			{
				row3.Candidates++;
			}
			MobItem component = ((Component)mob).GetComponent<MobItem>();
			if (!((Object)(object)component != (Object)null) || (int)((Item)component).itemState == 0)
			{
				Mob captured = mob;
				ThingSceneTargetType capturedType = sceneTargetType;
				LabelOutcome outcome = AddSceneLabel(capturedType, (Component)(object)captured, () => ThingCatalog.GetSceneTargetDisplayName(capturedType, _nameLanguage.Value), () => (Object)(object)captured != (Object)null && ((Component)captured).gameObject.activeInHierarchy && _selectedSceneTargetTypes.Contains(capturedType));
				row3?.Match(outcome);
			}
		}
		row?.End();
		row2?.End();
	}

	private bool ShouldPreferMobSceneLabel(Item item)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		if ((int)item.itemState != 0 || !(item is MobItem))
		{
			return false;
		}
		if (TryGetMobSceneTargetType(((Component)item).GetComponent<Mob>(), out var sceneTargetType))
		{
			return _selectedSceneTargetTypes.Contains(sceneTargetType);
		}
		return false;
	}

	private static bool TryGetMobSceneTargetType(Mob mob, out ThingSceneTargetType sceneTargetType)
	{
		if (mob is Beetle)
		{
			sceneTargetType = ThingSceneTargetType.Beetle;
			return true;
		}
		if (mob is Scorpion)
		{
			sceneTargetType = ThingSceneTargetType.Scorpion;
			return true;
		}
		sceneTargetType = ThingSceneTargetType.MushroomZombie;
		return false;
	}

	private void RefreshActiveSceneTargets<T>(ThingSceneTargetType sceneTargetType, Func<T, bool> additionalFilter = null) where T : Component
	{
		ScanCoverage.Row row = _phaseProfiler.Coverage.For(ScanCoverage.Name(sceneTargetType));
		if (!_selectedSceneTargetTypes.Contains(sceneTargetType))
		{
			if (row != null)
			{
				row.Skipped++;
			}
			return;
		}
		row?.Begin();
		T[] array = Object.FindObjectsByType<T>((FindObjectsSortMode)0);
		if (row != null)
		{
			row.Queries++;
			row.Candidates += array.Length;
		}
		T[] array2 = array;
		foreach (T val in array2)
		{
			if ((Object)(object)val == (Object)null || !((Component)val).gameObject.activeInHierarchy || !IsWithinLabelRange(((Component)val).transform) || (additionalFilter != null && !additionalFilter(val)))
			{
				continue;
			}
			T captured = val;
			float nextFilterCheck = 0f;
			bool matchesFilter = true;
			LabelOutcome outcome = AddSceneLabel(sceneTargetType, (Component)(object)captured, () => ThingCatalog.GetSceneTargetDisplayName(sceneTargetType, _nameLanguage.Value), () =>
			{
				if ((Object)(object)captured == (Object)null || !((Component)captured).gameObject.activeInHierarchy || !_selectedSceneTargetTypes.Contains(sceneTargetType))
				{
					return false;
				}
				if (additionalFilter != null && Time.unscaledTime >= nextFilterCheck)
				{
					matchesFilter = additionalFilter(captured);
					nextFilterCheck = Time.unscaledTime + 0.25f;
				}
				return matchesFilter;
			});
			row?.Match(outcome);
		}
		row?.End();
	}

	private LabelOutcome AddSceneLabel(ThingSceneTargetType sceneTargetType, Component target, Func<string> titleProvider, Func<bool> isValid, Func<Vector3> positionProvider = null)
	{
		if ((Object)(object)target == (Object)null || (Object)(object)target.gameObject == (Object)null)
		{
			return LabelOutcome.Filtered;
		}
		string key = "scene:" + sceneTargetType.ToString() + ":" + ((Object)target).GetInstanceID();
		return AddLabel(key, target.transform, titleProvider, isValid, positionProvider);
	}

	private LabelOutcome AddLabel(string key, Transform target, Func<string> titleProvider, Func<bool> isValid)
	{
		return AddLabel(key, target, titleProvider, isValid, null);
	}

	private LabelOutcome AddLabel(string key, Transform target, Func<string> titleProvider, Func<bool> isValid, Func<Vector3> positionProvider)
	{
		return AddLabel(key, target, titleProvider, isValid, positionProvider, null);
	}

	private LabelOutcome AddLabel(string key, Transform target, Func<string> titleProvider, Func<bool> isValid, Func<Vector3> positionProvider, Func<string> ownerProvider)
	{
		if ((Object)(object)_canvas == (Object)null || (Object)(object)_labelFont == (Object)null)
		{
			return LabelOutcome.Filtered;
		}
		if (_labels.ContainsKey(key))
		{
			return LabelOutcome.Reused;
		}
		if (!IsWithinLabelRange(target, positionProvider) || !IsWithinMapScope(target, positionProvider))
		{
			return LabelOutcome.Filtered;
		}
		float scopeCheckAt = Time.unscaledTime + (float)((uint)key.GetHashCode() % 251u) * 0.001f;
		int scopeRevision = _segmentFilter.Revision;
		ThingMapScope previousScope = _mapScope.Value;
		bool withinScope = true;
		Func<bool> isValid2 = () =>
		{
			if (isValid != null && !isValid())
			{
				return false;
			}
			if (Time.unscaledTime >= scopeCheckAt || scopeRevision != _segmentFilter.Revision || previousScope != _mapScope.Value)
			{
				withinScope = IsWithinMapScope(target, positionProvider);
				scopeCheckAt = Time.unscaledTime + 0.25f;
				scopeRevision = _segmentFilter.Revision;
				previousScope = _mapScope.Value;
			}
			return withinScope;
		};
		using (_phaseProfiler.Measure(32))
		{
			_labels.Add(key, new ThingLabel(key, ((Component)_canvas).transform, target, titleProvider, isValid2, positionProvider, ownerProvider, _labelFont, _labelTitleMaterial, _labelDetailMaterial, _fontSize.Value));
		}
		return LabelOutcome.Created;
	}

	private bool IsWithinLabelRange(Transform target, Func<Vector3> positionProvider = null)
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)target == (Object)null && positionProvider == null)
		{
			return false;
		}
		float value = _maxDistance.Value;
		Camera mainCamera = GetMainCamera();
		if (value <= 0f || (Object)(object)mainCamera == (Object)null)
		{
			return true;
		}
		return ThingLabelRange.Within(positionProvider?.Invoke() ?? target.position, ((Component)mainCamera).transform.position, value, 10f);
	}

	private bool IsWithinMapScope(Transform target, Func<Vector3> positionProvider)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)target != (Object)null)
		{
			if (_mapScope.Value != ThingMapScope.WholeMap)
			{
				return _segmentFilter.Includes(target, positionProvider?.Invoke() ?? target.position);
			}
			return true;
		}
		return false;
	}

	private void UpdateLabelStyleIfChanged()
	{
		if (_labelFontChoice.Value != _lastObservedLabelFont || !Mathf.Approximately(_fontSize.Value, _lastObservedFontSize) || _nameLanguage.Value != _lastObservedNameLanguage)
		{
			_lastObservedLabelFont = _labelFontChoice.Value;
			_lastObservedFontSize = _fontSize.Value;
			_lastObservedNameLanguage = _nameLanguage.Value;
			_labelFont = null;
			ReleaseLabelMaterial();
			_labelFontWarningLogged = false;
			ApplyLabelStyleToExisting(logResolution: true);
			if (_pickerWindow != null && _pickerWindow.IsOpen)
			{
				_pickerWindow.RefreshLanguage(_font);
			}
		}
	}

	private bool EnsureLabelFont(bool logResolution)
	{
		if ((Object)(object)_labelFont != (Object)null)
		{
			EnsureLabelMaterial();
			return true;
		}
		_labelFont = FontHelper.GetLabelFont(_labelFontChoice.Value);
		if (ThingCatalog.UseChineseNames(_nameLanguage.Value) && !FontHelper.IsChineseCapable(_labelFont))
		{
			_labelFont = FontHelper.GetChineseCapable() ?? _labelFont;
		}
		if ((Object)(object)_labelFont == (Object)null)
		{
			if (logResolution && !_labelFontWarningLogged)
			{
				_log.LogWarning((object)"[Display] No TMP font is currently available for location labels");
				_labelFontWarningLogged = true;
			}
			return false;
		}
		_labelFontWarningLogged = false;
		EnsureLabelMaterial();
		return true;
	}

	private void EnsureLabelMaterial()
	{
		if ((!((Object)(object)_labelTitleMaterial != (Object)null) || !((Object)(object)_labelDetailMaterial != (Object)null)) && !((Object)(object)_labelFont == (Object)null) && !((Object)(object)((TMP_Asset)_labelFont).material == (Object)null))
		{
			ReleaseLabelMaterial();
			_labelTitleMaterial = CreateLabelMaterial("WhereIsThing Label Title", 0.055f, 0.8f, 0.35f, 0.05f, 0.05f);
			_labelDetailMaterial = CreateLabelMaterial("WhereIsThing Label Detail", 0.035f, 0.72f, 0.3f, 0f, 0.08f);
		}
	}

	private Material CreateLabelMaterial(string name, float outlineWidth, float underlayAlpha, float underlayOffset, float underlayDilate, float underlaySoftness)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected Obj, but got Unknown
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		Material val = new Material(((TMP_Asset)_labelFont).material)
		{
			name = name,
			hideFlags = (HideFlags)61
		};
		if (val.HasProperty("_OutlineColor") && val.HasProperty("_OutlineWidth"))
		{
			val.EnableKeyword("OUTLINE_ON");
			val.SetColor("_OutlineColor", new Color(0f, 0f, 0f, 0.88f));
			val.SetFloat("_OutlineWidth", outlineWidth);
		}
		if (val.HasProperty("_UnderlayColor") && val.HasProperty("_UnderlayOffsetX") && val.HasProperty("_UnderlayOffsetY") && val.HasProperty("_UnderlayDilate") && val.HasProperty("_UnderlaySoftness"))
		{
			val.EnableKeyword("UNDERLAY_ON");
			val.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, underlayAlpha));
			val.SetFloat("_UnderlayOffsetX", underlayOffset);
			val.SetFloat("_UnderlayOffsetY", 0f - underlayOffset);
			val.SetFloat("_UnderlayDilate", underlayDilate);
			val.SetFloat("_UnderlaySoftness", underlaySoftness);
		}
		return val;
	}

	private void ReleaseLabelMaterial()
	{
		if ((Object)(object)_labelTitleMaterial != (Object)null)
		{
			Object.Destroy((Object)(object)_labelTitleMaterial);
			_labelTitleMaterial = null;
		}
		if ((Object)(object)_labelDetailMaterial != (Object)null)
		{
			Object.Destroy((Object)(object)_labelDetailMaterial);
			_labelDetailMaterial = null;
		}
	}

	private void ApplyLabelStyleToExisting(bool logResolution)
	{
		if (!EnsureLabelFont(logResolution))
		{
			return;
		}
		foreach (ThingLabel value in _labels.Values)
		{
			value.ApplyStyle(_labelFont, _labelTitleMaterial, _labelDetailMaterial, _fontSize.Value);
			value.RefreshContent();
		}
	}

	private void ApplyWindowChanges(HashSet<ushort> selection, HashSet<ThingLuggageType> selectedLuggageTypes, HashSet<ThingSceneTargetType> selectedSceneTargetTypes, ThingNameLanguage language)
	{
		if (!IsClientPresetRestricted() && !string.IsNullOrEmpty(_editingPresetId))
		{
			ThingPresetDefinition editableLocalPreset = GetEditableLocalPreset(_editingPresetId);
			if (editableLocalPreset != null)
			{
				editableLocalPreset.SelectedItemIds.Clear();
				editableLocalPreset.SelectedItemIds.UnionWith(selection ?? Enumerable.Empty<ushort>());
				editableLocalPreset.SelectedLuggageTypes.Clear();
				editableLocalPreset.SelectedLuggageTypes.UnionWith(selectedLuggageTypes ?? Enumerable.Empty<ThingLuggageType>());
				editableLocalPreset.SelectedSceneTargetTypes.Clear();
				editableLocalPreset.SelectedSceneTargetTypes.UnionWith(selectedSceneTargetTypes ?? Enumerable.Empty<ThingSceneTargetType>());
				_nameLanguage.Value = language;
				SaveLocalPresets();
				RefreshEffectivePresetState(refreshLabels: true, restartTimer: true);
				MarkShareDirty(immediate: true);
			}
		}
	}

	private void LoadSelection()
	{
		_selectedIds.Clear();
		string[] array = (_selectedItemIds.Value ?? string.Empty).Split(new char[3] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			if (ushort.TryParse(array[i], out var result))
			{
				_selectedIds.Add(result);
			}
		}
		_selectedLuggageTypes.Clear();
		string text = _selectedLuggageTypesConfig.Value ?? string.Empty;
		bool flag = !string.IsNullOrWhiteSpace(text);
		array = text.Split(new char[3] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			if (Enum.TryParse<ThingLuggageType>(array[i], ignoreCase: true, out var result2) && Enum.IsDefined(typeof(ThingLuggageType), result2))
			{
				_selectedLuggageTypes.Add(result2);
			}
		}
		if (!flag && _selectedLuggage.Value)
		{
			foreach (ThingLuggageType value in Enum.GetValues(typeof(ThingLuggageType)))
			{
				_selectedLuggageTypes.Add(value);
			}
			_selectedLuggageTypesConfig.Value = SerializeLuggageTypes(_selectedLuggageTypes);
		}
		ThingLocationScope thingLocationScope = _locationScopes.Value & ~ThingLocationScope.Luggage;
		if (_selectedLuggageTypes.Count > 0)
		{
			thingLocationScope |= ThingLocationScope.Luggage;
		}
		_locationScopes.Value = thingLocationScope;
		_selectedSceneTargetTypes.Clear();
		array = (_selectedSceneTargetTypesConfig.Value ?? string.Empty).Split(new char[3] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			if (Enum.TryParse<ThingSceneTargetType>(array[i], ignoreCase: true, out var result3) && Enum.IsDefined(typeof(ThingSceneTargetType), result3))
			{
				_selectedSceneTargetTypes.Add(result3);
			}
		}
	}

	private void LoadPresetState()
	{
		_localPresets.Clear();
		_localPresets.AddRange(ThingPresetCodec.DeserializePresets(_localPresetsConfig.Value));
		if (_localPresets.Count == 0)
		{
			_localPresets.Clear();
			_localPresets.Add(ThingPresetFactory.CreateAchievementPreset());
			_localPresets.Add(ThingPresetFactory.CreateSurvivalPreset());
			_localPresets.Add(ThingPresetFactory.CreateAscentEightPreset());
			_localPresets.Add(ThingPresetFactory.CreatePlayerPlacedPreset());
			if (_selectedIds.Count > 0 || _selectedLuggageTypes.Count > 0 || _selectedSceneTargetTypes.Count > 0)
			{
				ThingPresetDefinition thingPresetDefinition = new ThingPresetDefinition("preset-migrated", ThingUi.MigratedPresetName())
				{
					Published = false
				};
				thingPresetDefinition.SelectedItemIds.UnionWith(_selectedIds);
				thingPresetDefinition.SelectedLuggageTypes.UnionWith(_selectedLuggageTypes);
				thingPresetDefinition.SelectedSceneTargetTypes.UnionWith(_selectedSceneTargetTypes);
				_localPresets.Add(thingPresetDefinition);
				_activeLocalPresetIdConfig.Value = thingPresetDefinition.Id;
			}
			else
			{
				_activeLocalPresetIdConfig.Value = "preset-achievement";
			}
		}
		else
		{
			if (_presetSchemaVersion.Value < 3)
			{
				UpsertBuiltInPreset(ThingPresetFactory.CreateAchievementPreset(), 0, overwrite: true);
				UpsertBuiltInPreset(ThingPresetFactory.CreateSurvivalPreset(), 1, overwrite: true);
			}
			if (_presetSchemaVersion.Value < 4)
			{
				UpsertBuiltInPreset(ThingPresetFactory.CreateAscentEightPreset(), 2, overwrite: false);
			}
			if (_presetSchemaVersion.Value < 6)
			{
				UpsertBuiltInPreset(ThingPresetFactory.CreatePlayerPlacedPreset(), 3, overwrite: false);
			}
		}
		EnsureDefaultLocalPresets();
		_activeLocalPresetIds.Clear();
		_activeLocalPresetIds.AddRange(ThingPresetSelection.Load(_activeLocalPresetIdsConfig.Value, _activeLocalPresetIdConfig.Value, _localPresets.Select((ThingPresetDefinition preset) => preset.Id)));
		if (string.IsNullOrWhiteSpace(_selectedSharedPresetIdConfig.Value))
		{
			_selectedSharedPresetIdConfig.Value = "preset-achievement";
		}
		_selectedSharedPresetId = _selectedSharedPresetIdConfig.Value ?? string.Empty;
		_presetSchemaVersion.Value = 6;
		SaveLocalPresets();
	}

	private void EnsureDefaultLocalPresets()
	{
		UpsertBuiltInPreset(ThingPresetFactory.CreateAchievementPreset(), 0, overwrite: false);
		UpsertBuiltInPreset(ThingPresetFactory.CreateSurvivalPreset(), 1, overwrite: false);
		UpsertBuiltInPreset(ThingPresetFactory.CreateAscentEightPreset(), 2, overwrite: false);
		UpsertBuiltInPreset(ThingPresetFactory.CreatePlayerPlacedPreset(), 3, overwrite: false);
	}

	private void UpsertBuiltInPreset(ThingPresetDefinition builtInPreset, int insertIndex, bool overwrite)
	{
		ThingPresetDefinition thingPresetDefinition = _localPresets.FirstOrDefault((ThingPresetDefinition preset) => string.Equals(preset.Id, builtInPreset.Id, StringComparison.Ordinal));
		if (thingPresetDefinition == null)
		{
			_localPresets.Insert(Mathf.Min(insertIndex, _localPresets.Count), builtInPreset);
		}
		else if (overwrite)
		{
			thingPresetDefinition.Name = builtInPreset.Name;
			thingPresetDefinition.Published = true;
			thingPresetDefinition.SelectedItemIds.Clear();
			thingPresetDefinition.SelectedItemIds.UnionWith(builtInPreset.SelectedItemIds);
			thingPresetDefinition.SelectedLuggageTypes.Clear();
			thingPresetDefinition.SelectedLuggageTypes.UnionWith(builtInPreset.SelectedLuggageTypes);
			thingPresetDefinition.SelectedSceneTargetTypes.Clear();
			thingPresetDefinition.SelectedSceneTargetTypes.UnionWith(builtInPreset.SelectedSceneTargetTypes);
		}
	}

	private void MigratePlacedSceneTargetsToItems()
	{
		foreach (ThingPresetDefinition localPreset in _localPresets)
		{
			if (localPreset != null)
			{
				MigratePlacedSceneTarget(localPreset, ThingSceneTargetType.CheckpointFlagPlaced, "Flag_Plantable_Checkpoint");
				MigratePlacedSceneTarget(localPreset, ThingSceneTargetType.BounceShroomPlaced, "BounceShroom");
				MigratePlacedSceneTarget(localPreset, ThingSceneTargetType.RopePlaced, "RopeSpool", "Anti-Rope Spool", "RopeShooter", "RopeShooterAnti");
				MigratePlacedSceneTarget(localPreset, ThingSceneTargetType.PitonPlaced, "ClimbingSpike");
				MigratePlacedSceneTarget(localPreset, ThingSceneTargetType.MagicBeanVine, "MagicBean");
			}
		}
	}

	private void MigratePlacedSceneTarget(ThingPresetDefinition preset, ThingSceneTargetType sceneTargetType, params string[] itemPrefabNames)
	{
		if (!preset.SelectedSceneTargetTypes.Remove(sceneTargetType))
		{
			return;
		}
		foreach (ThingTargetDefinition item in _catalog)
		{
			if (item != null && !item.IsLuggage && !item.IsSceneTarget && item.Prefabs.Any((Item prefab) => (Object)(object)prefab != (Object)null && (Object)(object)((Component)prefab).gameObject != (Object)null && itemPrefabNames.Any((string name) => string.Equals(((Object)((Component)prefab).gameObject).name, name, StringComparison.OrdinalIgnoreCase))))
			{
				preset.SelectedItemIds.UnionWith(item.ItemIds);
			}
		}
	}

	private void SaveLocalPresets()
	{
		_selectionDirty = true;
		MarkShareDirty(immediate: false);
		_localPresetsConfig.Value = ThingPresetCodec.SerializePresets(_localPresets);
		_presetSchemaVersion.Value = 6;
		_activeLocalPresetIdsConfig.Value = string.Join(",", _activeLocalPresetIds);
		_activeLocalPresetIdConfig.Value = PrimaryLocalPresetId;
		_selectedSharedPresetIdConfig.Value = _selectedSharedPresetId;
		ThingPresetDefinition currentLocalPreset = GetCurrentLocalPreset();
		if (currentLocalPreset != null)
		{
			_selectedItemIds.Value = string.Join(",", (from id in currentLocalPreset.SelectedItemIds
				orderby id
				select id.ToString()).ToArray());
			_selectedLuggage.Value = currentLocalPreset.SelectedLuggageTypes.Count > 0;
			_selectedLuggageTypesConfig.Value = SerializeLuggageTypes(currentLocalPreset.SelectedLuggageTypes);
			_selectedSceneTargetTypesConfig.Value = SerializeSceneTargetTypes(currentLocalPreset.SelectedSceneTargetTypes);
		}
		PersistConfig();
	}

	private void OpenPresetPicker()
	{
		bool flag = !IsClientPresetRestricted();
		IEnumerable<ThingPresetDefinition> enumerable;
		if (!flag)
		{
			enumerable = GetSharedPresetSource();
		}
		else
		{
			IEnumerable<ThingPresetDefinition> localPresets = _localPresets;
			enumerable = localPresets;
		}
		IEnumerable<ThingPresetDefinition> presets = enumerable;
		IEnumerable<string> enumerable3;
		if (!flag)
		{
			IEnumerable<string> enumerable2 = new string[1] { _selectedSharedPresetId };
			enumerable3 = enumerable2;
		}
		else
		{
			IEnumerable<string> enumerable2 = _activeLocalPresetIds;
			enumerable3 = enumerable2;
		}
		IEnumerable<string> activePresetIds = enumerable3;
		bool usingFallbackPresets = !flag && !HasUsableSessionPresets();
		_pickerWindow.Open(presets, activePresetIds, flag, usingFallbackPresets, _shareModeConfig.Value, _locationScopes.Value, _scanMode.Value, _displayDuration.Value, _maxDistance.Value, _showOwnerNames.Value, (ThingPresetDefinition preset) => ThingPresetFactory.BuildSummary(preset, _catalog, _nameLanguage.Value), flag ? new Action<string>(SelectLocalPreset) : new Action<string>(SelectSharedPreset), flag ? new Action<string>(OpenSelectionEditor) : null, flag ? new Action<string, string>(RenameLocalPreset) : null, flag ? new Action<string>(TogglePresetPublished) : null, flag ? new Action<string>(DeleteLocalPreset) : null, flag ? new Action(CreatePreset) : null, flag ? new Action<ThingPresetShareMode>(SetShareMode) : null, SetLocationScope, CycleLocalScanMode, AdjustLocalDisplayDuration, SetShowOwnerNames, SetMaxDistance, _mapScope.Value, SetMapScope, _threatWarnings.Value, SetThreatWarnings);
	}

	private void SetMapScope(ThingMapScope scope)
	{
		_mapScope.Value = scope;
		PersistConfig();
		_nextRefresh = 0f;
		_nextSceneDiscovery = 0f;
		RefreshPickerSettings();
	}

	private void SelectLocalPreset(string presetId)
	{
		if (!IsClientPresetRestricted())
		{
			ThingPresetDefinition editableLocalPreset = GetEditableLocalPreset(presetId);
			if (editableLocalPreset != null && ThingPresetSelection.Toggle(_activeLocalPresetIds, editableLocalPreset.Id))
			{
				SaveLocalPresets();
				RefreshEffectivePresetState(refreshLabels: true, restartTimer: true);
				OpenPresetPicker();
			}
		}
	}

	private void SelectSharedPreset(string presetId)
	{
		if (!string.IsNullOrWhiteSpace(presetId))
		{
			_selectionDirty = true;
			_selectedSharedPresetId = presetId;
			_selectedSharedPresetIdConfig.Value = presetId;
			PersistConfig();
			RefreshEffectivePresetState(refreshLabels: true, restartTimer: true);
			OpenPresetPicker();
		}
	}

	private void OpenSelectionEditor(string presetId)
	{
		if (IsClientPresetRestricted())
		{
			return;
		}
		ThingPresetDefinition editableLocalPreset = GetEditableLocalPreset(presetId);
		if (editableLocalPreset != null)
		{
			_editingPresetId = editableLocalPreset.Id;
			SaveLocalPresets();
			if (_pickerWindow != null && _pickerWindow.IsOpen)
			{
				_pickerWindow.Close();
			}
			if (_window == null)
			{
				_window = new ThingSelectionWindow(_canvas, _font, ApplyWindowChanges, null);
			}
			_window.Open(_catalog, editableLocalPreset.SelectedItemIds, editableLocalPreset.SelectedLuggageTypes, editableLocalPreset.SelectedSceneTargetTypes, _nameLanguage.Value);
		}
	}

	private void CreatePreset()
	{
		if (!IsClientPresetRestricted())
		{
			ThingPresetDefinition thingPresetDefinition = ThingPresetFactory.CreateCustomPreset(_localPresets.Count((ThingPresetDefinition preset) => !ThingPresetFactory.IsBuiltInPresetId(preset.Id)) + 1);
			_localPresets.Add(thingPresetDefinition);
			_activeLocalPresetIds.Insert(0, thingPresetDefinition.Id);
			SaveLocalPresets();
			RefreshEffectivePresetState(refreshLabels: true, restartTimer: true);
			MarkShareDirty(immediate: true);
			OpenPresetPicker();
		}
	}

	private void RenameLocalPreset(string presetId, string requestedName)
	{
		if (IsClientPresetRestricted() || ThingPresetFactory.IsBuiltInPresetId(presetId))
		{
			return;
		}
		ThingPresetDefinition thingPresetDefinition = _localPresets.FirstOrDefault((ThingPresetDefinition value) => value != null && string.Equals(value.Id, presetId, StringComparison.Ordinal));
		if (thingPresetDefinition == null)
		{
			_log.LogWarning((object)("[Rename] Preset not found: '" + (presetId ?? string.Empty) + "'"));
			return;
		}
		string text = new string((requestedName ?? string.Empty).Where((char value) => !char.IsControl(value)).ToArray()).Trim();
		if (text.Length > 24)
		{
			text = text.Substring(0, 24).Trim();
		}
		if (string.IsNullOrWhiteSpace(text))
		{
			_log.LogWarning((object)("[Rename] Empty preset name rejected for '" + thingPresetDefinition.Id + "'"));
			OpenPresetPicker();
			return;
		}
		thingPresetDefinition.Name = text;
		SaveLocalPresets();
		MarkShareDirty(immediate: true);
		OpenPresetPicker();
	}

	private void DeleteLocalPreset(string presetId)
	{
		if (IsClientPresetRestricted() || ThingPresetFactory.IsBuiltInPresetId(presetId))
		{
			return;
		}
		ThingPresetDefinition thingPresetDefinition = _localPresets.FirstOrDefault((ThingPresetDefinition value) => string.Equals(value.Id, presetId, StringComparison.Ordinal));
		if (thingPresetDefinition != null && _localPresets.Count > 1)
		{
			_localPresets.Remove(thingPresetDefinition);
			_activeLocalPresetIds.Remove(presetId);
			if (_activeLocalPresetIds.Count == 0)
			{
				_activeLocalPresetIds.Add(_localPresets[0].Id);
			}
			SaveLocalPresets();
			RefreshEffectivePresetState(refreshLabels: true, restartTimer: true);
			MarkShareDirty(immediate: true);
			OpenPresetPicker();
		}
	}

	private void TogglePresetPublished(string presetId)
	{
		if (IsClientPresetRestricted())
		{
			return;
		}
		ThingPresetDefinition editableLocalPreset = GetEditableLocalPreset(presetId);
		if (editableLocalPreset != null)
		{
			if (ThingPresetFactory.IsBuiltInPresetId(editableLocalPreset.Id))
			{
				editableLocalPreset.Published = true;
				SaveLocalPresets();
				OpenPresetPicker();
			}
			else
			{
				editableLocalPreset.Published = !editableLocalPreset.Published;
				SaveLocalPresets();
				MarkShareDirty(immediate: true);
				OpenPresetPicker();
			}
		}
	}

	private void SetShareMode(ThingPresetShareMode shareMode)
	{
		_shareModeConfig.Value = shareMode;
		_lastObservedShareMode = shareMode;
		PersistConfig();
		MarkShareDirty(immediate: true);
		OpenPresetPicker();
	}

	private void SetLocationScope(ThingLocationScope scope, bool enabled)
	{
		ThingLocationScope value = _locationScopes.Value;
		value = ((!enabled) ? (value & ~scope) : (value | scope));
		if (value != _locationScopes.Value)
		{
			_locationScopes.Value = value;
			PersistConfig();
			RefreshEffectivePresetState(refreshLabels: true, restartTimer: true);
			RefreshPickerSettings();
		}
	}

	private void CycleLocalScanMode()
	{
		_scanMode.Value = ((_scanMode.Value == ThingScanMode.Persistent) ? ThingScanMode.Timed : ThingScanMode.Persistent);
		PersistConfig();
		ObserveScanSettings();
	}

	private void AdjustLocalDisplayDuration(int step)
	{
		float num = Mathf.Clamp(_displayDuration.Value + (float)step * 2f, 2f, 60f);
		if (!Mathf.Approximately(num, _displayDuration.Value))
		{
			_displayDuration.Value = num;
			PersistConfig();
			ObserveScanSettings();
		}
	}

	private void SetShowOwnerNames(bool enabled)
	{
		if (_showOwnerNames == null || _showOwnerNames.Value != enabled)
		{
			_showOwnerNames.Value = enabled;
			PersistConfig();
			if (_displayActive && _enabled.Value)
			{
				RefreshLabels();
			}
			RefreshPickerSettings();
		}
	}

	private void SetMaxDistance(float distance)
	{
		float num = Mathf.Clamp(Mathf.Round(distance / 20f) * 20f, 0f, 500f);
		if (_maxDistance == null || !Mathf.Approximately(_maxDistance.Value, num))
		{
			_maxDistance.Value = num;
			PersistConfig();
			if (_displayActive && _enabled.Value)
			{
				RefreshLabels();
			}
			RefreshPickerSettings();
		}
	}

	private void PersistConfig()
	{
		try
		{
			((BaseUnityPlugin)this).Config.Save();
		}
		catch (Exception ex)
		{
			_log.LogWarning((object)("[Presets] Config.Save failed: " + ex.Message));
		}
	}

	public void OnPlayerEnteredRoom(Player newPlayer)
	{
		if (newPlayer != null)
		{
			_ownerNamesByActor.Remove(newPlayer.ActorNumber);
		}
	}

	public void OnPlayerLeftRoom(Player otherPlayer)
	{
		if (otherPlayer != null)
		{
			_ownerNamesByActor.Remove(otherPlayer.ActorNumber);
		}
	}

	public void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
	{
		if (targetPlayer != null)
		{
			_ownerNamesByActor.Remove(targetPlayer.ActorNumber);
		}
	}

	private static string SerializeLuggageTypes(IEnumerable<ThingLuggageType> luggageTypes)
	{
		return string.Join(",", (from ThingLuggageType luggageType in Enum.GetValues(typeof(ThingLuggageType))
			where luggageTypes != null && luggageTypes.Contains(luggageType)
			select luggageType.ToString()).ToArray());
	}

	private static string SerializeSceneTargetTypes(IEnumerable<ThingSceneTargetType> sceneTargetTypes)
	{
		return string.Join(",", (from ThingSceneTargetType sceneTargetType in Enum.GetValues(typeof(ThingSceneTargetType))
			where sceneTargetTypes != null && sceneTargetTypes.Contains(sceneTargetType)
			select sceneTargetType.ToString()).ToArray());
	}

	private static bool TryGetBackpackData(ItemInstanceData data, out BackpackData backpackData)
	{
		backpackData = null;
		if (data != null && data.TryGetDataEntry<BackpackData>((DataEntryKey)7, ref backpackData) && backpackData != null)
		{
			return backpackData.itemSlots != null;
		}
		return false;
	}

	private void RemoveLabel(string key)
	{
		if (_labels.TryGetValue(key, out var value))
		{
			value.Dispose();
			_labels.Remove(key);
		}
	}

	private void ClearLabels()
	{
		foreach (ThingLabel value in _labels.Values)
		{
			value.Dispose();
		}
		_labels.Clear();
	}

	private static bool IsAltHeld()
	{
		if (!Input.GetKey((KeyCode)308))
		{
			return Input.GetKey((KeyCode)307);
		}
		return true;
	}

	private void TickPhaseTiming()
	{
		if (_debugPhaseTiming != null)
		{
			bool flag = _debugPhaseTiming.Value || (_scanKeyTimingActive && _phaseTimingOnScan.Value);
			if ((_phaseTimingOutput == null) & flag)
			{
				_phaseTimingOutput = ReportPhaseTiming;
			}
			if (_phaseProfiler.Tick(flag, _debugPhaseTimingSeconds.Value, Time.realtimeSinceStartup, _phaseTimingOutput, _displayActive && _enabled.Value) && _debugPhaseTiming.Value)
			{
				_debugPhaseTiming.Value = false;
			}
			if (!_phaseProfiler.Active)
			{
				_scanKeyTimingActive = false;
			}
			UpdatePhaseContext();
		}
	}

	private void RestartScanTiming()
	{
		if (_phaseTimingOutput == null)
		{
			_phaseTimingOutput = ReportPhaseTiming;
		}
		_phaseProfiler.Stop(Time.realtimeSinceStartup, _phaseTimingOutput, "scan-restarted");
		_phaseProfiler.StartWindow(_debugPhaseTimingSeconds.Value, Time.realtimeSinceStartup);
		_scanKeyTimingActive = true;
		UpdatePhaseContext();
	}

	private void UpdatePhaseContext()
	{
		if (_phaseProfiler.Active)
		{
			_phaseProfiler.Current = new BoundedPhaseProfiler.Context
			{
				Objects = _networkObjects.Count,
				Labels = _labels.Count,
				Selection = _diagnosticSelectionGeneration,
				Scene = _sceneGeneration,
				SelectedItems = _selectedIds.Count,
				LocationScopes = (int)_effectiveScopes,
				MapScope = (int)_mapScope.Value,
				Frame = Time.frameCount
			};
		}
	}

	private void ReportPhaseTiming(string report)
	{
		try
		{
			BoundedPhaseProfiler.SaveReport(Path.Combine(Paths.BepInExRootPath, "WhereIsThing", "diagnostics"), report);
		}
		catch (IOException ex)
		{
			ManualLogSource log = _log;
			if (log != null)
			{
				log.LogWarning((object)("Could not save phase timing report: " + ex.Message));
			}
		}
		catch (UnauthorizedAccessException ex2)
		{
			ManualLogSource log2 = _log;
			if (log2 != null)
			{
				log2.LogWarning((object)("Could not save phase timing report: " + ex2.Message));
			}
		}
		ManualLogSource log3 = _log;
		if (log3 != null)
		{
			log3.LogInfo((object)report);
		}
	}

	private void BeginPhotonCoverage()
	{
		if (_phaseProfiler.Active)
		{
			bool flag = _selectedIds.Count > 0;
			bool flag2 = (flag && _labelPlacedFromItemSelection) || _selectedSceneTargetTypes.Contains(ThingSceneTargetType.CheckpointFlagPlaced) || _selectedSceneTargetTypes.Contains(ThingSceneTargetType.BounceShroomPlaced) || _selectedSceneTargetTypes.Contains(ThingSceneTargetType.RopePlaced) || _selectedSceneTargetTypes.Contains(ThingSceneTargetType.PitonPlaced) || _selectedSceneTargetTypes.Contains(ThingSceneTargetType.MagicBeanVine);
			_photonCoverageMask = ((flag && (_effectiveScopes & ThingLocationScope.Ground) != 0) ? 1 : 0) | ((flag && (_effectiveScopes & ThingLocationScope.Held) != 0) ? 2 : 0) | ((flag && (_effectiveScopes & ThingLocationScope.Backpack) != 0) ? 4 : 0) | (flag2 ? 8 : 0);
			for (int i = 0; i < PhotonPaths.Length; i++)
			{
				_phaseProfiler.Coverage.Begin(PhotonPaths[i], (_photonCoverageMask & (1 << i)) != 0);
			}
		}
	}

	private void EndPhotonCoverage(bool interrupted)
	{
		if (_phaseProfiler.Active)
		{
			for (int i = 0; i < PhotonPaths.Length; i++)
			{
				if ((_photonCoverageMask & (1 << i)) != 0)
				{
					ScanCoverage.Row row = _phaseProfiler.Coverage.For(PhotonPaths[i]);
					if (interrupted)
					{
						row?.Interrupt();
					}
					else
					{
						row?.End();
					}
				}
			}
		}
		_photonCoverageMask = 0;
	}

	private void StartPhotonDiscoveryCycle()
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		if (!_photonDiscoveryActive)
		{
			_photonViewIterator = PhotonNetwork.PhotonViewCollection;
			_photonViewIterator.Reset();
			_photonDiscoveryGeneration++;
			_photonDiscoveryActive = true;
			BeginPhotonCoverage();
			_nextNetworkDiscovery = Time.unscaledTime + 0.5f;
		}
	}

	private void ProcessPhotonDiscovery()
	{
		using (_phaseProfiler.Measure(1))
		{
			PhotonBatchProfiler photonBatchProfiler = (_phaseProfiler.Active ? _phaseProfiler.Photon : null);
			photonBatchProfiler?.Begin(_phaseProfiler.Current.Frame, Stopwatch.GetTimestamp());
			try
			{
				ProcessPhotonBatch(photonBatchProfiler);
			}
			finally
			{
				photonBatchProfiler?.End(Stopwatch.GetTimestamp());
			}
		}
	}

	private void ProcessPhotonBatch(PhotonBatchProfiler timing)
	{
		ProcessClassificationRetries();
		if (!_photonDiscoveryActive)
		{
			if (PhotonNetwork.ViewCount == _lastPhotonViewCount && !(Time.unscaledTime >= _nextNetworkDiscovery))
			{
				timing?.Mark(PhotonStep.Setup);
				return;
			}
			StartPhotonDiscoveryCycle();
		}
		long timestamp = Stopwatch.GetTimestamp();
		timing?.Mark(PhotonStep.Setup, timestamp);
		int num = 0;
		while (num < 128)
		{
			if (!_photonViewIterator.MoveNext())
			{
				timing?.Mark(PhotonStep.Iterator);
				_photonDiscoveryActive = false;
				EndPhotonCoverage(interrupted: false);
				_lastPhotonViewCount = PhotonNetwork.ViewCount;
				CleanupNetworkObjectsIfDue();
				break;
			}
			PhotonView current = _photonViewIterator.Current;
			num++;
			timing?.Mark(PhotonStep.Iterator);
			timing?.BeginView();
			NetworkObjectRecord networkObjectRecord = null;
			int viewId = 0;
			if ((Object)(object)current != (Object)null && (Object)(object)((Component)current).gameObject != (Object)null)
			{
				networkObjectRecord = IndexAndSyncPhotonView(current, timing, out viewId);
			}
			long timestamp2 = Stopwatch.GetTimestamp();
			if (timing != null && timing.EndView(timestamp2, (networkObjectRecord == null) ? PhotonStep.Index : PhotonStep.Reconcile))
			{
				timing.SetLongestView(viewId, PhotonRecordKind(networkObjectRecord));
			}
			if ((double)(timestamp2 - timestamp) * 1000.0 / (double)Stopwatch.Frequency >= 0.75)
			{
				break;
			}
		}
	}

	private static string PhotonRecordKind(NetworkObjectRecord record)
	{
		if (record == null)
		{
			return "Skipped";
		}
		if (record.PlacedTargets.Count > 0 && (Object)(object)record.Item != (Object)null)
		{
			return "ItemAndPlaced";
		}
		if (record.PlacedTargets.Count > 0)
		{
			return "Placed";
		}
		if (record.Item is Backpack)
		{
			return "Backpack";
		}
		if (!((Object)(object)record.Item != (Object)null))
		{
			return "Other";
		}
		return "Item";
	}

	private NetworkObjectRecord IndexAndSyncPhotonView(PhotonView view, PhotonBatchProfiler timing, out int viewId)
	{
		viewId = view.ViewID;
		if (viewId == 0)
		{
			viewId = -((Object)view).GetInstanceID();
		}
		if (!_networkObjects.TryGetValue(viewId, out var value) || (Object)(object)value.View != (Object)(object)view)
		{
			if (value != null)
			{
				RemoveNetworkRecordLabels(value);
				RemoveClassificationRetry(value);
			}
			timing?.MarkDetail(PhotonDetail.IndexLookup);
			using (_phaseProfiler.Measure(33))
			{
				value = BuildNetworkObjectRecord(view, timing);
			}
			_networkObjects[viewId] = value;
			if (value.NeedsLateClassification)
			{
				_classificationRetries.Add(value);
			}
		}
		value.LastSeenGeneration = _photonDiscoveryGeneration;
		timing?.Mark(PhotonStep.Index);
		SyncNetworkObject(value, timing != null, timing);
		return value;
	}

	private NetworkObjectRecord BuildNetworkObjectRecord(PhotonView view, PhotonBatchProfiler timing = null)
	{
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_0347: Unknown result type (might be due to invalid IL or missing references)
		//IL_034d: Invalid comparison between Unknown and I4
		Item componentInParent = ((Component)view).GetComponentInParent<Item>(true);
		bool flag = IsPlayerCreatedView(view);
		NetworkObjectRecord networkObjectRecord = new NetworkObjectRecord
		{
			View = view,
			Item = (((Object)(object)componentInParent != (Object)null && (Object)(object)GetNearestNetworkView((Component)(object)componentInParent) == (Object)(object)view) ? componentInParent : null),
			FirstSeenAt = Time.unscaledTime
		};
		bool flag2 = false;
		timing?.MarkDetail(PhotonDetail.IndexIdentity);
		MushroomBounceBadgeTracker val = FindComponentInViewHierarchy<MushroomBounceBadgeTracker>(view);
		if ((Object)(object)val != (Object)null && TryGetPlacedSource(view, PlacedSourceKind.BounceShroom, out var source, out var sourceRoot))
		{
			int num = MatchThrownOwner(source, ((Component)val).transform.position);
			networkObjectRecord.PreferPlacedItemLabel = AddPlacedTarget(networkObjectRecord, "bounce-shroom", (Component)(object)val, view, source.SourceItem, "Bounce Shroom", ThingSceneTargetType.BounceShroomPlaced, null, num, allowViewOwner: false) != null;
			flag2 |= !view.IsRoomView && num <= 0;
		}
		if (TryGetPlacedSource(view, PlacedSourceKind.ShelfShroom, out source, out sourceRoot))
		{
			Component val2 = (Component)(((object)((Component)sourceRoot).GetComponentInChildren<ShelfShroom>(true)) ?? ((object)sourceRoot));
			int num2 = MatchThrownOwner(source, val2.transform.position);
			networkObjectRecord.PreferPlacedItemLabel = AddPlacedTarget(networkObjectRecord, "shelf-shroom", val2, view, source.SourceItem, "Shelf Shroom", null, null, num2, allowViewOwner: false) != null || networkObjectRecord.PreferPlacedItemLabel;
			flag2 |= !view.IsRoomView && num2 <= 0;
		}
		if (TryGetPlacedSource(view, PlacedSourceKind.CloudFungus, out source, out sourceRoot))
		{
			Component val3 = (Component)(((object)((Component)sourceRoot).GetComponentInChildren<CloudFungus>(true)) ?? ((object)sourceRoot));
			int num3 = MatchThrownOwner(source, val3.transform.position);
			networkObjectRecord.PreferPlacedItemLabel = AddPlacedTarget(networkObjectRecord, "cloud-fungus", val3, view, source.SourceItem, "Cloud Fungus", null, null, num3, allowViewOwner: false) != null || networkObjectRecord.PreferPlacedItemLabel;
			flag2 |= !view.IsRoomView && num3 <= 0;
		}
		timing?.MarkDetail(PhotonDetail.IndexFungi);
		if (flag)
		{
			CheckpointFlag val4 = FindComponentInViewHierarchy<CheckpointFlag>(view);
			if ((Object)(object)val4 != (Object)null && TryGetPlacedSource(view, PlacedSourceKind.CheckpointFlag, out source, out sourceRoot))
			{
				AddPlacedTarget(networkObjectRecord, "checkpoint", (Component)(object)val4, view, source.SourceItem, "Checkpoint Flag", ThingSceneTargetType.CheckpointFlagPlaced);
			}
			ScoutCannon val5 = FindComponentInViewHierarchy<ScoutCannon>(view);
			if ((Object)(object)val5 != (Object)null && TryGetPlacedSource(view, PlacedSourceKind.ScoutCannon, out source, out sourceRoot))
			{
				AddPlacedTarget(networkObjectRecord, "scout-cannon", (Component)(object)val5, view, source.SourceItem, "Scout Cannon", null);
			}
			JungleVine chainVine = FindComponentInViewHierarchy<JungleVine>(view);
			if ((Object)(object)chainVine != (Object)null && !IsBridgeVine(chainVine) && TryGetPlacedSource(view, PlacedSourceKind.ChainLauncher, out source, out sourceRoot))
			{
				AddPlacedTarget(networkObjectRecord, "chain-shooter", (Component)(object)chainVine, view, source.SourceItem, "Chain Launcher", null, () =>
				{
					//IL_002f: Unknown result type (might be due to invalid IL or missing references)
					//IL_001e: Unknown result type (might be due to invalid IL or missing references)
					return (!((Object)(object)chainVine.hangCenter == (Object)null)) ? chainVine.hangCenter.position : ((Component)chainVine).transform.position;
				});
			}
			Rope rope = FindComponentInViewHierarchy<Rope>(view);
			RopeAnchor attachedRopeAnchor = GetAttachedRopeAnchor(rope);
			PhotonView val6 = ResolveOwnerView((Component)(object)rope, view);
			PhotonView val7 = (((Object)(object)attachedRopeAnchor == (Object)null) ? null : ResolveOwnerView((Component)(object)attachedRopeAnchor, attachedRopeAnchor.photonView));
			if ((Object)(object)rope != (Object)null && (int)rope.attachmenState == 2 && !IsExcludedRope(rope, attachedRopeAnchor) && (Object)(object)val6 == (Object)(object)view && (Object)(object)val7 != (Object)null && TryGetPlacedSource(val7, PlacedSourceKind.Rope, out source, out sourceRoot))
			{
				PlacedTargetRecord ropeRecord = AddPlacedTarget(networkObjectRecord, "rope-spool-" + source.SpawnPrefabName, (Component)(object)rope, val7, source.SourceItem, "Rope", ThingSceneTargetType.RopePlaced);
				if (ropeRecord != null)
				{
					ropeRecord.OwnerView = val7;
					ropeRecord.OwnerActorNumber = GetActorNumber(val7);
					ropeRecord.ShowOwner = ropeRecord.OwnerActorNumber > 0;
					ropeRecord.Rope = rope;
					ropeRecord.IsRope = true;
					ropeRecord.RopeAnchor = attachedRopeAnchor;
					ropeRecord.PositionProvider = () =>
					{
						//IL_003b: Unknown result type (might be due to invalid IL or missing references)
						//IL_0051: Unknown result type (might be due to invalid IL or missing references)
						return (!((Object)(object)ropeRecord.RopeAnchor != (Object)null) || !((Object)(object)ropeRecord.RopeAnchor.anchorPoint != (Object)null)) ? ((Component)rope).transform.position : ropeRecord.RopeAnchor.anchorPoint.position;
					};
				}
			}
			ClimbHandle val8 = FindComponentInViewHierarchy<ClimbHandle>(view);
			ShittyPiton val9 = FindComponentInViewHierarchy<ShittyPiton>(view);
			Component val10 = (Component)(((object)val8) ?? ((object)val9));
			PlacedTargetRecord placedTargetRecord = null;
			if ((Object)(object)val10 != (Object)null && TryGetPlacedSource(view, PlacedSourceKind.Piton, out source, out sourceRoot))
			{
				placedTargetRecord = AddPlacedTarget(networkObjectRecord, "piton", val10, view, source.SourceItem, "Piton", ThingSceneTargetType.PitonPlaced);
			}
			if (placedTargetRecord != null)
			{
				placedTargetRecord.PitonHandle = val8;
			}
		}
		MagicBeanVine target = FindComponentInViewHierarchy<MagicBeanVine>(view);
		PlacedTargetRecord placedTargetRecord2 = AddPlacedTarget(networkObjectRecord, "magic-bean-vine", (Component)(object)target, view, FindCatalogItemPrefab("MagicBean"), "Magic Bean Vine", ThingSceneTargetType.MagicBeanVine);
		if (placedTargetRecord2 != null)
		{
			placedTargetRecord2.ShowOwner = false;
		}
		networkObjectRecord.NeedsLateClassification = !view.IsRoomView && ((networkObjectRecord.PlacedTargets.Count == 0) | flag2);
		timing?.MarkDetail(PhotonDetail.IndexPlaced);
		return networkObjectRecord;
	}

	private void ProcessClassificationRetries()
	{
		using (_phaseProfiler.Measure(2))
		{
			float unscaledTime = Time.unscaledTime;
			long timestamp = Stopwatch.GetTimestamp();
			int num = 0;
			int num2 = 0;
			int num3 = Math.Min(_classificationRetries.Count, 128);
			while (_classificationRetries.Count > 0 && num2 < num3 && num < 32)
			{
				if (_classificationRetryCursor >= _classificationRetries.Count)
				{
					_classificationRetryCursor = 0;
				}
				int classificationRetryCursor = _classificationRetryCursor;
				NetworkObjectRecord networkObjectRecord = _classificationRetries[classificationRetryCursor];
				num2++;
				if (networkObjectRecord == null || !networkObjectRecord.NeedsLateClassification || (Object)(object)networkObjectRecord.View == (Object)null || networkObjectRecord.NextRetryIndex >= ClassificationRetryDelays.Length || unscaledTime - networkObjectRecord.FirstSeenAt > 2.1f)
				{
					_classificationRetries.RemoveAt(classificationRetryCursor);
					continue;
				}
				if (unscaledTime - networkObjectRecord.FirstSeenAt < ClassificationRetryDelays[networkObjectRecord.NextRetryIndex])
				{
					_classificationRetryCursor++;
					continue;
				}
				num++;
				networkObjectRecord.NextRetryIndex++;
				int key = ((networkObjectRecord.View.ViewID == 0) ? (-((Object)networkObjectRecord.View).GetInstanceID()) : networkObjectRecord.View.ViewID);
				NetworkObjectRecord networkObjectRecord2 = BuildNetworkObjectRecord(networkObjectRecord.View);
				if (SameClassification(networkObjectRecord, networkObjectRecord2))
				{
					networkObjectRecord.NeedsLateClassification = networkObjectRecord2.NeedsLateClassification;
					networkObjectRecord2 = networkObjectRecord;
				}
				else
				{
					RemoveNetworkRecordLabels(networkObjectRecord);
					networkObjectRecord2.FirstSeenAt = networkObjectRecord.FirstSeenAt;
					networkObjectRecord2.NextRetryIndex = networkObjectRecord.NextRetryIndex;
					networkObjectRecord2.LastSeenGeneration = networkObjectRecord.LastSeenGeneration;
					_networkObjects[key] = networkObjectRecord2;
				}
				SyncNetworkObject(networkObjectRecord2);
				if (!networkObjectRecord2.NeedsLateClassification || networkObjectRecord2.NextRetryIndex >= ClassificationRetryDelays.Length)
				{
					_classificationRetries.RemoveAt(classificationRetryCursor);
				}
				else
				{
					_classificationRetries[classificationRetryCursor] = networkObjectRecord2;
					_classificationRetryCursor++;
				}
				if (!((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency >= 0.25))
				{
					continue;
				}
				break;
			}
		}
	}

	private static bool SameClassification(NetworkObjectRecord left, NetworkObjectRecord right)
	{
		if ((Object)(object)left.View != (Object)(object)right.View || (Object)(object)left.Item != (Object)(object)right.Item || left.PreferPlacedItemLabel != right.PreferPlacedItemLabel || left.PlacedTargets.Count != right.PlacedTargets.Count)
		{
			return false;
		}
		for (int i = 0; i < left.PlacedTargets.Count; i++)
		{
			PlacedTargetRecord placedTargetRecord = left.PlacedTargets[i];
			PlacedTargetRecord placedTargetRecord2 = right.PlacedTargets[i];
			if (placedTargetRecord.Key != placedTargetRecord2.Key || placedTargetRecord.FallbackName != placedTargetRecord2.FallbackName || (Object)(object)placedTargetRecord.Target != (Object)(object)placedTargetRecord2.Target || (Object)(object)placedTargetRecord.Definition != (Object)(object)placedTargetRecord2.Definition || (Object)(object)placedTargetRecord.View != (Object)(object)placedTargetRecord2.View || (Object)(object)placedTargetRecord.OwnerView != (Object)(object)placedTargetRecord2.OwnerView || placedTargetRecord.OwnerActorNumber != placedTargetRecord2.OwnerActorNumber || placedTargetRecord.LegacySceneTargetType != placedTargetRecord2.LegacySceneTargetType || (Object)(object)placedTargetRecord.Rope != (Object)(object)placedTargetRecord2.Rope || placedTargetRecord.IsRope != placedTargetRecord2.IsRope || (Object)(object)placedTargetRecord.RopeAnchor != (Object)(object)placedTargetRecord2.RopeAnchor || (Object)(object)placedTargetRecord.PitonHandle != (Object)(object)placedTargetRecord2.PitonHandle || placedTargetRecord.ShowOwner != placedTargetRecord2.ShowOwner || placedTargetRecord.PositionProvider == null != (placedTargetRecord2.PositionProvider == null))
			{
				return false;
			}
		}
		return true;
	}

	private static bool IsBridgeVine(JungleVine vine)
	{
		if ((Object)(object)vine == (Object)null)
		{
			return false;
		}
		if (!((Object)(object)((Component)vine).GetComponentInParent<BreakableBridge>(true) != (Object)null))
		{
			return (Object)(object)((Component)vine).GetComponentInChildren<BreakableBridge>(true) != (Object)null;
		}
		return true;
	}

	private PlacedTargetRecord AddPlacedTarget(NetworkObjectRecord record, string keyPrefix, Component target, PhotonView view, Item definition, string fallbackName, ThingSceneTargetType? legacySceneTargetType, Func<Vector3> positionProvider = null, int ownerActorNumber = 0, bool allowViewOwner = true)
	{
		if ((Object)(object)target == (Object)null || (Object)(object)view == (Object)null)
		{
			return null;
		}
		bool flag = legacySceneTargetType == ThingSceneTargetType.MagicBeanVine;
		if (((!flag & allowViewOwner) && !IsPlayerCreatedView(view)) || (flag && (Object)(object)GetNearestNetworkView(target) != (Object)(object)view))
		{
			return null;
		}
		PlacedTargetRecord placedTargetRecord = new PlacedTargetRecord
		{
			Key = "placed:" + keyPrefix + ":" + view.ViewID,
			FallbackName = fallbackName,
			Target = target,
			Definition = definition,
			View = view,
			OwnerView = (allowViewOwner ? ResolveOwnerView(target, view) : null),
			OwnerActorNumber = ownerActorNumber,
			LegacySceneTargetType = legacySceneTargetType,
			PositionProvider = positionProvider
		};
		if ((placedTargetRecord.OwnerActorNumber <= 0) & allowViewOwner)
		{
			placedTargetRecord.OwnerActorNumber = GetActorNumber(placedTargetRecord.OwnerView);
		}
		placedTargetRecord.ShowOwner = placedTargetRecord.OwnerActorNumber > 0;
		record.PlacedTargets.Add(placedTargetRecord);
		return placedTargetRecord;
	}

	private static T FindComponentInViewHierarchy<T>(PhotonView view) where T : Component
	{
		if ((Object)(object)view == (Object)null)
		{
			return default;
		}
		T componentInParent = ((Component)view).GetComponentInParent<T>(true);
		if (!((Object)(object)componentInParent != (Object)null))
		{
			return ((Component)view).GetComponentInChildren<T>(true);
		}
		return componentInParent;
	}

	private static PhotonView GetNearestNetworkView(Component target)
	{
		if ((Object)(object)target == (Object)null)
		{
			return null;
		}
		PhotonView componentInParent = target.GetComponentInParent<PhotonView>(true);
		if (!((Object)(object)componentInParent != (Object)null))
		{
			return target.GetComponentInChildren<PhotonView>(true);
		}
		return componentInParent;
	}

	private void SyncNetworkObject(NetworkObjectRecord record, bool reportScan = false, PhotonBatchProfiler timing = null)
	{
		record.DesiredLabelKeys.Clear();
		if ((Object)(object)record.Item != (Object)null)
		{
			SyncNetworkItem(record, reportScan, timing);
			timing?.Mark(PhotonStep.Item);
		}
		if (record.PlacedTargets.Count != 0)
		{
			foreach (PlacedTargetRecord placedTarget in record.PlacedTargets)
			{
				SyncPlacedTarget(record, placedTarget, reportScan);
			}
			timing?.Mark(PhotonStep.Placed);
		}
		ReconcileNetworkRecordLabels(record);
	}

	private void SyncNetworkItem(NetworkObjectRecord record, bool reportScan, PhotonBatchProfiler timing)
	{
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Invalid comparison between Unknown and I4
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f0: Invalid comparison between Unknown and I4
		Item item = record.Item;
		bool num = (Object)(object)item == (Object)null || (Object)(object)((Component)item).gameObject == (Object)null || !((Component)item).gameObject.activeInHierarchy || record.PreferPlacedItemLabel || ShouldPreferMobSceneLabel(item);
		timing?.MarkDetail(PhotonDetail.ItemFilter);
		if (num)
		{
			return;
		}
		Item identity = ThingPickupIdentity.Resolve(item);
		timing?.MarkDetail(PhotonDetail.ItemIdentity);
		ScanCoverage.Row row = null;
		if (reportScan && ((int)item.itemState == 0 || (int)item.itemState == 1))
		{
			ThingLocationScope thingLocationScope = (((int)item.itemState == 0) ? ThingLocationScope.Ground : ThingLocationScope.Held);
			if ((_effectiveScopes & thingLocationScope) != 0 && _selectedIds.Count > 0)
			{
				row = _phaseProfiler.Coverage.For((thingLocationScope == ThingLocationScope.Ground) ? "PhotonGround" : "PhotonHeld");
			}
			if (row != null)
			{
				row.Candidates++;
			}
		}
		if (_selectedIds.Contains(identity.itemID))
		{
			if ((_effectiveScopes & ThingLocationScope.Ground) != 0 && (int)item.itemState == 0 && ThingItemTraits.IsReusableGroundItem(item))
			{
				string key = "item:" + ((Object)item).GetInstanceID();
				LabelOutcome outcome = LabelOutcome.Reused;
				if (PrepareNetworkLabel(record, key, item.transform, item, identity, showOwner: false))
				{
					outcome = AddNetworkLabel(record, key, item.transform, () => ThingCatalog.GetDisplayName(identity, _nameLanguage.Value), () => IsSelectedGroundItem(item, identity) && ThingItemTraits.IsReusableGroundItem(item));
				}
				row?.Match(outcome);
			}
			else if ((_effectiveScopes & ThingLocationScope.Held) != 0 && (int)item.itemState == 1 && ShouldShowHeldItem(item))
			{
				string key2 = "held:" + ((Object)item).GetInstanceID();
				LabelOutcome outcome2 = LabelOutcome.Reused;
				if (PrepareNetworkLabel(record, key2, item.transform, item, identity, showOwner: false))
				{
					outcome2 = AddNetworkLabel(record, key2, item.transform, () => ThingCatalog.GetDisplayName(identity, _nameLanguage.Value), () =>
					{
						//IL_0014: Unknown result type (might be due to invalid IL or missing references)
						//IL_001a: Invalid comparison between Unknown and I4
						return (Object)(object)item != (Object)null && (int)item.itemState == 1 && ShouldShowHeldItem(item) && (_effectiveScopes & ThingLocationScope.Held) != 0 && _selectedIds.Contains(identity.itemID);
					});
				}
				row?.Match(outcome2);
			}
		}
		timing?.MarkDetail(PhotonDetail.ItemLabel);
		Item val = item;
		Backpack val2 = (Backpack)(object)((val is Backpack) ? val : null);
		if (!((Object)(object)val2 == (Object)null))
		{
			timing?.Mark(PhotonStep.Item);
			SyncBackpackSlots(record, val2, reportScan, timing);
			timing?.Mark(PhotonStep.Backpack);
		}
	}

	private void SyncBackpackSlots(NetworkObjectRecord record, Backpack backpack, bool reportScan, PhotonBatchProfiler timing)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		if ((_effectiveScopes & ThingLocationScope.Backpack) == 0 || (int)((Item)backpack).itemState != 0 || !TryGetBackpackData(((Item)backpack).data, out var backpackData))
		{
			timing?.MarkDetail(PhotonDetail.BackpackData);
			return;
		}
		timing?.MarkDetail(PhotonDetail.BackpackData);
		ScanCoverage.Row row = ((reportScan && _selectedIds.Count > 0) ? _phaseProfiler.Coverage.For("PhotonBackpack") : null);
		ItemSlot[] itemSlots = backpackData.itemSlots;
		foreach (ItemSlot slot in itemSlots)
		{
			if (row != null)
			{
				row.Candidates++;
			}
			if (slot == null || slot.IsEmpty() || (Object)(object)slot.prefab == (Object)null || !_selectedIds.Contains(ThingPickupIdentity.Resolve(slot.prefab).itemID))
			{
				continue;
			}
			Item contentPrefab = slot.prefab;
			string key = "backpack:" + ((Object)backpack).GetInstanceID() + ":" + slot.itemSlotID;
			if (!PrepareNetworkLabel(record, key, ((Item)backpack).transform, slot, contentPrefab, showOwner: false))
			{
				row?.Match(LabelOutcome.Reused);
				continue;
			}
			LabelOutcome outcome = AddNetworkLabel(record, key, ((Item)backpack).transform, () => ThingCatalog.GetDisplayName(contentPrefab, _nameLanguage.Value) + "\n" + ThingCatalog.GetContainerSuffix(_nameLanguage.Value), () =>
			{
				//IL_001e: Unknown result type (might be due to invalid IL or missing references)
				return (Object)(object)backpack != (Object)null && (int)((Item)backpack).itemState == 0 && (_effectiveScopes & ThingLocationScope.Backpack) != 0 && !slot.IsEmpty() && (Object)(object)slot.prefab == (Object)(object)contentPrefab && _selectedIds.Contains(ThingPickupIdentity.Resolve(contentPrefab).itemID);
			});
			row?.Match(outcome);
		}
		timing?.MarkDetail(PhotonDetail.BackpackSlots);
	}

	private bool PrepareNetworkLabel(NetworkObjectRecord record, string key, Transform target, object source, Item definition, bool showOwner)
	{
		record.DesiredLabelKeys.Add(key);
		record.LabelKeys.Add(key);
		if (record.LabelBindings.TryGetValue(key, out var value) && (Object)(object)value.Target == (Object)(object)target && value.Source == source && (Object)(object)value.Definition == (Object)(object)definition && value.ShowOwner == showOwner)
		{
			return !_labels.ContainsKey(key);
		}
		RemoveLabel(key);
		record.LabelBindings[key] = new NetworkLabelBinding
		{
			Target = target,
			Source = source,
			Definition = definition,
			ShowOwner = showOwner
		};
		return true;
	}

	private LabelOutcome AddNetworkLabel(NetworkObjectRecord record, string key, Transform target, Func<string> titleProvider, Func<bool> additionalValidity = null)
	{
		record.DesiredLabelKeys.Add(key);
		record.LabelKeys.Add(key);
		return AddLabel(key, target, titleProvider, () => (Object)(object)target != (Object)null && (Object)(object)((Component)target).gameObject != (Object)null && ((Component)target).gameObject.activeInHierarchy && (additionalValidity == null || additionalValidity()));
	}

	private void SyncPlacedTarget(NetworkObjectRecord record, PlacedTargetRecord placed, bool reportScan)
	{
		ScanCoverage.Row row = ((reportScan && (_photonCoverageMask & 8) != 0) ? _phaseProfiler.Coverage.For("PhotonPlaced") : null);
		if (row != null)
		{
			row.Candidates++;
		}
		RefreshPlacedRecordState(placed);
		if (!IsPlacedRecordValid(placed) || !IsPlacedRecordSelected(placed))
		{
			return;
		}
		if (!PrepareNetworkLabel(record, placed.Key, placed.Target.transform, placed, placed.Definition, placed.ShowOwner))
		{
			row?.Match(LabelOutcome.Reused);
			return;
		}
		Func<bool> isValid = () => (Object)(object)placed.Target != (Object)null && (Object)(object)placed.Target.gameObject != (Object)null && placed.Target.gameObject.activeInHierarchy && (Object)(object)placed.View != (Object)null && (Object)(object)((Component)placed.View).gameObject != (Object)null && ((Component)placed.View).gameObject.activeInHierarchy;
		Func<string> titleProvider = () => GetPlacedItemName(placed.Definition, placed.FallbackName);
		LabelOutcome outcome = ((!placed.ShowOwner) ? AddLabel(placed.Key, placed.Target.transform, titleProvider, isValid, placed.PositionProvider) : AddLabel(placed.Key, placed.Target.transform, titleProvider, isValid, placed.PositionProvider, () => GetOwnerName(placed.OwnerActorNumber, placed.OwnerView)));
		row?.Match(outcome);
	}

	private void RefreshPlacedRecordState(PlacedTargetRecord placed)
	{
		if (placed != null && !((Object)(object)placed.Rope == (Object)null))
		{
			RopeAnchor attachedRopeAnchor = GetAttachedRopeAnchor(placed.Rope);
			if ((Object)(object)attachedRopeAnchor == (Object)null || (Object)(object)attachedRopeAnchor.anchorPoint == (Object)null)
			{
				placed.RopeAnchor = attachedRopeAnchor;
			}
			else if (!((Object)(object)placed.RopeAnchor == (Object)(object)attachedRopeAnchor))
			{
				placed.RopeAnchor = attachedRopeAnchor;
				placed.Target = (Component)(object)attachedRopeAnchor;
			}
		}
	}

	private bool IsPlacedRecordSelected(PlacedTargetRecord placed)
	{
		if (_labelPlacedFromItemSelection && (Object)(object)placed.Definition != (Object)null && _selectedIds.Contains(placed.Definition.itemID))
		{
			return true;
		}
		if (placed.LegacySceneTargetType.HasValue)
		{
			return _selectedSceneTargetTypes.Contains(placed.LegacySceneTargetType.Value);
		}
		return false;
	}

	private bool IsPlacedRecordValid(PlacedTargetRecord placed)
	{
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Invalid comparison between Unknown and I4
		if (placed == null || (Object)(object)placed.Target == (Object)null || (Object)(object)placed.Target.gameObject == (Object)null || !placed.Target.gameObject.activeInHierarchy || (Object)(object)placed.View == (Object)null || (Object)(object)((Component)placed.View).gameObject == (Object)null || !((Component)placed.View).gameObject.activeInHierarchy)
		{
			return false;
		}
		if (placed.IsRope)
		{
			if ((Object)(object)placed.Rope != (Object)null && (Object)(object)placed.RopeAnchor != (Object)null && (Object)(object)placed.RopeAnchor.anchorPoint != (Object)null && (int)placed.Rope.attachmenState == 2 && (Object)(object)GetAttachedRopeAnchor(placed.Rope) == (Object)(object)placed.RopeAnchor)
			{
				return !IsExcludedRope(placed.Rope, placed.RopeAnchor);
			}
			return false;
		}
		if (!((Object)(object)placed.PitonHandle == (Object)null))
		{
			return IsPitonActive(placed.PitonHandle);
		}
		return true;
	}

	private void ReconcileNetworkRecordLabels(NetworkObjectRecord record)
	{
		_labelKeyRemovalBuffer.Clear();
		foreach (string labelKey in record.LabelKeys)
		{
			if (!record.DesiredLabelKeys.Contains(labelKey))
			{
				_labelKeyRemovalBuffer.Add(labelKey);
			}
		}
		foreach (string item in _labelKeyRemovalBuffer)
		{
			RemoveLabel(item);
			record.LabelKeys.Remove(item);
			record.LabelBindings.Remove(item);
		}
	}

	private void CleanupNetworkObjectsIfDue()
	{
		if (Time.unscaledTime < _nextNetworkCleanup)
		{
			return;
		}
		using (_phaseProfiler.Measure(3))
		{
			_nextNetworkCleanup = Time.unscaledTime + 5f;
			_networkRecordRemovalBuffer.Clear();
			foreach (KeyValuePair<int, NetworkObjectRecord> networkObject in _networkObjects)
			{
				NetworkObjectRecord value = networkObject.Value;
				if (value == null || value.LastSeenGeneration != _photonDiscoveryGeneration || (Object)(object)value.View == (Object)null || (Object)(object)((Component)value.View).gameObject == (Object)null)
				{
					_networkRecordRemovalBuffer.Add(networkObject.Key);
				}
			}
			foreach (int item in _networkRecordRemovalBuffer)
			{
				if (_networkObjects.TryGetValue(item, out var value2))
				{
					RemoveNetworkRecordLabels(value2);
					RemoveClassificationRetry(value2);
				}
				_networkObjects.Remove(item);
			}
		}
	}

	private void RemoveClassificationRetry(NetworkObjectRecord record)
	{
		for (int num = _classificationRetries.Count - 1; num >= 0; num--)
		{
			if (_classificationRetries[num] == record)
			{
				_classificationRetries.RemoveAt(num);
				if (_classificationRetryCursor > num)
				{
					_classificationRetryCursor--;
				}
			}
		}
	}

	private void RemoveNetworkRecordLabels(NetworkObjectRecord record)
	{
		if (record == null)
		{
			return;
		}
		foreach (string labelKey in record.LabelKeys)
		{
			RemoveLabel(labelKey);
		}
		record.LabelKeys.Clear();
		record.DesiredLabelKeys.Clear();
		record.LabelBindings.Clear();
	}

	private void ClearDiscoveryCaches()
	{
		CancelPickupPass();
		_scenePickups.Clear();
		_visitedStatues.Clear();
		_statueParents.Clear();
		ResetHazardIndex();
		OnCondorSceneChange();
		ResetSpikeIndex();
		EndPhotonCoverage(interrupted: true);
		_photonDiscoveryActive = false;
		_networkObjects.Clear();
		_classificationRetries.Clear();
		_classificationRetryCursor = 0;
		_thrownItemEvidence.Clear();
		_peakSequences.Clear();
		_sceneDiscoveryStep = 21;
		_nextNetworkDiscovery = 0f;
		_lastPhotonViewCount = -1;
		_nextNetworkCleanup = 0f;
		_nextSceneDiscovery = 0f;
	}

	private void CancelHazardPass()
	{
		if (_hazardPassActive)
		{
			for (int i = 0; i < HazardTypes.Length; i++)
			{
				if ((_hazardMask & (1 << i)) != 0)
				{
					_phaseProfiler.Coverage.For(ScanCoverage.Name(HazardTypes[i]))?.Interrupt();
				}
			}
		}
		_hazardPassActive = false;
		_hazardSourcesDone = false;
		ClearSporePass();
		_hazards.RestartPass();
	}

	private void ResetHazardIndex()
	{
		CancelHazardPass();
		_hazards.Clear();
	}

	private void RefreshRunSettingHazards()
	{
		int num = 0;
		for (int i = 0; i < HazardTypes.Length; i++)
		{
			if (_selectedSceneTargetTypes.Contains(HazardTypes[i]))
			{
				num |= 1 << i;
			}
		}
		if (_hazardPassActive && num != _hazardMask)
		{
			CancelHazardPass();
		}
		if (!_hazardPassActive)
		{
			_hazardMask = num;
			for (int j = 0; j < HazardTypes.Length; j++)
			{
				ScanCoverage.Row row = _phaseProfiler.Coverage.For(ScanCoverage.Name(HazardTypes[j]));
				if (row != null)
				{
					if ((num & (1 << j)) != 0)
					{
						row.Begin();
					}
					else
					{
						row.Skipped++;
					}
				}
			}
			if (num == 0)
			{
				return;
			}
			_hazardPassActive = true;
			bool flag = _liveHazards != _hazards;
			if (!_hazards.Seeded | flag)
			{
				if (flag)
				{
					_hazards.Clear();
				}
				ScanCoverage.Row row2 = _phaseProfiler.Coverage.For("RunSettingSources");
				using (_phaseProfiler.Measure(26))
				{
					DisableBasedOnRunSettings[] array = Object.FindObjectsByType<DisableBasedOnRunSettings>((FindObjectsInactive)1, (FindObjectsSortMode)0);
					_hazards.Seed(array);
					if (row2 != null)
					{
						row2.Queries++;
						row2.Candidates += array.Length;
						if (flag)
						{
							row2.Fallback++;
						}
						else
						{
							row2.Initial++;
						}
					}
					return;
				}
			}
		}
		if (!_hazardSourcesDone)
		{
			if (_visitHazard == null)
			{
				_visitHazard = VisitRunSettingHazard;
			}
			if (!_hazards.VisitBatch(_visitHazard, 128, 0.75))
			{
				return;
			}
			_hazardSourcesDone = true;
			if (_sporeRoots.Count > 0)
			{
				return;
			}
		}
		if (_sporeRoots.Count > 0 && !VisitSporeBatch())
		{
			return;
		}
		ClearSporePass();
		_hazardSourcesDone = false;
		_hazardPassActive = false;
		for (int k = 0; k < HazardTypes.Length; k++)
		{
			if ((num & (1 << k)) != 0)
			{
				_phaseProfiler.Coverage.For(ScanCoverage.Name(HazardTypes[k]))?.End();
			}
		}
	}

	private void VisitRunSettingHazard(DisableBasedOnRunSettings target)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Invalid comparison between Unknown and I4
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Invalid comparison between Unknown and I4
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Invalid comparison between Unknown and I4
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Invalid comparison between Unknown and I4
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Invalid comparison between Unknown and I4
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Invalid comparison between Unknown and I4
		SETTINGTYPE disableIfSettingDisabled = target.disableIfSettingDisabled;
		ThingSceneTargetType thingSceneTargetType;
		if ((int)disableIfSettingDisabled <= 1200)
		{
			if ((int)disableIfSettingDisabled != 1100)
			{
				if ((int)disableIfSettingDisabled != 1200)
				{
					return;
				}
				thingSceneTargetType = ThingSceneTargetType.ExplodingMushroom;
			}
			else
			{
				thingSceneTargetType = ThingSceneTargetType.Urch;
			}
		}
		else
		{
			if ((int)disableIfSettingDisabled == 1700)
			{
				if (_selectedSceneTargetTypes.Contains(ThingSceneTargetType.SporeCloud))
				{
					_sporeRoots.Add(target);
				}
				return;
			}
			if ((int)disableIfSettingDisabled != 2000)
			{
				if ((int)disableIfSettingDisabled != 3900)
				{
					return;
				}
				thingSceneTargetType = ThingSceneTargetType.TrapChest;
			}
			else
			{
				thingSceneTargetType = ThingSceneTargetType.Geyser;
			}
		}
		if (_selectedSceneTargetTypes.Contains(thingSceneTargetType))
		{
			RefreshRunSettingHazardLabel(target, thingSceneTargetType);
		}
	}

	private void RefreshRunSettingHazardLabel(DisableBasedOnRunSettings target, ThingSceneTargetType type)
	{
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		ScanCoverage.Row row = _phaseProfiler.Coverage.For(ScanCoverage.Name(type));
		if (row != null)
		{
			row.Candidates++;
		}
		Vector3? position = null;
		switch (type)
		{
		case ThingSceneTargetType.Urch:
			if (!HasObjectNameInHierarchy((Component)(object)target, "Urch"))
			{
				return;
			}
			break;
		case ThingSceneTargetType.ExplodingMushroom:
			if (!HasObjectNameInHierarchy((Component)(object)target, "Forest_SporeFungus", "Jungle_SporeMushroom", "Jungle_SporeMushroomExplo"))
			{
				return;
			}
			break;
		case ThingSceneTargetType.Geyser:
			if (!HasObjectNameInHierarchy((Component)(object)target, "Geyser") || HasObjectNameInHierarchy((Component)(object)target, "Eruption") || !HasComponentInHierarchy<TriggerEvent>((Component)(object)target) || !HasComponentInHierarchy<TimeEvent>((Component)(object)target) || !HasComponentInHierarchy<MultipleGroundPoints>((Component)(object)target))
			{
				return;
			}
			position = GetMultipleGroundPointsPosition((Component)(object)target);
			break;
		case ThingSceneTargetType.TrapChest:
			if (HasObjectNameInHierarchy((Component)(object)target, "LuggageTrick") && HasComponentInHierarchy<Luggage>((Component)(object)target) && HasComponentInHierarchy<TrickLuggage>((Component)(object)target) && HasComponentInHierarchy<SpineCheck>((Component)(object)target))
			{
				Luggage luggage = ((Component)target).GetComponentInParent<Luggage>(true) ?? ((Component)target).GetComponentInChildren<Luggage>(true);
				LabelOutcome? labelOutcome = RefreshLuggageLabel(luggage);
				if (labelOutcome.HasValue)
				{
					row?.Match(labelOutcome.Value);
				}
			}
			return;
		}
		LabelOutcome outcome = AddSceneLabel(type, (Component)(object)target, () => ThingCatalog.GetSceneTargetDisplayName(type, _nameLanguage.Value), () => (Object)(object)target != (Object)null && ((Component)target).gameObject.activeInHierarchy && _selectedSceneTargetTypes.Contains(type), position.HasValue ? ((Func<Vector3>)(() =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return position.Value;
		})) : null);
		row?.Match(outcome);
	}

	private LabelOutcome? RefreshLuggageLabel(Luggage luggage)
	{
		if ((Object)(object)luggage == (Object)null || !((Component)luggage).gameObject.activeInHierarchy)
		{
			return null;
		}
		TrickLuggage componentInChildren;
		ThingLuggageType luggageType;
		if (_selectedSceneTargetTypes.Contains(ThingSceneTargetType.TrapChest))
		{
			componentInChildren = ((Component)luggage).GetComponentInChildren<TrickLuggage>(true);
			if ((Object)(object)componentInChildren == (Object)null && _selectedLuggageTypes.Count == 0)
			{
				return null;
			}
			luggageType = ThingCatalog.GetLuggageType(luggage);
			if ((Object)(object)componentInChildren == (Object)null && !_selectedLuggageTypes.Contains(luggageType))
			{
				return null;
			}
		}
		else
		{
			luggageType = ThingCatalog.GetLuggageType(luggage);
			if (!_selectedLuggageTypes.Contains(luggageType))
			{
				return null;
			}
			componentInChildren = ((Component)luggage).GetComponentInChildren<TrickLuggage>(true);
		}
		if (luggage.IsOpen && !IsTrapActive(componentInChildren))
		{
			return null;
		}
		return AddLuggageLabel(luggage, luggageType, componentInChildren);
	}

	private LabelOutcome AddLuggageLabel(Luggage luggage, ThingLuggageType type, TrickLuggage trap)
	{
		string key = "luggage:" + ((Object)luggage).GetInstanceID();
		return AddLabel(key, ((Component)luggage).transform, () =>
		{
			string text = (((Object)(object)trap != (Object)null) ? ThingCatalog.GetSceneTargetDisplayName(ThingSceneTargetType.TrapChest, _nameLanguage.Value) : (ThingCatalog.IsOrdinaryLuggageType(type) ? ThingCatalog.GetOrdinaryLuggageName(_nameLanguage.Value) : ThingCatalog.GetLuggageDisplayName(type, _nameLanguage.Value)));
			if ((Object)(object)trap != (Object)null && luggage.IsOpen && IsTrapActive(trap))
			{
				text = text + "\n" + ThingCatalog.GetActiveTrapSuffix(_nameLanguage.Value);
			}
			return text;
		}, IsValid, () =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return luggage.Center();
		});
		bool IsValid()
		{
			if ((Object)(object)luggage != (Object)null && ((Component)luggage).gameObject.activeInHierarchy && (_selectedLuggageTypes.Contains(type) || ((Object)(object)trap != (Object)null && _selectedSceneTargetTypes.Contains(ThingSceneTargetType.TrapChest))))
			{
				if (luggage.IsOpen)
				{
					return IsTrapActive(trap);
				}
				return true;
			}
			return false;
		}
	}

	private static bool IsTrapActive(TrickLuggage trap)
	{
		if ((Object)(object)trap != (Object)null && ((Behaviour)trap).isActiveAndEnabled && (Object)(object)trap.statusField != (Object)null)
		{
			return ((Behaviour)trap.statusField).isActiveAndEnabled;
		}
		return false;
	}

	private void RefreshNapberryPlants()
	{
		bool flag = (_effectiveScopes & ThingLocationScope.Ground) != 0 && _selectedSceneTargetTypes.Contains(ThingSceneTargetType.NapberryHypnoOrb);
		ScanCoverage.Row row = _phaseProfiler.Coverage.Begin("NapberryPlant", flag);
		if (!flag)
		{
			return;
		}
		OrbThatMakesYouSleepy[] array = Object.FindObjectsByType<OrbThatMakesYouSleepy>((FindObjectsSortMode)0);
		if (row != null)
		{
			row.Queries++;
			row.Candidates += array.Length;
		}
		OrbThatMakesYouSleepy[] array2 = array;
		foreach (OrbThatMakesYouSleepy val in array2)
		{
			FakeItem val2 = (((Object)(object)val == (Object)null) ? null : val.fakeBerry);
			if (IsSelectedNapberryPlant(val, val2))
			{
				OrbThatMakesYouSleepy capturedPlant = val;
				FakeItem capturedFruit = val2;
				LabelOutcome outcome = AddLabel("plant:" + ((Object)capturedFruit).GetInstanceID(), ((Component)capturedFruit).transform, () => ThingCatalog.GetDisplayName(ThingPickupIdentity.Resolve(capturedFruit), _nameLanguage.Value), () => IsSelectedNapberryPlant(capturedPlant, capturedFruit));
				row?.Match(outcome);
			}
		}
		row?.End();
	}

	private bool IsSelectedNapberryPlant(OrbThatMakesYouSleepy plant, FakeItem fruit)
	{
		if ((Object)(object)plant != (Object)null && ((Component)plant).gameObject.activeInHierarchy && (Object)(object)plant.fakeBerry == (Object)(object)fruit && ThingNapberry.IsAvailable(fruit) && (_effectiveScopes & ThingLocationScope.Ground) != 0)
		{
			return _selectedSceneTargetTypes.Contains(ThingSceneTargetType.NapberryHypnoOrb);
		}
		return false;
	}

	private void BuildPlacedSourceIndexes()
	{
		_placedSourcesByPrefabName.Clear();
		_throwableSourcesByItemId.Clear();
		foreach (Item value in _itemDefinitionsByPrefabName.Values)
		{
			if ((Object)(object)value == (Object)null || (Object)(object)((Component)value).gameObject == (Object)null)
			{
				continue;
			}
			VineShooter[] componentsInChildren = ((Component)value).GetComponentsInChildren<VineShooter>(true);
			foreach (VineShooter val in componentsInChildren)
			{
				AddPlacedSource(value, val.vinePrefab, PlacedSourceKind.ChainLauncher, throwable: false);
			}
			RopeShooter[] componentsInChildren2 = ((Component)value).GetComponentsInChildren<RopeShooter>(true);
			foreach (RopeShooter val2 in componentsInChildren2)
			{
				AddPlacedSource(value, val2.ropeAnchorWithRopePref, PlacedSourceKind.Rope, throwable: false);
			}
			RopeTier[] componentsInChildren3 = ((Component)value).GetComponentsInChildren<RopeTier>(true);
			foreach (RopeTier val3 in componentsInChildren3)
			{
				AddPlacedSource(value, val3.anchorPrefab, PlacedSourceKind.Rope, throwable: false);
			}
			ShelfShroom[] componentsInChildren4 = ((Component)value).GetComponentsInChildren<ShelfShroom>(true);
			for (int i = 0; i < componentsInChildren4.Length; i++)
			{
				GameObject instantiateOnBreak = componentsInChildren4[i].instantiateOnBreak;
				PlacedSourceKind kind = (((Object)(object)instantiateOnBreak != (Object)null && ((Object)(object)instantiateOnBreak.GetComponentInChildren<MushroomBounceBadgeTracker>(true) != (Object)null || NormalizeObjectName(((Object)instantiateOnBreak).name).IndexOf("Bounce", StringComparison.OrdinalIgnoreCase) >= 0)) ? PlacedSourceKind.BounceShroom : PlacedSourceKind.ShelfShroom);
				AddPlacedSource(value, instantiateOnBreak, kind, throwable: true);
			}
			CloudFungus[] componentsInChildren5 = ((Component)value).GetComponentsInChildren<CloudFungus>(true);
			foreach (CloudFungus val4 in componentsInChildren5)
			{
				AddPlacedSource(value, val4.instantiateOnBreak, PlacedSourceKind.CloudFungus, throwable: true);
			}
			ClimbingSpikeComponent[] componentsInChildren6 = ((Component)value).GetComponentsInChildren<ClimbingSpikeComponent>(true);
			foreach (ClimbingSpikeComponent val5 in componentsInChildren6)
			{
				AddPlacedSource(value, val5.hammeredVersionPrefab, PlacedSourceKind.Piton, throwable: false);
			}
			Constructable[] componentsInChildren7 = ((Component)value).GetComponentsInChildren<Constructable>(true);
			for (int i = 0; i < componentsInChildren7.Length; i++)
			{
				GameObject constructedPrefab = componentsInChildren7[i].constructedPrefab;
				if ((Object)(object)constructedPrefab != (Object)null && (Object)(object)constructedPrefab.GetComponentInChildren<CheckpointFlag>(true) != (Object)null)
				{
					AddPlacedSource(value, constructedPrefab, PlacedSourceKind.CheckpointFlag, throwable: false);
				}
				if ((Object)(object)constructedPrefab != (Object)null && (Object)(object)constructedPrefab.GetComponentInChildren<ScoutCannon>(true) != (Object)null)
				{
					AddPlacedSource(value, constructedPrefab, PlacedSourceKind.ScoutCannon, throwable: false);
				}
			}
		}
	}

	private void AddPlacedSource(Item item, GameObject spawnedPrefab, PlacedSourceKind kind, bool throwable)
	{
		if ((Object)(object)item == (Object)null || (Object)(object)spawnedPrefab == (Object)null)
		{
			return;
		}
		string text = NormalizeObjectName(((Object)spawnedPrefab).name);
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		if (!_placedSourcesByPrefabName.TryGetValue(text, out var value))
		{
			value = new List<PlacedPrefabSource>();
			_placedSourcesByPrefabName.Add(text, value);
		}
		foreach (PlacedPrefabSource item3 in value)
		{
			if (item3.Kind == kind && (Object)(object)item3.SourceItem != (Object)null && item3.SourceItem.itemID == item.itemID)
			{
				return;
			}
		}
		PlacedPrefabSource item2 = new PlacedPrefabSource
		{
			Kind = kind,
			SourceItem = item,
			SpawnPrefabName = text
		};
		value.Add(item2);
		if (throwable)
		{
			if (!_throwableSourcesByItemId.TryGetValue(item.itemID, out var value2))
			{
				value2 = new List<PlacedPrefabSource>();
				_throwableSourcesByItemId.Add(item.itemID, value2);
			}
			value2.Add(item2);
		}
	}

	private bool TryGetPlacedSource(PhotonView view, PlacedSourceKind kind, out PlacedPrefabSource source, out Transform sourceRoot)
	{
		source = null;
		sourceRoot = null;
		if ((Object)(object)view == (Object)null || (Object)(object)((Component)view).gameObject == (Object)null)
		{
			return false;
		}
		Transform val = ((Component)view).transform;
		int num = 0;
		while ((Object)(object)val != (Object)null && num < 5)
		{
			if (TryGetPlacedSource(val, kind, out source))
			{
				sourceRoot = val;
				return true;
			}
			PhotonView val2 = (((Object)(object)val.parent == (Object)null) ? null : ((Component)val.parent).GetComponent<PhotonView>());
			if ((Object)(object)val2 != (Object)null && (Object)(object)val2 != (Object)(object)view)
			{
				break;
			}
			num++;
			val = val.parent;
		}
		Transform[] componentsInChildren = ((Component)view).GetComponentsInChildren<Transform>(true);
		foreach (Transform val3 in componentsInChildren)
		{
			if (TryGetPlacedSource(val3, kind, out source))
			{
				sourceRoot = val3;
				return true;
			}
		}
		return false;
	}

	private bool TryGetPlacedSource(Transform target, PlacedSourceKind kind, out PlacedPrefabSource source)
	{
		source = null;
		if ((Object)(object)target == (Object)null || (Object)(object)((Component)target).gameObject == (Object)null)
		{
			return false;
		}
		if (!_placedSourcesByPrefabName.TryGetValue(NormalizeObjectName(((Object)((Component)target).gameObject).name), out var value))
		{
			return false;
		}
		foreach (PlacedPrefabSource item in value)
		{
			if (item.Kind == kind)
			{
				source = item;
				return true;
			}
		}
		return false;
	}

	private static int GetActorNumber(PhotonView view)
	{
		if (!IsPlayerCreatedView(view))
		{
			return 0;
		}
		if (view.CreatorActorNr <= 0)
		{
			return view.Owner.ActorNumber;
		}
		return view.CreatorActorNr;
	}

	private static PhotonView GetDirectPlayerView(Component target)
	{
		if ((Object)(object)target == (Object)null)
		{
			return null;
		}
		PhotonView component = target.GetComponent<PhotonView>();
		if (!IsPlayerCreatedView(component))
		{
			return null;
		}
		return component;
	}

	private static PhotonView ResolveOwnerView(Component target, PhotonView sourceView)
	{
		PhotonView directPlayerView = GetDirectPlayerView(target);
		if ((Object)(object)directPlayerView != (Object)null)
		{
			return directPlayerView;
		}
		if (IsPlayerCreatedView(sourceView))
		{
			return sourceView;
		}
		return null;
	}

	private void SubscribeToItemThrown()
	{
		GlobalEvents.OnItemThrown = (Action<Item>)Delegate.Remove(GlobalEvents.OnItemThrown, new Action<Item>(OnItemThrown));
		GlobalEvents.OnItemThrown = (Action<Item>)Delegate.Combine(GlobalEvents.OnItemThrown, new Action<Item>(OnItemThrown));
	}

	private void UnsubscribeFromItemThrown()
	{
		GlobalEvents.OnItemThrown = (Action<Item>)Delegate.Remove(GlobalEvents.OnItemThrown, new Action<Item>(OnItemThrown));
	}

	private IEnumerator RefreshSceneEventSubscriptions()
	{
		yield return null;
		SubscribeToItemThrown();
		_peakSequences.Clear();
		_peakSequences.AddRange(Object.FindObjectsByType<PeakSequence>((FindObjectsSortMode)0));
	}

	private void OnItemThrown(Item item)
	{
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)item == (Object)null || (Object)(object)((Component)item).gameObject == (Object)null || (_throwableSourcesByItemId.Count == 0 && !TryLoadCatalog()) || !_throwableSourcesByItemId.TryGetValue(item.itemID, out var value) || value.Count == 0)
		{
			return;
		}
		object target;
		if (!(ItemLastThrownCharacterField == null))
		{
			object value2 = ItemLastThrownCharacterField.GetValue(item);
			target = ((value2 is Character) ? value2 : null);
		}
		else
		{
			target = null;
		}
		int actorNumber = GetActorNumber(ResolveOwnerView((Component)target, null));
		if (actorNumber <= 0)
		{
			return;
		}
		CleanupThrownItemEvidence();
		foreach (PlacedPrefabSource item2 in value)
		{
			_thrownItemEvidence.Add(new ThrownItemEvidence
			{
				Kind = item2.Kind,
				ItemId = item.itemID,
				SpawnPrefabName = item2.SpawnPrefabName,
				ActorNumber = actorNumber,
				Position = item.transform.position,
				ThrownAt = Time.unscaledTime,
				SceneGeneration = _sceneGeneration
			});
		}
		if (_thrownItemEvidence.Count > 64)
		{
			_thrownItemEvidence.RemoveRange(0, _thrownItemEvidence.Count - 64);
		}
	}

	private int MatchThrownOwner(PlacedPrefabSource source, Vector3 spawnedPosition)
	{
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		if (source == null)
		{
			return 0;
		}
		CleanupThrownItemEvidence();
		ThrownItemEvidence thrownItemEvidence = null;
		int num = 0;
		foreach (ThrownItemEvidence item in _thrownItemEvidence)
		{
			float num2 = Time.unscaledTime - item.ThrownAt;
			if (!item.Matched && item.SceneGeneration == _sceneGeneration && !(num2 < 0f) && !(num2 > 2f) && item.Kind == source.Kind && item.ItemId == source.SourceItem.itemID && string.Equals(item.SpawnPrefabName, source.SpawnPrefabName, StringComparison.OrdinalIgnoreCase) && !(Vector3.Distance(item.Position, spawnedPosition) > 12f))
			{
				thrownItemEvidence = item;
				num++;
				if (num > 1)
				{
					return 0;
				}
			}
		}
		if (thrownItemEvidence == null)
		{
			return 0;
		}
		thrownItemEvidence.Matched = true;
		return thrownItemEvidence.ActorNumber;
	}

	private void CleanupThrownItemEvidence()
	{
		float unscaledTime = Time.unscaledTime;
		for (int num = _thrownItemEvidence.Count - 1; num >= 0; num--)
		{
			ThrownItemEvidence thrownItemEvidence = _thrownItemEvidence[num];
			if (thrownItemEvidence == null || thrownItemEvidence.SceneGeneration != _sceneGeneration || unscaledTime - thrownItemEvidence.ThrownAt > 2.5f)
			{
				_thrownItemEvidence.RemoveAt(num);
			}
		}
	}

	private bool IsExcludedRope(Rope rope, RopeAnchor anchor)
	{
		if ((Object)(object)rope == (Object)null || rope.isHelicopterRope || HasComponentInParentsOrChildren<TempleEntranceRope>((Component)(object)rope) || HasComponentInParentsOrChildren<BreakableRopeAnchor>((Component)(object)rope) || HasComponentInParentsOrChildren<TempleEntranceRope>((Component)(object)anchor) || HasComponentInParentsOrChildren<BreakableRopeAnchor>((Component)(object)anchor))
		{
			return true;
		}
		foreach (PeakSequence peakSequence in _peakSequences)
		{
			if ((Object)(object)peakSequence != (Object)null && ((Object)(object)peakSequence.ropeInstance == (Object)(object)rope || ((Object)(object)peakSequence.ropeAnchorInstance != (Object)null && (Object)(object)peakSequence.ropeAnchorInstance.anchor == (Object)(object)anchor)))
			{
				return true;
			}
		}
		return false;
	}

	private static bool HasComponentInParentsOrChildren<T>(Component target) where T : Component
	{
		if ((Object)(object)target != (Object)null)
		{
			if (!((Object)(object)target.GetComponentInParent<T>(true) != (Object)null))
			{
				return (Object)(object)target.GetComponentInChildren<T>(true) != (Object)null;
			}
			return true;
		}
		return false;
	}

	private bool IsSelectedGroundItem(Item carrier, Item identity)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)carrier != (Object)null && (Object)(object)identity != (Object)null && ((Component)carrier).gameObject.activeInHierarchy && (int)carrier.itemState == 0 && (_effectiveScopes & ThingLocationScope.Ground) != 0)
		{
			return _selectedIds.Contains(identity.itemID);
		}
		return false;
	}

	private void IndexRootPlantIds()
	{
		_rootPlantIds.Clear();
		foreach (ThingTargetDefinition item in _catalog)
		{
			if (ThingPickupIdentity.IsRootPlant(item.Prefab))
			{
				_rootPlantIds.UnionWith(item.ItemIds);
			}
		}
	}

	private bool ShouldScanRootPlants()
	{
		if ((_effectiveScopes & ThingLocationScope.Ground) != 0)
		{
			return _rootPlantIds.Overlaps(_selectedIds);
		}
		return false;
	}

	private void RefreshRootPlantItems()
	{
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		bool flag = ShouldScanRootPlants();
		ScanCoverage.Row row = _phaseProfiler.Coverage.Begin("RootItem", flag);
		if (!flag)
		{
			return;
		}
		foreach (Item aLL_ITEM in Item.ALL_ITEMS)
		{
			if (row != null)
			{
				row.Candidates++;
			}
			Item identity = ThingPickupIdentity.Resolve(aLL_ITEM);
			if (!ThingPickupIdentity.IsRootPlant(identity) || !IsSelectedGroundItem(aLL_ITEM, identity))
			{
				continue;
			}
			Scene scene = ((Component)aLL_ITEM).gameObject.scene;
			if (scene.IsValid())
			{
				Item captured = aLL_ITEM;
				LabelOutcome outcome = AddLabel("item:" + ((Object)captured).GetInstanceID(), captured.transform, () => ThingCatalog.GetDisplayName(identity, _nameLanguage.Value), () => IsSelectedGroundItem(captured, identity));
				row?.Match(outcome);
			}
		}
		row?.End();
	}

	private bool RefreshRootPlantFakeItems()
	{
		if (!ShouldScanRootPlants())
		{
			SkipPickupPass("RootFakeItem");
			return true;
		}
		return VisitScenePickups("RootFakeItem", RefreshRootPlantLabel);
	}

	private void RefreshRootPlantLabel(FakeItem carrier)
	{
		ScanCoverage.Row row = _phaseProfiler.Coverage.For("RootFakeItem");
		if (row != null)
		{
			row.Candidates++;
		}
		Item identity = ThingPickupIdentity.Resolve(carrier);
		if (!carrier.pickedUp && ThingPickupIdentity.IsRootPlant(identity) && _selectedIds.Contains(identity.itemID) && !((Object)(object)((Component)carrier).GetComponentInParent<Item>() != (Object)null))
		{
			LabelOutcome outcome = AddLabel("plant:" + ((Object)carrier).GetInstanceID(), ((Component)carrier).transform, () => ThingCatalog.GetDisplayName(identity, _nameLanguage.Value), () => (Object)(object)carrier != (Object)null && ((Component)carrier).gameObject.activeInHierarchy && !carrier.pickedUp && (_effectiveScopes & ThingLocationScope.Ground) != 0 && _selectedIds.Contains(identity.itemID));
			row?.Match(outcome);
		}
	}

	private void NormalizePickupSelection(HashSet<ushort> selection)
	{
		foreach (ThingTargetDefinition item in _catalog)
		{
			foreach (Item prefab in item.Prefabs)
			{
				Item val = ThingPickupIdentity.Resolve(prefab);
				if ((Object)(object)val != (Object)null && prefab.itemID != val.itemID && selection.Remove(prefab.itemID))
				{
					selection.Add(val.itemID);
				}
			}
		}
	}

	private void MigratePickupSelections()
	{
		if (_pickupIdentityVersion.Value >= 1)
		{
			return;
		}
		HashSet<ushort> hashSet = new HashSet<ushort>();
		ThingPresetDefinition thingPresetDefinition = ThingPresetFactory.CreateSurvivalPreset();
		ThingPresetFactory.ResolveBuiltInItemTargets(thingPresetDefinition, _catalog);
		foreach (ThingTargetDefinition item in _catalog)
		{
			foreach (Item prefab in item.Prefabs)
			{
				Item val = ThingPickupIdentity.Resolve(prefab);
				if (thingPresetDefinition.SelectedItemIds.Contains(val.itemID) || (prefab.UIData != null && string.Equals(prefab.UIData.itemName, "Medicinal Root", StringComparison.OrdinalIgnoreCase)))
				{
					hashSet.Add(prefab.itemID);
				}
			}
		}
		foreach (ThingPresetDefinition localPreset in _localPresets)
		{
			if (localPreset.Id == "preset-survival" && localPreset.SelectedItemIds.SetEquals(hashSet))
			{
				localPreset.SelectedItemIds.Clear();
				localPreset.SelectedItemIds.UnionWith(thingPresetDefinition.SelectedItemIds);
			}
			else
			{
				NormalizePickupSelection(localPreset.SelectedItemIds);
			}
		}
		NormalizePickupSelection(_selectedIds);
		_pickupIdentityVersion.Value = 1;
		_log.LogInfo((object)"[Selection] Migrated pickup identities; hidden mandrakes are separate from medicinal roots.");
	}

	private void RefreshRegisteredTargets()
	{
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Invalid comparison between Unknown and I4
		bool flag = _selectedLuggageTypes.Count > 0 || _selectedSceneTargetTypes.Contains(ThingSceneTargetType.TrapChest);
		ScanCoverage.Row row = _phaseProfiler.Coverage.Begin("LuggageRegistry", flag);
		if (flag)
		{
			foreach (Luggage item in Luggage.ALL_LUGGAGE)
			{
				if (row != null)
				{
					row.Candidates++;
				}
				LabelOutcome? labelOutcome = RefreshLuggageLabel(item);
				if (labelOutcome.HasValue)
				{
					row?.Match(labelOutcome.Value);
				}
			}
			row?.End();
		}
		bool flag2 = _selectedSceneTargetTypes.Contains(ThingSceneTargetType.MushroomZombie);
		ScanCoverage.Row row2 = _phaseProfiler.Coverage.Begin("MushroomZombie", flag2);
		if (flag2)
		{
			ZombieManager existingZombieManager = GetExistingZombieManager();
			if ((Object)(object)existingZombieManager != (Object)null && existingZombieManager.zombies != null)
			{
				foreach (MushroomZombie zombie in existingZombieManager.zombies)
				{
					if (row2 != null)
					{
						row2.Candidates++;
					}
					if (!((Object)(object)zombie == (Object)null) && ((Component)zombie).gameObject.activeInHierarchy && (int)zombie.currentState != 6)
					{
						MushroomZombie captured = zombie;
						Character zombieCharacter = ((Component)captured).GetComponent<Character>();
						LabelOutcome outcome = AddSceneLabel(ThingSceneTargetType.MushroomZombie, (Component)(object)captured, () => ThingCatalog.GetSceneTargetDisplayName(ThingSceneTargetType.MushroomZombie, _nameLanguage.Value), () =>
						{
							//IL_0026: Unknown result type (might be due to invalid IL or missing references)
							//IL_002c: Invalid comparison between Unknown and I4
							return (Object)(object)captured != (Object)null && ((Component)captured).gameObject.activeInHierarchy && (int)captured.currentState != 6 && _selectedSceneTargetTypes.Contains(ThingSceneTargetType.MushroomZombie);
						}, () =>
						{
							//IL_0025: Unknown result type (might be due to invalid IL or missing references)
							//IL_0014: Unknown result type (might be due to invalid IL or missing references)
							return (!((Object)(object)zombieCharacter == (Object)null)) ? zombieCharacter.Center : ((Component)captured).transform.position;
						});
						row2?.Match(outcome);
					}
				}
				row2?.End();
			}
			else if (row2 != null)
			{
				row2.Unavailable++;
				row2.Interrupt();
			}
		}
		RefreshMobLabels();
		bool flag3 = _selectedSceneTargetTypes.Contains(ThingSceneTargetType.GhostBall);
		ScanCoverage.Row row3 = _phaseProfiler.Coverage.Begin("GhostBall", flag3);
		if (!flag3)
		{
			return;
		}
		GhostBallSpawner instance = GhostBallSpawner.Instance;
		GhostBall val = (((Object)(object)instance == (Object)null) ? null : instance.currentGhostBall);
		if (row3 != null && (Object)(object)val != (Object)null)
		{
			row3.Candidates++;
		}
		if ((Object)(object)val != (Object)null && ((Component)val).gameObject.activeInHierarchy)
		{
			GhostBall captured2 = val;
			LabelOutcome outcome2 = AddSceneLabel(ThingSceneTargetType.GhostBall, (Component)(object)captured2, () => ThingCatalog.GetSceneTargetDisplayName(ThingSceneTargetType.GhostBall, _nameLanguage.Value), () => (Object)(object)captured2 != (Object)null && ((Component)captured2).gameObject.activeInHierarchy && _selectedSceneTargetTypes.Contains(ThingSceneTargetType.GhostBall));
			row3?.Match(outcome2);
		}
		if ((Object)(object)instance != (Object)null)
		{
			row3?.End();
		}
		else if (row3 != null)
		{
			row3.Unavailable++;
			row3.Interrupt();
		}
	}

	private void ProcessSceneDiscovery()
	{
		if (_sceneDiscoveryStep >= 21)
		{
			if (_hazardPassActive)
			{
				using (_phaseProfiler.Measure(23))
				{
					RefreshRunSettingHazards();
					return;
				}
			}
			return;
		}
		if (_sceneDiscoveryStep == 20)
		{
			if (RefreshCondors())
			{
				_sceneDiscoveryStep++;
			}
			return;
		}
		if (_sceneDiscoveryStep == 0 && !ShouldScanStatues())
		{
			SkipPickupPass("Statue");
			_sceneDiscoveryStep++;
			return;
		}
		if (_sceneDiscoveryStep == 16)
		{
			_sceneDiscoveryStep = 17;
		}
		using (_phaseProfiler.Measure(6 + _sceneDiscoveryStep))
		{
			switch (_sceneDiscoveryStep++)
			{
			case 0:
				if (!VisitScenePickups("Statue", VisitStatueParents))
				{
					_sceneDiscoveryStep--;
				}
				break;
			case 1:
				RefreshActiveSceneTargets<TumbleWeed>(ThingSceneTargetType.TumbleWeed, (Func<TumbleWeed, bool>)null);
				break;
			case 2:
			{
				bool flag = _selectedSceneTargetTypes.Contains(ThingSceneTargetType.GloomBellTower);
				ScanCoverage.Row row = _phaseProfiler.Coverage.Begin("GloomBellTower", flag);
				if (!flag)
				{
					break;
				}
				foreach (GhostFire item in GloomSafeZone.ALL_GLOOM_SAFE_ZONES.OfType<GhostFire>())
				{
					if (row != null)
					{
						row.Candidates++;
					}
					if (!((Object)(object)item == (Object)null) && ((Component)item).gameObject.activeInHierarchy)
					{
						GhostFire captured = item;
						LabelOutcome outcome = AddSceneLabel(ThingSceneTargetType.GloomBellTower, (Component)(object)captured, () => ThingCatalog.GetGloomBellTowerLabelName(captured, _nameLanguage.Value), () => (Object)(object)captured != (Object)null && ((Component)captured).gameObject.activeInHierarchy && _selectedSceneTargetTypes.Contains(ThingSceneTargetType.GloomBellTower));
						row?.Match(outcome);
					}
				}
				row?.End();
				break;
			}
			case 3:
				RefreshActiveSceneTargets<Spider>(ThingSceneTargetType.Spider, (Func<Spider, bool>)null);
				break;
			case 4:
				RefreshActiveSceneTargets<BeeSwarm>(ThingSceneTargetType.BeeSwarm, (Func<BeeSwarm, bool>)null);
				break;
			case 5:
				RefreshActiveSceneTargets<Scoutmaster>(ThingSceneTargetType.Scoutmaster, (Func<Scoutmaster, bool>)null);
				break;
			case 6:
				if (!RefreshSpikeTraps())
				{
					_sceneDiscoveryStep--;
				}
				break;
			case 7:
				RefreshActiveSceneTargets<Antlion>(ThingSceneTargetType.Antlion, (Func<Antlion, bool>)null);
				break;
			case 8:
				RefreshActiveSceneTargets<VenusFlyTrap>(ThingSceneTargetType.VenusFlyTrap, (Func<VenusFlyTrap, bool>)null);
				break;
			case 9:
				RefreshActiveSceneTargets<Tornado>(ThingSceneTargetType.Tornado, (Func<Tornado, bool>)null);
				break;
			case 10:
				RefreshNapberryPlants();
				break;
			case 11:
				RefreshActiveSceneTargets<ArrowShooter>(ThingSceneTargetType.ArrowShooter, (Func<ArrowShooter, bool>)null);
				break;
			case 12:
				RefreshActiveSceneTargets<MovingSawBlade>(ThingSceneTargetType.MovingSawBlade, (Func<MovingSawBlade, bool>)null);
				break;
			case 13:
				RefreshActiveSceneTargets<SpikeRoller>(ThingSceneTargetType.SpikeRoller, (Func<SpikeRoller, bool>)null);
				break;
			case 14:
				RefreshActiveSceneTargets<SwingingAxe>(ThingSceneTargetType.SwingingAxe, (Func<SwingingAxe, bool>)null);
				break;
			case 15:
				RefreshActiveSceneTargets<SlipperyJellyfish>(ThingSceneTargetType.SlipperyJellyfish, (Func<SlipperyJellyfish, bool>)((SlipperyJellyfish target) => HasRunSetting((Component)(object)target, (SETTINGTYPE)1000)));
				break;
			case 17:
				RefreshRunSettingHazards();
				break;
			case 18:
				RefreshRootPlantItems();
				break;
			case 19:
				if (!RefreshRootPlantFakeItems())
				{
					_sceneDiscoveryStep--;
				}
				break;
			case 16:
				break;
			}
		}
	}

	private void RefreshAmuletStatueLabel(PropSpawner_AmuletStatues statue)
	{
		ScanCoverage.Row row = _phaseProfiler.Coverage.For("Statue");
		if (row != null)
		{
			row.Candidates++;
		}
		if (((Component)statue).transform.childCount == 0)
		{
			return;
		}
		Transform prop = ((Component)statue).transform.GetChild(0);
		if (!((Component)prop).gameObject.activeInHierarchy)
		{
			return;
		}
		FakeItem fragment;
		using (_phaseProfiler.Measure(31))
		{
			fragment = FindAmuletStatueFakeItem(statue, ((Component)prop).gameObject);
		}
		if (!((Object)(object)fragment == (Object)null) && ((Component)fragment).gameObject.activeInHierarchy && !fragment.pickedUp && TryGetAmuletStatueItem(statue, ((Component)prop).gameObject, fragment, out var itemId, out var definition) && _selectedIds.Contains(itemId))
		{
			string key = "statue:" + ((Object)statue).GetInstanceID();
			LabelOutcome outcome = AddLabel(key, ((Component)fragment).transform, () => GetAmuletStatueLabelName(definition), () => (Object)(object)statue != (Object)null && (Object)(object)prop != (Object)null && (Object)(object)fragment != (Object)null && ((Component)fragment).gameObject.activeInHierarchy && !fragment.pickedUp && ((Component)statue).transform.childCount > 0 && (Object)(object)((Component)statue).transform.GetChild(0) == (Object)(object)prop && ((Component)fragment).transform.IsChildOf(prop) && _selectedIds.Contains(itemId) && (_effectiveScopes & ThingLocationScope.Statue) != 0);
			row?.Match(outcome);
		}
	}

	private static FakeItem FindAmuletStatueFakeItem(PropSpawner_AmuletStatues statue, GameObject statueObject)
	{
		if ((Object)(object)statueObject == (Object)null)
		{
			return null;
		}
		bool flag = TryGetAmuletIndexFromStatue(statue, statueObject, out var index);
		FakeItem val = null;
		FakeItem[] componentsInChildren = statueObject.GetComponentsInChildren<FakeItem>(true);
		FakeItem[] array = componentsInChildren;
		foreach (FakeItem val2 in array)
		{
			if (!((Object)(object)val2 == (Object)null))
			{
				if ((Object)(object)val == (Object)null)
				{
					val = val2;
				}
				if (flag && (Object)(object)val2.realItemPrefab != (Object)null && TryGetAmuletIndex(val2.realItemPrefab, out var index2) && index2 == index)
				{
					return val2;
				}
			}
		}
		if (componentsInChildren.Length != 1)
		{
			return null;
		}
		return val;
	}

	private bool TryGetAmuletStatueItem(PropSpawner_AmuletStatues statue, GameObject statueObject, FakeItem statueFragment, out ushort itemId, out Item definition)
	{
		itemId = ushort.MaxValue;
		definition = null;
		Item val = (((Object)(object)statueFragment != (Object)null) ? statueFragment.realItemPrefab : null);
		if ((Object)(object)val != (Object)null && TryGetAmuletIndex(val, out var _))
		{
			definition = val;
			itemId = definition.itemID;
			return true;
		}
		if (!TryGetAmuletIndexFromStatue(statue, statueObject, out var index2))
		{
			return false;
		}
		definition = _amuletByIndex[index2];
		if ((Object)(object)definition == (Object)null)
		{
			return false;
		}
		itemId = definition.itemID;
		return true;
	}

	private static bool TryGetAmuletIndexFromStatue(PropSpawner_AmuletStatues statue, GameObject statueObject, out int index)
	{
		index = -1;
		if (TryGetAmuletIndexFromName(((Object)(object)statueObject == (Object)null) ? null : ((Object)statueObject).name, out index))
		{
			return true;
		}
		if ((Object)(object)statue != (Object)null && ((PropSpawner)statue).props != null && ((PropSpawner)statue).props.Length == 4 && statue.statueIndex >= 0 && statue.statueIndex < 4)
		{
			index = statue.statueIndex;
			return true;
		}
		return false;
	}

	private static bool TryGetAmuletIndexFromName(string value, out int index)
	{
		index = -1;
		if (string.IsNullOrEmpty(value))
		{
			return false;
		}
		string text = value.ToLowerInvariant();
		if (text.Contains("doublejump") || text.Contains("double_jump") || text.Contains("superjump") || text.Contains("initiative"))
		{
			index = 0;
			return true;
		}
		if (text.Contains("infinitestam") || text.Contains("infinite_stam") || text.Contains("stamina") || text.Contains("ambition"))
		{
			index = 1;
			return true;
		}
		if (text.Contains("healing") || text.Contains("heal") || text.Contains("tenacity"))
		{
			index = 2;
			return true;
		}
		if (text.Contains("clone") || text.Contains("generosity"))
		{
			index = 3;
			return true;
		}
		return false;
	}

	private static bool TryGetAmuletIndex(Item item, out int index)
	{
		index = -1;
		AmuletBase val = default;
		if ((Object)(object)item == (Object)null || !((Component)item).TryGetComponent<AmuletBase>(ref val))
		{
			return false;
		}
		index = val.amuletIndex;
		if (index >= 0)
		{
			return index < 4;
		}
		return false;
	}

	private bool ShouldScanStatues()
	{
		if ((_effectiveScopes & ThingLocationScope.Statue) == 0)
		{
			return false;
		}
		foreach (ushort selectedId in _selectedIds)
		{
			if (_amuletIds.Contains(selectedId) || !_catalogItemIds.Contains(selectedId))
			{
				return true;
			}
		}
		return false;
	}

	private string GetAmuletStatueLabelName(Item definition)
	{
		string statueSuffix = ThingCatalog.GetStatueSuffix(_nameLanguage.Value);
		if ((Object)(object)definition == (Object)null)
		{
			return statueSuffix;
		}
		return ThingCatalog.GetDisplayName(definition, _nameLanguage.Value) + "\n" + statueSuffix;
	}

	private string GetPlacedItemName(Item definition, string fallbackName)
	{
		if (!((Object)(object)definition == (Object)null))
		{
			return ThingCatalog.GetDisplayName(definition, _nameLanguage.Value);
		}
		return fallbackName;
	}

	private Item FindCatalogItemPrefab(params string[] itemPrefabNames)
	{
		if (itemPrefabNames == null || itemPrefabNames.Length == 0)
		{
			return null;
		}
		foreach (string value in itemPrefabNames)
		{
			if (!string.IsNullOrWhiteSpace(value) && _itemDefinitionsByPrefabName.TryGetValue(NormalizeObjectName(value), out var value2))
			{
				return value2;
			}
		}
		return null;
	}

	private void BuildCatalogIndexes()
	{
		_itemDefinitionsByPrefabName.Clear();
		_catalogItemIds.Clear();
		_amuletIds.Clear();
		Array.Clear(_amuletByIndex, 0, _amuletByIndex.Length);
		IndexRootPlantIds();
		foreach (ThingTargetDefinition item in _catalog)
		{
			if (item == null || item.IsLuggage || item.IsSceneTarget)
			{
				continue;
			}
			foreach (Item prefab in item.Prefabs)
			{
				if ((Object)(object)prefab == (Object)null || (Object)(object)((Component)prefab).gameObject == (Object)null)
				{
					continue;
				}
				_itemDefinitionsByPrefabName[NormalizeObjectName(((Object)((Component)prefab).gameObject).name)] = prefab;
				_catalogItemIds.Add(prefab.itemID);
				if (TryGetAmuletIndex(prefab, out var index))
				{
					_amuletIds.Add(prefab.itemID);
					if ((Object)(object)_amuletByIndex[index] == (Object)null)
					{
						_amuletByIndex[index] = prefab;
					}
				}
			}
		}
		BuildPlacedSourceIndexes();
	}

	private void InstallPickupTracking()
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected Obj, but got Unknown
		try
		{
			_harmony.Patch((MethodBase)AccessTools.DeclaredMethod(typeof(FakeItem), "Awake", (Type[])null, (Type[])null), new HarmonyMethod(typeof(WhereIsThingPlugin), "OnFakeItemAwake", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			_awakePickupIndex = _scenePickups;
		}
		catch (Exception ex)
		{
			_log.LogWarning((object)("Could not track new scene pickups. Using a fresh snapshot each validation cycle. " + ex.Message));
		}
	}

	private static void OnFakeItemAwake(FakeItem __instance)
	{
		_awakePickupIndex?.Observe(__instance);
	}

	private void InstallHazardTracking()
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Expected Obj, but got Unknown
		try
		{
			HarmonyMethod val = new HarmonyMethod(typeof(WhereIsThingPlugin), "OnHazardObserved", (Type[])null);
			_harmony.Patch((MethodBase)AccessTools.DeclaredMethod(typeof(DisableBasedOnRunSettings), "Awake", (Type[])null, (Type[])null), (HarmonyMethod)null, val, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			_harmony.Patch((MethodBase)AccessTools.DeclaredMethod(typeof(DisableBasedOnRunSettings), "OnEnable", (Type[])null, (Type[])null), (HarmonyMethod)null, val, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			_liveHazards = _hazards;
		}
		catch (Exception ex)
		{
			_log.LogWarning((object)("Could not track scene hazards. Using a fresh snapshot each validation cycle. " + ex.Message));
		}
	}

	private static void OnHazardObserved(DisableBasedOnRunSettings __instance)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Invalid comparison between Unknown and I4
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Invalid comparison between Unknown and I4
		if (_liveHazards != null && _liveHazards.Seeded && !((Object)(object)__instance == (Object)null) && (((Object)__instance).hideFlags & 0x34) != 52 && (((Object)((Component)__instance).gameObject).hideFlags & 0x34) != 52)
		{
			_liveHazards.Observe(__instance);
		}
	}

	private void InstallSpikeTracking()
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected Obj, but got Unknown
		try
		{
			_harmony.Patch((MethodBase)AccessTools.DeclaredMethod(typeof(SpikeTrap), "Start", (Type[])null, (Type[])null), (HarmonyMethod)null, new HarmonyMethod(typeof(WhereIsThingPlugin), "OnSpikeStarted", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			_liveSpikes = _spikes;
		}
		catch (Exception ex)
		{
			_log.LogWarning((object)("Could not observe new spike traps. Refreshing the snapshot each selected pass. " + ex.Message));
		}
	}

	private void InstallCondorTracking()
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected Obj, but got Unknown
		try
		{
			_harmony.Patch((MethodBase)AccessTools.DeclaredMethod(typeof(Condor), "Start", (Type[])null, (Type[])null), (HarmonyMethod)null, new HarmonyMethod(typeof(WhereIsThingPlugin), "OnCondorStarted", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			Stopwatch stopwatch = ((_debugPhaseTiming.Value || _phaseTimingOnScan.Value) ? Stopwatch.StartNew() : null);
			int num = BeginCondorTracking();
			if (stopwatch != null)
			{
				_log.LogInfo((object)$"Condor startup snapshot: candidates={num} elapsedMs={stopwatch.Elapsed.TotalMilliseconds:F3}");
			}
		}
		catch (Exception ex)
		{
			_log.LogWarning((object)("Could not track newly started condors. Using a fresh snapshot per selected scan cycle. " + ex.Message));
		}
	}

	private void OnHazardSceneUnloaded(Scene scene)
	{
		ResetHazardIndex();
		OnCondorSceneChange();
		ResetSpikeIndex();
	}

	private void RestartSceneDiscovery()
	{
		CancelHazardPass();
		CancelPickupPass();
		CancelCondorPass();
		CancelSpikePass();
		_sceneDiscoveryStep = 0;
		_nextSceneDiscovery = Time.unscaledTime + 5f;
		_visitedStatues.Clear();
		if (_awakePickupIndex != _scenePickups)
		{
			_scenePickups.Clear();
		}
	}

	private void CancelPickupPass()
	{
		if (_pickupPass != null)
		{
			_phaseProfiler.Coverage.For(_pickupPass)?.Interrupt();
		}
		_pickupPass = null;
		_scenePickups.RestartPass();
	}

	private void SkipPickupPass(string path)
	{
		CancelPickupPass();
		_phaseProfiler.Coverage.Begin(path, selected: false);
	}

	private bool VisitScenePickups(string path, Action<FakeItem> visit)
	{
		ScanCoverage.Row row = _phaseProfiler.Coverage.For(path);
		if (_pickupPass != path)
		{
			CancelPickupPass();
			_pickupPass = path;
			row?.Begin();
		}
		if (!_scenePickups.Seeded)
		{
			if (row != null)
			{
				row.Queries++;
				if (_awakePickupIndex == _scenePickups)
				{
					row.Initial++;
				}
				else
				{
					row.Fallback++;
				}
			}
			using (_phaseProfiler.Measure(27))
			{
				_scenePickups.Seed(Resources.FindObjectsOfTypeAll<FakeItem>());
			}
			return false;
		}
		if (!_scenePickups.VisitBatch(visit, 128, 0.75))
		{
			return false;
		}
		_pickupPass = null;
		row?.End();
		return true;
	}

	private void VisitStatueParents(FakeItem carrier)
	{
		using (_phaseProfiler.Measure(30))
		{
			((Component)carrier).GetComponentsInParent<PropSpawner_AmuletStatues>(false, _statueParents);
		}
		foreach (PropSpawner_AmuletStatues statueParent in _statueParents)
		{
			if ((Object)(object)statueParent != (Object)null && _visitedStatues.Add(statueParent))
			{
				RefreshAmuletStatueLabel(statueParent);
			}
		}
		_statueParents.Clear();
	}

	private static void OnSpikeStarted(SpikeTrap __instance)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Invalid comparison between Unknown and I4
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Invalid comparison between Unknown and I4
		if (_liveSpikes != null && _liveSpikes.Seeded && !((Object)(object)__instance == (Object)null) && (((Object)__instance).hideFlags & 0x34) != 52 && (((Object)((Component)__instance).gameObject).hideFlags & 0x34) != 52)
		{
			_liveSpikes.Observe(__instance);
		}
	}

	private void CancelSpikePass()
	{
		if (_spikePassActive)
		{
			_phaseProfiler.Coverage.For("SpikeTrap")?.Interrupt();
			_spikePassActive = false;
			_spikes.RestartPass();
		}
	}

	private void ResetSpikeIndex()
	{
		CancelSpikePass();
		_spikes.Clear();
	}

	private bool RefreshSpikeTraps()
	{
		if (!_selectedSceneTargetTypes.Contains(ThingSceneTargetType.SpikeTrap))
		{
			CancelSpikePass();
			_phaseProfiler.Coverage.Begin("SpikeTrap", selected: false);
			return true;
		}
		ScanCoverage.Row row = _phaseProfiler.Coverage.For("SpikeTrap");
		if (!_spikePassActive)
		{
			_spikePassActive = true;
			row?.Begin();
			bool flag = _liveSpikes != _spikes;
			if (flag)
			{
				_spikes.Clear();
			}
			if (!_spikes.Seeded)
			{
				using (_phaseProfiler.Measure(42))
				{
					_spikes.Seed(Object.FindObjectsByType<SpikeTrap>((FindObjectsInactive)1, (FindObjectsSortMode)0));
				}
				if (row != null)
				{
					row.Queries++;
					if (flag)
					{
						row.Fallback++;
					}
					else
					{
						row.Initial++;
					}
				}
				return false;
			}
		}
		if (_visitSpike == null)
		{
			_visitSpike = VisitSpike;
			_spikeTitle = () => ThingCatalog.GetSceneTargetDisplayName(ThingSceneTargetType.SpikeTrap, _nameLanguage.Value);
		}
		if (!_spikes.VisitBatch(_visitSpike, 128, 0.75))
		{
			return false;
		}
		row?.End();
		_spikePassActive = false;
		return true;
	}

	private void VisitSpike(SpikeTrap trap)
	{
		ScanCoverage.Row row = _phaseProfiler.Coverage.For("SpikeTrap");
		if (row != null)
		{
			row.Candidates++;
		}
		if (IsWithinLabelRange(((Component)trap).transform))
		{
			if (!_spikeMarkers.TryGetValue(trap, out var value))
			{
				value = new SpikeMarker(trap, this);
				_spikeMarkers.Add(trap, value);
			}
			LabelOutcome outcome = AddLabel(value.Key, ((Component)trap).transform, _spikeTitle, value.IsValid);
			row?.Match(outcome);
		}
	}

	private void ClearSporePass()
	{
		_sporeRoots.Clear();
		_sporeEmitters.Clear();
		_nextSporeRoot = (_nextSporeEmitter = 0);
	}

	private bool VisitSporeBatch()
	{
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Invalid comparison between Unknown and I4
		using (_phaseProfiler.Measure(22))
		{
			long timestamp = Stopwatch.GetTimestamp();
			ScanCoverage.Row row = _phaseProfiler.Coverage.For("SporeCloud");
			for (int i = 0; i < 128; i++)
			{
				if (_nextSporeEmitter < _sporeEmitters.Count)
				{
					VisitSporeEmitter(_sporeEmitters[_nextSporeEmitter++], _sporeRoots[_nextSporeRoot - 1], row);
				}
				else
				{
					if (_nextSporeRoot == _sporeRoots.Count)
					{
						return true;
					}
					DisableBasedOnRunSettings val = _sporeRoots[_nextSporeRoot++];
					_sporeEmitters.Clear();
					_nextSporeEmitter = 0;
					if ((Object)(object)val != (Object)null && ((Component)val).gameObject.activeInHierarchy && (int)val.disableIfSettingDisabled == 1700)
					{
						((Component)val).GetComponentsInChildren<WindAffectedStatusEmitter>(false, _sporeEmitters);
						if (row != null)
						{
							row.SubtreeQueries++;
						}
					}
				}
				if ((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency >= 0.75)
				{
					break;
				}
			}
			return _nextSporeRoot == _sporeRoots.Count && _nextSporeEmitter == _sporeEmitters.Count;
		}
	}

	private void VisitSporeEmitter(WindAffectedStatusEmitter emitter, DisableBasedOnRunSettings root, ScanCoverage.Row row)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Invalid comparison between Unknown and I4
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Invalid comparison between Unknown and I4
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Invalid comparison between Unknown and I4
		if ((Object)(object)emitter == (Object)null || (Object)(object)root == (Object)null || (int)root.disableIfSettingDisabled != 1700 || !((Component)emitter).gameObject.activeInHierarchy || (((Object)emitter).hideFlags & 0x34) == 52 || (((Object)((Component)emitter).gameObject).hideFlags & 0x34) == 52 || (Object)(object)((Component)emitter).GetComponentInParent<DisableBasedOnRunSettings>() != (Object)(object)root)
		{
			return;
		}
		if (row != null)
		{
			row.Candidates++;
		}
		if (!IsWithinLabelRange(((StatusEmitter)emitter).transform))
		{
			return;
		}
		if (!_sporeMarkers.TryGetValue(emitter, out var value))
		{
			value = new SporeMarker(emitter, this);
			_sporeMarkers.Add(emitter, value);
		}
		if (_sporeTitle == null)
		{
			_sporeTitle = () => ThingCatalog.GetSceneTargetDisplayName(ThingSceneTargetType.SporeCloud, _nameLanguage.Value);
		}
		LabelOutcome outcome = AddLabel(value.Key, ((StatusEmitter)emitter).transform, _sporeTitle, value.IsValid);
		row?.Match(outcome);
	}

	private SharedRoomSnapshot ReadSharedRoomSnapshot()
	{
		Hashtable customProperties = ((RoomInfo)PhotonNetwork.CurrentRoom).CustomProperties;
		return new SharedRoomSnapshot
		{
			Room = PhotonNetwork.CurrentRoom,
			Master = GetCurrentMasterActorNumber(),
			Mode = customProperties[(object)"WIT.ShareMode"],
			Protocol = customProperties[(object)"WIT.Protocol"],
			Actor = customProperties[(object)"WIT.Actor"],
			Payload = customProperties[(object)"WIT.Payload"]
		};
	}

	private void ObserveScanSettings()
	{
		ThingScanMode value = _scanMode.Value;
		float num = Mathf.Clamp(_displayDuration.Value, 2f, 60f);
		if (!_scanSettingsObserved || value != _observedScanMode || !Mathf.Approximately(num, _observedDisplayDuration))
		{
			bool scanSettingsObserved = _scanSettingsObserved;
			_scanSettingsObserved = true;
			_observedScanMode = value;
			_observedDisplayDuration = num;
			RefreshEffectivePresetState(scanSettingsObserved, scanSettingsObserved);
			RefreshPickerSettings();
		}
	}

	private void RefreshPickerSettings()
	{
		if (_pickerWindow != null && _pickerWindow.IsOpen)
		{
			_pickerWindow.RefreshSettings(_locationScopes.Value, _scanMode.Value, _displayDuration.Value, _maxDistance.Value, _showOwnerNames.Value, _mapScope.Value, _threatWarnings.Value);
		}
	}

	private void PublishShareStateIfNeeded()
	{
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Expected Obj, but got Unknown
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Expected Obj, but got Unknown
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Expected Obj, but got Unknown
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Expected Obj, but got Unknown
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Expected Obj, but got Unknown
		//IL_0179: Expected Obj, but got Unknown
		if (!_shareDirty || Time.unscaledTime - _lastPublishAt < 0.25f || !PhotonNetwork.InRoom || PhotonNetwork.OfflineMode || !PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null || PhotonNetwork.LocalPlayer == null || PhotonNetwork.LocalPlayer.ActorNumber <= 0)
		{
			return;
		}
		string text = string.Empty;
		if (_shareModeConfig.Value == ThingPresetShareMode.PublishedPresets)
		{
			text = ThingPresetCodec.SerializePresets(_localPresets.Where((ThingPresetDefinition preset) => preset.Published || ThingPresetFactory.IsBuiltInPresetId(preset.Id)));
		}
		string text2 = ComputePayloadHash(text);
		if (_hasSubmittedShare && _lastSubmittedRoom == PhotonNetwork.CurrentRoom && _lastSubmittedActor == PhotonNetwork.LocalPlayer.ActorNumber && _lastSubmittedMode == _shareModeConfig.Value && string.Equals(text, _lastPublishedSharePayload, StringComparison.Ordinal) && string.Equals(text2, _lastPublishedShareHash, StringComparison.Ordinal))
		{
			_shareDirty = false;
			_lastPublishAt = Time.unscaledTime;
			return;
		}
		Hashtable val = new Hashtable();
		((Dictionary<object, object>)val).Add((object)"WIT.ShareMode", (object)(int)_shareModeConfig.Value);
		((Dictionary<object, object>)val).Add((object)"WIT.Protocol", (object)2);
		((Dictionary<object, object>)val).Add((object)"WIT.Actor", (object)((PhotonNetwork.LocalPlayer == null) ? (-1) : PhotonNetwork.LocalPlayer.ActorNumber));
		((Dictionary<object, object>)val).Add((object)"WIT.Hash", (object)text2);
		((Dictionary<object, object>)val).Add((object)"WIT.Payload", (object)(text ?? string.Empty));
		Hashtable val2 = val;
		_lastPublishAt = Time.unscaledTime;
		if (PhotonNetwork.CurrentRoom.SetCustomProperties(val2, (Hashtable)null, (WebFlags)null))
		{
			_hasSubmittedShare = true;
			_lastSubmittedRoom = PhotonNetwork.CurrentRoom;
			_lastSubmittedActor = PhotonNetwork.LocalPlayer.ActorNumber;
			_lastSubmittedMode = _shareModeConfig.Value;
			_lastPublishedSharePayload = text;
			_lastPublishedShareHash = text2;
			_shareDirty = false;
			_lastPublishAt = Time.unscaledTime;
		}
	}

	private void MarkShareDirty(bool immediate)
	{
		_shareDirty = true;
		if (immediate && Time.unscaledTime - _lastPublishAt >= 0.25f)
		{
			_lastPublishAt = -10f;
		}
	}

	private static string ComputePayloadHash(string payload)
	{
		uint num = 2166136261u;
		string text = payload ?? string.Empty;
		foreach (char c in text)
		{
			num ^= c;
			num *= 16777619;
		}
		return num.ToString("X8", CultureInfo.InvariantCulture);
	}

	private void UpdateRoomState()
	{
		int num;
		object obj;
		if (PhotonNetwork.InRoom && !PhotonNetwork.OfflineMode)
		{
			num = ((PhotonNetwork.CurrentRoom != null) ? 1 : 0);
			if (num != 0)
			{
				obj = PhotonNetwork.CurrentRoom;
				goto IL_0024;
			}
		}
		else
		{
			num = 0;
		}
		obj = null;
		goto IL_0024;
		IL_0024:
		Room val = (Room)obj;
		bool flag = val != _observedRoom;
		if (flag)
		{
			ResetThreatWarnings();
			_observedRoom = val;
			_hasSubmittedShare = false;
			_lastSubmittedRoom = null;
			_incomingShareSnapshot = null;
			_lastPublishAt = -10f;
			_nextCatalogAttempt = 0f;
			_ownerNamesByActor.Clear();
			ClearSessionOverlay();
			if (val != null)
			{
				if (PhotonNetwork.IsMasterClient)
				{
					MarkShareDirty(immediate: true);
				}
				else
				{
					ApplySharedStateFromRoomProperties();
				}
			}
		}
		bool flag2 = IsClientPresetRestricted();
		bool flag3 = flag2 != _lastObservedClientRestriction;
		if (flag3)
		{
			_lastObservedClientRestriction = flag2;
			_selectionDirty = true;
			if (_window != null && _window.IsOpen)
			{
				_window.Close();
			}
			_editingPresetId = string.Empty;
		}
		bool flag4 = _shareModeConfig.Value != _lastObservedShareMode;
		if (flag4)
		{
			_lastObservedShareMode = _shareModeConfig.Value;
			PersistConfig();
			MarkShareDirty(immediate: true);
		}
		if (flag | flag3)
		{
			RefreshEffectivePresetState(refreshLabels: true, restartTimer: false);
		}
		if (_pickerWindow != null && _pickerWindow.IsOpen && ((flag3 | flag4) || (flag & flag2)))
		{
			OpenPresetPicker();
		}
		if (num == 0)
		{
			return;
		}
		if (PhotonNetwork.IsMasterClient)
		{
			if (_shareModeConfig.Value == ThingPresetShareMode.PublishedPresets && _catalog.Count == 0 && Time.unscaledTime >= _nextCatalogAttempt)
			{
				_nextCatalogAttempt = Time.unscaledTime + 0.5f;
				TryLoadCatalog();
			}
			PublishShareStateIfNeeded();
		}
		else
		{
			if (_sessionPresets.Count <= 0 || _sessionValid || !(_sessionStaleUntil > 0f) || !(Time.unscaledTime >= _sessionStaleUntil))
			{
				return;
			}
			ClearSessionOverlay();
			_incomingShareSnapshot = null;
			if (flag2)
			{
				RefreshEffectivePresetState(refreshLabels: true, restartTimer: false);
				if (_pickerWindow != null && _pickerWindow.IsOpen)
				{
					OpenPresetPicker();
				}
			}
		}
	}

	public void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
	{
		if (!PhotonNetwork.IsMasterClient && propertiesThatChanged != null && (((Dictionary<object, object>)(object)propertiesThatChanged).ContainsKey((object)"WIT.ShareMode") || ((Dictionary<object, object>)(object)propertiesThatChanged).ContainsKey((object)"WIT.Protocol") || ((Dictionary<object, object>)(object)propertiesThatChanged).ContainsKey((object)"WIT.Actor") || ((Dictionary<object, object>)(object)propertiesThatChanged).ContainsKey((object)"WIT.Payload") || ((Dictionary<object, object>)(object)propertiesThatChanged).ContainsKey((object)"WIT.Hash")) && ApplySharedStateFromRoomProperties() && IsClientPresetRestricted())
		{
			RefreshEffectivePresetState(refreshLabels: true, restartTimer: false);
			if (_pickerWindow != null && _pickerWindow.IsOpen)
			{
				OpenPresetPicker();
			}
		}
	}

	public void OnMasterClientSwitched(Player newMasterClient)
	{
		_hasSubmittedShare = false;
		_incomingShareSnapshot = null;
		_selectionDirty = true;
		if (PhotonNetwork.IsMasterClient)
		{
			ClearSessionOverlay();
			MarkShareDirty(immediate: true);
		}
		else
		{
			_sessionValid = false;
			_sessionStaleUntil = Time.unscaledTime + 3f;
			ApplySharedStateFromRoomProperties();
		}
		RefreshEffectivePresetState(refreshLabels: true, restartTimer: false);
		if (_pickerWindow != null && _pickerWindow.IsOpen && (PhotonNetwork.IsMasterClient || IsClientPresetRestricted()))
		{
			OpenPresetPicker();
		}
	}

	private void ClearSessionOverlay()
	{
		_selectionDirty = true;
		_sessionPresets.Clear();
		_sessionSourceActor = -1;
		_sessionValid = false;
		_sessionStaleUntil = -1f;
	}

	private bool ApplySharedStateFromRoomProperties()
	{
		if (!PhotonNetwork.InRoom || PhotonNetwork.OfflineMode || PhotonNetwork.CurrentRoom == null || PhotonNetwork.IsMasterClient)
		{
			return false;
		}
		SharedRoomSnapshot sharedRoomSnapshot = ReadSharedRoomSnapshot();
		if (_incomingShareSnapshot != null && _incomingShareSnapshot.SameAs(sharedRoomSnapshot))
		{
			return false;
		}
		_incomingShareSnapshot = sharedRoomSnapshot;
		if (!TryGetRoomInt("WIT.ShareMode", out var value) || !TryGetRoomInt("WIT.Actor", out var value2) || !TryGetRoomInt("WIT.Protocol", out var value3) || !TryGetRoomString("WIT.Payload", out var value4) || value2 != GetCurrentMasterActorNumber() || value3 != 2)
		{
			if (_sessionStaleUntil > Time.unscaledTime)
			{
				return false;
			}
			bool result = _sessionPresets.Count > 0 || _sessionValid;
			ClearSessionOverlay();
			return result;
		}
		if (value != 2 || string.IsNullOrWhiteSpace(value4))
		{
			bool result2 = _sessionPresets.Count > 0 || _sessionValid;
			ClearSessionOverlay();
			return result2;
		}
		List<ThingPresetDefinition> list = ThingPresetCodec.DeserializePresets(value4);
		if (list.Count == 0)
		{
			bool result3 = _sessionPresets.Count > 0 || _sessionValid;
			ClearSessionOverlay();
			return result3;
		}
		_sessionPresets.Clear();
		_sessionPresets.AddRange(list);
		_sessionSourceActor = value2;
		_sessionValid = true;
		_sessionStaleUntil = -1f;
		_selectionDirty = true;
		if (!_sessionPresets.Any((ThingPresetDefinition preset) => string.Equals(preset.Id, _selectedSharedPresetId, StringComparison.Ordinal)))
		{
			_selectedSharedPresetId = _sessionPresets[0].Id;
			_selectedSharedPresetIdConfig.Value = _selectedSharedPresetId;
		}
		return true;
	}

	private bool TryGetRoomInt(string key, out int value)
	{
		value = 0;
		if (PhotonNetwork.CurrentRoom == null || ((RoomInfo)PhotonNetwork.CurrentRoom).CustomProperties == null)
		{
			return false;
		}
		if (!((Dictionary<object, object>)(object)((RoomInfo)PhotonNetwork.CurrentRoom).CustomProperties).TryGetValue((object)key, out object value2))
		{
			return false;
		}
		if (value2 is int)
		{
			value = (int)value2;
			return true;
		}
		return false;
	}

	private bool TryGetRoomString(string key, out string value)
	{
		value = null;
		if (PhotonNetwork.CurrentRoom == null || ((RoomInfo)PhotonNetwork.CurrentRoom).CustomProperties == null)
		{
			return false;
		}
		if (!((Dictionary<object, object>)(object)((RoomInfo)PhotonNetwork.CurrentRoom).CustomProperties).TryGetValue((object)key, out object value2))
		{
			return false;
		}
		value = value2 as string;
		return value != null;
	}

	private int GetCurrentMasterActorNumber()
	{
		if (PhotonNetwork.MasterClient != null)
		{
			return PhotonNetwork.MasterClient.ActorNumber;
		}
		return -1;
	}

	private bool HasUsableSessionPresets()
	{
		if (_sessionValid && _sessionSourceActor == GetCurrentMasterActorNumber() && _sessionPresets.Count > 0)
		{
			return true;
		}
		if (_sessionPresets.Count > 0)
		{
			return _sessionStaleUntil > Time.unscaledTime;
		}
		return false;
	}

	private IEnumerable<ThingPresetDefinition> GetSharedPresetSource()
	{
		if (HasUsableSessionPresets())
		{
			return _sessionPresets;
		}
		return _builtInPresets;
	}

	private ThingPresetDefinition GetCurrentEffectivePreset()
	{
		if (IsClientPresetRestricted())
		{
			List<ThingPresetDefinition> list = GetSharedPresetSource().ToList();
			if (list.Count == 0)
			{
				return null;
			}
			ThingPresetDefinition thingPresetDefinition = list.FirstOrDefault((ThingPresetDefinition preset) => string.Equals(preset.Id, _selectedSharedPresetId, StringComparison.Ordinal));
			if (thingPresetDefinition == null)
			{
				thingPresetDefinition = list[0];
				_selectedSharedPresetId = thingPresetDefinition.Id;
				_selectedSharedPresetIdConfig.Value = _selectedSharedPresetId;
			}
			return thingPresetDefinition;
		}
		return GetCurrentLocalPreset();
	}

	private ThingPresetDefinition GetCurrentLocalPreset()
	{
		return GetEditableLocalPreset(PrimaryLocalPresetId);
	}

	private ThingPresetDefinition GetEditableLocalPreset(string presetId)
	{
		if (string.IsNullOrWhiteSpace(presetId))
		{
			presetId = PrimaryLocalPresetId;
		}
		ThingPresetDefinition thingPresetDefinition = _localPresets.FirstOrDefault((ThingPresetDefinition value) => string.Equals(value.Id, presetId, StringComparison.Ordinal));
		if (thingPresetDefinition == null && _localPresets.Count > 0)
		{
			thingPresetDefinition = _localPresets[0];
		}
		return thingPresetDefinition;
	}

	private void RefreshEffectivePresetState(bool refreshLabels, bool restartTimer)
	{
		bool flag = IsClientPresetRestricted();
		bool flag2 = flag && HasUsableSessionPresets();
		bool num = _selectionDirty || flag != _selectionWasRestricted || flag2 != _selectionUsedShared;
		ThingLocationScope effectiveScopes = _effectiveScopes;
		bool flag3 = false;
		if (num)
		{
			IEnumerable<ThingPresetDefinition> enumerable;
			if (!flag)
			{
				enumerable = _localPresets.Where((ThingPresetDefinition preset) => _activeLocalPresetIds.Contains(preset.Id));
			}
			else
			{
				IEnumerable<ThingPresetDefinition> enumerable2 = new ThingPresetDefinition[1] { GetCurrentEffectivePreset() };
				enumerable = enumerable2;
			}
			IEnumerable<ThingPresetDefinition> presets = enumerable;
			_labelPlacedFromItemSelection = ThingPresetSelection.Combine(presets, _nextItemSelection, _selectedLuggageTypes, _nextSceneSelection);
			NormalizePickupSelection(_nextItemSelection);
			ThingNapberry.ExpandSelection(_catalog, _nextItemSelection, _nextSceneSelection);
			if (!_selectedIds.SetEquals(_nextItemSelection) || !_selectedSceneTargetTypes.SetEquals(_nextSceneSelection))
			{
				_selectedIds.Clear();
				_selectedIds.UnionWith(_nextItemSelection);
				_selectedSceneTargetTypes.Clear();
				_selectedSceneTargetTypes.UnionWith(_nextSceneSelection);
				flag3 = true;
			}
			SetWarningSelection(ThreatWarnings.FromSelection(_selectedSceneTargetTypes));
			_selectionDirty = false;
			_diagnosticSelectionGeneration++;
			_selectionWasRestricted = flag;
			_selectionUsedShared = flag2;
		}
		_effectiveScopes = _locationScopes.Value;
		_effectiveScanMode = _scanMode.Value;
		_effectiveDisplayDuration = Mathf.Clamp(_displayDuration.Value, 2f, 60f);
		_effectiveScopes &= ~ThingLocationScope.Luggage;
		if (_selectedLuggageTypes.Count > 0)
		{
			_effectiveScopes |= ThingLocationScope.Luggage;
		}
		if (_displayActive && (flag3 || effectiveScopes != _effectiveScopes))
		{
			RestartSceneDiscovery();
		}
		if (refreshLabels && _displayActive)
		{
			if (restartTimer)
			{
				_hideAt = ((_effectiveScanMode == ThingScanMode.Timed) ? (Time.unscaledTime + Mathf.Max(0.5f, _effectiveDisplayDuration)) : float.PositiveInfinity);
			}
			RefreshLabels();
		}
	}

	private bool IsClientPresetRestricted()
	{
		return ThingPresetSelection.IsClientRestricted(_restrictClientPresets.Value, PhotonNetwork.InRoom, PhotonNetwork.OfflineMode, PhotonNetwork.IsMasterClient);
	}

	private bool TryLoadCatalog()
	{
		if (_catalog.Count > 0)
		{
			return true;
		}
		List<ThingTargetDefinition> list = ThingCatalog.Load();
		if (list.Count == 0 || !list.Any((ThingTargetDefinition definition) => definition.Prefabs.Any()))
		{
			return false;
		}
		_catalog.AddRange(list);
		BuildCatalogIndexes();
		MigratePickupSelections();
		MigratePlacedSceneTargetsToItems();
		BuildBuiltInPresetCache();
		ResolveBuiltInPresetTargets();
		SaveLocalPresets();
		_selectionDirty = true;
		MarkShareDirty(immediate: false);
		RefreshEffectivePresetState(refreshLabels: false, restartTimer: false);
		foreach (ThingTargetDefinition item in _catalog)
		{
			if (!item.IsLuggage && (item.ItemIds.Any(_selectedIds.Contains) || (item.IsSceneTarget && _selectedSceneTargetTypes.Contains(item.SceneTargetType))))
			{
				item.SetSelected(_selectedIds, _selectedLuggageTypes, _selectedSceneTargetTypes, selected: true);
			}
		}
		_selectedItemIds.Value = string.Join(",", (from id in _selectedIds
			orderby id
			select id.ToString()).ToArray());
		_selectedSceneTargetTypesConfig.Value = SerializeSceneTargetTypes(_selectedSceneTargetTypes);
		return true;
	}

	private void BuildBuiltInPresetCache()
	{
		_selectionDirty = true;
		_builtInPresets.Clear();
		ThingPresetDefinition item = ThingPresetFactory.CreateAchievementPreset();
		ThingPresetDefinition thingPresetDefinition = ThingPresetFactory.CreateSurvivalPreset();
		ThingPresetDefinition thingPresetDefinition2 = ThingPresetFactory.CreateAscentEightPreset();
		ThingPresetDefinition thingPresetDefinition3 = ThingPresetFactory.CreatePlayerPlacedPreset();
		ThingPresetFactory.ResolveBuiltInItemTargets(thingPresetDefinition, _catalog);
		ThingPresetFactory.ResolveBuiltInItemTargets(thingPresetDefinition2, _catalog);
		ThingPresetFactory.ResolveBuiltInItemTargets(thingPresetDefinition3, _catalog);
		_builtInPresets.Add(item);
		_builtInPresets.Add(thingPresetDefinition);
		_builtInPresets.Add(thingPresetDefinition2);
		_builtInPresets.Add(thingPresetDefinition3);
	}

	private void ResolveBuiltInPresetTargets()
	{
		foreach (ThingPresetDefinition preset in _localPresets)
		{
			int num = ThingPresetFactory.ResolveBuiltInItemTargets(preset, _catalog);
			if (num > 0)
			{
				List<string> list = (from definition in _catalog
					where definition != null && !definition.IsLuggage && !definition.IsSceneTarget && definition.ItemIds.Any(preset.SelectedItemIds.Contains)
					select definition.GetDisplayName(ThingNameLanguage.English)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy((string value) => value, StringComparer.OrdinalIgnoreCase).ToList();
				string text = "[Presets] Resolved built-in targets for '" + ThingPresetFactory.GetDisplayName(preset) + "' (" + preset.Id + "): addedItemIds=" + num + ", targetGroups=" + list.Count + ", targets=[" + string.Join(", ", list.ToArray()) + "]";
				if (list.Count < 4)
				{
					_log.LogWarning((object)(text + "; expected 4 target groups"));
				}
			}
			else if ((string.Equals(preset.Id, "preset-survival", StringComparison.Ordinal) || string.Equals(preset.Id, "preset-ascent-8", StringComparison.Ordinal) || string.Equals(preset.Id, "preset-player-placed", StringComparison.Ordinal)) && preset.SelectedItemIds.Count == 0)
			{
				_log.LogWarning((object)("[Presets] Built-in target resolution found no items for '" + ThingPresetFactory.GetDisplayName(preset) + "' (" + preset.Id + ")"));
			}
		}
	}

	private void SetThreatWarnings(bool enabled)
	{
		if (_threatWarnings.Value != enabled)
		{
			_threatWarnings.Value = enabled;
			if (!enabled)
			{
				ResetThreatWarnings();
			}
			PersistConfig();
			RefreshPickerSettings();
		}
	}

	private void InstallWarningHooks()
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Expected Obj, but got Unknown
		_warningPlugin = this;
		try
		{
			_harmony.Patch((MethodBase)AccessTools.DeclaredMethod(typeof(Condor), "RPCA_CondorAction", (Type[])null, (Type[])null), (HarmonyMethod)null, new HarmonyMethod(typeof(WhereIsThingPlugin), "OnCondorWarningAction", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		}
		catch (Exception ex)
		{
			_log.LogWarning((object)("Could not observe condor dive warnings. " + ex.Message));
		}
	}

	private void SetWarningSelection(ThreatKind selected)
	{
		if (_warningSelection != selected)
		{
			if (((_warningSelection ^ selected) & ThreatKind.Zombie) != 0)
			{
				_zombieNearby = false;
				_nextZombieCheck = 0f;
			}
			if ((selected & ThreatKind.Condor) == 0)
			{
				_condorWarningUntil = 0f;
			}
			if (selected == ThreatKind.None || ((_announcedWarnings & selected) == 0 && _announcedWarnings != ThreatKind.None))
			{
				StopWarningSound();
			}
			_announcedWarnings &= selected;
			_warningSelection = selected;
		}
	}

	private ZombieManager GetExistingZombieManager()
	{
		GameUtils instance = GameUtils.instance;
		if ((Object)(object)instance == (Object)null)
		{
			return _zombieManager = null;
		}
		if ((Object)(object)_zombieManager == (Object)null || (Object)(object)((Component)_zombieManager).gameObject != (Object)(object)((Component)instance).gameObject)
		{
			((Component)instance).TryGetComponent<ZombieManager>(ref _zombieManager);
		}
		return _zombieManager;
	}

	private bool HasNearbyZombie(Character player)
	{
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Invalid comparison between Unknown and I4
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		ZombieManager existingZombieManager = GetExistingZombieManager();
		if ((Object)(object)existingZombieManager == (Object)null)
		{
			return false;
		}
		List<MushroomZombie> zombies = existingZombieManager.zombies;
		if (zombies == null || zombies.Count == 0)
		{
			return false;
		}
		Vector3 val = (((Object)(object)player.refs?.hip != (Object)null) ? player.refs.hip.transform.position : ((Component)player).transform.position);
		float num = (float)_zombieWarningDistance.Value + (_zombieNearby ? 5f : 0f);
		Character val4 = default;
		for (int i = 0; i < zombies.Count; i++)
		{
			MushroomZombie val2 = zombies[i];
			if (!((Object)(object)val2 == (Object)null) && ((Behaviour)val2).isActiveAndEnabled && val2.isNPCZombie && (int)val2.currentState != 6)
			{
				Vector3 val3 = ((((Component)val2).TryGetComponent<Character>(ref val4) && (Object)(object)val4.refs?.hip != (Object)null) ? val4.refs.hip.transform.position : ((Component)val2).transform.position) - val;
				if (val3.sqrMagnitude <= num * num)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static void OnCondorWarningAction(PhotonView __0, CondorActionType __1)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		WhereIsThingPlugin warningPlugin = _warningPlugin;
		if ((int)__1 != 0 || (Object)(object)warningPlugin == (Object)null || !warningPlugin._enabled.Value || !warningPlugin._threatWarnings.Value || (warningPlugin._warningSelection & ThreatKind.Condor) == 0)
		{
			return;
		}
		warningPlugin.UpdatePhaseContext();
		using (warningPlugin._phaseProfiler.Measure(38))
		{
			Character localCharacter = Character.localCharacter;
			if (!((Object)(object)localCharacter == (Object)null) && !((Object)(object)localCharacter.data == (Object)null) && !localCharacter.data.dead && !((Object)(object)__0 == (Object)null) && !((Object)(object)__0 != (Object)(object)((MonoBehaviourPun)localCharacter).photonView))
			{
				warningPlugin.UseWarningPlayer(localCharacter);
				warningPlugin._condorWarningUntil = Time.unscaledTime + 2f;
			}
		}
	}

	private void UseWarningPlayer(Character player)
	{
		if (_warningPlayer != player)
		{
			ResetThreatWarnings();
			_warningPlayer = player;
		}
	}

	private void ResetThreatWarnings()
	{
		_warningPlayer = null;
		_zombieManager = null;
		_zombieNearby = false;
		_condorWarningUntil = (_nextZombieCheck = (_nextWarningFontTry = (_nextWarningSoundTry = 0f)));
		_drawnWarnings = (_announcedWarnings = ThreatKind.None);
		StopWarningSound();
		HideWarningText();
	}

	private void HideWarningText()
	{
		if ((Object)(object)_warningText != (Object)null && ((Component)_warningText).gameObject.activeSelf)
		{
			((Component)_warningText).gameObject.SetActive(false);
		}
	}

	private void TickThreatWarnings()
	{
		bool flag = (_warningSelection & ThreatKind.Zombie) != 0;
		if (!_threatWarnings.Value || !_enabled.Value || _warningSelection == ThreatKind.None || (!flag && _warningPlayer == null))
		{
			if (_warningPlayer != null)
			{
				ResetThreatWarnings();
			}
			return;
		}
		Character localCharacter = Character.localCharacter;
		if ((Object)(object)localCharacter == (Object)null || (Object)(object)localCharacter.data == (Object)null || localCharacter.data.dead)
		{
			if (_warningPlayer != null)
			{
				ResetThreatWarnings();
			}
			return;
		}
		UseWarningPlayer(localCharacter);
		float unscaledTime = Time.unscaledTime;
		if (flag && unscaledTime >= _nextZombieCheck)
		{
			_nextZombieCheck = unscaledTime + 0.25f;
			using (_phaseProfiler.Measure(36))
			{
				_zombieNearby = HasNearbyZombie(localCharacter);
			}
		}
		ThreatKind threatKind = ThreatKind.None;
		if (unscaledTime < _condorWarningUntil)
		{
			threatKind |= ThreatKind.Condor;
		}
		if (_zombieNearby)
		{
			threatKind |= ThreatKind.Zombie;
		}
		if (threatKind == ThreatKind.None)
		{
			_nextWarningSoundTry = 0f;
			if (!flag && ((Object)(object)_warningAudio == (Object)null || !_warningAudio.isPlaying))
			{
				_warningPlayer = null;
			}
		}
		_announcedWarnings &= threatKind;
		if ((threatKind & ~_announcedWarnings) != 0 && unscaledTime >= _nextWarningSoundTry)
		{
			if (TryPlayWarningSound(threatKind & ~_announcedWarnings))
			{
				_announcedWarnings = threatKind;
			}
			else
			{
				_nextWarningSoundTry = unscaledTime + 1f;
			}
		}
		bool flag2 = threatKind != ThreatKind.None && ThingUi.IsChinese;
		if ((threatKind == _drawnWarnings && (threatKind == ThreatKind.None || flag2 == _warningChinese)) || (threatKind != ThreatKind.None && unscaledTime < _nextWarningFontTry))
		{
			return;
		}
		using (_phaseProfiler.Measure(37))
		{
			DrawThreatWarnings(threatKind, flag2, unscaledTime);
		}
	}

	private void CacheLavaWarningSound()
	{
		GUIManager instance = GUIManager.instance;
		if (!((Object)(object)instance == (Object)null) && !((Object)(object)instance.lavaRises == (Object)null) && (!((Object)(object)_warningAudioGui == (Object)(object)instance) || !((Object)(object)_lavaSound != (Object)null)))
		{
			Transform val = instance.lavaRises.transform.Find("SFX");
			_lavaSound = (((Object)(object)val != (Object)null) ? ((Component)val).GetComponent<AudioSource>() : null);
			_warningAudioGui = instance;
		}
	}

	private bool TryPlayWarningSound(ThreatKind started)
	{
		using (_phaseProfiler.Measure(39))
		{
			if (!PrepareWarningSound())
			{
				return false;
			}
		}
		int stage = (((started & ThreatKind.Condor) != 0) ? 40 : 41);
		using (_phaseProfiler.Measure(stage))
		{
			_warningAudio.Play();
		}
		return true;
	}

	private bool PrepareWarningSound()
	{
		CacheLavaWarningSound();
		if ((Object)(object)_canvas == (Object)null || (Object)(object)_lavaSound == (Object)null || (Object)(object)_warningAudioGui == (Object)null || (Object)(object)_warningAudioGui != (Object)(object)GUIManager.instance)
		{
			return false;
		}
		AudioClip clip = _lavaSound.clip;
		if ((Object)(object)clip == (Object)null)
		{
			return false;
		}
		if ((Object)(object)_warningAudio == (Object)null)
		{
			_warningAudio = ((Component)_canvas).gameObject.AddComponent<AudioSource>();
			_warningAudio.playOnAwake = false;
			_warningAudio.spatialBlend = 0f;
			_warningAudio.loop = false;
		}
		_warningAudio.clip = clip;
		_warningAudio.outputAudioMixerGroup = _lavaSound.outputAudioMixerGroup;
		_warningAudio.volume = _lavaSound.volume;
		_warningAudio.pitch = _lavaSound.pitch;
		return true;
	}

	private void StopWarningSound()
	{
		if ((Object)(object)_warningAudio != (Object)null && _warningAudio.isPlaying)
		{
			_warningAudio.Stop();
		}
	}

	private void DrawThreatWarnings(ThreatKind visible, bool chinese, float now)
	{
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Expected Obj, but got Unknown
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		if (visible == ThreatKind.None)
		{
			HideWarningText();
		}
		else
		{
			if ((Object)(object)_canvas == (Object)null)
			{
				return;
			}
			TMP_FontAsset val = (((Object)(object)_font != (Object)null) ? _font : FontHelper.GetChineseCapable());
			if ((Object)(object)val == (Object)null)
			{
				_nextWarningFontTry = now + 1f;
				return;
			}
			_font = val;
			if ((Object)(object)_warningText == (Object)null)
			{
				GameObject val2 = new GameObject("WhereIsThingThreatWarnings", new Type[1] { typeof(RectTransform) });
				val2.transform.SetParent(((Component)_canvas).transform, false);
				_warningText = val2.AddComponent<TextMeshProUGUI>();
				RectTransform rectTransform = ((TMP_Text)_warningText).rectTransform;
				rectTransform.anchorMin = new Vector2(0.04f, 0.84f);
				rectTransform.anchorMax = new Vector2(0.96f, 0.84f);
				rectTransform.sizeDelta = new Vector2(0f, 210f);
				((TMP_Text)_warningText).alignment = (TextAlignmentOptions)514;
				((TMP_Text)_warningText).fontSize = 60f;
				((TMP_Text)_warningText).fontStyle = (FontStyles)1;
				((Graphic)_warningText).color = Color32.op_Implicit(new Color32(byte.MaxValue, (byte)48, (byte)48, byte.MaxValue));
				((Graphic)_warningText).raycastTarget = false;
			}
			if ((Object)(object)((TMP_Text)_warningText).font != (Object)(object)val || !Mathf.Approximately(((TMP_Text)_warningText).outlineWidth, 0.08f))
			{
				((TMP_Text)_warningText).font = val;
				((TMP_Text)_warningText).outlineColor = new Color32((byte)30, (byte)0, (byte)0, byte.MaxValue);
				((TMP_Text)_warningText).outlineWidth = 0.08f;
			}
			((TMP_Text)_warningText).text = ThreatWarnings.Message(visible, chinese);
			((Component)_warningText).gameObject.SetActive(true);
		}
		_drawnWarnings = visible;
		_warningChinese = chinese;
	}
}
