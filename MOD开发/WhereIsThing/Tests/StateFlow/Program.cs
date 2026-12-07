using System;
using System.Linq;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Zorro.Core;
using PhotonHashtable = ExitGames.Client.Photon.Hashtable;
namespace WhereIsThing { public sealed partial class WhereIsThingPlugin {
        private static WhereIsThingPlugin NewHost(string name)
        {
            Time.unscaledTime=100;
            SingletonAsset<ItemDatabase>.Instance=null;
            PhotonNetwork.InRoom=true; PhotonNetwork.OfflineMode=false; PhotonNetwork.IsMasterClient=true;
            PhotonNetwork.LocalPlayer=new(){ActorNumber=1}; PhotonNetwork.MasterClient=PhotonNetwork.LocalPlayer;
            PhotonNetwork.CurrentRoom=new(){Name=name};
            var p=new WhereIsThingPlugin();
            p._localPresets.Add(new ThingPresetDefinition("test","Test"){Published=true});
            Input.Down.Clear();
            Singleton<MapHandler>.Instance=null;
            p.ObserveScanSettings();
            p._displayActive=true;
            p.RefreshEffectivePresetState(true,true);
            p._refreshCount=0;
            return p;
        }

        private static PhotonHashtable SharedProperties(int actor, string name="Shared", string id="shared")
        {
            var preset=new ThingPresetDefinition(id,name){Published=true};
            preset.SelectedItemIds.Add(501);
            return new(){[ShareModePropertyKey]=(int)ThingPresetShareMode.PublishedPresets,[ShareProtocolPropertyKey]=2,
                [ShareActorPropertyKey]=actor,[SharePayloadPropertyKey]=ThingPresetCodec.SerializePresets(new[]{preset}),[ShareHashPropertyKey]="compat"};
        }

        private static void TestCondors(Action<string,bool> check)
        {
            var p = NewHost("condors");
            var first = new Condor { rb = new Component() };
            var dormant = new Condor { isActiveAndEnabled = false };
            p._worldCondors = new[] { first, dormant };
            check("condor observation bootstraps existing active and inactive birds once", p.BeginCondorTracking() == 2 && p._nativeCondorQueries == 1);
            void Scan() { for (int n = 0; n < 1024; n++) if (p.RefreshCondors()) return; throw new Exception("Condor scan did not finish"); }
            p._phaseProfiler.StartWindow(45, 100);
            Scan();
            check("unselected condors cause no further queries or labels", p._nativeCondorQueries == 1 && p.Labels.Count == 0);
            p._selectedSceneTargetTypes.Add(ThingSceneTargetType.Condor);
            for (int i = 0; i < 9; i++) Scan();
            var label = p.Labels.Values.Single();
            check("nine selected condor passes need no query after startup", p._nativeCondorQueries == 1);
            check("condor label follows the flying body", label.target == first.rb.transform && label.valid());
            p._phaseProfiler.Stop(145, null, "test");
            check("condor scan coverage records no post-startup query and stable reuse", p._phaseProfiler.LastReport.Contains("path=Condor scene=0 selection=0 skipped=1 starts=9 complete=9") &&
                p._phaseProfiler.LastReport.Contains("initialQueries=0 fallbackQueries=0") && p._phaseProfiler.LastReport.Contains("created=1 reused=8"));
            for (int i = 0; i < 32; i++) Scan();
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1024; i++) Scan();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            check("1024 stable condor passes allocate no managed bytes in test doubles", bytes == 0);
            first.isActiveAndEnabled = false;
            check("disabled condor invalidates its existing label", !label.valid());
            first.isActiveAndEnabled = true;
            dormant.isActiveAndEnabled = true;
            var late = new Condor(); OnCondorStarted(late); OnCondorStarted(late);
            OnCondorStarted(new Condor { hideFlags = HideFlags.DontSave });
            Scan();
            check("late and re-enabled condors each label once without another query", p.Labels.Count == 3 && p._nativeCondorQueries == 1);
            p._selectedSceneTargetTypes.Clear(); Scan();
            check("deselection invalidates all condor labels", p.Labels.Values.All(x => !x.valid()));
            first.gameObject.scene.Valid = false; late.gameObject.scene.Valid = false;
            var arriving = new Condor(); OnCondorStarted(arriving);
            p.OnCondorSceneChange(); p.Labels.Clear();
            p._worldCondors = Array.Empty<Condor>();
            p._selectedSceneTargetTypes.Add(ThingSceneTargetType.Condor); Scan(); Scan();
            check("scene change preserves a surviving bird and a bird started before selection", p.Labels.Count == 2 && p.Labels.Values.Any(l => l.target == dormant.transform) && p.Labels.Values.Any(l => l.target == arriving.transform) && p._nativeCondorQueries == 1);
            dormant.gameObject.scene.Valid = false; arriving.gameObject.scene.Valid = false;
            p.OnCondorSceneChange(); p.OnCondorSceneChange(); p.Labels.Clear(); Scan();
            check("repeated empty scene changes remove old birds without rescanning", p.Labels.Count == 0 && p._nativeCondorQueries == 1);
            _liveCondors = null; p._phaseProfiler.StartWindow(45, 200); Scan();
            p._worldCondors = new[] { new Condor() }; Scan(); p._phaseProfiler.Stop(245, null, "test");
            check("condor fallback is explicit and discovers new birds", p._nativeCondorQueries == 3 && p.Labels.Count == 1 && p._phaseProfiler.LastReport.Contains("fallbackQueries=2"));
        }

        private static void TestWindowSettings(Action<string, bool> check)
        {
            var window = new ScanWindow();
            var settings = new ScanWindow.Settings();
            int formatted = 0;
            for (int i = 0; i < 18; i++)
            {
                settings.Nearest = i;
                for (int sample = 0; sample < 3; sample++)
                    if (window.NeedsSnapshot(settings))
                    {
                        window.SaveSnapshot(i, "presetIds=local");
                        formatted++;
                    }
            }
            var text = new System.Text.StringBuilder();
            window.AppendReport(text);
            check("settings timeline formats each change once and bounds retained rows", formatted == 16 &&
                text.ToString().Contains("ScanSettings frame=15") && text.ToString().Contains("omittedScanSettings=2"));
            check("no nearest execution produces no nearest pass summary", !text.ToString().Contains("NearestWindow"));
            window.Reset();
            text.Clear();
            window.AppendReport(text);
            check("next window forgets settings and omissions", !text.ToString().Contains("ScanSettings") && window.NeedsSnapshot(settings));
        }

