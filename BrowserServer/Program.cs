using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.StaticFiles;

var builder = WebApplication.CreateBuilder(args);
// Keep invite codes out of request logs.
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ["application/wasm", "application/octet-stream", "application/javascript", "text/javascript", "application/json"];
});
var app = builder.Build();
app.UseResponseCompression();
app.UseDefaultFiles();
var types = new FileExtensionContentTypeProvider();
types.Mappings[".wasm"] = "application/wasm";
types.Mappings[".dll"] = "application/octet-stream";
types.Mappings[".dat"] = "application/octet-stream";
types.Mappings[".blat"] = "application/octet-stream";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = types,
    OnPrepareResponse = file =>
    {
        // Revalidate the entry point and code on navigation. Let the much
        // larger artwork and audio stay in the normal browser cache.
        if (Path.GetExtension(file.File.Name) is ".html" or ".js" or ".json" or ".dll")
            file.Context.Response.Headers.CacheControl = "no-cache";
    }
});
app.UseWebSockets();

var waiting = new ConcurrentDictionary<string, Room>();
app.MapGet("/coop", async (HttpContext context) =>
{
    var request = context.Request;
    if (!context.WebSockets.IsWebSocketRequest ||
        !Uri.TryCreate(request.Headers.Origin, UriKind.Absolute, out var origin) ||
        !origin.Authority.Equals(request.Host.Value, StringComparison.OrdinalIgnoreCase) ||
        !int.TryParse(request.Query["size"], out var size) || size is < 2 or > 3 ||
        !int.TryParse(request.Query["hero"], out var hero) || hero is < 0 or > 2 ||
        !int.TryParse(request.Query["difficulty"], out var difficulty) || difficulty is < 0 or > 2)
    {
        context.Response.StatusCode = 400;
        return;
    }
    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    var code = request.Query["room"].ToString();
    var host = code.Length == 0;
    var player = new Player(socket, hero);
    Room? room;
    if (host)
    {
        room = new Room(size);
        do code = RandomNumberGenerator.GetString("ABCDEFGHJKLMNPQRSTUVWXYZ23456789", 8);
        while (!waiting.TryAdd(code, room));
    }
    else if (!waiting.TryGetValue(code, out room) || !room.Join(player))
    {
        await socket.CloseOutputAsync(WebSocketCloseStatus.PolicyViolation, "Room unavailable. Check the code or create a new room.", context.RequestAborted);
        return;
    }

    using var abort = context.RequestAborted.Register(room.Stop);
    try
    {
        if (host)
        {
            var input = player.ReadInput(room);
            try
            {
                await room.Play(player, code, difficulty);
            }
            finally
            {
                room.Stop();
                await input;
            }
        }
        else
        {
            await player.ReadInput(room);
        }
    }
    catch (Exception e) when (e is WebSocketException or OperationCanceledException or TimeoutException) { }
    finally
    {
        if (host) waiting.TryRemove(new KeyValuePair<string, Room>(code, room));
        room.Stop();
    }
});
app.Run();

sealed class Room(int size)
{
    readonly CancellationTokenSource ended = new();
    public CancellationToken Token => ended.Token;
    public void Stop() => ended.Cancel();
    readonly TaskCompletionSource<Player>[] guests = Enumerable.Range(1, size - 1)
        .Select(_ => new TaskCompletionSource<Player>(TaskCreationOptions.RunContinuationsAsynchronously)).ToArray();
    int joined;

    public bool Join(Player player)
    {
        var index = Interlocked.Increment(ref joined) - 1;
        return !Token.IsCancellationRequested && index < guests.Length && guests[index].TrySetResult(player);
    }

    public async Task Play(Player host, string code, int difficulty)
    {
        var players = new Player[size];
        var heroes = new int[size];
        using var lobby = CancellationTokenSource.CreateLinkedTokenSource(Token);
        lobby.CancelAfter(TimeSpan.FromMinutes(10));
        for (var i = 0; i < size; i++)
        {
            players[i] = i == 0 ? host : await guests[i - 1].Task.WaitAsync(lobby.Token);
            var choice = players[i].Hero;
            while (Array.IndexOf(heroes, choice, 0, i) >= 0) choice = (choice + 1) % 3;
            heroes[i] = choice;
            if (i + 1 == size) break;
            for (var seat = 0; seat <= i; seat++)
                await players[seat].Send(new { code, seat, size, heroes = heroes[..(i + 1)] }, lobby.Token);
        }

        // Every browser receives the same roster, seed and stream of inputs.
        var seed = Random.Shared.Next();
        for (var seat = 0; seat < size; seat++)
            await players[seat].Send(new { seat, heroes, difficulty, seed }, Token);
        var frame = new byte[4];
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (long tick = 1; !Token.IsCancellationRequested; tick++)
        {
            var delay = tick * 1000 / 60 - clock.ElapsedMilliseconds;
            if (delay > 0) await Task.Delay((int)delay, Token);
            // Nine buttons per player fit into a single 32-bit simulation tick.
            var inputs = 0;
            for (var i = 0; i < size; i++)
                inputs |= (players[i].Sample() & 0x1ff) << (9 * i);
            BinaryPrimitives.WriteInt32LittleEndian(frame, inputs);
            foreach (var player in players)
                await player.Socket.SendAsync(frame, WebSocketMessageType.Binary, true, Token);
        }
    }
}

sealed class Player(WebSocket socket, int hero)
{
    public WebSocket Socket => socket;
    public int Hero => hero;
    readonly object gate = new();
    ushort held, pressed;

    public Task Send(object value, CancellationToken token) =>
        socket.SendAsync(JsonSerializer.SerializeToUtf8Bytes(value), WebSocketMessageType.Text, true, token);

    public ushort Sample()
    {
        lock (gate)
        {
            // Preserve a quick tap even when both transitions arrived between ticks.
            var result = (ushort)(held | pressed);
            pressed = 0;
            return result;
        }
    }

    public async Task ReadInput(Room room)
    {
        var buffer = new byte[2];
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(room.Token);
        try
        {
            while (true)
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(30));
                var message = await socket.ReceiveAsync(buffer, timeout.Token);
                if (message.MessageType != WebSocketMessageType.Binary || !message.EndOfMessage || message.Count != 2)
                    return;
                lock (gate)
                {
                    var next = BinaryPrimitives.ReadUInt16LittleEndian(buffer);
                    pressed |= (ushort)(next & ~held);
                    held = next;
                }
            }
        }
        finally { room.Stop(); }
    }
}
