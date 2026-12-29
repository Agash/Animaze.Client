using System.Collections.Immutable;
using System.Net.WebSockets;
using System.Numerics;
using System.Text.Json;
using Animaze.Client.Overrides;

namespace Animaze.Client.Tests;

/// <summary>The messages are those of Animaze's API reference.</summary>
[TestClass]
public sealed class AnimazeClientTests(TestContext testContext)
{
    private CancellationToken Ct => testContext.CancellationToken;

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task GetLists_AsDocumented_AreReadAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        _ = app.Answers("GetAvatars", """{"avatars":["avatar03","AvatarBomb"]}""")
            .Answers("GetScenes", """{"scenes":["Spaceship","Stream"]}""")
            .Answers(
                "GetEmotes",
                """{"emotes":[{"friendlyName":"Alarm","itemName":"Emote_Alarm"}]}"""
            )
            .Answers(
                "GetSpecialActions",
                """{"specialActions":[{"animName":"Come here","index":0}]}"""
            )
            .Answers("GetPoses", """{"poseList":[{"animName":"Tongue Out","index":1}]}""")
            .Answers(
                "GetIdleAnims",
                """{"idleList":[{"animName":"Default Idle","index":0},{"animName":"Bored","index":2}]}"""
            );
        await using AnimazeClient client = await app.ConnectAsync(Ct);

        Assert.AreSequenceEqual(["avatar03", "AvatarBomb"], await client.GetAvatarsAsync(Ct));
        Assert.AreSequenceEqual(["Spaceship", "Stream"], await client.GetScenesAsync(Ct));
        Assert.AreSequenceEqual(
            [new AnimazeEmote("Alarm", "Emote_Alarm")],
            await client.GetEmotesAsync(Ct)
        );
        Assert.AreSequenceEqual(
            [new AnimazeAnimation("Come here", 0)],
            await client.GetSpecialActionsAsync(Ct)
        );
        Assert.AreSequenceEqual(
            [new AnimazeAnimation("Tongue Out", 1)],
            await client.GetPosesAsync(Ct)
        );
        Assert.AreSequenceEqual(
            [new AnimazeAnimation("Default Idle", 0), new AnimazeAnimation("Bored", 2)],
            await client.GetIdleAnimationsAsync(Ct)
        );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task GetLoaded_AsDocumented_IsReadAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        _ = app.Answers(
                "GetCurrentAvatarInfo",
                """
                {"avatars":[{"animStandard":"AnimazeStandard_1_0","description":"A red panda.","friendlyName":"Fluffo",
                "isCustomized":true,"itemName":"avatar01_BS_Full","itemType":"Avatar3D","numProps":1,"props":["crown_king"]}],
                "numAvatars":1}
                """
            )
            .Answers(
                "GetCurrentSceneInfo",
                """{"description":"A gamer's room.","friendlyName":"The RGB Room","itemName":"RGBRoom"}"""
            );
        await using AnimazeClient client = await app.ConnectAsync(Ct);

        AnimazeAvatarInfo avatar = Assert.ContainsSingle(await client.GetLoadedAvatarsAsync(Ct));

        Assert.AreEqual("avatar01_BS_Full", avatar.ItemName);
        Assert.AreEqual("Fluffo", avatar.FriendlyName);
        Assert.IsTrue(avatar.IsCustomized);
        Assert.AreSequenceEqual(["crown_king"], avatar.Props ?? []);
        Assert.AreEqual(
            new AnimazeSceneInfo("RGBRoom", "The RGB Room", "A gamer's room."),
            await client.GetLoadedSceneAsync(Ct)
        );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task GetPictures_Base64_GivesTheirBytesAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        _ = app.Answers(
                "GetQuickscenes",
                """{"quickslots":[{"index":0,"image":"AQID"},{"index":3,"name":"Test"}]}"""
            )
            .Answers("GetItemIcon", """{"image":"BAU="}""");
        await using AnimazeClient client = await app.ConnectAsync(Ct);

        ImmutableArray<AnimazeQuickscene> quickscenes = await client.GetQuickscenesAsync(Ct);
        ReadOnlyMemory<byte> icon = await client.GetItemIconAsync("avatar03", Ct);