        internal static void RunStateFlows(Action<string,bool> check)
        {
            TestCondors(check);
            TestSpikeScan(check);
            TestTimedScanRestart(check);
            TestWindowSettings(check);
            TestDiagnosticDetails(check);
            var scanLog = new List<string>();
            var trace = new ScanStallLog(scanLog.Add);
            trace.ObserveState(false, true, false);
            trace.ObserveState(true, false, false);
            trace.ObserveState(true, false, false);
            trace.ObserveState(true, true, true);
            trace.ObserveState(true, false, false);
            check("scan logging records each off/on/off state once", scanLog.Count == 3 &&
                scanLog[0].EndsWith("enabled=False active=False") && scanLog[1].EndsWith("enabled=True active=True") &&
                scanLog[2].EndsWith("enabled=False active=False"));
            trace.ObserveState(false, false, false);
            trace.ObserveState(false, true, true);
            trace.ObserveState(true, true, true);
            check("re-enabling scan logging starts with a fresh baseline", scanLog.Count == 5 &&
                scanLog[3].EndsWith("logging=False") && scanLog[4].EndsWith("enabled=True active=True"));
            TestSkyPalette(check);
            TestEmptyPresets(check);
            TestNearestItems(check);
            TestNapberryIndex(check);
            TestSporeScan(check);
            TestThreatWarnings(check);
            TestWarningSources(check);
            trace.BeginProjection();
            GC.Collect(0);
            System.Threading.Thread.Sleep(60);
            trace.EndProjection(19);
            check("a slow projection reports its Unity frame, label count and observed collections",
                scanLog.Count == 6 && scanLog[5].StartsWith($"SlowProjection frame={Time.frameCount} labels=19 ") &&
                int.Parse(scanLog[5].Split('=').Last()) >= 1);
            var diagnostic=new BoundedPhaseProfiler("Update","Nested");
            var pending = new BoundedPhaseProfiler("Update");
            int completed = 0;
            pending.Tick(true, 45, 0, null, false);
            pending.Tick(true, 45, 120, null, false);
            check("waiting for a scan does not consume the timing window", !pending.Active && pending.LastReport == "");
            pending.Tick(false, 45, 121, null, false);
            pending.Tick(false, 45, 122, null, true);
            check("pending timing can be cancelled before scanning", !pending.Active);
            pending.Tick(true, 45, 150, null, true);
            pending.Tick(true, 45, 194, null, false);
            check("started scan window keeps its deadline", pending.Active);
            check("scan window saves after 45 seconds from its actual start",
                pending.Tick(true, 45, 195, report => completed++, false) && completed == 1);
            check("phase timer defaults off",!diagnostic.Active);
            int reports=0;diagnostic.Tick(true,30,0,_=>reports++);
            for(int i=1;i<=100;i++){diagnostic.Current=new BoundedPhaseProfiler.Context{Objects=i,Selection=4,Frame=1000+i};diagnostic.Observe(0,i*.001);diagnostic.Observe(1,.001);}
            check("phase percentile upper bound covers P95",diagnostic.P95Upper(0)>=.095&&diagnostic.P95Upper(0)<=.1);
            check("phase timer expires at configured deadline",diagnostic.Tick(true,30,30,_=>reports++)&&!diagnostic.Active&&reports==1);
            check("phase report retains nested context",diagnostic.LastReport.Contains("objects=100")&&diagnostic.LastReport.Contains("selection=4")&&diagnostic.LastReport.Contains("nested=true"));
            string reportDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                string firstReport = BoundedPhaseProfiler.SaveReport(reportDirectory, diagnostic.LastReport);
                string secondReport = BoundedPhaseProfiler.SaveReport(reportDirectory, "second window");
                check("phase report persists full text and peak frame",
                    System.IO.File.ReadAllText(firstReport) == diagnostic.LastReport && diagnostic.LastReport.Contains("frame=1100"));
                check("successive phase reports have independent files",
                    secondReport != firstReport && System.IO.File.ReadAllText(secondReport) == "second window");
            }
            finally
            {
                if (System.IO.Directory.Exists(reportDirectory)) System.IO.Directory.Delete(reportDirectory, true);
            }
            diagnostic.Tick(true,30,100,_=>reports++);check("phase timer does not restart itself",!diagnostic.Active&&reports==1);
            diagnostic.Tick(false,30,100,null);diagnostic.Tick(true,30,100,null);check("explicit rearm starts a new window",diagnostic.Active);
            var scope=diagnostic.Measure(0);diagnostic.Tick(false,30,101,null);diagnostic.Tick(true,30,102,null);scope.Dispose();
            check("old phase scopes cannot pollute a new window",diagnostic.P95Upper(0)==0);
            diagnostic.Stop(103,null,"test");
            var batches = diagnostic.Photon;
            long ms = System.Diagnostics.Stopwatch.Frequency / 1000;
            diagnostic.StartWindow(45, 104);
            batches.Begin(500, 0);
            batches.Mark(PhotonStep.Setup, ms);
            batches.Mark(PhotonStep.Iterator, 2 * ms);
            batches.BeginView();
            batches.SetItem(typeof(Item), 42, "GroundMatched");
            batches.Mark(PhotonStep.Index, 3 * ms);
            batches.MarkDetail(PhotonDetail.ItemFilter, 3 * ms + ms / 2);
            batches.Mark(PhotonStep.Item, 4 * ms);
            batches.MarkDetail(PhotonDetail.BackpackData, 6 * ms);
            batches.MarkDetail(PhotonDetail.BackpackSlots, 14 * ms);
            batches.Mark(PhotonStep.Backpack, 14 * ms);
            if (batches.EndView(15 * ms)) batches.SetLongestView(123, "Backpack");
            batches.Mark(PhotonStep.Iterator, 16 * ms);
            batches.BeginView();
            batches.SetItem(typeof(Luggage), 99, "PlacedPreferred");
            batches.Mark(PhotonStep.Placed, 17 * ms);
            if (batches.EndView(18 * ms)) batches.SetLongestView(999, "Placed");
            batches.End(19 * ms);
            for (int i = 0; i < 32; i++) { batches.Begin(600+i, 0); batches.End(6 * ms); }
            batches.Begin(900, 0); batches.End(70 * ms);
            batches.Begin(901, 0); batches.End(4 * ms);
            diagnostic.Stop(110, null, "test");
            string batchReport = diagnostic.LastReport;
            check("slow view substeps survive a following shorter view without changing parent totals", batchReport.Contains("viewItemFilterMs=0.5000") && batchReport.Contains("viewBackpackDataMs=2.0000 viewBackpackSlotsMs=8.0000"));
            string slowView = batchReport.Split('\n').Single(line => line.Contains("PhotonSlowBatch frame=500 "));
            check("slow view identity and filter stay attached to that view", slowView.Contains("itemType=Item itemId=42 itemFilter=GroundMatched gc0Delta=") && !slowView.Contains("PlacedPreferred"));
            check("batch without a view does not inherit the previous identity", batchReport.Split('\n').Single(line => line.Contains("PhotonSlowBatch frame=900 ")).Contains("itemType=None itemId=-1 itemFilter=NoView"));
            check("batch preserves the slowest view and its longest substage", batchReport.Contains(
                "frame=500 processed=2 totalMs=19.0000 longestViewId=123 kind=Backpack viewMs=13.0000 viewStep=Backpack stepMs=10.0000"));
            check("batch stages partition the time across both views", batchReport.Contains(
                "SetupMs=1.0000 IteratorMs=2.0000 IndexMs=1.0000 ItemMs=1.0000 BackpackMs=10.0000 PlacedMs=1.0000 ReconcileMs=2.0000 FinishMs=1.0000"));
            check("bounded batches retain late worst frame and count displaced records", batchReport.Contains(
                "frame=900 processed=0") && batchReport.Contains("savedPhotonSlowBatches=32 omittedPhotonSlowBatches=2"));
            check("ordinary batches stay out of the report", !batchReport.Contains("frame=901"));
            check("Photon window includes all batches and fast paths in its totals",
                batchReport.Contains("PhotonWindow batches=35 processed=2 totalMs=285.0000") &&
                batchReport.Contains("ReconcileMs=2.0000 FinishMs=267.0000"));
            diagnostic.StartWindow(45, 111); diagnostic.Stop(112, null, "test");
            check("starting a new window clears Photon records and losses", !diagnostic.LastReport.Contains("PhotonSlowBatch frame=") &&
                diagnostic.LastReport.Contains("savedPhotonSlowBatches=0 omittedPhotonSlowBatches=0") &&
                diagnostic.LastReport.Contains("PhotonWindow batches=0 processed=0 totalMs=0.0000"));
            var overlap = new BoundedPhaseProfiler("Update", "LabelProjection", "NetworkCleanup", "Scene00Statues");
            overlap.Tick(true, 45, 0, null);
            overlap.Current = new BoundedPhaseProfiler.Context { Frame = 12 };
            overlap.Observe(2, 2);
            overlap.Observe(3, 3);
            overlap.Observe(1, 1);
            overlap.Observe(0, 8);
            overlap.Current = new BoundedPhaseProfiler.Context { Frame = 13 };
            overlap.Observe(2, 1);
            overlap.Observe(0, 4);
            for (int i = 0; i < 127; i++)
            {
                overlap.Observe(3, 1);
                overlap.Observe(0, 2);
            }
            overlap.Stop(45, null, "test");
            check("same frame includes independent discovery and projection costs", overlap.LastReport.Contains(
                "frame=12 scannedStatues=True ranCleanup=True updateMs=8.0000 statueMs=3.0000 cleanupMs=2.0000 projectionMs=1.0000"));
            check("cleanup-only frame does not inherit previous costs", overlap.LastReport.Contains(
                "frame=13 scannedStatues=False ranCleanup=True updateMs=4.0000 statueMs=0.0000 cleanupMs=1.0000 projectionMs=0.0000"));
            check("bounded detail reports omitted discovery frames", overlap.LastReport.Contains("omittedDiscoveryFrames=1"));
            var p=NewHost("A"); p.UpdateRoomState();
            check("initial submission",PhotonNetwork.CurrentRoom.PublishCalls==1);
            p.MarkShareDirty(false); Time.unscaledTime++; p.PublishShareStateIfNeeded();
            check("unchanged same-session data is suppressed",PhotonNetwork.CurrentRoom.PublishCalls==1);
            PhotonNetwork.CurrentRoom=new(){Name="B"}; Time.unscaledTime++; p.UpdateRoomState();
            check("identical data is submitted to another room",PhotonNetwork.CurrentRoom.PublishCalls==1);
            PhotonNetwork.CurrentRoom=new(){Name="B"}; Time.unscaledTime++; p.UpdateRoomState();
            check("same-name new room object is a new session",PhotonNetwork.CurrentRoom.PublishCalls==1);
            PhotonNetwork.InRoom=false; p.UpdateRoomState();
            check("leave invalidates submitted cache",!p._hasSubmittedShare);
            PhotonNetwork.InRoom=true; Time.unscaledTime++; p.UpdateRoomState();
            check("rejoin submits again",PhotonNetwork.CurrentRoom.PublishCalls==2);

