using System;
using System.Collections.Generic;
using System.Linq;

// Minimal test doubles: no game assemblies or native Unity calls are loaded.
namespace UnityEngine
{
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z) { this.x=x;this.y=y;this.z=z; }
        public static Vector3 zero => new Vector3(0,0,0);
        public float sqrMagnitude => x*x+y*y+z*z;
        public static Vector3 operator -(Vector3 a,Vector3 b) => new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator +(Vector3 a,Vector3 b) => new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator *(Vector3 a,float b) => new Vector3(a.x*b,a.y*b,a.z*b);
        public static Vector3 up=>new Vector3(0,1,0);public static Vector3 down=>new Vector3(0,-1,0);
        public static Vector3 forward=>new Vector3(0,0,1);
        public static Vector3 operator -(Vector3 value)=>new Vector3(-value.x,-value.y,-value.z);
    }
    public struct Quaternion
    {
        public float x,y,z,w;
        public Quaternion(float x,float y,float z,float w){this.x=x;this.y=y;this.z=z;this.w=w;}
        public static Quaternion identity=>new Quaternion(0,0,0,1);
        public static Quaternion AngleAxis(float degrees,Vector3 axis)
        {
            float length=(float)Math.Sqrt(axis.x*axis.x+axis.y*axis.y+axis.z*axis.z);
            float half=degrees*(float)Math.PI/360f,scale=(float)Math.Sin(half)/length;
            return new Quaternion(axis.x*scale,axis.y*scale,axis.z*scale,(float)Math.Cos(half));
        }
        public static Quaternion Inverse(Quaternion value)
        {
            float length=value.x*value.x+value.y*value.y+value.z*value.z+value.w*value.w;
            return new Quaternion(-value.x/length,-value.y/length,-value.z/length,value.w/length);
        }
        public static Quaternion operator *(Quaternion a,Quaternion b)=>new Quaternion(
            a.w*b.x+a.x*b.w+a.y*b.z-a.z*b.y,
            a.w*b.y-a.x*b.z+a.y*b.w+a.z*b.x,
            a.w*b.z+a.x*b.y-a.y*b.x+a.z*b.w,
            a.w*b.w-a.x*b.x-a.y*b.y-a.z*b.z);
        public static Vector3 operator *(Quaternion q,Vector3 v)
        {
            float xx=q.x*q.x,yy=q.y*q.y,zz=q.z*q.z,xy=q.x*q.y,xz=q.x*q.z,yz=q.y*q.z;
            float wx=q.w*q.x,wy=q.w*q.y,wz=q.w*q.z;
            return new Vector3((1f-2f*(yy+zz))*v.x+2f*(xy-wz)*v.y+2f*(xz+wy)*v.z,
                2f*(xy+wz)*v.x+(1f-2f*(xx+zz))*v.y+2f*(yz-wx)*v.z,
                2f*(xz-wy)*v.x+2f*(yz+wx)*v.y+(1f-2f*(xx+yy))*v.z);
        }
    }
    public class Component
    {
        public HideFlags hideFlags;
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public bool isActiveAndEnabled = true;
        public Component() { gameObject=new GameObject(); gameObject.Components.Add(this); }
        protected Component(GameObject obj) { gameObject=obj; }
        public T GetComponent<T>() where T:class
        {
            foreach (var component in gameObject.Components) if (component is T match) return match;
            return null;
        }
        public bool TryGetComponent<T>(out T result) where T:class { result = GetComponent<T>(); return result != null; }
        public void GetComponentsInParent<T>(bool inactive, List<T> results) where T:class
        {
            results.Clear();
            for (var t=transform;t!=null;t=t.parent)
                if (inactive || t.gameObject.activeInHierarchy) results.AddRange(t.gameObject.Components.OfType<T>());
        }
        public T GetComponentInParent<T>(bool inactive=false) where T:class
        {
            for(Transform t=transform;t!=null;t=t.parent) { var value=t.GetComponent<T>();if(value!=null)return value; }
            return null;
        }
        public T GetComponentInChildren<T>(bool inactive=false) where T:class => GetComponent<T>();
        public void GetComponentsInChildren<T>(bool inactive, List<T> results) where T:class
        {
            results.Clear();
            CollectChildren(gameObject, inactive, results);
        }
        private static void CollectChildren<T>(GameObject obj, bool inactive, List<T> results) where T:class
        {
            foreach (var component in obj.Components) if (component is T match) results.Add(match);
            foreach (var child in obj.transform.Children)
                if (inactive || child.gameObject.activeInHierarchy) CollectChildren(child.gameObject, inactive, results);
        }
        public int GetInstanceID() => GetHashCode();
    }
    public class GameObject
    {
        public HideFlags hideFlags;
        public string name=""; public bool activeInHierarchy=true; public string tag="";
        public Transform transform; public Scene scene=new Scene();
        public List<Component> Components=new List<Component>();
        public GameObject() { transform=new Transform(this);Components.Add(transform); }
        public T AddComponent<T>() where T:Component,new() { var component = new T { gameObject = this }; Components.Add(component); return component; }
        public bool CompareTag(string value)=>tag==value;
        public bool TryGetComponent<T>(out T result) where T:class { result = Components.OfType<T>().FirstOrDefault(); return result != null; }
        public T[] GetComponentsInChildren<T>(bool inactive) where T:class => Components.OfType<T>()
            .Concat(transform.Children.Where(c=>inactive || c.gameObject.activeInHierarchy)
                .SelectMany(c=>c.gameObject.GetComponentsInChildren<T>(inactive))).ToArray();
    }
    public class Scene { public bool Valid = true; public bool IsValid()=>Valid; }
    public class Transform:Component
    {
        private Transform _parent;
        internal readonly List<Transform> Children = new();
        public Transform parent { get=>_parent; set { _parent?.Children.Remove(this); _parent=value; _parent?.Children.Add(this); } }
        public int childCount => Children.Count;
        public Transform Find(string name) => Children.FirstOrDefault(child => child.gameObject.name == name);
        public Transform GetChild(int i) => Children[i];
        public Vector3 position;
        private Quaternion _localRotation=Quaternion.identity;
        public Quaternion localRotation { get=>_localRotation; set=>_localRotation=value; }
        public Quaternion rotation
        {
            get=>parent==null?_localRotation:parent.rotation*_localRotation;
            set=>_localRotation=parent==null?value:Quaternion.Inverse(parent.rotation)*value;
        }
        public Vector3 forward=>rotation*Vector3.forward;
        public Transform(GameObject obj):base(obj) {}
        public bool IsChildOf(Transform root) { for(var t=parent;t!=null;t=t.parent)if(t==root)return true;return false; }
    }
    public static class Time { public static float unscaledTime; public static int frameCount; public static float realtimeSinceStartup => unscaledTime; }
    public enum FindObjectsSortMode { None }
    public enum FindObjectsInactive { Include, Exclude }
    [Flags] public enum HideFlags { None=0, DontSave=52 }
    public struct RaycastHit { public Transform transform; public float distance; }
    public enum QueryTriggerInteraction { Ignore }
    public static class Physics
    {
        public const int DefaultRaycastLayers=-5; public static RaycastHit[] Hits=Array.Empty<RaycastHit>();
        public static int RaycastNonAlloc(Vector3 origin,Vector3 direction,RaycastHit[] results,float distance,int mask,QueryTriggerInteraction query)
        { Array.Copy(Hits,results,Hits.Length);return Hits.Length; }
    }
}
namespace Zorro.Core
{
    public static class Singleton<T> { public static T Instance; }
    public static class SingletonAsset<T> { public static T Instance; }
}
public class UIData { public string itemName; public bool canPocket=true,canBackpack=true; }
public class Flare:UnityEngine.Component {}
public enum ItemState { Ground,Held }
public class Item:UnityEngine.Component
{
    [Flags] public enum ItemTags { ScoutAmulet=1,GoldenIdol=2,BingBong=4,Mystical=8,PackagedFood=16,Berry=32,Mushroom=64,GourmandRequirement=128,Bird=256 }
    public static List<Item> ALL_ITEMS=new List<Item>();
    public ushort itemID; public Item isSecretlyOtherItemPrefab; public UIData UIData=new UIData();
    public ItemTags itemTags; public ItemState itemState; public string GameNameOverride; public bool blockInteraction;
    public string GetName()=>GameNameOverride??LocalizedText.GetText(LocalizedText.GetNameIndex(UIData.itemName),LocalizedText.CURRENT_LANGUAGE);
}
public class FakeItem:UnityEngine.Component { public Item realItemPrefab; public bool pickedUp; }
namespace Peak
{
    public class PropSpawner_AmuletStatues:UnityEngine.Component { public int statueIndex; public UnityEngine.GameObject[] props; }
    public class AmuletBase:UnityEngine.Component { public int amuletIndex; }
    public class SpikeTrap:UnityEngine.Component { }
}
public class OrbThatMakesYouSleepy:UnityEngine.Component { public FakeItem fakeBerry; }
public class ItemDatabase { public Dictionary<ushort,Item> itemLookup=new Dictionary<ushort,Item>(); }
[Flags] public enum SpawnPool { LuggageBeach=1,LuggageJungle=2,LuggageTundra=4,LuggageCaldera=8,LuggageClimber=16,LuggageAncient=32,LuggageMesa=64,LuggageRoots=128,LuggageGloom=256,LuggageCitadel=512,LuggageClown=1024 }
public class Spawner:UnityEngine.Component { public enum SpawnMode { SingleItem, SpawnPool, HeightBasedSpawnPools, Guidebook } public SpawnMode spawnMode; public SpawnPool spawnPool; public SpawnPool effectiveSpawnPool; public bool useEffectiveSpawnPool; protected SpawnPool GetSpawnPool()=>useEffectiveSpawnPool?effectiveSpawnPool:spawnPool; }
public class Luggage:Spawner { public static List<Luggage> ALL_LUGGAGE = new(); public bool IsOpen; public UnityEngine.Vector3 Center()=>transform.position; public string GetName()=>gameObject.name; }
public class RespawnChest:Luggage {}
public class LuggageCursed:Luggage {}
public class GhostFire:UnityEngine.Component { public bool isLit; public string displayNameIndex="FIRE";public string GetName()=>"Fire"; }
public class StatusField:UnityEngine.Component {}
namespace Peak { public class EarlyWorm:UnityEngine.Component {} public class TrickLuggage:UnityEngine.Component { public StatusField statusField; } }
public static class LocalizedText
{
    public enum Language { English,SimplifiedChinese,TraditionalChinese,French }
    public static Language CURRENT_LANGUAGE;
    public static Dictionary<string,string[]> Names=new Dictionary<string,string[]>();
    public static string GetNameIndex(string name)=>"NAME_"+name.ToUpperInvariant();
    public static string GetText(string name,Language language) => Names.TryGetValue(name,out var values)?values[(int)language]:"LOC: "+name;
}
public class Biome { public enum BiomeType { Shore,Tropics,Alpine,Volcano,Peak,Void } }
public class MapHandler
{
    public class MapSegment { public UnityEngine.GameObject segmentParent,segmentCampfire;public Biome.BiomeType biome; }
    public MapSegment[] segments; public int Current;
    public static MapSegment CurrentMapSegment => Zorro.Core.Singleton<MapHandler>.Instance.segments[Zorro.Core.Singleton<MapHandler>.Instance.Current];
}
public class MountainProgressHandler
{
    public class ProgressPoint { public UnityEngine.Transform transform; public Biome.BiomeType biome; }
    public ProgressPoint[] progressPoints;
}
public partial class Character:UnityEngine.Component { public static Character localCharacter;public UnityEngine.Vector3 Center=>transform.position; }
namespace WhereIsThing
{
    public class TestSetting<T> { public T Value; }
    public class TestLog { public void LogInfo(string text) {} public void LogWarning(string text) {} }
    public sealed partial class WhereIsThingPlugin
    {
        private static int SceneColorId(ThingSceneTargetType type) => 65536 + (int)type;
        private static int LuggageColorId(ThingLuggageType type) => 131072 + (int)type;
        internal ThingLocationScope _effectiveScopes=ThingLocationScope.Ground;
        internal List<ThingTargetDefinition> _catalog=new List<ThingTargetDefinition>();
        internal HashSet<ushort> _selectedIds=new HashSet<ushort>();
        internal HashSet<ThingLuggageType> _selectedLuggageTypes=new HashSet<ThingLuggageType>();
        internal HashSet<ThingSceneTargetType> _selectedSceneTargetTypes=new HashSet<ThingSceneTargetType>();
        internal List<ThingPresetDefinition> _localPresets=new List<ThingPresetDefinition>();
        internal TestSetting<int> _pickupIdentityVersion=new TestSetting<int>();
        internal TestSetting<ThingNameLanguage> _nameLanguage=new TestSetting<ThingNameLanguage>();
        internal TestLog _log=new TestLog();
        internal Dictionary<string,(UnityEngine.Transform target,Func<string> title,Func<bool> valid)> Labels=new();
        private const int NetworkObjectsPerFrame = 128;
        private const double DiscoveryBudgetMilliseconds = 0.75;
        internal static List<FakeItem> FakeItems=new();
        internal static List<OrbThatMakesYouSleepy> NapberryPlants=new();
        private T[] FindObjectsByType<T>(UnityEngine.FindObjectsSortMode sort)=>FakeItems.Cast<UnityEngine.Component>().Concat(NapberryPlants).OfType<T>().ToArray();
        private LabelOutcome AddLabel(string key,UnityEngine.Transform target,Func<string> title,Func<bool> valid,Func<UnityEngine.Vector3> position=null, int colorId=-1, bool nearestItem=false)
        { if (Labels.ContainsKey(key)) return LabelOutcome.Reused; Labels[key]=(target,title,valid); return LabelOutcome.Created; }
        private BoundedPhaseProfiler _phaseProfiler=new BoundedPhaseProfiler("Update","Network","Retry","Cleanup","Refresh","Projection");
        private readonly SceneComponentIndex<FakeItem> _testPickups = new();
        private void SkipPickupPass(string path) => _testPickups.RestartPass();
        private bool VisitScenePickups(string path, Action<FakeItem> visit) => _testPickups.VisitBatch(visit, 128, double.PositiveInfinity);
        internal void Plants()
        {
            IndexRootPlantIds();
            if (!_testPickups.Seeded) _testPickups.Seed(FakeItems.ToArray());
            RefreshRootPlantItems();
            while (!RefreshRootPlantFakeItems()) { }
        }
        internal void NewPickup(FakeItem item) => _testPickups.Observe(item);
        private OrbThatMakesYouSleepy[] FindNapberryPlants() => NapberryPlants.ToArray();
        internal void Napberries() { while (!RefreshNapberryPlants()) { } }
        internal void Migrate()=>MigratePickupSelections();
        internal void Chest(Luggage luggage)=>RefreshLuggageLabel(luggage);
    }
}