        Assert.HasCount(2, quickscenes);
        Assert.AreEqual(0, quickscenes[0].Index);
        Assert.IsNull(quickscenes[0].Name);
        Assert.AreSequenceEqual((byte[])[1, 2, 3], quickscenes[0].Image.ToArray());
        Assert.AreEqual(new(3, "Test"), quickscenes[1]);
        Assert.AreSequenceEqual((byte[])[4, 5], icon.ToArray());
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Transforms_AsDocumented_AreReadAndWrittenAsync()
    {
        const string Transform = """{"position":[0.5,1.75,1],"rotation":[0,0,0,1],"scale":2}""";
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        _ = app.Answers("GetAvatarTransform", Transform)
            .Answers("GetCameraTransform", """{"position":[0,1,2],"rotation":[0,0,0,1]}""")
            .Answers("GetCameraFov", """{"fov":60}""");
        await using AnimazeClient client = await app.ConnectAsync(Ct);

        AvatarTransform avatar = await client.GetAvatarTransformAsync(Ct);
        CameraTransform camera = await client.GetCameraTransformAsync(Ct);
        float fieldOfView = await client.GetCameraFieldOfViewAsync(Ct);
        await client.SetAvatarTransformAsync(avatar with { Scale = 3 }, Ct);
        await client.SetCameraTransformAsync(camera, Ct);
        await client.SetCameraFieldOfViewAsync(45, Ct);

        Assert.AreEqual(new(new Vector3(0.5f, 1.75f, 1), Quaternion.Identity, 2), avatar);
        Assert.AreEqual(new(new Vector3(0, 1, 2), Quaternion.Identity), camera);
        Assert.AreEqual(60f, fieldOfView);
        Assert.AreSequenceEqual(
            [
                """{"action":"SetAvatarTransform","position":[0.5,1.75,1],"rotation":[0,0,0,1],"scale":3}""",
                """{"action":"SetCameraTransform","position":[0,1,2],"rotation":[0,0,0,1]}""",
                """{"action":"SetCameraFov","fov":45}""",
            ],
            await RequestsAsync(app, skip: 3, take: 3)
        );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Overrides_AsDocumented_AreReadAndWrittenAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        _ = app.Answers(
            "GetOverride",
            """{"behavior":"Sound to Mouth Open","value":true,"mouthSmoothTime":0.25,"soundSensitivity":2}"""
        );
        await using AnimazeClient client = await app.ConnectAsync(Ct);

        await client.SetOverrideAsync(new AutoBlink(IsEnabled: true, Frequency: 0.5f), Ct);
        await client.SetOverrideAsync(new CrossEyes(IsEnabled: false), Ct);
        SoundToMouthOpen mouth = await client.GetOverrideAsync<SoundToMouthOpen>(Ct);

        Assert.AreEqual(new SoundToMouthOpen(IsEnabled: true, 0.25f, 2), mouth);
        Assert.AreSequenceEqual(
            [
                """{"action":"SetOverride","frequency":0.5,"behavior":"Auto Blink","value":true}""",
                """{"action":"SetOverride","behavior":"Cross Eyes","value":false}""",
                """{"action":"GetOverride","behavior":"Sound to Mouth Open"}""",
            ],
            await RequestsAsync(app, skip: 0, take: 3)
        );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Commands_AsDocumented_AreSentAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        _ = app.Answers("ChatbotSendMessage", """{"response":"Hello there"}""")
            .Answers("GetQuickscenes", """{"quickslots":[{"index":1,"name":"Test"}]}""");
        await using AnimazeClient client = await app.ConnectAsync(Ct);

        await client.LoadAvatarAsync("Avatar03", Ct);
        await client.TriggerEmoteAsync("Emote_Alarm", Ct);
        await client.SetIdleAnimationAsync(2, Ct);
        await client.SaveQuicksceneAsync(1, Ct);
        await client.SetBroadcastAsync(isOn: true, Ct);
        await client.CalibrateTrackerAsync(Ct);
        await client.SpeakAsync("word for word", Ct);
        string reply = await client.SendChatPalMessageAsync("hi", Ct);

        Assert.AreEqual("Hello there", reply);
        Assert.AreSequenceEqual(
            [
                """{"action":"GetItemIcon","name":"Avatar03"}""",
                """{"action":"LoadAvatar","name":"Avatar03"}""",
                """{"action":"GetItemIcon","name":"Emote_Alarm"}""",
                """{"action":"TriggerEmote","itemName":"Emote_Alarm"}""",
                """{"action":"TriggerIdle","index":2}""",
                """{"action":"GetQuickscenes"}""",
                """{"action":"SaveQuickscene","index":1}""",
                """{"action":"Broadcast","toggle":true}""",
                """{"action":"CalibrateTracker"}""",
                """{"action":"ChatbotSendMessage","message":"-echo word for word"}""",
                """{"action":"ChatbotSendMessage","message":"hi"}""",
            ],
            await RequestsAsync(app, skip: 0, take: 11)
        );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Items_AnimazeDoesNotHave_AreNeverSentAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        _ = app.Answers("GetItemIcon", """{"error":"item not found","image":""}""");
        await using AnimazeClient client = await app.ConnectAsync(Ct);

        AnimazeException avatar = await Assert.ThrowsExactlyAsync<AnimazeException>(() =>
            client.LoadAvatarAsync("nobody", Ct)
        );
        _ = await Assert.ThrowsExactlyAsync<AnimazeException>(() =>
            client.LoadSceneAsync("nowhere", Ct)
        );
        _ = await Assert.ThrowsExactlyAsync<AnimazeException>(() =>
            client.TriggerEmoteAsync("nothing", Ct)
        );

        Assert.AreEqual("Animaze has no item 'nobody' for 'LoadAvatar'.", avatar.Message);
        Assert.AreEqual("LoadAvatar", avatar.Action);
        Assert.AreSequenceEqual(
            [
                """{"action":"GetItemIcon","name":"nobody"}""",
                """{"action":"GetItemIcon","name":"nowhere"}""",
                """{"action":"GetItemIcon","name":"nothing"}""",
            ],
            await RequestsAsync(app, skip: 0, take: 3)
        );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task SaveQuickscene_EmptySlot_IsRefusedAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        _ = app.Answers("GetQuickscenes", """{"quickslots":[{"index":1,"name":"Test"}]}""");
        await using AnimazeClient client = await app.ConnectAsync(Ct);

        AnimazeException refused = await Assert.ThrowsExactlyAsync<AnimazeException>(() =>
            client.SaveQuicksceneAsync(0, Ct)
        );

        Assert.AreEqual("Animaze has no quickscene 0 to save over.", refused.Message);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("""{"value":true,"range":0.08,"maxSmoothingValue":0}""", null, 0.08f)]
    [DataRow("""{"value":true,"range":0.9,"maxSmoothingValue":0.08}""", 0.9f, 0.08f)]
    public async Task HeadAngles_SecondSettingUnderTheNameOfTheFirst_IsPutRightAsync(
        string answer,
        float? range,
        float? smoothing
    )
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        _ = app.Answers(
            "GetOverride",
            answer.Insert(1, "\"behavior\":\"Extreme Head Angles Attenuation\",")
        );
        await using AnimazeClient client = await app.ConnectAsync(Ct);