            p=NewHost("mode"); p._shareModeConfig.Value=ThingPresetShareMode.BuiltInOnly; p.UpdateRoomState();
            Time.unscaledTime++;p._shareModeConfig.Value=ThingPresetShareMode.Off; p.UpdateRoomState();
            check("BuiltInOnly to Off changes room mode",(int)PhotonNetwork.CurrentRoom.CustomProperties[ShareModePropertyKey]==0);
            Time.unscaledTime++;p._shareModeConfig.Value=ThingPresetShareMode.BuiltInOnly; p.UpdateRoomState();
            check("Off to BuiltInOnly changes room mode",(int)PhotonNetwork.CurrentRoom.CustomProperties[ShareModePropertyKey]==1);
            Time.unscaledTime++;PhotonNetwork.LocalPlayer.ActorNumber=7; p.MarkShareDirty(true); p.PublishShareStateIfNeeded();
            check("new publisher actor is submitted",(int)PhotonNetwork.CurrentRoom.CustomProperties[ShareActorPropertyKey]==7);
            int calls=PhotonNetwork.CurrentRoom.PublishCalls; Time.unscaledTime++;p.OnMasterClientSwitched(PhotonNetwork.LocalPlayer); p.PublishShareStateIfNeeded();
            check("becoming host forces publication even with identical data",PhotonNetwork.CurrentRoom.PublishCalls==calls+1);

            p=NewHost("failure"); PhotonNetwork.CurrentRoom.Failures=1; p.UpdateRoomState();
            check("failed submission retains dirty and does not cache success",p._shareDirty && !p._hasSubmittedShare);
            Time.unscaledTime+=0.1f; p.PublishShareStateIfNeeded();
            check("failed submission is throttled",PhotonNetwork.CurrentRoom.PublishCalls==1);
            Time.unscaledTime+=0.2f; p.PublishShareStateIfNeeded();
            check("failed submission can recover",PhotonNetwork.CurrentRoom.PublishCalls==2 && !p._shareDirty);
            p=NewHost("deferred"); PhotonNetwork.CurrentRoom.Deferred=true; p.UpdateRoomState();
            check("send acceptance is distinct from server echo",PhotonNetwork.CurrentRoom.CustomProperties.Count==0);
            Time.unscaledTime++; p.MarkShareDirty(false); p.PublishShareStateIfNeeded();
            check("pending echo does not cause same-content retransmission",PhotonNetwork.CurrentRoom.PublishCalls==1);
            PhotonNetwork.CurrentRoom.Echo();
            check("deferred echo contains expected actor",(int)PhotonNetwork.CurrentRoom.CustomProperties[ShareActorPropertyKey]==1);

            p=NewHost("catalog"); p._localPresets.Clear(); p._localPresets.Add(ThingPresetFactory.CreateSurvivalPreset()); p.UpdateRoomState();
            var root=new Item{itemID=501,UIData=new UIData{itemName="Medicinal Root"}}; root.gameObject.name="MedicinalRoot";
            var db=new ItemDatabase();db.itemLookup[root.itemID]=root;SingletonAsset<ItemDatabase>.Instance=db;
            p.TryLoadCatalog();Time.unscaledTime++;p.PublishShareStateIfNeeded();
            var shared=ThingPresetCodec.DeserializePresets((string)PhotonNetwork.CurrentRoom.CustomProperties[SharePayloadPropertyKey]).Single();
            check("catalog resolution republishes resolved item IDs",shared.SelectedItemIds.Contains(root.itemID));
            calls=PhotonNetwork.CurrentRoom.PublishCalls;p.TryLoadCatalog();Time.unscaledTime++;p.PublishShareStateIfNeeded();
            check("catalog cache does not repeatedly publish",PhotonNetwork.CurrentRoom.PublishCalls==calls);

