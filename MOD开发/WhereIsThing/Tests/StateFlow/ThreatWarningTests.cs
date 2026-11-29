using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public partial class Character
{
    public class Refs { public Component hip = new(); }
    public class Data { public bool dead; }
    public Refs refs = new();
    public Data data = new();
    public PhotonView photonView = new();
}
public class GameUtils : Component { public static GameUtils instance; }
public class ZombieManager : Component { public List<MushroomZombie> zombies = new(); }
public class MushroomZombie : Component
{
    public enum State { Sleeping, Chasing, Dead }
    public State currentState;
    public bool isNPCZombie = true;
}
public class GUIManager { public static GUIManager instance; public GameObject lavaRises; }
namespace UnityEngine
{
    public class AudioSource : Component
    {
        public object clip, outputAudioMixerGroup;
        public float volume, pitch, spatialBlend;
        public bool loop, playOnAwake, isPlaying;
        public int plays;
        public void Play() { plays++; isPlaying = true; }
        public void Stop() { isPlaying = false; }
    }
}

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private readonly TestSetting<bool> _threatWarnings = new() { Value = ThreatWarnings.DefaultEnabled };
        private readonly TestSetting<int> _zombieWarningDistance = new() { Value = ThreatWarnings.DefaultZombieWarningDistance };
        private static WhereIsThingPlugin _warningPlugin;
        private ThreatKind _warningSelection, _drawnWarnings, _announcedWarnings;
        private Character _warningPlayer;
        private ZombieManager _zombieManager;
        private bool _zombieNearby, _warningChinese;
        private float _nextZombieCheck, _condorWarningUntil, _nextWarningFontTry, _nextWarningSoundTry;
        private GUIManager _warningAudioGui;
        private AudioSource _lavaSound, _warningAudio;
        private int _warningDrawCalls;
        private const int ZombieProximityStage = 36, WarningHudStage = 37, CondorWarningStage = 38;
        private const int WarningSoundPrepareStage = 39, CondorSoundPlayStage = 40, ZombieSoundPlayStage = 41;
        private void DrawThreatWarnings(ThreatKind visible, bool chinese, float now)
        {
            _warningDrawCalls++;
            _drawnWarnings = visible;
            _warningChinese = chinese;
        }
        private void HideWarningText() { }

        private static void TestWarningSources(Action<string, bool> check)
        {
            var p = _warningPlugin = NewHost("warning-sources");
            p._localPresets[0].SelectedSceneTargetTypes.UnionWith(new[] { ThingSceneTargetType.MushroomZombie, ThingSceneTargetType.Condor });
            p.SaveLocalPresets();
            p.RefreshEffectivePresetState(false, false);
            var player = Character.localCharacter = new Character();
            var game = GameUtils.instance = new GameUtils();
            p.RefreshRegisteredTargets();
            check("zombie map scan and proximity check leave a missing manager absent", p.Labels.Count == 0 && !p.HasNearbyZombie(player) && game.GetComponent<ZombieManager>() == null);
            var manager = game.gameObject.AddComponent<ZombieManager>();
            manager.zombies.Add(new MushroomZombie());
            p.RefreshRegisteredTargets();
            check("map and proximity both pick up a manager created later by the game", p.Labels.Count == 1 && p.HasNearbyZombie(player) && p._zombieManager == manager);
            GameUtils.instance = new GameUtils();
            p.RefreshRegisteredTargets();
            check("replacing GameUtils drops the former manager without creating another", p._zombieManager == null && !p.HasNearbyZombie(player) && GameUtils.instance.GetComponent<ZombieManager>() == null);
            GameUtils.instance = null;
            check("proximity tolerates an absent GameUtils", !p.HasNearbyZombie(player));

            p.SetThreatWarnings(true);
            var stages = new string[CondorWarningStage + 1];
            stages[CondorWarningStage] = "CondorWarningEvent";
            p._phaseProfiler = new BoundedPhaseProfiler(stages);
            p._phaseProfiler.StartWindow(45, Time.unscaledTime);
            int previousFrame = Time.frameCount;
            Time.frameCount = 100;
            p.UpdatePhaseContext();
            Time.frameCount = 101;
            OnCondorWarningAction(player.photonView, Condor.CondorActionType.Swoop);
            p._phaseProfiler.Stop(Time.unscaledTime, null, "test");
            check("dive received before Update records frame 101 in the exported event", p._phaseProfiler.LastReport.Contains("CondorWarningEvent Count=1 ") && p._phaseProfiler.LastReport.Contains(" frame=101}"));
            Time.frameCount = previousFrame;
            _warningPlugin = null;
            Character.localCharacter = null;
        }

        private static void TestThreatWarnings(Action<string, bool> check)
        {
            var p = _warningPlugin = NewHost("warnings");
            var stages = new string[ZombieSoundPlayStage + 1];
            stages[WarningSoundPrepareStage] = "WarningSoundPrepare";
            stages[CondorSoundPlayStage] = "CondorSoundPlay";
            stages[ZombieSoundPlayStage] = "ZombieSoundPlay";
            p._phaseProfiler = new BoundedPhaseProfiler(stages);
            p._phaseProfiler.StartWindow(45, Time.unscaledTime);
            p.UpdateRoomState();
            p._displayActive = false;
            var player = Character.localCharacter = new Character();
            GameUtils.instance = new GameUtils();
            var manager = GameUtils.instance.gameObject.AddComponent<ZombieManager>();
            var npc = new MushroomZombie();
            var body = npc.gameObject.AddComponent<Character>();
            npc.transform.position = new Vector3(1000, 0, 0);
            manager.zombies.Add(npc);
            GUIManager.instance = new GUIManager { lavaRises = new GameObject { activeInHierarchy = false } };
            var soundChild = new GameObject { name = "SFX" };
            soundChild.transform.parent = GUIManager.instance.lavaRises.transform;
            var original = soundChild.AddComponent<AudioSource>();
            original.clip = new object(); original.outputAudioMixerGroup = new object(); original.volume = .5f; original.pitch = 1f;
            p.CacheLavaWarningSound();
            soundChild.transform.parent = null;

            void Select(params ThingSceneTargetType[] targets)
            {
                var selected = p._localPresets[0].SelectedSceneTargetTypes;
                selected.Clear(); selected.UnionWith(targets);
                p._selectionDirty = true;
                p.RefreshEffectivePresetState(false, false);
            }
            void Tick(float seconds = 0f) { Time.unscaledTime += seconds; p.TickThreatWarnings(); }
            void Move(float distance) { body.refs.hip.transform.position = new Vector3(0, distance, 0); Tick(.26f); }

            Select(ThingSceneTargetType.MushroomZombie, ThingSceneTargetType.Condor);
            OnCondorWarningAction(player.photonView, Condor.CondorActionType.Swoop);
            Tick();
            check("default-off skips proximity, HUD and audio", !p._threatWarnings.Value && p._zombieManager == null && p._warningAudio == null && p._warningDrawCalls == 0);
            Select(ThingSceneTargetType.Spider); p.SetThreatWarnings(true); Tick();
            check("spider-only selections retain map tags without proximity or sound", p._selectedSceneTargetTypes.Contains(ThingSceneTargetType.Spider) && p._zombieManager == null && p._warningAudio == null);
            Select(ThingSceneTargetType.MushroomZombie);
            Move(30.01f); check("outside thirty metres stays quiet", p._drawnWarnings == ThreatKind.None && p._warningAudio == null);
            Move(30f);
            var audio = p._warningAudio;
            check("an existing NPC at thirty metres warns without C, using its live body", p._drawnWarnings == ThreatKind.Zombie && !p._displayActive && audio?.plays == 1);
            check("the local source plays the original lava clip with its mixer and settings", audio.clip == original.clip && audio.outputAudioMixerGroup == original.outputAudioMixerGroup && audio.volume == .5f && audio.pitch == 1f && audio.spatialBlend == 0 && !audio.loop && !audio.playOnAwake);
            check("detached game sound and original HUD remain untouched", original.plays == 0 && !GUIManager.instance.lavaRises.activeInHierarchy);
            int draws = p._warningDrawCalls;
            Move(35f); Tick(4f);
            check("at the exit boundary the persistent warning does not redraw or replay", p._drawnWarnings == ThreatKind.Zombie && audio.plays == 1 && p._warningDrawCalls == draws);
            body.refs.hip.transform.position = new Vector3(0, 36f, 0); Tick(.1f);
            check("proximity check is throttled", p._drawnWarnings == ThreatKind.Zombie);
            Tick(.16f); Move(33f);
            check("leaving thirty-five metres re-arms only inside thirty metres", p._drawnWarnings == ThreatKind.None && audio.plays == 1);
            player.refs.hip.transform.position = new Vector3(0, 4f, 0); Tick(.26f);
            check("walking up to an existing zombie alerts again", p._drawnWarnings == ThreatKind.Zombie && audio.plays == 2);
            npc.currentState = MushroomZombie.State.Dead; Tick(.26f);
            npc.currentState = MushroomZombie.State.Sleeping; npc.isNPCZombie = false; Tick(.26f);
            npc.isNPCZombie = true; npc.isActiveAndEnabled = false; Tick(.26f);
            check("dead, player-derived and inactive zombies are excluded", p._drawnWarnings == ThreatKind.None && audio.plays == 2);
            npc.isActiveAndEnabled = true;
            Select(ThingSceneTargetType.Condor);
            OnCondorWarningAction(new PhotonView(), Condor.CondorActionType.Swoop);
            OnCondorWarningAction(player.photonView, Condor.CondorActionType.Carry); Tick();
            check("condor teammate dives and carry events stay quiet", p._drawnWarnings == ThreatKind.None && audio.plays == 2);
            var extra = new ThingPresetDefinition("extra", "Extra"); extra.SelectedSceneTargetTypes.Add(ThingSceneTargetType.MushroomZombie);
            p._localPresets.Add(extra); p._activeLocalPresetIds.Add(extra.Id);
            Select(ThingSceneTargetType.Condor);
            OnCondorWarningAction(player.photonView, Condor.CondorActionType.Swoop); Tick();
            check("simultaneous alerts from active presets share one sound", p._drawnWarnings == (ThreatKind.Zombie | ThreatKind.Condor) && audio.plays == 3);
            OnCondorWarningAction(player.photonView, Condor.CondorActionType.Swoop); Tick(.2f);
            check("repeated dive updates do not restart audio", audio.plays == 3);
            Tick(2.1f); check("only the dive text expires after two seconds", p._drawnWarnings == ThreatKind.Zombie);
            OnCondorWarningAction(player.photonView, Condor.CondorActionType.Swoop); Tick();
            check("a new targeted dive sounds even with the zombie alert already visible", audio.plays == 4);
            p._activeLocalPresetIds.Remove(extra.Id); Select(ThingSceneTargetType.Condor); Tick();
            check("deselecting zombies preserves the current dive", p._drawnWarnings == ThreatKind.Condor && audio.plays == 4);
            p.SetThreatWarnings(false);
            check("switching off immediately clears HUD and stops only the warning source", p._drawnWarnings == ThreatKind.None && !audio.isPlaying && p._zombieManager == null);
            Select(ThingSceneTargetType.MushroomZombie); p.SetThreatWarnings(true);
            player.data.dead = true; Tick(); check("no warnings for a dead local player", p._drawnWarnings == ThreatKind.None && audio.plays == 4);
            player.data.dead = false; p._restrictClientPresets.Value = false; PhotonNetwork.IsMasterClient = false;
            PhotonNetwork.CurrentRoom = new() { Name = "client" }; p.UpdateRoomState(); Tick();
            check("client warns for already synchronized nearby NPCs", p._drawnWarnings == ThreatKind.Zombie && audio.plays == 5);
            Character.localCharacter = new Character(); Character.localCharacter.refs.hip.transform.position = new Vector3(100, 0, 0); Tick();
            check("changing characters clears the previous proximity and sound", p._drawnWarnings == ThreatKind.None && !audio.isPlaying);
            GUIManager.instance = new GUIManager { lavaRises = new GameObject() };
            Character.localCharacter = player; Tick();
            check("missing scene audio does not hide a warning or reuse obsolete audio", p._drawnWarnings == ThreatKind.Zombie && audio.plays == 5);
            soundChild.transform.parent = GUIManager.instance.lavaRises.transform;
            Tick(.5f); check("unavailable sound lookup is throttled", audio.plays == 5);
            Tick(.51f); check("late scene audio plays once when available", audio.plays == 6);
            p._zombieWarningDistance.Value = 10;
            Tick(.26f);
            check("reducing the live config clears a zombie outside the new range", p._drawnWarnings == ThreatKind.None);
            p._zombieWarningDistance.Value = 50;
            Move(54f); // The player's hip is four metres above the origin.
            check("increasing the config triggers at the new fifty metre boundary", p._drawnWarnings == ThreatKind.Zombie && audio.plays == 7);
            Move(59f);
            check("the configured radius keeps its five metre release margin", p._drawnWarnings == ThreatKind.Zombie && audio.plays == 7);
            Move(59.01f);
            check("moving beyond the configured release boundary clears the alert", p._drawnWarnings == ThreatKind.None);
            p._phaseProfiler.Stop(Time.unscaledTime, null, "test");
            string timing = p._phaseProfiler.LastReport;
            check("two local dive sounds are recorded including a shared warning", timing.Contains("CondorSoundPlay Count=2 "));
            check("audio timing counts only actual playback and separates preparation retries", timing.Contains("ZombieSoundPlay Count=5 ") && timing.Contains("WarningSoundPrepare Count=8 "));
            p.SetThreatWarnings(false); _warningPlugin = null; Character.localCharacter = null; GameUtils.instance = null; GUIManager.instance = null;
        }
    }
}
