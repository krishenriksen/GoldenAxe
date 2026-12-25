using System;

namespace GoldenAxe;

internal interface ICampaignAudio : IDisposable
{
    void SetPaused(bool paused);
    void Play(ArcadeSound sound, float pan);
    void Play(ArcadeSound sound, float pan, float volume);
    void Update(int requested, double elapsed, float sceneGain);
}
