using Animaze.Client;

// Animaze.Client.Sample                 lists what the running Animaze offers, then prints its events
// Animaze.Client.Sample <item name>     plays an emote first
using CancellationTokenSource stop = new();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

await using AnimazeClient animaze = new();
TaskCompletionSource ended = new();
animaze.AvatarChanged += (_, e) => Console.WriteLine($"The avatar is now {e.AvatarName}.");
animaze.ChatPalSpeechStarted += (_, _) => Console.WriteLine("ChatPal speaks.");
animaze.Disconnected += (_, _) => ended.TrySetResult();

try
{
    await animaze.ConnectAsync(stop.Token);
    Print("Avatars", await animaze.GetAvatarsAsync(stop.Token));
    Print("Scenes", await animaze.GetScenesAsync(stop.Token));
    Print("Emotes", (await animaze.GetEmotesAsync(stop.Token)).Select(emote => emote.ItemName));
    Print(
        "Special actions",
        (await animaze.GetSpecialActionsAsync(stop.Token)).Select(action => action.Name)
    );
    if (args is [string emote])
    {
        await animaze.TriggerEmoteAsync(emote, stop.Token);
    }

    Console.WriteLine("Ctrl+C stops.");
    await ended.Task.WaitAsync(stop.Token);
}
catch (AnimazeException ex)
{
    await Console.Error.WriteLineAsync(ex.Message);
    return 1;
}
catch (OperationCanceledException)
{
    // Ctrl+C ends the sample.
}

return 0;

static void Print(string title, IEnumerable<string> names) =>
    Console.WriteLine($"{title}: {string.Join(", ", names)}");
