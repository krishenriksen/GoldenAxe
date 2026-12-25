// Code authored by Dean Edis (DeanTheCoder).
// Anyone is free to copy, modify, use, compile, or distribute this software,
// either in source code form or as a compiled binary, for any purpose.
//
// If you modify the code, please retain this copyright header,
// and consider contributing back to the repository or letting us know
// about your modifications. Your contributions are valued!
//
// THE SOFTWARE IS PROVIDED AS IS, WITHOUT WARRANTY OF ANY KIND.

using System;
using System.Collections.Generic;
using System.Linq;

namespace GoldenAxe;

internal sealed class Campaign : IDisposable
{
    private const int TitleIdleSeconds = 15;
    private const int EndFadeTicks = 45;
    private const int StageEndTicks = 180;
    internal const int IntroFadeTicks = 20;
    internal const int IntroDurationTicks = 120 + IntroFadeTicks * 2;
    private readonly ArcadeData[] m_areas = new ArcadeData[ArcadeData.AreaCount];
    private ArcadeData m_data;
    private Game m_game;
    private readonly ICampaignAudio m_audio;
    private ArcadeRenderer m_renderer;
    private CodedController m_controller;
    private readonly KeyboardController m_keyboard = new();
    private readonly HashSet<Key> m_pressedKeys = [];
    private readonly PixelScreenData m_arcade;
    private PixelScreenData m_wide;
    private readonly int[] m_card = new int[ArcadeData.Width * ArcadeData.Height];
    private PixelScreenData m_pixels;
    private double m_accumulator;
    private int m_endTicks;
    private Rgb[][] m_fadePalettes;
    private ArcadeTitleCard m_intro;
    private int m_introTicks;
    private ArcadeTitleCard m_title;
    private AnimatedTitle m_animatedTitle;
    private double? m_titleSeconds;
    private HeroSelection m_selection;
    private Difficulty m_difficulty = Difficulty.Arcade;
    private bool m_fadeInTitle;
    private IArcadeMap m_map;
    private double m_mapSeconds;
    private VictoryAlbum m_album;
    private System.Drawing.Rectangle m_photoCrop;
    private double m_albumFadeAt = double.PositiveInfinity;
    private bool ShowingAlbum => m_map != null && m_map is not RiftMap && m_game.RescuingCaptives;
    private double AlbumBrightness => Math.Clamp(1 - (m_mapSeconds - m_albumFadeAt) / 0.8, 0, 1);
    private PauseScreen m_pause = new();
    private readonly SaveGameStore m_saveGame;
    private AreaCheckpoint m_checkpoint;
    private double m_savedSeconds;
    private bool CanPause => m_introTicks == 0 && !m_titleSeconds.HasValue && m_selection == null;

    internal static int EndDelayTicks(Game game) => game.RescuingCaptives
        ? CastleRescue.Duration : game.IsCamp && game.Complete ? EndFadeTicks : StageEndTicks;

    internal static int FadeLevel(Game game, int endTicks)
    {
        var fadeTicks = EndDelayTicks(game) - endTicks;
        var duration = game.RescuingCaptives ? CastleRescue.FadeTicks : EndFadeTicks;
        return fadeTicks < duration ? Math.Clamp(fadeTicks * 30 / duration, 0, 30) : Math.Min(30, game.TickCount);
    }
    private bool IsInteractive => m_controller == null;
    private bool CanSave => m_onlineControllers == null && IsInteractive && CanPause && m_map == null && !m_game.Complete && !m_game.GameOver;

    // The browser combines keyboard, touch and gamepad presses before sending them.
    public void SetKey(Key key, bool down)
    {
        if (!down)
        {
            if (m_pressedKeys.Remove(key))
                m_keyboard.SetKey(key, false);
            return;
        }
        if (!m_pressedKeys.Add(key))
            return;
        // These must come first: any other key starts the title, leaves the demo or fades the album.
        if (key == Key.F5)
        {
            if (CanSave)
                m_savedSeconds = m_saveGame.Save(m_checkpoint) ? 1.5 : 0;
            return;
        }
        if (key == Key.F9)
        {
            LoadCheckpoint();
            return;
        }
        if (ShowingAlbum)
        {
            m_albumFadeAt = Math.Min(m_albumFadeAt, m_mapSeconds);
            return;
        }
        if (key == Key.P && CanPause)
            m_keyboard.SetKey(key, true);
        else if (m_pause.Paused)
            return;
        else if (!IsInteractive || key == Key.Escape && m_selection != null)
            StartCycle();
        else if (m_introTicks == 0 && m_titleSeconds.HasValue)
            StartSelection(demo: false);
        else
            m_keyboard.SetKey(key, true);
    }

