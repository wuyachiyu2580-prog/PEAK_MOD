using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Photon.Pun;

namespace UnityEngine
{
    public static class Mathf
    {
        public static float Clamp(float v,float a,float b)=>Math.Min(Math.Max(v,a),b);
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static float Min(float a,float b)=>Math.Min(a,b);
        public static int Min(int a,int b)=>Math.Min(a,b);
        public static float Round(float value)=>(float)Math.Round(value);
        public static bool Approximately(float a,float b)=>Math.Abs(a-b)<0.00001f;
    }
    public enum KeyCode { C, Escape, LeftAlt }
    public static class Input
    {
        public static HashSet<KeyCode> Down=new();
        public static bool GetKeyDown(KeyCode key)=>Down.Contains(key);
    }
    public class Light:Component {}
    public class Camera:Component { public static Camera main; }
    public static class Screen { public static int width=1920,height=1080; }
    public struct Vector2
    {
        public float x,y;
        public Vector2(float a,float b){x=a;y=b;}
        public static Vector2 zero=>new(0,0);
    }
}
namespace ExitGames.Client.Photon
{
    public class Hashtable:Dictionary<string,object>
    {
        public new object this[string key] { get=>TryGetValue(key,out var v)?v:null; set=>base[key]=value; }
    }
}
namespace Photon.Realtime
{
    public class Player { public int ActorNumber; }
    public class Room
    {
        public string Name;
        public ExitGames.Client.Photon.Hashtable CustomProperties=new();
        public int PublishCalls,Failures;
        public bool Deferred;
        private ExitGames.Client.Photon.Hashtable pending;
        public bool SetCustomProperties(ExitGames.Client.Photon.Hashtable values)
        {
            PublishCalls++;
            if(Failures>0){Failures--;return false;}
            pending=new();foreach(var pair in values)pending[pair.Key]=pair.Value;
            if(!Deferred)Echo();
            return true;
        }
        public void Echo(){foreach(var pair in pending)CustomProperties[pair.Key]=pair.Value;pending=null;}
    }
}
namespace Photon.Pun
{
    public class PhotonView:Component { public int ViewID; }
    public static class PhotonNetwork
    {
        public static bool InRoom=true,OfflineMode,IsMasterClient=true;
        public static Photon.Realtime.Room CurrentRoom;
        public static Photon.Realtime.Player LocalPlayer=new(){ActorNumber=1},MasterClient=LocalPlayer;
    }
}
public class DayNightManager { public static DayNightManager instance; public Transform earth; public Light sun, moon; public float specialDaySunBlend; }
namespace TrueFinalAscent
{
    internal static class FinalAscentShockFrostGalaxyNight
    {
        private static Transform _earth;
        private static Quaternion _nightTurn;
        private static int _armed=-1;
        private static bool _swapped;
        internal static void Configure(Transform earth,Quaternion nightTurn,int armed,bool swapped)
        { _earth=earth;_nightTurn=nightTurn;_armed=armed;_swapped=swapped; }
    }
}
public class Rope:Component {}
public class DisableBasedOnRunSettings:Component { public RunSettings.SETTINGTYPE disableIfSettingDisabled; }
public class Condor : UnityEngine.Component { public UnityEngine.Component rb; public enum CondorActionType { Swoop, Carry, LetGo, GiveUp } }
public class WindAffectedStatusEmitter : Component { public bool emitterDisabledByWind; }
public static class RunSettings { public enum SETTINGTYPE { Hazard_Urchins, Hazard_ExplodingMushrooms, Hazard_Geysers, Hazard_TrapChest, Hazard_SporeClouds, Hazard_Jellyfish } }
public class TumbleWeed : Component { }
public class Spider : Component { }
public class BeeSwarm : Component { }
public class Scoutmaster : Component { }
public class Antlion : Component { }
public class VenusFlyTrap : Component { }
public class Tornado : Component { }
public class ArrowShooter : Component { }
public class SwingingAxe : Component { }
public class SlipperyJellyfish : Component { }
namespace Peak
{
    public class MovingSawBlade : Component { }
    public class SpikeRoller : Component { }
    public static class GloomSafeZone { public static readonly List<GhostFire> ALL_GLOOM_SAFE_ZONES = new(); }
    public class GhostBall : Component { }
    public class GhostBallSpawner { public static GhostBallSpawner Instance; public GhostBall currentGhostBall; }
}
public class TriggerEvent:Component {}
public class TimeEvent:Component {}
public class MultipleGroundPoints:Component {}
public class SpineCheck:Component {}
public class RopeAnchor:Component {}
public class ClimbHandle:Component {}
namespace WhereIsThing
{
    public class TestWindow
    {
        public bool IsOpen;
        public void Close()=>IsOpen=false;
        public void Tick(){}
        public void RefreshColorSwatches(){}
    }
    internal sealed class TestCanvas : Component { public float scaleFactor=1f; }
    internal static class FontHelper { internal static object GetChineseCapable() => new object(); }
    internal sealed class ThingPresetPickerWindow : TestPicker
    {
        internal ThingPresetPickerWindow(TestCanvas canvas, object font) { }
    }
    internal partial class TestPicker
    {
        private bool _isOpen;
        private class Overlay { public bool activeSelf; }
        private Overlay _renameOverlay=new();
        public bool IsOpen {get=>_isOpen;set=>_isOpen=value;}
        public bool RenameOpen {get=>_renameOverlay.activeSelf;set=>_renameOverlay.activeSelf=value;}
        public int SettingsRefreshes;
        public void RefreshPaletteCaption(){}
        private void MaintainCursor(){}
        private void CloseRenameDialog()=>_renameOverlay.activeSelf=false;
        public void Close(){_isOpen=false;CloseRenameDialog();}
        public void RefreshActivePresets(IEnumerable<string> ids) { }
        public void RefreshSettings(ThingLocationScope s,ThingScanMode m,float d,float max,bool owner,ThingMapScope map,bool warnings,int nearestCount,bool nearestPerItemType)=>SettingsRefreshes++;
    }
    public class ThingLabel
    {
        public string Key;
        public bool IsValid=true;
        public int Updates;
        internal int ColorId, ColorCategory, Rgb = -1;
        internal Transform Anchor;
        internal LinkedListNode<ThingLabel> ColorNode;
        internal Func<string> TitleProvider;
        internal string Title;
        internal void RefreshContent() => Title = TitleProvider();
        internal void Tint(int rgb) => Rgb = rgb;
        internal bool Update(Camera c,Vector3 p,float d,bool offscreen,Vector2 center,float edge,ProjectionProfiler timing = null){Updates++;timing?.PositionDone();return true;}
    }
    internal partial class TestLabelText
    {
        private bool _hasTextState,_lastPlaceAboveTarget;
        private bool _sky;
        private string _lastTitle="",_lastOwner="",_lastDistance="";
        private float _fontSize=22;
        private const float OwnerFontScale=.78f,DistanceFontScale=.78f,SkyLabelFontScale=3f,RowGap=1;
        public sealed class Text {public string text; public float height;}
        private readonly Text _mainTitle=new(),_mainOwner=new(),_mainDistance=new();
        public int LayoutWrites;
        public bool Sky { set { _sky=value; InvalidateStyle(); } }
        public float TitleHeight=>_mainTitle.height;
        private int CountLines(string value)=>1+(value??"").Count(c=>c=='\n');
        private void SetTextPart(Text text,string value,bool enabled,float y,float height,Vector2 pivot,Vector2 pos)
        {LayoutWrites++;text.text=value;text.height=height;}
        public void Render(string t,string o,string d,bool above, ProjectionProfiler timing = null)=>SetText(t,o,d,above,timing);
        public string Distance=>_mainDistance.text;
        public void InvalidateStyle()=>_hasTextState=false;
    }
    public sealed partial class WhereIsThingPlugin
    {
        private DisableBasedOnRunSettings[] _worldHazards = Array.Empty<DisableBasedOnRunSettings>();
        private int _nativeHazardQueries;
        private Condor[] _worldCondors = Array.Empty<Condor>();
        private int _nativeCondorQueries;
        private Peak.SpikeTrap[] _worldSpikes = Array.Empty<Peak.SpikeTrap>();
        private int _nativeSpikeQueries;
        private const int SpikeQueryStage = 42;
        private const int RunSettingQueryStage = 26, CondorStage = 34, CondorQueryStage = 35;
        private T[] FindObjectsByType<T>(FindObjectsInactive inactive, FindObjectsSortMode sort)
        {
            if (typeof(T) == typeof(Condor)) { _nativeCondorQueries++; return (T[])(object)_worldCondors.Clone(); }
            if (typeof(T) == typeof(Peak.SpikeTrap)) { _nativeSpikeQueries++; return (T[])(object)_worldSpikes.Clone(); }
            _nativeHazardQueries++;
            return _worldHazards.OfType<T>().ToArray();
        }
        private const int StatueParentsStage = 30, StatueFragmentStage = 31;
        private static bool HasObjectNameInHierarchy(Component target, params string[] names) =>
            names.Any(name => target.gameObject.name.Contains(name));
        private static bool HasComponentInHierarchy<T>(Component target) where T : Component => target.GetComponent<T>() != null;
        private static Vector3 GetMultipleGroundPointsPosition(Component target) => target.transform.position;
        private readonly TestSetting<bool> _scanStallLogging = new();
        private readonly ScanStallLog _scanStalls = new(_ => { });
        private readonly TestSetting<bool> _phaseTimingOnScan = new(), _debugPhaseTiming = new();
        private readonly TestSetting<int> _debugPhaseTimingSeconds = new() { Value = 45 };
        private readonly List<string> _timingReports = new();
        private Action<string> _phaseTimingOutput;
        private bool _scanKeyTimingActive;
        private readonly List<string> _diagnosticLines = new();
        private void WriteScanDiagnostic(string line) => _diagnosticLines.Add(line);
        private void ReportPhaseTiming(string report) => _timingReports.Add(report);
        private int _sceneGeneration;
        private const int ShareProtocolVersion=2,PresetSchemaVersion=7,SceneDiscoveryStepCount=21,CreateLabelStage=32;
        private TestSetting<int> _nearestItemCount = new();
        private TestSetting<bool> _nearestPerItemType = new() { Value = true };
        private int _emptyPresetHints;
        private void ShowEmptyPresetHint() => _emptyPresetHints++;
        private const float NetworkDiscoveryInterval=.5f;
        private const int ClassificationRetriesPerFrame=32;
        private const double ClassificationRetryBudgetMilliseconds=.25;
        private static readonly float[] ClassificationRetryDelays={.05f,.15f,.30f,.50f,1f,2f};
        private const string ShareModePropertyKey="WIT.ShareMode",ShareProtocolPropertyKey="WIT.Protocol",
            ShareActorPropertyKey="WIT.Actor",ShareHashPropertyKey="WIT.Hash",SharePayloadPropertyKey="WIT.Payload";
        private bool _shareDirty=true,_sessionValid,_labelPlacedFromItemSelection,_displayActive,_lastObservedClientRestriction;
        private string _lastPublishedSharePayload="",_lastPublishedShareHash="",_editingPresetId="";
        private float _lastPublishAt=-10,_sessionStaleUntil=-1,_hideAt;
        private int _sessionSourceActor=-1;
        private ThingPresetShareMode _lastObservedShareMode=ThingPresetShareMode.PublishedPresets;
        private List<ThingPresetDefinition> _sessionPresets=new(),_builtInPresets=new();
        private List<string> _activeLocalPresetIds=new(){"test"};
        private string PrimaryLocalPresetId=>_activeLocalPresetIds.FirstOrDefault()??"";
        private string _selectedSharedPresetId="";
        private Dictionary<int,string> _ownerNamesByActor=new();
        private TestSetting<bool> _restrictClientPresets=new(){Value=true},_enabled=new(){Value=true},_showOwnerNames=new(),_showOffscreen=new();
        private TestSetting<ThingPresetShareMode> _shareModeConfig=new(){Value=ThingPresetShareMode.PublishedPresets};
        private TestSetting<ThingLocationScope> _locationScopes=new(){Value=ThingLocationScope.Ground};
        private TestSetting<ThingScanMode> _scanMode=new(){Value=ThingScanMode.Timed};
        private TestSetting<float> _displayDuration=new(){Value=8},_maxDistance=new(){Value=500};
        private TestSetting<ThingMapScope> _mapScope=new();
        private TestSetting<KeyCode> _windowKey=new(){Value=KeyCode.C},_scanKey=new(){Value=KeyCode.C};
        private TestSetting<string> _selectedSharedPresetIdConfig=new(),_selectedItemIds=new(),_selectedSceneTargetTypesConfig=new(),
            _localPresetsConfig=new(),_activeLocalPresetIdsConfig=new(),_activeLocalPresetIdConfig=new(),_selectedLuggageTypesConfig=new();
        private TestSetting<int> _presetSchemaVersion=new();
        private TestSetting<bool> _selectedLuggage=new();
        private ThingScanMode _effectiveScanMode;
        private float _effectiveDisplayDuration,_nextRefresh,_nextSceneDiscovery,_nextCameraCheck;
        private TestWindow _window=new();
        private TestPicker _pickerWindow=new();
        private int _refreshCount,_pickerCount,_clearCount,_sceneDiscoveryStep;
        private Dictionary<string,ThingLabel> _labels=new();
        private List<ThingLabel> _labelUpdateBuffer=new();
        private List<string> _labelKeyRemovalBuffer=new();
        private List<NetworkObjectRecord> _classificationRetries=new();
        private Dictionary<int,NetworkObjectRecord> _networkObjects=new();
        private int _classificationRetryCursor;
        private NetworkObjectRecord _nextClassification,_lastSynced;
        private NetworkObjectRecord BuildNetworkObjectRecord(PhotonView view)=>_nextClassification;
        private void SyncNetworkObject(NetworkObjectRecord record)=>_lastSynced=record;
        private ThingSegmentFilter _segmentFilter=new();
        private int _observedSegmentRevision;
        private ThingMapScope _observedMapScope;
        private Camera _mainCamera;
        private void RefreshLabels()=>_refreshCount++;
        private void OpenPresetPicker(InputDiagnostics timing = null){_pickerCount++;_pickerWindow.IsOpen=true;_pickerWindow.RenameOpen=false;}
        private int _configSaves;
        private void PersistConfig() => _configSaves++;
        private readonly HashSet<ushort> _catalogItemIds = new(), _amuletIds = new();
        private readonly Item[] _amuletByIndex = new Item[4];
        private readonly Dictionary<string, Item> _itemDefinitionsByPrefabName = new();
        private readonly HashSet<Peak.PropSpawner_AmuletStatues> _visitedStatues = new();
        private readonly List<Peak.PropSpawner_AmuletStatues> _statueParents = new();
        private static string NormalizeObjectName(string name) => name.ToLowerInvariant();
        private void BuildPlacedSourceIndexes() { }
        private bool IsWithinLabelRange(Transform target)=>true;
        private void UpdateLabelStyleIfChanged(){}
        private bool IsAltHeld()=>Input.Down.Contains(KeyCode.LeftAlt);
        private object _font;
        private void ClearLabels(){ResetNearestItems();_clearCount++;_labels.Clear();Labels.Clear();}
        private void RemoveRenderedLabel(string key) { if (_labels.TryGetValue(key,out var label)) { ForgetLabelColor(label); _labels.Remove(key); } }
        private static bool TickPaletteWindow() => false;
        private readonly Dictionary<int,int> _colorAliases = new(), _colorCategories = new();
        private TestSetting<string> _localColors = new();
        private readonly TestConfig Config = new();
        private class TestConfig { public bool SaveOnConfigSet; }
        private readonly LabelPalette _palette = new();
        private readonly LinkedList<ThingLabel> _colorLabels = new();
        private LinkedListNode<ThingLabel> _nextColor;
        private void CreateColoredLabel(string key, Transform target, Func<string> title, Func<bool> valid,
            Func<Vector3> position, Func<string> owner, int colorId, bool sky, Func<Vector3> skyDirectionProvider = null)
        {
            var label = new ThingLabel { Key=key, Anchor=target, ColorId=colorId, TitleProvider=title };
            label.RefreshContent();
            _labels.Add(key, label);
        }
    private TestCanvas _canvas = new();
        private object _labelFont = new();
        private int _photonSteps;
        private void ProcessPhotonDiscovery() => _photonSteps++;
        private const int RunSettingsStep = 17, CondorStep = 20;
        private void RefreshMobLabels() { }
        private const float FullValidationInterval = 5f;
        private readonly SceneComponentIndex<FakeItem> _scenePickups = new();
        private static SceneComponentIndex<FakeItem> _awakePickupIndex;
        private string _pickupPass;
    }
}