            p=NewHost("automatic-catalog");p._localPresets.Clear();p._localPresets.Add(ThingPresetFactory.CreateSurvivalPreset());
            p.UpdateRoomState();
            check("unready catalog schedules a bounded retry",p._catalog.Count==0 && p._nextCatalogAttempt==100.5f);
            SingletonAsset<ItemDatabase>.Instance=new ItemDatabase();Time.unscaledTime+=0.5f;p.UpdateRoomState();
            check("scene-only entries cannot finalize an empty item database",p._catalog.Count==0 && p._pickupIdentityVersion.Value==0);
            float attempts=p._nextCatalogAttempt;Time.unscaledTime+=0.1f;p.UpdateRoomState();
            check("catalog retry is not attempted each frame",p._nextCatalogAttempt==attempts);
            SingletonAsset<ItemDatabase>.Instance=db;Time.unscaledTime+=0.5f;p.UpdateRoomState();
            shared=ThingPresetCodec.DeserializePresets((string)PhotonNetwork.CurrentRoom.CustomProperties[SharePayloadPropertyKey]).Single();
            check("host publishes ready catalog without opening UI or scanning",shared.SelectedItemIds.Contains(501));
            attempts=p._nextCatalogAttempt;Time.unscaledTime++;p.UpdateRoomState();
            check("ready catalog stops readiness retries",p._nextCatalogAttempt==attempts);

            p=NewHost("client");PhotonNetwork.IsMasterClient=false;PhotonNetwork.MasterClient=new(){ActorNumber=2};
            p._hideAt=108;p._pickerWindow.IsOpen=true;Time.unscaledTime=105;
            p.OnRoomPropertiesUpdate(new(){{"Game.Unrelated",1}});
            check("unrelated properties do not extend timer",p._hideAt==108);
            check("unrelated properties do not parse or rebuild picker",p._incomingShareSnapshot==null && p._pickerCount==0);
            PhotonNetwork.CurrentRoom.CustomProperties=SharedProperties(2);p.OnRoomPropertiesUpdate(new(){{SharePayloadPropertyKey,"changed"}});
            check("real shared change refreshes content without extending timer",p._refreshCount==1 && p._hideAt==108);
            check("real shared change updates restricted picker",p._pickerCount==1 && p._sessionValid);
            var priorSnapshot=p._incomingShareSnapshot;
            var priorPreset=p._sessionPresets[0];
            p.OnRoomPropertiesUpdate(new(){{SharePayloadPropertyKey,"same"}});
            check("same relevant values do not reparse or rebuild",ReferenceEquals(priorSnapshot,p._incomingShareSnapshot) && ReferenceEquals(priorPreset,p._sessionPresets[0]) && p._pickerCount==1);
            PhotonNetwork.CurrentRoom.CustomProperties[ShareHashPropertyKey]="other";p.OnRoomPropertiesUpdate(new(){{ShareHashPropertyKey,"other"}});
            check("unused hash-only update does not reparse",ReferenceEquals(priorSnapshot,p._incomingShareSnapshot));
            p._restrictClientPresets.Value=false;PhotonNetwork.CurrentRoom.CustomProperties=SharedProperties(2,"Renamed");p.OnRoomPropertiesUpdate(new(){{SharePayloadPropertyKey,"changed"}});
            check("unrestricted client retains local UI and timer",p._pickerCount==1 && p._refreshCount==1 && p._hideAt==108);
            check("unrestricted client keeps incoming cache ready",p._sessionPresets.Single().Name=="Renamed");
            p._restrictClientPresets.Value=true;p.RefreshEffectivePresetState(true,false);
            check("reenabling restriction uses the cached shared target",p._selectedIds.Contains(501) && p._hideAt==108);
            PhotonNetwork.MasterClient=new(){ActorNumber=3};p.OnMasterClientSwitched(PhotonNetwork.MasterClient);
            check("host transition preserves existing three-second grace",p.HasUsableSessionPresets() && p._sessionStaleUntil==108);
            Time.unscaledTime=106;PhotonNetwork.CurrentRoom.CustomProperties=SharedProperties(3,"NewHost");p.OnRoomPropertiesUpdate(new(){{ShareActorPropertyKey,3}});
            check("new host data replaces stale session",p._sessionValid && p._sessionSourceActor==3 && p._sessionStaleUntil<0);
            PhotonNetwork.CurrentRoom.CustomProperties[ShareProtocolPropertyKey]=99;p.OnRoomPropertiesUpdate(new(){{ShareProtocolPropertyKey,99}});
            check("invalid protocol falls back without restarting timer",!p._sessionValid && p._sessionPresets.Count==0 && p._hideAt==108);

            p=NewHost("grace");PhotonNetwork.IsMasterClient=false;PhotonNetwork.MasterClient=new(){ActorNumber=2};
            PhotonNetwork.CurrentRoom.CustomProperties=SharedProperties(2);p.UpdateRoomState();p._hideAt=108;
            Time.unscaledTime=105;PhotonNetwork.MasterClient=new(){ActorNumber=3};p.OnMasterClientSwitched(PhotonNetwork.MasterClient);
            Time.unscaledTime=107.9f;p.UpdateRoomState();check("grace retains old preset until deadline",p.HasUsableSessionPresets());
            Time.unscaledTime=108;p.UpdateRoomState();check("grace expires even without another property callback",p._sessionPresets.Count==0 && p._hideAt==108);
            PhotonNetwork.CurrentRoom.CustomProperties=SharedProperties(3);p.OnRoomPropertiesUpdate(new(){{ShareActorPropertyKey,3}});
            check("late new host data recovers after grace expiry",p._sessionValid && p._sessionSourceActor==3);
            PhotonNetwork.CurrentRoom=new(){Name="grace"};p.UpdateRoomState();
            check("same-name new room cannot retain previous shared overlay",p._sessionPresets.Count==0 && !p._sessionValid);

            p=NewHost("timer");p._scanMode.Value=ThingScanMode.Persistent;p.ObserveScanSettings();
            check("persistent mode has infinite deadline",float.IsPositiveInfinity(p._hideAt));
            Time.unscaledTime=105;p._scanMode.Value=ThingScanMode.Timed;p.ObserveScanSettings();
            check("external persistent to timed starts a finite duration",p._hideAt==113 && p._effectiveScanMode==ThingScanMode.Timed);
            Time.unscaledTime=106;p.ObserveScanSettings();
            check("unchanged configuration never restarts timer",p._hideAt==113);
            p.RefreshEffectivePresetState(true,false);
            check("content-only refresh preserves deadline",p._hideAt==113);
            p._displayDuration.Value=10;p.ObserveScanSettings();
            check("explicit duration change restarts current timed scan",p._hideAt==116);
            p._scanMode.Value=ThingScanMode.Persistent;p.ObserveScanSettings();
            check("timed to persistent clears finite expiry",float.IsPositiveInfinity(p._hideAt));
            p._displayActive=false;p._scanMode.Value=ThingScanMode.Timed;p.ObserveScanSettings();
            check("configuration change does not start an inactive scan",!p._displayActive);
            p._displayActive=true;p.RefreshEffectivePresetState(true,true);
            check("explicit user restart retains existing refresh behavior",p._hideAt==116);