    public void ClearInput()
    {
        m_pressedKeys.Clear();
        m_keyboard.Clear();
    }

    public void Dispose()
    {
        if (m_game != null)
            m_game.PlaySound = null;
        m_audio?.Dispose();
        m_map?.Dispose();
    }

    public Campaign(SaveGameStore saveGame = null, ICampaignAudio audio = null)
    {
        m_audio = audio;
        m_saveGame = saveGame ?? new SaveGameStore(SaveGameStore.DefaultFile);
        LoadArea(0);
        m_pixels = m_arcade = new PixelScreenData(ArcadeData.Width, ArcadeData.Height, m_data.Palette);
        m_wide = new PixelScreenData(ArcadeData.WideWidth, ArcadeData.Height, m_data.Palette);
        m_intro = ArcadeTitleCard.Load("intro.png", m_data.Palette.Length);
        m_introTicks = m_intro == null ? 0 : IntroDurationTicks;
        m_title = ArcadeTitleCard.TryLoad(System.IO.Path.Combine(ArcadeData.LocalAssetDirectory, "title.png"), m_data.Palette.Length);
        m_animatedTitle = m_title == null ? AnimatedTitle.Load(m_data) : null;
        if (m_title == null && m_animatedTitle == null)
            m_title = ArcadeTitleCard.Load("title.png", m_data.Palette.Length);
        StartCycle();
    }

    private KeyboardController[] m_onlineControllers;
    private long m_onlineTick;
    private int m_previousButtons;
    private static readonly Key[] s_buttons =
        [Key.Left, Key.Right, Key.Up, Key.Down, Key.S, Key.LeftShift, Key.D, Key.A, Key.P];
    internal bool OnlineFinished { get; private set; }

    internal enum Card { None, Intro, Title, Select, Map, Rift }

    internal RiftMap Crossing => m_map as RiftMap;

    internal ArcadeParchment Parchment => m_map as ArcadeParchment;
    private bool FinalVictory => MapIndex == NorthCampaign.Keep && Parchment != null;
    internal int MapIndex => m_data.AreaIndex;
    internal void WriteParchment(Span<int> output)
    {
        int next = Parchment.WritePresentation(output);
        if (!FinalVictory) return;
        // The final chart carries the party after the variable-length ink tiles.
        output[next++] = m_game.Players.Length;
        foreach (var player in m_game.Players)
            output[next++] = Array.IndexOf(HeroDefinition.All, player.Character);
    }

    internal bool Paused => m_pause.Paused;
    internal int EndMessage => DisplayGame == null ? 0 : m_renderer.EndMessage;
    internal int SavedOpacity => CanSave ? (int)(255 * Math.Min(1, m_savedSeconds / 0.75)) : 0;
    internal void WriteAlbum(Span<int> output) =>
        m_album.WritePresentation(output, MapIndex, m_photoCrop, ShowingAlbum ? m_mapSeconds : -1, AlbumBrightness);

    internal HeroSelection Selection => m_selection;
    internal int TitleTick => (int)(m_titleSeconds.GetValueOrDefault() * 60);
    private double IntroBrightness => Math.Min(1, Math.Min(IntroDurationTicks - m_introTicks, m_introTicks) / (double)IntroFadeTicks);

    // Return the HD layer opacity separately so the arcade animation can play underneath.
    internal (Card Art, double Opacity) Artwork
    {
        get
        {
            if (Crossing is { } crossing) return (Card.Rift, Math.Clamp(Math.Min(crossing.Time, RiftMap.Duration - crossing.Time) * 2, 0, 1));
            if (Parchment is { } map) return (Card.Map, map.Opacity * (ShowingAlbum ? AlbumBrightness : 1));
            if (m_introTicks > 0) return (Card.Intro, IntroBrightness);
            if (m_selection != null) return (Card.Select, m_selection.Brightness);
            if (m_titleSeconds.HasValue && m_animatedTitle != null)
                return (Card.Title, AnimatedTitle.ArtworkOpacity(TitleTick));
            return (Card.None, 0);
        }
    }

    internal PaintedStage Painting => m_pixels?.Painting;
    internal Game DisplayGame => m_pixels == m_wide ? m_game : null;
    internal DisplaySurf Surf => m_renderer.Surf;
    internal IReadOnlyList<DisplayPose> Poses => m_renderer.Poses;
    internal byte[] PoseDepth => m_pixels.PoseDepth;

