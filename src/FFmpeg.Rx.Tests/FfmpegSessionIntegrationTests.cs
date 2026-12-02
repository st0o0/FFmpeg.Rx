using FFmpeg.Rx.Events;
using FFmpeg.Rx.Models;
using R3;

namespace FFmpeg.Rx.Tests;

public sealed class FfmpegSessionIntegrationTests
{
    private const string MissingBinary = "nonexistent-ffmpeg-binary-12345";

    [Fact]
    public async Task Missing_binary_produces_failed_result()
    {
        var events = new List<FfmpegEvent>();

        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new UrlInputConfig(new Uri("https://example.com/v.mp4"))],
            [new OutputConfig(new FileDestination("out.mkv"))],
            BinaryPath: MissingBinary));

        session.Events.Subscribe(events.Add);

        var result = await session.RunAsync(TestContext.Current.CancellationToken);

        Assert.False(result.Success);
        Assert.Equal(1, result.ExitCode);
        Assert.StartsWith("Failed to start FFmpeg", result.Error, StringComparison.Ordinal);
        var failed = Assert.IsType<FailedEvent>(Assert.Single(events));
        Assert.Equal(1, failed.ExitCode);
    }

    [Fact]
    public async Task Probe_failure_for_missing_input_does_not_abort_run()
    {
        var events = new List<FfmpegEvent>();
        var missingInput = Path.Combine(Path.GetTempPath(), $"ffmpeg_rx_missing_{Guid.NewGuid():N}.mp4");

        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(missingInput)],
            [new OutputConfig(new FileDestination("out.mkv"))],
            BinaryPath: MissingBinary));

        session.Events.Subscribe(events.Add);

        var result = await session.RunAsync(TestContext.Current.CancellationToken);

        Assert.False(result.Success);
        Assert.Equal(1, result.ExitCode);
        Assert.StartsWith("Failed to start FFmpeg", result.Error, StringComparison.Ordinal);
        var failed = Assert.IsType<FailedEvent>(Assert.Single(events));
        Assert.Equal(1, failed.ExitCode);
    }

    [Fact]
    public async Task Cancelled_token_yields_cancelled_result_and_failed_event()
    {
        var events = new List<FfmpegEvent>();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(typeof(FfmpegSessionIntegrationTests).Assembly.Location)],
            [new OutputConfig(new FileDestination("out.mkv"))],
            BinaryPath: MissingBinary));

        session.Events.Subscribe(events.Add);

        var result = await session.RunAsync(cts.Token);

        Assert.False(result.Success);
        Assert.Equal(-1, result.ExitCode);
        Assert.Equal("Cancelled", result.Error);
        var failed = Assert.IsType<FailedEvent>(Assert.Single(events));
        Assert.Equal(-1, failed.ExitCode);
        Assert.Equal("Cancelled", failed.Error);
    }

    [Fact]
    public void IFfmpegSession_is_implemented_by_FfmpegSession()
    {
        var spec = new PipelineConfig(
            [new FileInputConfig("input.mp4")],
            [new OutputConfig(new FileDestination("out.mp4"))]);

        var session = FfmpegSession.Create(spec);
        Assert.IsAssignableFrom<IFfmpegSession>(session);
    }
}