            p=NewHost("failure-edits");PhotonNetwork.CurrentRoom.Failures=1;p.UpdateRoomState();
            Time.unscaledTime+=0.1f;p.MarkShareDirty(true);p.PublishShareStateIfNeeded();
            check("urgent edit cannot bypass failed-send throttle",PhotonNetwork.CurrentRoom.PublishCalls==1 && p._shareDirty);
            Time.unscaledTime+=0.2f;p.PublishShareStateIfNeeded();check("urgent edit recovers after throttle",PhotonNetwork.CurrentRoom.PublishCalls==2);
            p=NewHost("actor-not-ready");PhotonNetwork.LocalPlayer=null;p.UpdateRoomState();
            check("missing local actor does not publish invalid actor",PhotonNetwork.CurrentRoom.PublishCalls==0 && p._shareDirty);
            PhotonNetwork.LocalPlayer=new(){ActorNumber=1};p.UpdateRoomState();check("local actor readiness permits submission",PhotonNetwork.CurrentRoom.PublishCalls==1);

            p=NewHost("selection-cache");p._localPresets[0].SelectedItemIds.Add(10);p.SaveLocalPresets();p.RefreshEffectivePresetState(false,false);
            check("saved preset content invalidates effective selection",p._selectedIds.SetEquals(new ushort[]{10}));
            var second=new ThingPresetDefinition("second","Second");second.SelectedItemIds.Add(20);p._localPresets.Add(second);p.SaveLocalPresets();p.SelectLocalPreset(second.Id);
            check("active preset toggle recomputes union",p._selectedIds.SetEquals(new ushort[]{10,20}));
            p.SelectLocalPreset("test");check("deselected preset disappears from cached union",p._selectedIds.SetEquals(new ushort[]{20}));
            p._localPresets[1].SelectedItemIds.Clear();p._localPresets[1].SelectedItemIds.Add(30);p.SaveLocalPresets();p.RefreshEffectivePresetState(false,false);
            check("editing active preset updates cached targets",p._selectedIds.SetEquals(new ushort[]{30}));
            p._restrictClientPresets.Value=true;PhotonNetwork.IsMasterClient=false;PhotonNetwork.MasterClient=new(){ActorNumber=2};
            PhotonNetwork.CurrentRoom.CustomProperties=SharedProperties(2);p.UpdateRoomState();
            check("restriction switches cached source to shared preset",p._selectedIds.SetEquals(new ushort[]{501}));
            p._restrictClientPresets.Value=false;p.UpdateRoomState();check("unrestrict restores unchanged local union",p._selectedIds.SetEquals(new ushort[]{30}));

            p = NewHost("scene-font");
            p._sceneDiscoveryStep = 0;
            p._labelFont = null; p.Update(); p.Update();
            check("discovery waits for label font after scene change", p._sceneDiscoveryStep == 0 && p._photonSteps == 0);
            p._labelFont = new(); p._canvas = null; p.Update();
            check("discovery waits while canvas is unavailable", p._sceneDiscoveryStep == 0 && p._photonSteps == 0);
            p._canvas = new(); p.Update();
            check("both discovery paths resume when label resources are ready", p._sceneDiscoveryStep == 1 && p._photonSteps == 1);

            p = NewHost("scan-key");
            p._catalog.Add(new ThingTargetDefinition(new[] { root }));
            p._localPresets[0].SelectedItemIds.Add(root.itemID);
            p._selectionDirty = true;
            p.Update();
            p._displayActive = false;
            p._refreshCount = 0;
            Input.Down.Add(KeyCode.C);
            p.Update();
            check("scan key refreshes once on the activation frame", p._displayActive && p._refreshCount == 1);
            check("scan key timing is opt-in", !p._phaseProfiler.Active);
            Input.Down.Clear();
            Time.unscaledTime += 0.25f;
            p.Update();
            check("next frame before the discovery deadline skips refresh", p._refreshCount == 1);
            int beforeRestart = p._refreshCount;
            Input.Down.Add(KeyCode.C);
            p.Update();
            check("another scan key immediately refreshes once and restarts timed display",
                p._refreshCount == beforeRestart + 1 && p._hideAt == Time.unscaledTime + 8f);
            Input.Down.Clear();
            int beforeScheduled = p._refreshCount;
            Time.unscaledTime += NetworkDiscoveryInterval;
            p.Update();
            check("automatic refresh resumes at its normal deadline", p._refreshCount == beforeScheduled + 1);

            p._phaseTimingOnScan.Value = true;
            p.Update();
            check("enabling the option waits for the next key press", !p._phaseProfiler.Active);
            Input.Down.Add(KeyCode.C);
            p.Update();
            check("scan key starts a local window", p._phaseProfiler.Active && p._timingReports.Count == 0);
            check("successful scan records preparation and handler time", p._diagnosticLines.Any(line =>
                line.StartsWith("ScanRequest frame=") && line.Contains("result=started") && line.Contains("beginMs=") && line.Contains("handlerMs=")));
            Time.unscaledTime += 5;
            p.Update();
            var restarted = p._diagnosticLines.Last(line => line.StartsWith("ScanRequest"));
            check("restarting records old report flush, new window, context and timer transition independently",
                restarted.Contains("flushOldWindowMs=") && restarted.Contains("startWindowMs=") && restarted.Contains("contextSnapshotMs=") && restarted.Contains("resumeUpdateScopeMs="));
            check("first press has no old report flush", p._diagnosticLines.First(line => line.StartsWith("ScanRequest") && line.Contains("startWindowMs=")).Contains("checkOldWindowMs="));
            check("pressing again saves the first window including the scan frame",
                p._timingReports.Count == 1 && p._timingReports[0].Contains("reason=scan-restarted durationSeconds=5.000") &&
                p._timingReports[0].Contains("Projection Count=1"));
            check("restarted short window carries its scan request, preset and actual target ids",
                p._timingReports[0].Contains("ScanRequest frame=") && p._timingReports[0].Contains("ScanSettings frame=") &&
                p._timingReports[0].Contains("presetSource=local presetIds=test items=" + root.itemID));
            Input.Down.Clear();
            Time.unscaledTime += 44;
            p.Update();
            check("second window has its own deadline", p._phaseProfiler.Active);
            Time.unscaledTime += 1;
            p.Update();
            check("timeout saves once and keeps the scan key option enabled", !p._phaseProfiler.Active &&
                p._phaseTimingOnScan.Value && p._timingReports.Count == 2 &&
                p._timingReports[1].Contains("reason=timeout durationSeconds=45.000"));
            Input.Down.Add(KeyCode.C);
            p.Update();
            check("scan after timeout starts another window", p._phaseProfiler.Active && p._timingReports.Count == 2);
            Input.Down.Clear();
            p._phaseTimingOnScan.Value = false;
            p.Update();
            check("disabling the trigger saves an active key window", !p._phaseProfiler.Active && p._timingReports.Count == 3);