    internal void StartOnline(int hero, int partner, int difficulty, int seed, int third = -1)
    {
        ResetScreens();
        m_introTicks = 0;
        m_titleSeconds = null;
        m_onlineControllers = third < 0 ? [m_keyboard, new()] : [m_keyboard, new(), new()];
        m_onlineTick = m_previousButtons = 0;
        OnlineFinished = false;
        LoadArea(0);
        m_album = new VictoryAlbum(new Random(seed));
        BeginArea(new Game(m_data, hero, new Random(seed), playOpening: true,
            difficulty: (Difficulty)difficulty, partners: third < 0 ? [partner] : [partner, third]));
    }

    internal void OnlineTick(int buttons, bool render)
    {
        // Double taps use the shared clock, including when a client catches up after a delay.
        for (var player = 0; player < m_onlineControllers.Length; player++)
        for (var i = 0; i < s_buttons.Length; i++)
        {
            var mask = 1 << (player * s_buttons.Length + i);
            if (((buttons ^ m_previousButtons) & mask) != 0)
                m_onlineControllers[player].SetKey(s_buttons[i], (buttons & mask) != 0, m_onlineTick * 1000 / 60);
        }
        m_previousButtons = buttons;
        m_onlineTick++;
        UpdateScene(1.0 / 60, render);
    }

    public void Update(double elapsed)
    {
        UpdateScene(elapsed);
        if (m_savedSeconds <= 0)
            return;
        m_savedSeconds = Math.Max(0, m_savedSeconds - Math.Max(0, elapsed));
    }

    private void UpdateScene(double elapsed, bool render = true)
    {
        m_photoCrop = default;
        var second = m_onlineControllers?[1].Read() ?? default;
        var third = m_onlineControllers?.Length == 3 ? m_onlineControllers[2].Read() : default;
        var pause = m_keyboard.TakePausePress();
        if (m_onlineControllers != null)
            for (var i = 1; i < m_onlineControllers.Length; i++)
                pause |= m_onlineControllers[i].TakePausePress();
        if (pause && CanPause)
        {
            second = third = default;
            m_pause.Toggle(m_game, m_map != null);
            m_audio?.SetPaused(m_pause.Paused);
            m_keyboard.Read();
        }
        m_pause.Advance(m_game, elapsed);
        if (m_pause.Paused)
        {
            m_keyboard.Read();
            if (!render) return;
            Draw(FadeLevel(m_game, m_endTicks));
            m_pause.Draw(m_pixels, m_renderer, m_game);
            return;
        }
        if (m_introTicks == 0 && m_titleSeconds is double titleAge)
        {
            m_titleSeconds = titleAge + Math.Max(elapsed, 0);
            if (m_titleSeconds >= TitleIdleSeconds)
                StartSelection(demo: true);
        }
        if (m_map == null)
            m_accumulator += Math.Clamp(elapsed, 0, 0.1);
        else
        {
            m_mapSeconds += Math.Max(0, elapsed);
            var skip = IsInteractive && (m_keyboard.Read().AdvanceDialogue || second.AdvanceDialogue || third.AdvanceDialogue);
            if (ShowingAlbum && skip) m_albumFadeAt = Math.Min(m_albumFadeAt, m_mapSeconds);
            if (ShowingAlbum ? AlbumBrightness <= 0 : skip || !m_map.AdvanceTo(m_mapSeconds))
            {
                m_pixels = m_arcade;
                m_map.Draw(m_pixels, null, double.PositiveInfinity);
                var page = Crossing?.Page;
                m_map.Dispose();
                m_map = null;
                m_keyboard.Clear();
                if (page.HasValue) FinishCrossing(page.Value);
                else FinishMap();
                return;
            }
        }
        while (m_map == null && m_accumulator >= 1.0 / 60)
        {
            m_accumulator -= 1.0 / 60;
            if (m_introTicks > 0)
            {
                if (--m_introTicks == 0)
                    m_keyboard.Clear();
                continue;
            }
            if (m_titleSeconds.HasValue)
                continue;

            if (m_selection != null)
            {
                if (m_selection.Tick(IsInteractive ? m_keyboard.Read() : default))
                {
                    int hero = m_selection.Hero;
                    if (IsInteractive)
                        HeroPreference.Selected = hero;
                    m_difficulty = m_selection.Difficulty;
                    if (m_game.Character != HeroDefinition.All[hero] || m_game.Difficulty != m_difficulty)
                        StartGame(hero);
                    m_selection = null;
                    m_keyboard.Clear();
                }
                continue;
            }
            m_game.Tick(IsInteractive ? m_keyboard.Read() : m_controller.Read(m_game), second, third);
            if ((m_game.Complete || m_game.GameOver) && ++m_endTicks >= EndDelayTicks(m_game))
            {
                m_keyboard.Clear();
                if (m_game.GameOver)
                {
                    StartCycle();
                }
                else if (!m_game.IsCamp && m_data.HasCamp)
                {
                    m_game.StartCamp();
                    m_fadePalettes = null;
                }
                else
                {
                    m_map = m_data.IsRift ? new RiftMap(RiftCampaign.PageAfter(m_data.AreaIndex)) : IArcadeMap.Load(m_data);
                    if (m_map == null)
                        FinishMap();
                    else
                    {
                        m_mapSeconds = 0;
                        m_albumFadeAt = 58;
                        m_accumulator = 0;
                    }
                }
                m_endTicks = 0;
            }
        }
        var fade = FadeLevel(m_game, m_endTicks);
        if (m_audio is { } audio)
        {
            var music = m_introTicks > 0 ? 0 : m_titleSeconds.HasValue || m_selection != null ? 0xc5 :
                ShowingAlbum || FinalVictory ? 0xca : m_map != null ? 0xc7 : ArcadeMusic.ForGame(m_game);
            var levelVisible = m_map == null && m_introTicks == 0 && !m_titleSeconds.HasValue && m_selection == null;
            audio.Update(music, elapsed, ShowingAlbum ? (float)AlbumBrightness : levelVisible ? fade / 30f : m_selection?.Brightness ?? 1f);
        }
        if (!render) return;
        Draw(fade);
        if (CanPause && m_map == null)
            m_pause.Draw(m_pixels, m_renderer, m_game);
    }