        Assert.AreEqual(
            new ExtremeHeadAnglesAttenuation(IsEnabled: true, range, smoothing),
            await client.GetOverrideAsync<ExtremeHeadAnglesAttenuation>(Ct)
        );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Requests_ManyAtOnce_EachGetsItsOwnAnswerAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        _ = app.Answers("GetAvatars", """{"avatars":["a"]}""")
            .Answers("GetScenes", """{"scenes":["s"]}""");
        await using AnimazeClient client = await app.ConnectAsync(Ct);

        string[] names =
        [
            .. (
                await Task.WhenAll(
                    Enumerable
                        .Range(0, 40)
                        .Select(async i =>
                            i % 2 == 0
                                ? await client.GetAvatarsAsync(Ct)
                                : await client.GetScenesAsync(Ct)
                        )
                )
            ).Select(static list => list.Single()),
        ];

        Assert.AreSequenceEqual(
            Enumerable.Range(0, 40).Select(static i => i % 2 == 0 ? "a" : "s"),
            names
        );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Request_Refused_ThrowsWithTheActionAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        _ = app.Answers("LoadAvatar", """{"error":"Avatar not found"}""")
            .Answers("GetPoses", """{"poseList":"none"}""");
        await using AnimazeClient client = await app.ConnectAsync(Ct);

        AnimazeException refused = await Assert.ThrowsExactlyAsync<AnimazeException>(() =>
            client.LoadAvatarAsync("Nobody", Ct)
        );
        AnimazeException unreadable = await Assert.ThrowsExactlyAsync<AnimazeException>(() =>
            client.GetPosesAsync(Ct)
        );

        Assert.AreEqual("LoadAvatar", refused.Action);
        Assert.Contains("Avatar not found", refused.Message);
        Assert.AreEqual("GetPoses", unreadable.Action);
        Assert.IsInstanceOfType<JsonException>(unreadable.InnerException);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Request_NoAnswer_TimesOutAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        _ = app.Answers("CalibrateTracker", json: null);
        await using AnimazeClient client = new(
            new() { Endpoint = app.Endpoint, RequestTimeout = TimeSpan.FromMilliseconds(50) }
        );
        await client.ConnectAsync(Ct);