            p = NewHost("scan-unavailable");
            p._phaseTimingOnScan.Value = true;
            p._displayActive = false;
            p.UpdateRoomState();
            Input.Down.Add(KeyCode.C);
            p.Update();
            check("scan waits for a usable catalog", !p._displayActive && p._refreshCount == 0);
            p._catalog.Add(new ThingTargetDefinition(new[] { root }));
            p.Update();
            check("empty selection keeps scan inactive", !p._displayActive && p._refreshCount == 0);
            check("unavailable catalog and empty preset are reported without starting a window",
                p._diagnosticLines.Any(line => line.Contains("result=catalog-unavailable")) &&
                p._diagnosticLines.Any(line => line.Contains("result=empty-selection")) && !p._phaseProfiler.Active);
            check("declined scans contain only work actually executed", p._diagnosticLines.Where(line => line.StartsWith("ScanRequest")).All(line =>
                line.Contains("beginMs=") && line.Contains("beginMemory{") && !line.Contains("startWindowMs=")));
            p._pickerWindow = null;
            p._localPresets[0].SelectedItemIds.Add(root.itemID);
            p._selectionDirty = true;
            Input.Down.Add(KeyCode.LeftAlt);
            p.Update();
            check("Alt+C opens the picker without starting a scan",
                p._pickerWindow.IsOpen && !p._displayActive && p._refreshCount == 0 && !p._phaseProfiler.Active && p._timingReports.Count == 0);
            Input.Down.Clear();

            check("first Alt+C separates catalog, font, creation and preparation", p._diagnosticLines.Last(line => line.StartsWith("PresetWindowKey")).Contains("action=first-open") &&
                new[]{"catalogMs=", "fontMs=", "createUIMs=", "preparePresetsMs=", "result=ok"}.All(p._diagnosticLines.Last(line => line.StartsWith("PresetWindowKey")).Contains));
            p.ToggleWindow(); p.ToggleWindow();
            check("close and reopen have distinct measured work", p._diagnosticLines.Any(line => line.Contains("action=close-picker") && line.Contains("closeMs=")) &&
                p._diagnosticLines.Any(line => line.Contains("action=reopen") && !line.Contains("createUIMs=")));
            p._window.IsOpen = true; p.ToggleWindow();
            check("Alt+C identifies closing the editor", p._diagnosticLines.Last().Contains("action=close-editor"));
            p=NewHost("menu");p.UpdateRoomState();p._refreshCount=0;p._hideAt=108;p._pickerWindow.IsOpen=true;
            var label=new ThingLabel{Key="moving"};p._labels[label.Key]=label;Time.unscaledTime=105;p.Update();
            check("open picker continues updating label projection",label.Updates==1);
            label.IsValid=false;p.Update();check("open picker removes invalid picked target",!p._labels.ContainsKey(label.Key));
            Time.unscaledTime=108;p.Update();check("timed scan expires while picker is open",!p._displayActive && p._clearCount>0);
            p._displayActive=true;p._enabled.Value=false;p.Update();check("disable takes effect while picker is open",!p._displayActive);
            p._enabled.Value=true;p._displayActive=true;p._scanMode.Value=ThingScanMode.Persistent;p.ObserveScanSettings();
            Time.unscaledTime=120;p._scanMode.Value=ThingScanMode.Timed;p.Update();check("configuration mode change works while picker is open",p._hideAt==128 && p._displayActive);
            Time.unscaledTime=128;p._scanMode.Value=ThingScanMode.Persistent;p.Update();check("switch to persistent applies before expiry check",p._displayActive && float.IsPositiveInfinity(p._hideAt));
            p._pickerWindow.RenameOpen=true;Input.Down.Add(KeyCode.Escape);p.Update();
            check("first Escape closes rename only",p._pickerWindow.IsOpen && !p._pickerWindow.RenameOpen);
            p.Update();check("second Escape closes picker",!p._pickerWindow.IsOpen);Input.Down.Clear();
            p._pickerWindow.IsOpen=true;Input.Down.Add(KeyCode.C);int refreshes=p._refreshCount;p.Update();
            check("scan hotkey is suppressed while menu is open",p._refreshCount==refreshes);Input.Down.Clear();
            p._pickerWindow.IsOpen=false;p._window.IsOpen=true;Time.unscaledTime=130;p._scanMode.Value=ThingScanMode.Timed;p.ObserveScanSettings();
            Time.unscaledTime=138;p.Update();check("timed expiry also runs in selection editor",!p._displayActive);

            var labelText=new TestLabelText();labelText.Render("Berry","Player","10m",true);int writes=labelText.LayoutWrites;
            labelText.Render("Berry","Player","11m",true);check("distance change updates text without relayout",labelText.Distance=="11m" && labelText.LayoutWrites==writes);
            labelText.Render("Root","Player","11m",true);check("changed title still relayouts",labelText.LayoutWrites==writes+3);
            writes=labelText.LayoutWrites;labelText.Render("","","11m",false);check("screen boundary changes layout",labelText.LayoutWrites==writes+3);
            writes=labelText.LayoutWrites;labelText.InvalidateStyle();labelText.Render("","","11m",false);check("style invalidation still relayouts",labelText.LayoutWrites==writes+3);
            labelText.Sky=true;labelText.Render("Sun","","",true);float skyTitleHeight=labelText.TitleHeight;
            labelText.Sky=false;labelText.Render("Sun","","",true);check("celestial title layout doubles the previous 1.5x font size",Math.Abs(skyTitleHeight-labelText.TitleHeight*3f)<0.01f);

            var view=new PhotonView();var item=new Item();var left=new NetworkObjectRecord{View=view,Item=item};var right=new NetworkObjectRecord{View=view,Item=item};
            check("unchanged ordinary item classification can retain labels",SameClassification(left,right));
            right.Item=new Item();check("replacement item is not reused",!SameClassification(left,right));right.Item=item;
            var target=new Component();var a=new PlacedTargetRecord{Key="placed",Target=target,View=view,OwnerActorNumber=1};
            var b=new PlacedTargetRecord{Key="placed",Target=target,View=view,OwnerActorNumber=1};left.PlacedTargets.Add(a);right.PlacedTargets.Add(b);
            check("unchanged placed classification can retain callbacks",SameClassification(left,right));
            b.OwnerActorNumber=2;check("new owner requires binding refresh",!SameClassification(left,right));b.OwnerActorNumber=1;b.RopeAnchor=new RopeAnchor();
            check("new rope anchor requires binding refresh",!SameClassification(left,right));

            p=NewHost("bindings");var record=new NetworkObjectRecord();var carrier=new Component();var slotBinding=new object();var definition=new Item();
            check("first binding requests label creation",p.PrepareNetworkLabel(record,"slot",carrier.transform,slotBinding,definition,false));
            p._labels["slot"]=new ThingLabel{Key="slot"};record.DesiredLabelKeys.Clear();
            check("identical binding avoids rebuilding delegates",!p.PrepareNetworkLabel(record,"slot",carrier.transform,slotBinding,definition,false));
            p.ReconcileNetworkRecordLabels(record);
            check("reused label remains in desired set",p._labels.ContainsKey("slot") && record.DesiredLabelKeys.Contains("slot"));
            check("same slot new item removes old binding",p.PrepareNetworkLabel(record,"slot",carrier.transform,slotBinding,new Item(),false) && !p._labels.ContainsKey("slot"));
            p._labels["slot"]=new ThingLabel{Key="slot"};
            check("replaced slot object refreshes callbacks",p.PrepareNetworkLabel(record,"slot",carrier.transform,new object(),definition,false) && !p._labels.ContainsKey("slot"));
            p._labels["slot"]=new ThingLabel{Key="slot"};
            check("new target transform refreshes binding",p.PrepareNetworkLabel(record,"slot",new Component().transform,slotBinding,definition,false) && !p._labels.ContainsKey("slot"));
            record.DesiredLabelKeys.Clear();p.ReconcileNetworkRecordLabels(record);
            check("removed target releases cached binding",record.LabelBindings.Count==0 && record.LabelKeys.Count==0);

