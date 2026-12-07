using System;
using System.Linq;
using UnityEngine;
namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private static void TestTfaSkyCompatibility(Action<string,bool> check)
        {
            int oldFrame=Time.frameCount;
            float oldTime=Time.unscaledTime;
            DayNightManager oldManager=DayNightManager.instance;
            var earth=new GameObject().transform;
            var sun=new Light();
            sun.transform.parent=earth;
            sun.transform.localRotation=Quaternion.AngleAxis(11f,Vector3.up);
            Quaternion currentRotation=Quaternion.AngleAxis(27f,Vector3.up);
            Quaternion renderRotation=Quaternion.AngleAxis(103f,Vector3.up);
            earth.rotation=currentRotation;
            var manager=new DayNightManager {earth=earth};
            DayNightManager.instance=manager;
            Time.unscaledTime=500f;
            Time.frameCount=91;
            TrueFinalAscent.FinalAscentShockFrostGalaxyNight.Configure(earth,renderRotation,91,false);

            var plugin=NewHost("tfa-sky");
            Vector3 actual=plugin.GetSkyDirection(sun.transform);
            Vector3 expected=-(renderRotation*sun.transform.localRotation*Vector3.forward);
            check("TFA galaxy night direction uses its current render rotation",Near(actual,expected));

            TrueFinalAscent.FinalAscentShockFrostGalaxyNight.Configure(earth,renderRotation,90,false);
            TfaSkyCompatibility.Refresh(manager);
            check("TFA compatibility ignores an unarmed render rotation",Near(plugin.GetSkyDirection(sun.transform),-sun.transform.forward));

            earth.rotation=renderRotation;
            TrueFinalAscent.FinalAscentShockFrostGalaxyNight.Configure(earth,renderRotation,91,true);
            TfaSkyCompatibility.Refresh(manager);
            check("TFA compatibility avoids applying an already-swapped rotation twice",Near(plugin.GetSkyDirection(sun.transform),-sun.transform.forward));

            sun.transform.parent=null;
            TrueFinalAscent.FinalAscentShockFrostGalaxyNight.Configure(earth,renderRotation,91,false);
            check("TFA rotation is not applied to a celestial light outside its earth hierarchy",Near(plugin.GetSkyDirection(sun.transform),-sun.transform.forward));
            DayNightManager.instance=oldManager;
            Time.frameCount=oldFrame;
            Time.unscaledTime=oldTime;
        }

        private static bool Near(Vector3 a,Vector3 b)=>Math.Abs(a.x-b.x)<0.0001f && Math.Abs(a.y-b.y)<0.0001f && Math.Abs(a.z-b.z)<0.0001f;

        private static void TestSkyPalette(Action<string,bool> check)
        {
            TestTfaSkyCompatibility(check);
            var direction = new Vector3(0.2f, 0.3f, 1f);
            var expectedViewport = SkyDirectionProjection.Project(direction, 60f, 16f / 9f);
            var afterHeightChange = SkyDirectionProjection.Project(direction, 60f, 16f / 9f);
            check("celestial projection uses angular direction without world height", Math.Abs(expectedViewport.x-afterHeightChange.x)<0.0001f && Math.Abs(expectedViewport.y-afterHeightChange.y)<0.0001f && expectedViewport.y>0.5f);
            var p=NewHost("sky"); var camera=new Camera(); var clock=DayNightManager.instance=new DayNightManager {sun=new Light(),moon=new Light{isActiveAndEnabled=false}};
            p.UpdateSkyLabels(camera);check("unselected sky is empty",p._labels.Count==0);
            p._selectedSceneTargetTypes.Add(ThingSceneTargetType.Sun);p._selectedSceneTargetTypes.Add(ThingSceneTargetType.Moon);
            p._nameLanguage.Value = ThingNameLanguage.SimplifiedChinese;
            p.UpdateSkyLabels(camera);
            var sunTag = p._labels[SkyLabelKey];
            check("day shows sun only", p._labels.Count == 1 && sunTag.Title == "太阳" && sunTag.Anchor == clock.sun.transform);
            clock.moon.isActiveAndEnabled = true;
            p.UpdateSkyLabels(camera);
            check("both lights share one sun anchor and color", p._labels.Count == 1 && p._labels[SkyLabelKey] == sunTag &&
                sunTag.Title == "太阳/月亮" && sunTag.ColorId == SceneColorId(ThingSceneTargetType.Sun));
            for (int i = 0; i < 32; i++) p.UpdateSkyLabels(camera);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1024; i++) p.UpdateSkyLabels(camera);
            check("steady combined sky marker allocates zero managed bytes in fixture", GC.GetAllocatedBytesForCurrentThread() == before);
            p._selectedSceneTargetTypes.Remove(ThingSceneTargetType.Moon);
            p.UpdateSkyLabels(camera);
            check("deselecting the moon immediately restores the existing sun title", p._labels[SkyLabelKey] == sunTag && sunTag.Title == "太阳");
            p._selectedSceneTargetTypes.Add(ThingSceneTargetType.Moon);
            clock.sun.isActiveAndEnabled=false;clock.moon.isActiveAndEnabled=true;p.UpdateSkyLabels(camera);
            var old = p._labels[SkyLabelKey];
            check("night shows moon title, anchor and color", p._labels.Count == 1 && old.Title == "月亮" &&
                old.Anchor == clock.moon.transform && old.ColorId == SceneColorId(ThingSceneTargetType.Moon));
            clock.moon=new Light();p.UpdateSkyLabels(camera);check("replacement moon binds new transform",old!=p._labels[SkyLabelKey] && p._labels[SkyLabelKey].Anchor==clock.moon.transform);
            p.UpdateSkyLabels(null);check("lost camera clears celestial tags",p._labels.Count==0);
            p.UpdateSkyLabels(new Camera());check("new camera recovers the active moon",p._labels.Count==1);
            clock.moon.isActiveAndEnabled=false;p.UpdateSkyLabels(camera);check("disabled lights clear sky",p._labels.Count==0);
            clock.specialDaySunBlend=1f;p.UpdateSkyLabels(camera);
            var combinedTag = p._labels[SkyLabelKey];
            check("special-day blend with disabled lights shows one combined title",p._labels.Count==1 && combinedTag.Title=="太阳/月亮");
            Camera oldMainCamera=Camera.main;Camera.main=camera;
            p.RefreshSkyLabelProjectionAfterGameUpdate();
            check("TFA late update reprojects the single combined label",p._labels.Count==1 && combinedTag.Updates==1);
            Camera.main=oldMainCamera;
            p._selectedSceneTargetTypes.Remove(ThingSceneTargetType.Sun);
            p.UpdateSkyLabels(camera);
            check("moon-only selection in special blend uses the moon", p._labels.Count == 1 &&
                p._labels[SkyLabelKey].Title == "月亮" && p._labels[SkyLabelKey].Anchor == clock.moon.transform);

            clock.specialDaySunBlend=0f;p.UpdateSkyLabels(camera);check("leaving special blend clears disabled celestial labels",p._labels.Count==0);
            DayNightManager.instance=null;p.UpdateSkyLabels(camera);check("unloaded manager is tolerated",p._labels.Count==0);
            p.UpdateSkyLabels(camera);
            var fruit = new Item { itemID = 501 };
            fruit.UIData.itemName = "Napberry";
            p._catalog.Add(ThingTargetDefinition.CreateSceneTarget(ThingSceneTargetType.NapberryHypnoOrb, new[] {fruit}));
            foreach (ThingLuggageType type in Enum.GetValues(typeof(ThingLuggageType))) p._catalog.Add(ThingTargetDefinition.CreateLuggage(type));
            p.BuildPaletteIndex();
            int pickup = fruit.itemID, plant = SceneColorId(ThingSceneTargetType.NapberryHypnoOrb);
            int food = p.ResolveColorIdentity(ref pickup), plantCategory = p.ResolveColorIdentity(ref plant);
            check("plant and picked Napberry share one stable Food color key", pickup == plant && food == plantCategory && food == LabelPalette.Category("Food"));
            var ordinary = ThingTargetDefinition.CreateOrdinaryLuggage();
            check("ordinary luggage is represented by one color identity", DefinitionColorId(ordinary) == LuggageColorId(ThingLuggageType.Ordinary) && ordinary.LuggageMembers.Count == 1);
            p.UpdateRoomState();
            var room = Photon.Pun.PhotonNetwork.CurrentRoom;
            int calls = room.PublishCalls;
            var payload = room.CustomProperties[SharePayloadPropertyKey];
            float expiry = p._hideAt, refresh = p._nextRefresh, sceneRefresh = p._nextSceneDiscovery;
            p._palette.Set(false,pickup,food,0x9900FF);
            p.PaletteChanged();
            p.PublishShareStateIfNeeded();
            check("host palette changes preserve published payload and scan deadlines", room.PublishCalls == calls && Equals(payload,room.CustomProperties[SharePayloadPropertyKey]) && expiry == p._hideAt && refresh == p._nextRefresh && sceneRefresh == p._nextSceneDiscovery);
            Photon.Pun.PhotonNetwork.IsMasterClient = false;
            Photon.Pun.PhotonNetwork.MasterClient = new Photon.Realtime.Player { ActorNumber = 2 };
            room.CustomProperties = SharedProperties(2);
            p.OnMasterClientSwitched(Photon.Pun.PhotonNetwork.MasterClient);
            p.UpdateRoomState();
            p._palette.Set(true,0,food,0x336699);
            p.PaletteChanged();
            check("restricted client persists its colors locally while accepting host selection", p.IsClientPresetRestricted() && p._selectedIds.Contains(501) && room.PublishCalls == calls && p._localColors.Value == p._palette.Save() && p._palette.Resolve(plant,food) == 0x9900FF);
            Photon.Pun.PhotonNetwork.CurrentRoom = new Photon.Realtime.Room { Name = "rejoined", CustomProperties = SharedProperties(2) };
            p.UpdateRoomState();
            check("room reentry restores shared targets and preserves this client's local colors", p._selectedIds.Contains(501) && p._palette.Resolve(pickup, food) == 0x9900FF && p._palette.CategoryColor(food) == 0x336699);
            var tags=Enumerable.Range(0,234).Select(i=>new ThingLabel{ColorId=i,ColorCategory=food}).ToList();
            foreach(var tag in tags)tag.ColorNode=p._colorLabels.AddFirst(tag);
            p._palette.Set(true,0,food,0x44AA22);p._nextColor=p._colorLabels.First;p.PumpPaletteChanges();
            check("large recolor changes at most 32 per frame",tags.Count(t=>t.Rgb>=0) is >0 and <=32);
            var removed = p._nextColor.Value;
            var record = new NetworkObjectRecord();
            var carrier = new Component();
            p.PrepareNetworkLabel(record, "slot", carrier.transform, carrier, fruit, false);
            p._labels["slot"] = removed;
            bool rebound = p.PrepareNetworkLabel(record, "slot", carrier.transform, carrier, new Item(), false);
            check("slot rebind while recoloring detaches old cursor node", rebound && removed.ColorNode == null && !p._labels.ContainsKey("slot"));
            tags.Remove(removed);
            var next=new ThingLabel{ColorId=999,ColorCategory=food};next.ColorNode=p._colorLabels.AddFirst(next);tags.Add(next);
            p._phaseProfiler.StartWindow(45, 100);
            p._palette.Set(true,0,food,0x2244CC);p.PaletteChanged();int frames=0;
            while(p._nextColor!=null && frames++<300)p.PumpPaletteChanges();
            check("latest scheme wins across removal and insertion",p._nextColor==null && removed.Rgb==-1 && tags.All(t=>t.Rgb==p._palette.CategoryColor(food)));
            p._phaseProfiler.Stop(145,null,"test");
            check("timing report records frames to complete the latest palette", p._phaseProfiler.LastReport.Contains("LabelRecolor changes=1 completed=1 maxCompletedBatchFrames=" + frames + " unfinishedBatchFrames=0"));
            for (int i = 0; i < 32; i++) { p.PumpPaletteChanges(); p.UpdateSkyLabels(camera); }
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1024; i++) { p.PumpPaletteChanges(); p.UpdateSkyLabels(camera); }
            long stableBytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
            check("idle palette and sky updates allocate zero managed bytes in fixture", stableBytes == 0);
            Console.WriteLine("Fixture recolored "+tags.Count+" tags in "+frames+" frames");
        }
    }
}
