using FFmpeg.Rx.Events;
using FFmpeg.Rx.IntegrationTests.Internal;
using FFmpeg.Rx.Models;
using FFmpeg.Rx.Probing;
using R3;

namespace FFmpeg.Rx.IntegrationTests.EventStream;

public sealed class SessionLifecycleTests : FfmpegTestBase
{
    [Fact(Timeout = 30000)]
    public async Task Session_emits_started_and_completed_event()
    {
        var events = new List<FfmpegEvent>();

        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(TestAsset("video_h264_aac_5s.mp4"))],
            [new OutputConfig(
                new FileDestination(OutputPath("out.mkv")),
                Streams: [new StreamConfig(0, 0, StreamType.Video, new StreamCopy())])]));

        session.Events.Subscribe(events.Add);

        var result = await session.RunAsync(TestContext.Current.CancellationToken);

        Assert.True(result.Success, result.Error);
        Assert.IsType<StartedEvent>(events[0]);
        var completed = Assert.IsType<CompletedEvent>(events[^1]);
        Assert.Equal(0, completed.ExitCode);
        Assert.Single(events, e => e is StartedEvent);
        Assert.Single(events, e => e is CompletedEvent);
        Assert.DoesNotContain(events, e => e is FailedEvent);
    }

    [Fact(Timeout = 30000)]
    public async Task Failed_run_emits_started_and_failed_event()
    {
        var events = new List<FfmpegEvent>();

        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(TestAsset("corrupt.mp4"))],
            [new OutputConfig(new FileDestination(OutputPath("out.mp4")))]));

        session.Events.Subscribe(events.Add);

        var result = await session.RunAsync(TestContext.Current.CancellationToken);

        Assert.False(result.Success);
        Assert.IsType<StartedEvent>(events[0]);
        var failed = Assert.IsType<FailedEvent>(events[^1]);
        Assert.Equal(result.ExitCode, failed.ExitCode);
        Assert.Equal(result.Error, failed.Error);
        Assert.DoesNotContain(events, e => e is CompletedEvent);
    }

    [Fact(Timeout = 30000)]
    public async Task Double_run_throws()
    {
        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(TestAsset("video_h264_aac_5s.mp4"))],
            [new OutputConfig(
                new FileDestination(OutputPath("out.mkv")),
                Streams: [new StreamConfig(0, 0, StreamType.Video, new StreamCopy())])]));

        var first = await session.RunAsync(TestContext.Current.CancellationToken);
        Assert.True(first.Success, first.Error);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => session.RunAsync(TestContext.Current.CancellationToken));
        Assert.Contains("already been run", ex.Message, StringComparison.Ordinal);
    }

    [Fact(Timeout = 30000)]
    public async Task Probe_failure_on_corrupt_input_does_not_abort_run()
    {
        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(TestAsset("corrupt.mp4"))],
            [new OutputConfig(new FileDestination(OutputPath("out.mp4")))]));

        await Assert.ThrowsAsync<FfprobeException>(
            () => Ffprobe.AnalyseAsync(TestAsset("corrupt.mp4"), TestContext.Current.CancellationToken));

        var result = await session.RunAsync(TestContext.Current.CancellationToken);

        Assert.False(result.Success);
        Assert.NotEqual(0, result.ExitCode);
        Assert.DoesNotContain("Failed to start FFmpeg", result.Error, StringComparison.Ordinal);
    }
}