            p=NewHost("retry-integration");view=new PhotonView{ViewID=8};item=new Item();
            var original=new NetworkObjectRecord{View=view,Item=item,FirstSeenAt=99.9f,NeedsLateClassification=true,LastSeenGeneration=7};
            p._networkObjects[8]=original;p._classificationRetries.Add(original);original.LabelKeys.Add("live");p._labels["live"]=new ThingLabel{Key="live"};
            p._nextClassification=new NetworkObjectRecord{View=view,Item=item,NeedsLateClassification=true};p.ProcessClassificationRetries();
            check("unchanged retry preserves existing record and label",ReferenceEquals(p._networkObjects[8],original) && ReferenceEquals(p._lastSynced,original) && p._labels.ContainsKey("live"));
            check("unchanged retry advances its original retry cursor",original.NextRetryIndex==1 && ReferenceEquals(p._classificationRetries[0],original));
            Time.unscaledTime+=.1f;p._nextClassification=new NetworkObjectRecord{View=view,Item=new Item(),NeedsLateClassification=false};p.ProcessClassificationRetries();
            check("changed retry removes stale label and replaces record",!p._labels.ContainsKey("live") && ReferenceEquals(p._networkObjects[8],p._nextClassification));
            check("changed retry retains timing generation and finishes",p._classificationRetries.Count==0 && p._nextClassification.FirstSeenAt==99.9f && p._nextClassification.LastSeenGeneration==7 && p._nextClassification.NextRetryIndex==2);

            p=NewHost("settings-ui");p._pickerWindow.IsOpen=true;p._pickerWindow.RenameOpen=true;p._hideAt=108;Time.unscaledTime=105;
            p.SetMaxDistance(240);check("distance changes retain picker rename and deadline",p._pickerCount==0 && p._pickerWindow.RenameOpen && p._hideAt==108 && p._maxDistance.Value==240);
            int settingsRefreshes=p._pickerWindow.SettingsRefreshes;p.SetMaxDistance(240);
            check("unchanged distance does not refresh settings",p._pickerWindow.SettingsRefreshes==settingsRefreshes);
            p.SetLocationScope(ThingLocationScope.Held,true);check("scope settings update without rebuilding preset rows",p._pickerCount==0 && p._pickerWindow.RenameOpen && (p._effectiveScopes&ThingLocationScope.Held)!=0 && p._hideAt==113);
            p.SetShowOwnerNames(true);check("owner setting preserves local editor",p._pickerCount==0 && p._pickerWindow.RenameOpen);
            p.CycleLocalScanMode();check("own UI mode change uses shared observer",p._effectiveScanMode==ThingScanMode.Persistent && float.IsPositiveInfinity(p._hideAt));
            p.CycleLocalScanMode();p.AdjustLocalDisplayDuration(1);check("own UI duration uses shared observer",p._effectiveDisplayDuration==10 && p._hideAt==115);
            Time.unscaledTime++;p.ObserveScanSettings();check("next frame does not restart own UI change again",p._hideAt==115);
            p._displayActive = false;
            int saved = p._configSaves, refreshed = p._refreshCount;
            p.SetMaxDistance(260);
            p.SetShowOwnerNames(false);
            check("hidden labels allow both settings to save without a scan", p._configSaves == saved + 2 && p._refreshCount == refreshed && p._maxDistance.Value == 260 && !p._showOwnerNames.Value);
            p._displayActive = true;
            p._enabled.Value = false;
            p.SetMaxDistance(280);
            p.SetShowOwnerNames(true);
            check("disabled plugin saves both settings even before the next Update clears display", p._configSaves == saved + 4 && p._refreshCount == refreshed && p._maxDistance.Value == 280 && p._showOwnerNames.Value);
            p._enabled.Value = true;
            p.SetMaxDistance(300);
            p.SetShowOwnerNames(false);
            check("both settings immediately refresh an enabled active display", p._configSaves == saved + 6 && p._refreshCount == refreshed + 2);

