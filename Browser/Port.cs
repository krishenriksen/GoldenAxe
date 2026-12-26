using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

[assembly: SupportedOSPlatform("browser")]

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
        game = new Campaign(audio: new ArcadeAudio());
    }
    [JSExport]
    public static void Input(string name, bool down)
    {
        game.SetKey(Enum.Parse<Key>(name), down);
        if (name == "F5" && down && File.Exists(SaveGameStore.DefaultFile))
            Store("save", File.ReadAllText(SaveGameStore.DefaultFile));
    }

    // Card, opacity and subtitle/difficulty, followed by three back-to-front figures.
    // In gameplay, 3..6 describe the surf and 7..14 the terrain panorama and fade.
    // During northern boss fights, 8..12 carry the spell clock, center, impact and size.
    // Boss health and the Forge Bull shock wave timing and radius occupy 15..17.
    // Slots 18..33 describe the painting, 34..69 the HUD, and 70 onward the actor list.
    // Keep prompts and album data outside both the pose list and variable-length map data.
    const int PromptOffset = 72 + FighterArtwork.Limit * 10;
    const int GearOffset = PromptOffset + 4 + VictoryAlbum.PresentationSize;
    // Count, three ten-word player records, then five words per ground item.
    static readonly int[] view = GC.AllocateArray<int>(GearOffset + 31 + GearDrop.Limit * 5, pinned: true);
    [JSExport] public static unsafe int Presentation()
    {
        var (card, opacity) = game.Artwork;
        view[PromptOffset] = game.DisplayGame?.GoVisible == true ? 1 : 0;
        view[PromptOffset + 1] = game.EndMessage;
        view[PromptOffset + 2] = game.Paused ? 1 : 0;
        view[PromptOffset + 3] = game.SavedOpacity;
        game.WriteAlbum(view.AsSpan(PromptOffset + 4, VictoryAlbum.PresentationSize));
        view[GearOffset] = 0;
        view[0] = (int)card;
        view[3] = 0;
        view[1] = (int)Math.Round(opacity * 255);
        if (game.Crossing is { } voyage)
        {
            view[2] = voyage.Page;
            view[3] = (int)(voyage.Time * 60);
            fixed (int* p = view) return (int)p;
        }
        if (game.Parchment != null)
        {
            view[2] = game.MapIndex;
            game.WriteParchment(view.AsSpan(3, PromptOffset - 3));
            fixed (int* p = view) return (int)p;
        }
        view[2] = (int)Math.Round(AnimatedTitle.SubtitleOpacity(game.TitleTick) * 255);
        if (game.Selection is { } selection)
        {
            view[2] = selection.Demo ? -1 : (int)selection.Difficulty;
            Span<HeroSelection.Figure> figures = stackalloc HeroSelection.Figure[3];
            selection.Project(figures);
            for (int i = 0; i < figures.Length; i++)
            {
                var figure = figures[i];
                var j = 3 + i * 5;
                view[j] = figure.Hero;
                view[j+1] = (int)Math.Round(figure.X * 100);
                view[j+2] = (int)Math.Round(figure.Feet * 100);
                view[j+3] = (int)Math.Round(figure.Scale * 1000);
                view[j+4] = figure.Opacity;
            }
        }
        var art = game.Painting;
        view[18] = art?.Count ?? 0;
        if (card == Campaign.Card.None)
        {
            view[14] = art?.Fade ?? 0;
            view[7] = 0;
            if (art?.Crossing is { } crossing)
            {
                view[7] = crossing.Art + 1;
                view[8] = crossing.X + art.ShiftX;
                view[9] = crossing.Y + art.ShiftY;
                view[10] = crossing.Width;
                view[11] = crossing.Height;
                view[12] = crossing.FadeLeft;
                view[13] = crossing.FadeRight;
            }
        }
        if (art != null)
        {
            view[19] = art.Night ? (game.DisplayGame?.AreaIndex ?? 0) + 1 : 0;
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
                view[j+6] = panel.Art < PaintedStage.Skyline.Length ? PaintedStage.Skyline[panel.Art] : 0;
            }
        }
        var scene = game.DisplayGame;
        view[34] = scene != null && scene.Opening == null ? scene.HudOpacity : 0;
        view[70] = scene == null ? 0 : game.Poses.Count;
        if (scene != null)
        {
            // Selection and gameplay never share a frame.
            view[3] = game.Surf.Opacity;
            view[4] = game.Surf.Age;
            view[5] = game.Surf.Top;
            view[6] = game.Surf.Scroll;
            view[15] = 0;
            if (scene.AreaIndex is RiftCampaign.Foundry or NorthCampaign.Pass or NorthCampaign.Keep)
            {
                // These stages have no crossing panorama. Use its slots for the boss spell.
                view[8] = 0;
                foreach (var actor in scene.Actors)
                {
                    if (actor.BossHealthLimit <= 0) continue;
                    view[15] = actor.Health * 1000 / actor.BossHealthLimit;
                    if (actor.State != FighterState.Channeling) continue;
                    var point = scene.ProjectView(actor.TargetX, actor.TargetZ, scene.Ground(actor.TargetX, actor.TargetZ));
                    view[8] = actor.StateTicks + 1;
                    view[9] = (int)Math.Round(point.X) + (art?.ShiftX ?? 0);
                    view[10] = (int)Math.Round(point.Y) + (art?.ShiftY ?? 0);
                    view[11] = NorthCampaign.StrikeTick;
                    view[12] = actor.Kind == ActorKind.Stormcaller ? NorthCampaign.StormRadius : NorthCampaign.SunHalfWidth;
                }
            }
            view[16] = RiftCampaign.QuakeTick;
            view[17] = RiftCampaign.QuakeRadius;
            view[35] = (RiftCampaign.Includes(scene.AreaIndex) ? scene.AreaIndex : scene.AreaIndex * 2 + 1) + (scene.IsCamp ? 1 : 0);
            view[36] = scene.UnlimitedLives ? -1 : scene.Lives;
            view[37] = scene.HeroHealthSlots;
            view[38] = scene.Players.Length;
            view[39] = scene.TickCount;
            foreach (var actor in scene.Players)
            {
                int j = 40 + actor.PlayerIndex * 10;
                view[j] = Array.IndexOf(HeroDefinition.All, actor.Character);
                view[j+1] = actor.Health * 100 / Game.HealthPerSlot;
                view[j+2] = actor.Potions;
                view[j+3] = ArcadeRenderer.MeterLeft(scene, actor.PlayerIndex);
                view[j+4] = actor.Character.MagicLevels;
                // The first tier always starts with one bottle.
                for (int level = 1; level < actor.Character.MagicLevels; level++)
                    view[j+4+level] = actor.Character.MagicThresholds[level];
            }
            WriteEquipment(scene, art?.ShiftX ?? 0, art?.ShiftY ?? 0);
            fixed (byte* mask = game.PoseDepth) view[71] = (int)mask;
            for (int i = 0; i < game.Poses.Count; i++)
            {
                var pose = game.Poses[i];
                int j = 72 + i * 10;
                view[j] = pose.Art.Sheet;
                view[j+1] = pose.Art.Row;
                view[j+2] = pose.Art.Column;
                view[j+3] = pose.Bounds.X;
                view[j+4] = pose.Bounds.Bottom;
                view[j+5] = pose.Bounds.Width;
                view[j+6] = pose.Bounds.Height;
                view[j+7] = pose.Facing;
                // Four bytes keep the ten-word pose layout and the rest of the frame intact.
                view[j+8] = pose.Opacity | (pose.Breath << 8) | (pose.Bar.Health << 16) | (pose.Bar.Trail << 24);
                if (pose.Effect != null)
                {
                    fixed (byte* rgba = pose.Effect) view[j+9] = (int)rgba;
                }
                else
                    view[j+9] = (pose.Flash ? 1 : 0) | (pose.Grounded ? 2 : 0) | (pose.Struck ? 4 : 0)
                        | (scene.IsCamp ? 8 : 0) | (pose.FlipY ? 16 : 0) | (pose.Prone ? 32 : 0)
                        | (pose.Stone << 8) | (pose.Palette << 16);
            }
        }
        fixed (int* p = view) return (int)p;
    }
    private static void WriteEquipment(Game scene, int dx, int dy)
    {
        foreach (var player in scene.Players)
        {
            int j = GearOffset + 1 + player.PlayerIndex * 10;
            view[j] = player.Gear.Weapon;
            view[j+1] = player.Gear.Shield;
            view[j+2] = player.Gear.Armor;
            view[j+3] = Math.Max(0, player.ShieldReadyTick - scene.TickCount);
            view[j+4] = player.Gear.ShieldRecharge;
            view[j+5] = player.GearPickupTick < 0 ? 0 : player.GearNotice;
            view[j+6] = scene.TickCount - player.GearPickupTick;
            var point = scene.ProjectView(player.X, player.Z, player.Y);
            view[j+7] = (int)Math.Round(point.X) + dx;
            view[j+8] = (int)Math.Round(point.Y) + dy;
            view[j+9] = player.Facing;
        }
        view[GearOffset] = scene.Drops.Count;
        for (int i = 0; i < scene.Drops.Count; i++)
        {
            var drop = scene.Drops[i];
            var point = scene.ProjectView(drop.X, drop.Z, drop.Y);
            int j = GearOffset + 31 + i * 5;
            view[j] = (int)drop.Slot;
            view[j+1] = drop.Level;
            view[j+2] = (int)Math.Round(point.X) + dx;
            view[j+3] = (int)Math.Round(point.Y) + dy;
            view[j+4] = scene.TickCount - drop.Tick;
        }
    }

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
internal sealed partial class ArcadeAudio : ICampaignAudio
{
    int track;
    float gain;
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
