using System;
using CastleBuilder.Engine;
using Microsoft.Xna.Framework.Audio;

namespace CastleBuilder.Services;

public class AudioManager
{
    private readonly ProceduralAudio _audio;
    private SoundEffectInstance? _ambientInstance;
    private SoundEffectInstance? _crowdMurmurInstance;
    private SoundEffectInstance? _setupThemeInstance;
    private long _lastQuestProgressMs;

    public AudioManager(ProceduralAudio audio)
    {
        _audio = audio;
    }

    public void PlayPlace() => _audio.PlaceSound.Play(0.65f, -0.1f, 0f);

    public void PlayError() => _audio.ErrorSound.Play(0.5f, 0f, 0f);

    public void PlayClick() => _audio.UIClickSound.Play(0.35f, 0f, 0f);
    public void PlayDialogueBlip() => PlayDialogueBlip(1);
    public void PlayDialogueBlip(int variant)
    {
        int idx = Math.Clamp(variant, 0, _audio.DialogueBlipVariants.Length - 1);
        _audio.DialogueBlipVariants[idx].Play(0.18f, 0.04f, 0f);
    }
    public void PlayQuestAccepted() => _audio.QuestAcceptSound.Play(0.5f, 0f, 0f);
    public void PlayQuestProgress()
    {
        long now = Environment.TickCount64;
        if (now - _lastQuestProgressMs < 140) return;
        _lastQuestProgressMs = now;
        _audio.QuestProgressSound.Play(0.45f, 0f, 0f);
    }
    public void PlayQuestComplete() => _audio.QuestCompleteSound.Play(0.6f, 0f, 0f);
    public void PlayTravel() => _audio.TravelSound.Play(0.5f, -0.05f, 0f);
    public void PlayBarter() => _audio.BarterSound.Play(0.4f, 0.1f, 0f);

    public void StartAmbient()
    {
        StopSetupTheme();
        if (_ambientInstance != null && _ambientInstance.State == SoundState.Playing)
            return;

        _ambientInstance?.Dispose();
        _ambientInstance = _audio.AmbientLoop.CreateInstance();
        _ambientInstance.IsLooped = true;
        _ambientInstance.Volume = 0.25f;
        _ambientInstance.Play();
    }

    public void SetTownCrowdMurmur(bool enabled)
    {
        if (!enabled)
        {
            if (_crowdMurmurInstance != null)
            {
                _crowdMurmurInstance.Stop();
                _crowdMurmurInstance.Dispose();
                _crowdMurmurInstance = null;
            }
            return;
        }

        if (_crowdMurmurInstance != null && _crowdMurmurInstance.State == SoundState.Playing)
            return;

        _crowdMurmurInstance?.Dispose();
        _crowdMurmurInstance = _audio.CrowdMurmurLoop.CreateInstance();
        _crowdMurmurInstance.IsLooped = true;
        _crowdMurmurInstance.Volume = 0.14f;
        _crowdMurmurInstance.Play();
    }

    public void StartSetupTheme()
    {
        StopAmbient();
        if (_setupThemeInstance != null && _setupThemeInstance.State == SoundState.Playing)
            return;

        _setupThemeInstance?.Dispose();
        _setupThemeInstance = _audio.SetupThemeLoop.CreateInstance();
        _setupThemeInstance.IsLooped = true;
        _setupThemeInstance.Volume = 0.3f;
        _setupThemeInstance.Play();
    }

    public void StopAmbient()
    {
        if (_ambientInstance == null) return;
        _ambientInstance.Stop();
        _ambientInstance.Dispose();
        _ambientInstance = null;
        SetTownCrowdMurmur(false);
    }

    public void StopSetupTheme()
    {
        if (_setupThemeInstance == null) return;
        _setupThemeInstance.Stop();
        _setupThemeInstance.Dispose();
        _setupThemeInstance = null;
    }
}
