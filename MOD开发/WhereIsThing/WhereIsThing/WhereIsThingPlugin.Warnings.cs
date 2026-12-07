using System;
using BepInEx.Configuration;
using HarmonyLib;
using Photon.Pun;
using TMPro;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private ConfigEntry<bool> _threatWarnings;
        private ConfigEntry<int> _zombieWarningDistance;
        private static WhereIsThingPlugin _warningPlugin;
        private ThreatKind _warningSelection, _drawnWarnings, _announcedWarnings;
        private Character _warningPlayer;
        private ZombieManager _zombieManager;
        private bool _zombieNearby;
        private float _nextZombieCheck, _condorWarningUntil, _nextWarningFontTry, _nextWarningSoundTry;
        private GUIManager _warningAudioGui;
        private AudioSource _lavaSound, _warningAudio;
        private TextMeshProUGUI _warningText;
        private bool _warningChinese;

        private void SetThreatWarnings(bool enabled)
        {
            if (_threatWarnings.Value == enabled) return;
            _threatWarnings.Value = enabled;
            if (!enabled) ResetThreatWarnings();
            PersistConfig();
            RefreshPickerSettings();
        }

        private void InstallWarningHooks()
        {
            _warningPlugin = this;
            try
            {
                _harmony.Patch(AccessTools.DeclaredMethod(typeof(Condor), nameof(Condor.RPCA_CondorAction)),
                    postfix: new HarmonyMethod(typeof(WhereIsThingPlugin), nameof(OnCondorWarningAction)));
            }
            catch (Exception ex) { _log.LogWarning("Could not observe condor dive warnings. " + ex.Message); }
        }

        private void SetWarningSelection(ThreatKind selected)
        {
            if (_warningSelection == selected) return;
            if (((_warningSelection ^ selected) & ThreatKind.Zombie) != 0)
            {
                _zombieNearby = false;
                _nextZombieCheck = 0f;
            }
            if ((selected & ThreatKind.Condor) == 0) _condorWarningUntil = 0f;
            if (selected == ThreatKind.None || ((_announcedWarnings & selected) == ThreatKind.None && _announcedWarnings != ThreatKind.None))
                StopWarningSound();
            _announcedWarnings &= selected;
            _warningSelection = selected;
        }

        private ZombieManager GetExistingZombieManager()
        {
            // The singleton getter adds a gameplay component if it is missing.
            var game = GameUtils.instance;
            if (game == null) return _zombieManager = null;
            if (_zombieManager == null || _zombieManager.gameObject != game.gameObject)
                game.TryGetComponent(out _zombieManager);
            return _zombieManager;
        }

        private bool HasNearbyZombie(Character player)
        {
            var manager = GetExistingZombieManager();
            if (manager == null) return false;
            var zombies = manager.zombies;
            if (zombies == null || zombies.Count == 0) return false;
            var center = player.refs?.hip != null ? player.refs.hip.transform.position : player.transform.position;
            float radius = _zombieWarningDistance.Value + (_zombieNearby ? ThreatWarnings.ZombieExitMargin : 0f);
            for (int i = 0; i < zombies.Count; i++)
            {
                var zombie = zombies[i];
                if (zombie == null || !zombie.isActiveAndEnabled || !zombie.isNPCZombie || zombie.currentState == MushroomZombie.State.Dead) continue;
                var position = zombie.TryGetComponent<Character>(out var body) && body.refs?.hip != null
                    ? body.refs.hip.transform.position : zombie.transform.position;
                if ((position - center).sqrMagnitude <= radius * radius) return true;
            }
            return false;
        }

        private static void OnCondorWarningAction(PhotonView __0, Condor.CondorActionType __1)
        {
            var plugin = _warningPlugin;
            if (__1 != Condor.CondorActionType.Swoop || plugin == null || !plugin._enabled.Value ||
                !plugin._threatWarnings.Value || (plugin._warningSelection & ThreatKind.Condor) == 0) return;
            plugin.UpdatePhaseContext(); // Photon may dispatch before this frame's Update.
            using (plugin._phaseProfiler.Measure(CondorWarningStage))
            {
                var player = Character.localCharacter;
                if (player == null || player.data == null || player.data.dead || __0 == null || __0 != player.photonView) return;
                plugin.UseWarningPlayer(player);
                plugin._condorWarningUntil = Time.unscaledTime + 2f;
            }
        }

        private void UseWarningPlayer(Character player)
        {
            if (ReferenceEquals(_warningPlayer, player)) return;
            ResetThreatWarnings();
            _warningPlayer = player;
        }

        private void ResetThreatWarnings()
        {
            _warningPlayer = null;
            _zombieManager = null;
            _zombieNearby = false;
            _condorWarningUntil = _nextZombieCheck = _nextWarningFontTry = _nextWarningSoundTry = 0f;
            _drawnWarnings = _announcedWarnings = ThreatKind.None;
            StopWarningSound();
            HideWarningText();
        }

        private void HideWarningText()
        {
            if (_warningText != null && _warningText.gameObject.activeSelf) _warningText.gameObject.SetActive(false);
        }

        private void TickThreatWarnings()
        {
            bool checkZombies = (_warningSelection & ThreatKind.Zombie) != 0;
            if (!_threatWarnings.Value || !_enabled.Value || _warningSelection == ThreatKind.None ||
                (!checkZombies && ReferenceEquals(_warningPlayer, null)))
            {
                if (!ReferenceEquals(_warningPlayer, null)) ResetThreatWarnings();
                return;
            }
            var player = Character.localCharacter;
            if (player == null || player.data == null || player.data.dead)
            {
                if (!ReferenceEquals(_warningPlayer, null)) ResetThreatWarnings();
                return;
            }
            UseWarningPlayer(player);
            float now = Time.unscaledTime;
            if (checkZombies && now >= _nextZombieCheck)
            {
                _nextZombieCheck = now + ThreatWarnings.ZombieCheckInterval;
                using (_phaseProfiler.Measure(ZombieProximityStage)) _zombieNearby = HasNearbyZombie(player);
            }
            ThreatKind visible = ThreatKind.None;
            if (now < _condorWarningUntil) visible |= ThreatKind.Condor;
            if (_zombieNearby) visible |= ThreatKind.Zombie;
            if (visible == ThreatKind.None)
            {
                _nextWarningSoundTry = 0f;
                if (!checkZombies && (_warningAudio == null || !_warningAudio.isPlaying)) _warningPlayer = null;
            }
            _announcedWarnings &= visible;
            if ((visible & ~_announcedWarnings) != ThreatKind.None && now >= _nextWarningSoundTry)
            {
                if (TryPlayWarningSound(visible & ~_announcedWarnings)) _announcedWarnings = visible;
                else _nextWarningSoundTry = now + 1f;
            }
            bool chinese = visible != ThreatKind.None && ThingUi.IsChinese;
            if (visible == _drawnWarnings && (visible == ThreatKind.None || chinese == _warningChinese)) return;
            if (visible != ThreatKind.None && now < _nextWarningFontTry) return;
            using (_phaseProfiler.Measure(WarningHudStage)) DrawThreatWarnings(visible, chinese, now);
        }

        private void CacheLavaWarningSound()
        {
            var gui = GUIManager.instance;
            if (gui == null || gui.lavaRises == null) return;
            if (_warningAudioGui == gui && _lavaSound != null) return;
            // The SFX child detaches on first activation (NoParent.Start). Keep the original source reference.
            var child = gui.lavaRises.transform.Find("SFX");
            _lavaSound = child != null ? child.GetComponent<AudioSource>() : null;
            _warningAudioGui = gui;
        }

        private bool TryPlayWarningSound(ThreatKind started)
        {
            using (_phaseProfiler.Measure(WarningSoundPrepareStage))
                if (!PrepareWarningSound()) return false;
            // Simultaneous alerts use one sound. Attribute it to the targeted dive when present.
            int stage = (started & ThreatKind.Condor) != 0 ? CondorSoundPlayStage : ZombieSoundPlayStage;
            using (_phaseProfiler.Measure(stage)) _warningAudio.Play();
            return true;
        }

        private bool PrepareWarningSound()
        {
            CacheLavaWarningSound();
            if (_canvas == null || _lavaSound == null || _warningAudioGui == null || _warningAudioGui != GUIManager.instance) return false;
            var clip = _lavaSound.clip;
            if (clip == null) return false;
            if (_warningAudio == null)
            {
                _warningAudio = _canvas.gameObject.AddComponent<AudioSource>();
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
            if (_warningAudio != null && _warningAudio.isPlaying) _warningAudio.Stop();
        }

        private void DrawThreatWarnings(ThreatKind visible, bool chinese, float now)
        {
            if (visible == ThreatKind.None)
            {
                HideWarningText();
            }
            else
            {
                if (_canvas == null) return;
                TMP_FontAsset font = _font;
                if (font == null)
                {
                    using var operation = MeasureOperation("WarningFontLookup");
                    font = FontHelper.GetChineseCapable();
                }
                if (font == null) { _nextWarningFontTry = now + 1f; return; }
                _font = font;
                if (_warningText == null)
                {
                    using var operation = MeasureOperation("CreateWarningText");
                    var obj = new GameObject("WhereIsThingThreatWarnings", typeof(RectTransform));
                    obj.transform.SetParent(_canvas.transform, false);
                    _warningText = obj.AddComponent<TextMeshProUGUI>();
                    var rect = _warningText.rectTransform;
                    rect.anchorMin = new Vector2(0.04f, 0.84f);
                    rect.anchorMax = new Vector2(0.96f, 0.84f);
                    rect.sizeDelta = new Vector2(0f, 210f);
                    _warningText.alignment = TextAlignmentOptions.Center;
                    _warningText.fontSize = 60f;
                    _warningText.fontStyle = FontStyles.Bold;
                    _warningText.color = new Color32(255, 48, 48, 255);
                    _warningText.raycastTarget = false;
                }
                const float outlineWidth = 0.08f;
                if (_warningText.font != font || !Mathf.Approximately(_warningText.outlineWidth, outlineWidth))
                {
                    _warningText.font = font;
                    _warningText.outlineColor = new Color32(30, 0, 0, 255);
                    _warningText.outlineWidth = outlineWidth;
                }
                _warningText.text = ThreatWarnings.Message(visible, chinese);
                _warningText.gameObject.SetActive(true);
            }
            _drawnWarnings = visible;
            _warningChinese = chinese;
        }
    }
}