            p=NewHost("filters");var fruit=new FakeItem();FakeItems.Clear();FakeItems.Add(fruit);bool allow=true;
            void FinishHazardPass()
            {
                for (int i = 0; i < 1024 && p._hazardPassActive; i++) p.RefreshRunSettingHazards();
                if (p._hazardPassActive) throw new Exception("Hazard pass did not finish");
            }
            _liveHazards = p._hazards;
            p._phaseProfiler.StartWindow(45,100);
            p.RefreshRunSettingHazards();
            check("unselected hazards skip the native query", p._nativeHazardQueries == 0);
            p._worldHazards = Enumerable.Range(0, 300).Select(i =>
            {
                var h = new DisableBasedOnRunSettings { disableIfSettingDisabled = RunSettings.SETTINGTYPE.Hazard_Urchins };
                h.gameObject.name = "Urch";
                return h;
            }).ToArray();
            p._selectedSceneTargetTypes.Add(ThingSceneTargetType.Urch);
            p._worldHazards[0].gameObject.activeInHierarchy = false;
            p._worldHazards[1].isActiveAndEnabled = false;
            p.RefreshRunSettingHazards();
            check("native seed yields before inspecting targets", p._hazardPassActive && p.Labels.Count == 0 && p._nativeHazardQueries == 1);
            p.RefreshRunSettingHazards();
            check("large seed spans multiple bounded batches", p._hazardPassActive && p.Labels.Count == 0);
            FinishHazardPass();
            check("all active hosts including disabled components stay discoverable", p.Labels.Count == 299);
            var late = new DisableBasedOnRunSettings { disableIfSettingDisabled = RunSettings.SETTINGTYPE.Hazard_Urchins };
            late.gameObject.name = "Urch"; p._hazards.Observe(late); p._hazards.Observe(late);
            p._worldHazards[0].gameObject.activeInHierarchy = true;
            for (int i = 0; i < 9; i++) { p.RefreshRunSettingHazards(); FinishHazardPass(); }
            check("nine stable validations have no repeat query, late and re-enabled hazards appear", p._nativeHazardQueries == 1 && p.Labels.Count == 301);
            p._phaseProfiler.Stop(145,null,"test");
            check("coverage reports new, reused and first query separately", p._phaseProfiler.LastReport.Contains("created=301") && p._phaseProfiler.LastReport.Contains("initialQueries=1 fallbackQueries=0"));
            p.RefreshRunSettingHazards(); p._selectedSceneTargetTypes.Clear(); p.RefreshRunSettingHazards();
            check("deselection cancels outstanding hazard discovery", !p._hazardPassActive);
            p.ResetHazardIndex(); p.Labels.Clear(); p._worldHazards = Array.Empty<DisableBasedOnRunSettings>();
            p._selectedSceneTargetTypes.Add(ThingSceneTargetType.Geyser);
            p._phaseProfiler.StartWindow(45,150);
            p.RefreshRunSettingHazards(); FinishHazardPass();
            p._phaseProfiler.Stop(195,null,"test");
            check("new scene resets candidates and records an actual zero-hit pass", p._nativeHazardQueries == 2 && p.Labels.Count == 0 && p._phaseProfiler.LastReport.Contains("path=Geyser scene=0 selection=0 skipped=0 starts=1 complete=1 zeroHitPasses=1"));
            _liveHazards = null;
            p._phaseProfiler.StartWindow(45,200);
            for (int i = 0; i < 2; i++) { p.RefreshRunSettingHazards(); FinishHazardPass(); }
            p._phaseProfiler.Stop(245,null,"test");
            check("missing observation hook re-queries and discloses each fallback", p._nativeHazardQueries == 4 && p._phaseProfiler.LastReport.Contains("initialQueries=0 fallbackQueries=2"));
            p.ResetHazardIndex(); _liveHazards = p._hazards;
            DisableBasedOnRunSettings Hazard(RunSettings.SETTINGTYPE setting, string name)
            {
                var h = new DisableBasedOnRunSettings {disableIfSettingDisabled = setting};
                h.gameObject.name = name;
                return h;
            }
            var mushroom = Hazard(RunSettings.SETTINGTYPE.Hazard_ExplodingMushrooms, "Jungle_SporeMushroomExplo");
            var geyser = Hazard(RunSettings.SETTINGTYPE.Hazard_Geysers, "Geyser");
            geyser.gameObject.Components.AddRange(new Component[] {new TriggerEvent(), new TimeEvent(), new MultipleGroundPoints()});
            var eruption = Hazard(RunSettings.SETTINGTYPE.Hazard_Geysers, "Geyser_Eruption");
            eruption.gameObject.Components.AddRange(geyser.gameObject.Components);
            var chestHazard = Hazard(RunSettings.SETTINGTYPE.Hazard_TrapChest, "LuggageTrick");
            var chest = new Luggage {spawnPool = SpawnPool.LuggageBeach};
            var trapComponent = new Peak.TrickLuggage {statusField = new StatusField()};
            chest.gameObject.Components.Add(trapComponent);
            chestHazard.gameObject.Components.AddRange(new Component[] {chest, trapComponent, new SpineCheck()});
            p._worldHazards = new[] {late, mushroom, geyser, eruption, chestHazard,
                Hazard(RunSettings.SETTINGTYPE.Hazard_ExplodingMushrooms, "Unrelated"),
                Hazard(RunSettings.SETTINGTYPE.Hazard_Geysers, "GeyserMissingComponents")};
            p._selectedSceneTargetTypes.UnionWith(HazardTypes);
            p.RefreshRunSettingHazards(); FinishHazardPass();
            check("four selected hazard types preserve their original targets", p.Labels.Count == 4 &&
                new[] {late.transform,mushroom.transform,geyser.transform,chest.transform}.All(tr => p.Labels.Values.Any(v => v.target == tr)));
            check("registry and hazard scans reuse the same chest label", p.RefreshLuggageLabel(chest) == LabelOutcome.Reused && p.Labels.Count == 4);
            p._phaseProfiler.StartWindow(45,300);
            var interrupted = p._phaseProfiler.Coverage.Begin("boundary-test", true);
            interrupted.Candidates++;
            p._phaseProfiler.Coverage.SetContext(2,3);
            p._phaseProfiler.Coverage.For("boundary-test").End();
            p._phaseProfiler.Stop(345,null,"test");
            check("cross-generation partial passes cannot become a complete zero hit", p._phaseProfiler.LastReport.Contains("zeroHitPasses=0 partialEnds=0 interrupted=1") &&
                p._phaseProfiler.LastReport.Contains("zeroHitPasses=0 partialEnds=1 interrupted=0"));
            _liveHazards = null;
            p._selectedSceneTargetTypes.Clear();
            p.Labels.Clear();
            p._selectedSceneTargetTypes.Add(ThingSceneTargetType.SporeCloud);
            p.RefreshActiveSceneTargets<FakeItem>(ThingSceneTargetType.SporeCloud,x=>allow);
            var sceneLabel=p.Labels.Values.Single();check("scene predicate starts valid",sceneLabel.valid());allow=false;Time.unscaledTime+=0.3f;
            check("existing scene label rechecks additional predicate",!sceneLabel.valid());FakeItems.Clear();
            p = NewHost("statue");
            var amulet = new Item { itemID = 101 }; amulet.UIData.itemName = "Healing Amulet";
            amulet.gameObject.Components.Add(new Peak.AmuletBase { amuletIndex = 2 });
            var ordinary = new Item { itemID = 102 }; ordinary.UIData.itemName = "Bandages";
            SingletonAsset<ItemDatabase>.Instance = new ItemDatabase();
            foreach (var prefab in new[] {amulet, ordinary}) SingletonAsset<ItemDatabase>.Instance.itemLookup[prefab.itemID] = prefab;
            p._catalog.AddRange(ThingCatalog.Load()); p.BuildCatalogIndexes();
            p._effectiveScopes = ThingLocationScope.Statue; p._selectedIds.Add(102);
            check("known ordinary selection skips statue pass", !p.ShouldScanStatues());
            p._selectedIds.Add(54321); check("unknown custom selection keeps statue pass", p.ShouldScanStatues());
            p._selectedIds.Clear(); p._selectedIds.Add(101); check("selected amulet enables statue pass", p.ShouldScanStatues());
            var statue = new Peak.PropSpawner_AmuletStatues(); var prop = new GameObject {name = "Healing"}; prop.transform.parent = statue.transform;
            var fragment = new FakeItem(); fragment.transform.parent = prop.transform;
            p.VisitStatueParents(fragment);
            var statueLabel = p.Labels.Values.Single();
            check("statue fallback resolves selected catalog amulet", statueLabel.target == fragment.transform && statueLabel.valid());
            fragment.pickedUp = true; check("picked fragment invalidates statue label", !statueLabel.valid());
            p.Labels.Clear(); p._visitedStatues.Clear(); p.VisitStatueParents(fragment);
            check("picked statue skips label construction", p.Labels.Count == 0);
            fragment.pickedUp = false; p._visitedStatues.Clear(); p.VisitStatueParents(fragment);
            check("denied statue pickup restores label", p.Labels.Values.Single().valid());
            prop.transform.parent = null;
            check("replacing child invalidates old statue label", !statueLabel.valid());
            var newProp = new GameObject {name = "Unknown"}; newProp.transform.parent = statue.transform;
            var newFragment = new FakeItem {realItemPrefab = amulet}; newFragment.transform.parent = newProp.transform;
            p.Labels.Clear(); p._visitedStatues.Clear(); p.VisitStatueParents(newFragment);
            check("replacement fragment uses its real item without a statue index", p.Labels.Values.Single().target == newFragment.transform);
            p=NewHost("camera");Camera.main=new Camera();var camera=p.GetMainCamera();Camera.main=new Camera();Time.unscaledTime+=0.6f;
            check("same-scene camera replacement is observed",p.GetMainCamera()==Camera.main && p.GetMainCamera()!=camera);

        }
    }
}
internal static class ResearchProgram
{
    public static void Main()
    {
        int total=0;
        WhereIsThing.WhereIsThingPlugin.RunStateFlows((name,ok)=>{
            if(!ok)throw new Exception("FAILED: "+name);
            total++;Console.WriteLine("PASS: "+name);
        });
        Console.WriteLine("All "+total+" production state-flow checks passed. Game/API doubles; native rendering and networking still require in-game validation.");
    }
}