    internal void ResizeView(int width)
    {
        if (width == m_wide.Width) return;
        if (width is < ArcadeData.WideWidth or > ArcadeData.MaxViewWidth)
            throw new ArgumentOutOfRangeException(nameof(width));
        m_wide = new PixelScreenData(width, ArcadeData.Height, m_data.Palette);
        m_game.ViewWidth = width;
        if (m_pause.Paused) m_pause.PositionFrog(m_game, m_map != null);
    }

    public void CopyFrame(Span<int> destination)
    {
        if (m_pixels == m_wide)
        {
            m_pixels.CopyToBgra(destination);
            return;
        }
        // Title, selection and map recordings are fixed-size arcade artwork.
        m_arcade.CopyToBgra(m_card);
        destination.Fill(unchecked((int)0xff000000));
        var margin = (m_wide.Width - ArcadeData.Width) / 2;
        for (var y = 0; y < ArcadeData.Height; y++)
            m_card.AsSpan(y * ArcadeData.Width, ArcadeData.Width).CopyTo(destination[(y * m_wide.Width + margin)..]);
    }

    private void Draw(int fade)
    {
        var pixels = m_pixels = CanPause && m_map == null ? m_wide : m_arcade;
        if (m_map != null)
        {
            pixels.OutputColorCurve = null;
            var elapsed = ShowingAlbum ? Math.Min(6, m_mapSeconds) : m_mapSeconds;
            if (Parchment is { } map)
            {
                // The browser paints the map and develops the victory photos in HD.
                map.SetTime(elapsed);
                pixels.ClearBgraFrame();
            }
            else m_map.Draw(pixels, null, elapsed);
            return;
        }

        if (m_introTicks > 0)
        {
            m_intro.Draw(pixels, m_intro.Palette, IntroBrightness);
            return;
        }

        if (m_titleSeconds is double titleSeconds)
        {
            var tick = (int)(titleSeconds * 60);
            var brightness = m_fadeInTitle ? Math.Min(1, tick / (double)IntroFadeTicks) : 1;
            if (m_animatedTitle != null)
            {
                m_animatedTitle.Draw(pixels, m_animatedTitle.Palette, tick, TitleIdleSeconds * 60, brightness);
            }
            else
                m_title.Draw(pixels, m_title.Palette, brightness);
            return;
        }

        if (m_selection != null)
        {
            m_selection.Draw(pixels, m_selection.Palette);
            return;
        }

        pixels.SetPalette(GetFadePalette(fade));
        m_renderer.Draw(pixels, m_game, effectOpacity: (byte)(255 * fade / 30));
        if (fade == 30 && !m_data.IsRift && !m_pause.Paused)
            m_photoCrop = m_album.Consider(m_game, pixels, m_renderer);
    }

