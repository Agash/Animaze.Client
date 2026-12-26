using System.Collections.Immutable;
using System.Globalization;
using Animaze.Client.Overrides;

namespace Animaze.Client.Tests;

/// <summary>Run against a real Animaze with an avatar loaded, and leave it as it was. README.md says how.</summary>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
public sealed class LiveTests(TestContext testContext)
{
    private const double Tolerance = 0.01;

    private static AnimazeClient? _client;

    private static AnimazeClient Client =>
        _client ?? throw new InvalidOperationException("Animaze is not connected.");

    private CancellationToken Ct => testContext.CancellationToken;

    [ClassInitialize]
    public static async Task ConnectAsync(TestContext context)
    {
        if (Environment.GetEnvironmentVariable("ANIMAZE_LIVE_TESTS") is not "1")
        {
            Assert.Inconclusive("Set ANIMAZE_LIVE_TESTS to 1 while Animaze runs with its API on.");
        }

        AnimazeClient client = new(new() { RequestTimeout = TimeSpan.FromSeconds(10) });
        await client.ConnectAsync(context.CancellationToken);
        _client = client;
    }

    [ClassCleanup]
    public static async Task DisconnectAsync()
    {
        if (_client is not null)
        {
            await _client.DisposeAsync();
        }
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Avatar_IsLoadedAsync()
    {
        testContext.WriteLine($"Avatars: {string.Join(", ", await Client.GetAvatarsAsync(Ct))}");
        AnimazeAvatarInfo avatar = Assert.ContainsSingle(await Client.GetLoadedAvatarsAsync(Ct));
        testContext.WriteLine(avatar.ToString());

        await Client.LoadAvatarAsync("AvatarBomb", Ct);
        ImmutableArray<AnimazeAvatarInfo> loaded = await Client.GetLoadedAvatarsAsync(Ct);
        await Client.LoadAvatarAsync(avatar.ItemName, Ct);

        Assert.AreEqual("AvatarBomb", Assert.ContainsSingle(loaded).ItemName);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Item_ThatIsNotThere_IsRefusedAndAnimazeGoesOnAsync()
    {
        _ = await Assert.ThrowsExactlyAsync<AnimazeException>(() =>
            Client.TriggerEmoteAsync("nothing", Ct)
        );
        _ = await Assert.ThrowsExactlyAsync<AnimazeException>(() =>
            Client.LoadSceneAsync("nowhere", Ct)
        );
        _ = await Assert.ThrowsExactlyAsync<AnimazeException>(() =>
            Client.LoadAvatarAsync("nobody", Ct)
        );

        Assert.IsNotEmpty(await Client.GetEmotesAsync(Ct));
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Scene_IsLoadedAgainAsync()
    {
        testContext.WriteLine($"Scenes: {string.Join(", ", await Client.GetScenesAsync(Ct))}");
        AnimazeSceneInfo scene = await Client.GetLoadedSceneAsync(Ct);
        testContext.WriteLine(scene.ToString());

        await Client.LoadSceneAsync(scene.ItemName, Ct);

        Assert.AreEqual(scene, await Client.GetLoadedSceneAsync(Ct));
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Quickscene_IsSavedAndLoadedAsync()
    {
        ImmutableArray<AnimazeQuickscene> before = await Client.GetQuickscenesAsync(Ct);
        testContext.WriteLine(string.Join(", ", before));

        AnimazeQuickscene quickscene = before[0];
        await Client.LoadQuicksceneAsync(quickscene.Index, Ct);
        await Client.SaveQuicksceneAsync(quickscene.Index, Ct);

        Assert.AreSequenceEqual(before, await Client.GetQuickscenesAsync(Ct));
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Icon_IsAPictureAsync()
    {
        ReadOnlyMemory<byte> icon = await Client.GetItemIconAsync("avatar01_BS_Full", Ct);

        testContext.WriteLine($"{icon.Length} bytes: {Convert.ToHexString(icon.Span[..8])}");
        Assert.IsGreaterThan(100, icon.Length);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Emote_IsTriggeredAsync()
    {
        ImmutableArray<AnimazeEmote> emotes = await Client.GetEmotesAsync(Ct);
        testContext.WriteLine(string.Join(", ", emotes));

        await Client.TriggerEmoteAsync(emotes[0].ItemName, Ct);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Animations_AreTriggeredAsync()
    {
        ImmutableArray<AnimazeAnimation> actions = await Client.GetSpecialActionsAsync(Ct);
        ImmutableArray<AnimazeAnimation> poses = await Client.GetPosesAsync(Ct);
        ImmutableArray<AnimazeAnimation> idles = await Client.GetIdleAnimationsAsync(Ct);
        testContext.WriteLine($"Actions: {string.Join(", ", actions)}");
        testContext.WriteLine($"Poses: {string.Join(", ", poses)}");
        testContext.WriteLine($"Idle: {string.Join(", ", idles)}");

        await Client.TriggerSpecialActionAsync(actions[0].Index, Ct);
        await Client.TriggerPoseAsync(poses[0].Index, Ct);
        await Client.TriggerPoseAsync(poses[0].Index, Ct);
        await Client.SetIdleAnimationAsync(idles[^1].Index, Ct);
        await Client.SetIdleAnimationAsync(idles[0].Index, Ct);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task AvatarTransform_IsChangedAsync()
    {
        AvatarTransform before = await Client.GetAvatarTransformAsync(Ct);
        testContext.WriteLine(before.ToString());

        await Client.SetAvatarTransformAsync(before with { Scale = before.Scale * 1.25f }, Ct);
        AvatarTransform changed = await Client.GetAvatarTransformAsync(Ct);
        await Client.SetAvatarTransformAsync(before, Ct);

        Assert.AreEqual(before.Scale * 1.25f, changed.Scale, before.Scale * Tolerance);
        AvatarTransform after = await Client.GetAvatarTransformAsync(Ct);
        Assert.AreEqual(before.Scale, after.Scale, before.Scale * Tolerance);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Camera_IsMovedAsync()
    {
        CameraTransform before = await Client.GetCameraTransformAsync(Ct);
        float degrees = await Client.GetCameraFieldOfViewAsync(Ct);
        testContext.WriteLine(
            string.Create(CultureInfo.InvariantCulture, $"{before}, {degrees} degrees")
        );

        await Client.SetCameraFieldOfViewAsync(degrees + 5, Ct);
        float changed = await Client.GetCameraFieldOfViewAsync(Ct);
        await Client.SetCameraFieldOfViewAsync(degrees, Ct);
        await Client.SetCameraTransformAsync(before, Ct);

        testContext.WriteLine((await Client.GetCameraTransformAsync(Ct)).ToString());
        Assert.AreEqual(degrees + 5, changed, Tolerance);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task AlternateLipsyncRetargeting_IsSwitchedAsync() =>
        SwitchAsync<AlternateLipsyncRetargeting>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task AutoBlink_IsSwitchedAsync() => SwitchAsync<AutoBlink>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task BreathingBehavior_IsSwitchedAsync() => SwitchAsync<BreathingBehavior>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task CrossEyes_IsSwitchedAsync() => SwitchAsync<CrossEyes>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task EnhancedBodyMovement2D_IsSwitchedAsync() => SwitchAsync<EnhancedBodyMovement2D>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task EnhancedBodyMovement3D_IsSwitchedAsync() => SwitchAsync<EnhancedBodyMovement3D>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task ExtremeHeadAnglesAttenuation_IsSwitchedAsync() =>
        SwitchAsync<ExtremeHeadAnglesAttenuation>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task FollowMouseCursor_IsSwitchedAsync() => SwitchAsync<FollowMouseCursor>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task ForcedSymmetryEyebrows_IsSwitchedAsync() => SwitchAsync<ForcedSymmetryEyebrows>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task ForcedSymmetryEyelids_IsSwitchedAsync() => SwitchAsync<ForcedSymmetryEyelids>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task ForcedSymmetryMouth_IsSwitchedAsync() => SwitchAsync<ForcedSymmetryMouth>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task IdleIntensity_IsSwitchedAsync() => SwitchAsync<IdleIntensity>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task InferredBodyYawMovement_IsSwitchedAsync() => SwitchAsync<InferredBodyYawMovement>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task LookAtCamera_IsSwitchedAsync() => SwitchAsync<LookAtCamera>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task LookAtCameraHead_IsSwitchedAsync() => SwitchAsync<LookAtCameraHead>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task MouseKeyboardBehavior_IsSwitchedAsync() => SwitchAsync<MouseKeyboardBehavior>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task PupilBehavior_IsSwitchedAsync() => SwitchAsync<PupilBehavior>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task SoundToMouthOpen_IsSwitchedAsync() => SwitchAsync<SoundToMouthOpen>();

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public Task TrackedBlinking_IsSwitchedAsync() => SwitchAsync<TrackedBlinking>();

    private async Task SwitchAsync<TOverride>()
        where TOverride : AnimazeOverride, IAnimazeOverride<TOverride>
    {
        TOverride before = await Client.GetOverrideAsync<TOverride>(Ct);
        testContext.WriteLine(before.ToString());
        TOverride other = before with { IsEnabled = !before.IsEnabled };

        await Client.SetOverrideAsync(other, Ct);
        TOverride changed = await Client.GetOverrideAsync<TOverride>(Ct);
        await Client.SetOverrideAsync(before, Ct);

        Assert.AreEqual(other, changed);
        Assert.AreEqual(before, await Client.GetOverrideAsync<TOverride>(Ct));
    }
}
