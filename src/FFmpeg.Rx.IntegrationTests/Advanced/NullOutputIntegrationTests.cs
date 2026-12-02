using FFmpeg.Rx.Codecs;
using FFmpeg.Rx.Events;
using FFmpeg.Rx.IntegrationTests.Internal;
using FFmpeg.Rx.Models;
using R3;

namespace FFmpeg.Rx.IntegrationTests.Advanced;

public sealed class NullOutputIntegrationTests : FfmpegTestBase
{
    [Fact(Timeout = 30000)]
    public async Task Null_output_completes()
    {
        var events = new List<FfmpegEvent>();

        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(TestAsset("video_h264_aac_5s.mp4"))],
            [new OutputConfig(NullDestination.Instance, Container: ContainerFormat.Null)]));

        session.Events.Subscribe(events.Add);

        var result = await session.RunAsync(TestContext.Current.CancellationToken);

        Assert.True(result.Success, result.Error);
        Assert.Equal(0, result.ExitCode);
        Assert.Null(result.Error);
        Assert.IsType<StartedEvent>(events[0]);
        var completed = Assert.IsType<CompletedEvent>(events[^1]);
        Assert.Equal(0, completed.ExitCode);
        Assert.DoesNotContain(events, e => e is FailedEvent);
    }
}