    private void FinishMap()
    {
        if (m_game.AreaIndex == NorthCampaign.Keep)
        {
            StartCycle();
            return;
        }
        if (m_game.AreaIndex + 1 == m_areas.Length)
        {
            m_map = new RiftMap(0);
            m_mapSeconds = m_accumulator = 0;
            return;
        }
        LoadArea(m_game.AreaIndex + 1);
        BeginArea(m_game.ContinueIn(m_data));
    }

    private void FinishCrossing(int page)
    {
        if (page == NorthCampaign.FirstPage - 1)
        {
            // Keep the island's closing story before opening the northern chart.
            m_map = new RiftMap(NorthCampaign.FirstPage);
            m_mapSeconds = m_accumulator = 0;
            return;
        }
        if (page == NorthCampaign.LastPage)
        {
            // First Light and the victory parchment each take a separate advance.
            m_map = VictoryMap.Load(m_data);
            m_mapSeconds = m_accumulator = 0;
            if (m_map == null) StartCycle();
            else Parchment.SetTime(0);
            return;
        }
        LoadArea(page < NorthCampaign.FirstPage ? RiftCampaign.Strand + page :
            NorthCampaign.Bay + 2 * (page - NorthCampaign.FirstPage));
        BeginArea(m_game.ContinueIn(m_data));
    }

    private void LoadCheckpoint()
    {
        // Read first, so a missing or damaged save leaves the current screen alone.
        if (m_saveGame.Load() is not { } checkpoint)
            return;
        if (m_pause.Paused)
            m_audio?.SetPaused(false);
        ResetScreens();
        m_introTicks = 0;
        m_titleSeconds = null;
        LoadArea(checkpoint.Area);
        m_album = new VictoryAlbum();
        BeginArea(Game.StartFrom(checkpoint, m_data));
    }

    private void ResetScreens()
    {
        m_pause = new PauseScreen();
        m_map?.Dispose();
        m_map = null;
        m_selection = null;
        m_controller = null;
        m_keyboard.Clear();
        m_accumulator = 0;
        m_endTicks = 0;
    }

    private void StartCycle()
    {
        if (m_onlineControllers != null)
        {
            OnlineFinished = true;
            return;
        }
        ResetScreens();
        LoadArea(0);
        StartGame(HeroPreference.Selected);
        m_fadeInTitle = m_introTicks > 0;
        m_titleSeconds = 0;
        if (m_title == null && m_animatedTitle == null)
            StartSelection(demo: false);
    }

    private void StartSelection(bool demo)
    {
        m_titleSeconds = null;
        m_controller = demo ? new CodedController() : null;
        // The title's existing game is reused when the hero and difficulty match.
        m_game.UnlimitedLives = demo;
        m_selection = HeroSelection.Load(m_data, HeroPreference.Selected, demo, m_game.PlaySound, demo ? Difficulty.Arcade : m_difficulty,
            (sound, pan) => m_audio?.Play(sound, pan, 0.5f));
        m_keyboard.Clear();
    }

    private void StartGame(int hero)
    {
        m_album = new VictoryAlbum();
        BeginArea(new Game(m_data, hero, playOpening: true, difficulty: m_difficulty));
    }

    private void BeginArea(Game game)
    {
        m_savedSeconds = 0;
        m_game = game;
        game.UnlimitedLives = !IsInteractive;
        game.ViewWidth = m_wide.Width;
        m_checkpoint = game.CreateCheckpoint();
        if (m_audio != null)
            m_game.PlaySound = m_audio.Play;
    }

    private void LoadArea(int area)
    {
        m_data = RiftCampaign.Includes(area) ? m_areas[0].RiftArea(area) :
            m_areas[area] ??= new ArcadeData(ArcadeData.AssetDirectory, area);
        m_renderer = new ArcadeRenderer(m_data) { BrowserPresentation = true };
        m_fadePalettes = null;
    }

    private Rgb[] GetFadePalette(int level)
    {
        m_fadePalettes ??= CreateFadePalettes(m_data.Palette, m_data.Black);
        return m_fadePalettes[level];
    }

    internal static Rgb[][] CreateFadePalettes(Rgb[] source, byte black)
    {
        var background = source[black];
        var palettes = new Rgb[31][];
        for (var step = 0; step <= 30; step++)
        {
            palettes[step] = source.Select(c => new Rgb(
                (byte)(background.R + (c.R - background.R) * step / 30),
                (byte)(background.G + (c.G - background.G) * step / 30),
                (byte)(background.B + (c.B - background.B) * step / 30))).ToArray();
        }
        return palettes;
    }

}
