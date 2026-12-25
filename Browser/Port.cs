using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices.JavaScript;
using Avalonia.Input;
namespace GoldenAxe;

internal static partial class Port
{
    static Campaign game;
    static readonly int[] pixels = GC.AllocateArray<int>(ArcadeData.MaxViewWidth * ArcadeData.Height, pinned: true);
    public static void Main() { }
    [JSImport("store", "host")] internal static partial void Store(string name, string value);
    [JSExport]
    public static void Start(string save, string hero)
    {
        using var data = typeof(Port).Assembly.GetManifestResourceStream("data.zip");
        ZipFile.ExtractToDirectory(data, ArcadeData.AssetDirectory);
        Directory.CreateDirectory(Path.GetDirectoryName(SaveGameStore.DefaultFile)!);
        if (save.Length > 0) File.WriteAllText(SaveGameStore.DefaultFile, save);
        if (hero.Length > 0) File.WriteAllText(Path.Combine(Path.GetDirectoryName(SaveGameStore.DefaultFile)!, "hero.txt"), hero);
        game = new Campaign(true, browser: true);
    }
    [JSExport]
    public static void Input(string name, bool down)
    {
        game.SetKey(Enum.Parse<Key>(name), down);
        if (name == "F5" && down && File.Exists(SaveGameStore.DefaultFile))
            Store("save", File.ReadAllText(SaveGameStore.DefaultFile));
    }
    [JSExport] public static void Solo(int hero, int difficulty)
    {
        game.StartSolo(hero, difficulty);
        Store("hero", hero.ToString());
    }

    // One contiguous snapshot per displayed frame. The network simulation never reads it.
    static readonly int[] view = GC.AllocateArray<int>(36, pinned: true);
    [JSExport] public static unsafe int Presentation()
    {
        var scene = game.CurrentGame;
        var art = game.Painting;
        view[0] = game.AtTitle ? -1 : game.ShowingMap ? 0 : scene.Players.Length;
        view[1] = scene.Lives;
        view[2] = scene.AreaIndex * 2 + (scene.IsCamp ? 2 : 1);
        view[3] = scene.Opening == null ? scene.HudOpacity : 0;
        view[4] = scene.HeroHealthLimit;
        view[5] = scene.Opening?.ShowingDialogue == true ? 1 : 0;
        foreach (var actor in scene.Players)
        {
            var i = 6 + actor.PlayerIndex * 4;
            view[i] = Array.IndexOf(HeroDefinition.All, actor.Character);
            view[i+1] = actor.Health;
            view[i+2] = actor.Potions;
            view[i+3] = actor.Character.PotionCapacity;
        }
        view[18] = art?.Count ?? 0;
        if (art != null)
        {
            view[19] = art.Night ? 1 : 0;
            for (int i = 0; i < art.Count; i++)
            {
                var panel = art.Panels[i];
                var j = 20 + i * 7;
                view[j] = panel.Art;
                view[j+1] = panel.X + art.ShiftX;
                view[j+2] = panel.Y + art.ShiftY;
                view[j+3] = panel.Width;
                view[j+4] = panel.Height;
                view[j+5] = panel.Horizon;
                view[j+6] = PaintedStage.Skyline[panel.Art];
            }
        }
        fixed (int* p = view) return (int)p;
    }
    [JSExport] public static string Dialogue() => string.Join(" ", game.CurrentGame.Opening.DialogueLines);
    [JSExport]
    public static void Online(int hero, int partner, int third, int difficulty, int seed) =>
        game.StartOnline(hero, partner, difficulty, seed, third);

    [JSExport]
    public static unsafe int OnlineTick(int buttons, bool render)
    {
        game.OnlineTick(buttons, render);
        if (game.OnlineFinished) return -1;
        if (!render) return 0;
        game.CopyFrame(pixels);
        fixed (int* p = pixels) return (int)p;
    }

    [JSExport] public static int Resize(int width)
    {
        width = Math.Clamp(width, ArcadeData.WideWidth, ArcadeData.MaxViewWidth);
        game.ResizeView(width);
        return width;
    }

    [JSExport] public static void Clear() => game.ClearInput();
    [JSExport]
    public static unsafe int Tick(double dt)
    {
        var before = HeroPreference.Selected;
        game.Update(dt);
        if (before != HeroPreference.Selected) Store("hero", HeroPreference.Selected.ToString());
        game.CopyFrame(pixels);
        fixed (int* p = pixels) return (int)p;
    }
}
internal sealed partial class ArcadeAudio : IDisposable
{
    int track;
    float gain;
    public static ArcadeAudio TryOpen() => new();
    [JSImport("effect", "host")] static partial void Effect(int id, double pan, double volume);
    [JSImport("music", "host")] static partial void Music(int id, double volume, double start, double end);
    [JSImport("pause", "host")] internal static partial void Pause(bool paused);
    public void SetPaused(bool paused) => Pause(paused);
    public void Play(ArcadeSound id, float pan) => Play(id, pan, 1);
    public void Play(ArcadeSound id, float pan, float volume) => Effect((int)id, pan, volume * 0.8);
    public void Update(int requested, double elapsed, float sceneGain)
    {
        track = ArcadeMusic.Advance(track, requested, elapsed, sceneGain, ref gain);
        var (start, end) = ArcadeMusic.Loop(track);
        Music(track, ArcadeMusic.Volume * gain, start, end);
    }
    public void Dispose() => Music(0, 0, 0, 0);
}