        AnimazeException error = await Assert.ThrowsExactlyAsync<AnimazeException>(() =>
            client.CalibrateTrackerAsync(Ct)
        );

        Assert.IsInstanceOfType<TimeoutException>(error.InnerException);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Events_FailingHandlerAndGarbage_TheOthersStillArriveAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        await using AnimazeClient client = await app.ConnectAsync(Ct);
        WebSocket socket = await app.SocketAsync(Ct);
        List<string> seen = [];
        TaskCompletionSource<JsonElement> unknown = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        client.ChatPalSpeechStarted += (_, _) => throw new InvalidOperationException("Failed.");
        client.AvatarChanged += (_, e) => seen.Add(e.AvatarName);
        client.ChatPalSpeechEnded += (_, _) => seen.Add("ended");
        client.UnknownEventReceived += (_, e) => unknown.TrySetResult(e.Message);

        await FakeAnimaze.SendAsync(socket, """{"event":"ChatbotSpeechStarted"}""", Ct);
        await FakeAnimaze.SendAsync(socket, "not json", Ct);
        await FakeAnimaze.SendAsync(
            socket,
            """{"event":"AvatarChanged","new_avatar":"One","new_avatar":"Two"}""",
            Ct
        );
        await FakeAnimaze.SendAsync(
            socket,
            """{"event":"AvatarChanged","new_avatar":"AvatarBomb"}""",
            Ct
        );
        await FakeAnimaze.SendAsync(socket, """{"event":"ChatbotSpeechEnded"}""", Ct);
        await FakeAnimaze.SendAsync(
            socket,
            """{"event":"SceneChanged","new_scene":"Stream"}""",
            Ct
        );

        JsonElement message = await unknown.Task.WaitAsync(Ct);
        Assert.AreEqual("Stream", message.GetProperty("new_scene").GetString());
        Assert.AreSequenceEqual(["AvatarBomb", "ended"], seen);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Connection_LostWhileWaiting_FailsTheRequestAndConnectsAgainAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        _ = app.Answers("CalibrateTracker", json: null);
        await using AnimazeClient client = await app.ConnectAsync(Ct);
        TaskCompletionSource disconnected = new(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Disconnected += (_, _) => disconnected.TrySetResult();
        Task waiting = client.CalibrateTrackerAsync(Ct);
        _ = await app.RequestAsync(Ct);

        (await app.SocketAsync(Ct)).Abort();

        _ = await Assert.ThrowsExactlyAsync<AnimazeException>(() => waiting);
        await disconnected.Task.WaitAsync(Ct);
        Assert.IsFalse(client.IsConnected);
        _ = await Assert.ThrowsExactlyAsync<AnimazeException>(() => client.GetPosesAsync(Ct));
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Connection_ClosedByAnimaze_IsAnsweredAndEndsAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        await using AnimazeClient client = await app.ConnectAsync(Ct);
        WebSocket socket = await app.SocketAsync(Ct);
        TaskCompletionSource disconnected = new(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Disconnected += (_, _) => disconnected.TrySetResult();

        await socket.CloseOutputAsync(
            WebSocketCloseStatus.NormalClosure,
            statusDescription: null,
            Ct
        );

        await disconnected.Task.WaitAsync(Ct);
        await app.ClosedByClient.WaitAsync(Ct);
        _ = await Assert.ThrowsExactlyAsync<AnimazeException>(() => client.GetPosesAsync(Ct));
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Disconnect_ThenConnect_OpensANewConnectionAsync()
    {
        await using FakeAnimaze app = await FakeAnimaze.StartAsync(Ct);
        await using AnimazeClient client = await app.ConnectAsync(Ct);

        await client.ConnectAsync(Ct);
        await client.DisconnectAsync(Ct);
        Assert.IsFalse(client.IsConnected);
        await client.ConnectAsync(Ct);

        Assert.IsTrue(client.IsConnected);
        await client.LoadSceneAsync("Stream", Ct);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task ConnectAsync_NobodyListens_ThrowsAsync()
    {
        Uri endpoint;
        await using (FakeAnimaze gone = await FakeAnimaze.StartAsync(Ct))
        {
            endpoint = gone.Endpoint;
        }

        await using AnimazeClient client = new(new() { Endpoint = endpoint });

        _ = await Assert.ThrowsExactlyAsync<AnimazeException>(() => client.ConnectAsync(Ct));
    }

    private async Task<string[]> RequestsAsync(FakeAnimaze app, int skip, int take)
    {
        List<string> requests = [];
        while (requests.Count < skip + take)
        {
            requests.Add(await app.RequestAsync(Ct));
        }

        return [.. requests.Skip(skip)];
    }
}
