using FFmpeg.Rx.IntegrationTests.Internal;
using FFmpeg.Rx.Models;

namespace FFmpeg.Rx.IntegrationTests.Advanced;

public sealed class MetadataTests : FfmpegTestBase
{
    [Fact(Timeout = 30000)]
    public async Task Strip_all_metadata()
    {
        var ct = TestContext.Current.CancellationToken;
        var tagged = OutputPath("tagged.mp4");
        var stripped = OutputPath("stripped.mp4");

        await using var tagSession = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(TestAsset("video_h264_aac_5s.mp4"))],
            [new OutputConfig(
                new FileDestination(tagged),
                Streams: [
                    new StreamConfig(0, 0, StreamType.Video, new StreamCopy()),
                    new StreamConfig(0, 0, StreamType.Audio, new StreamCopy())
                ],
                Metadata: new MetadataConfig(GlobalEntries: [new("title", "Original Title")]))]));

        var tagResult = await tagSession.RunAsync(ct);
        Assert.True(tagResult.Success, tagResult.Error);
        await FfmpegAssert.HasFormatTag(tagged, "title", "Original Title", ct);

        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(tagged)],
            [new OutputConfig(
                new FileDestination(stripped),
                Streams: [
                    new StreamConfig(0, 0, StreamType.Video, new StreamCopy()),
                    new StreamConfig(0, 0, StreamType.Audio, new StreamCopy())
                ],
                Metadata: new MetadataConfig(StripAll: true))]));

        var result = await session.RunAsync(ct);

        Assert.True(result.Success, result.Error);
        FfmpegAssert.OutputExists(stripped);
        await FfmpegAssert.HasNoFormatTag(stripped, "title", ct);
        await FfmpegAssert.HasVideoStream(stripped, "h264", ct);
        await FfmpegAssert.HasAudioStream(stripped, "aac", ct);
    }

    [Fact(Timeout = 30000)]
    public async Task Add_global_metadata()
    {
        var ct = TestContext.Current.CancellationToken;
        var output = OutputPath("titled.mp4");

        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(TestAsset("video_h264_aac_5s.mp4"))],
            [new OutputConfig(
                new FileDestination(output),
                Streams: [
                    new StreamConfig(0, 0, StreamType.Video, new StreamCopy()),
                    new StreamConfig(0, 0, StreamType.Audio, new StreamCopy())
                ],
                Metadata: new MetadataConfig(
                    GlobalEntries: [new("title", "Test Title")]))]));

        var result = await session.RunAsync(ct);

        Assert.True(result.Success, result.Error);
        FfmpegAssert.OutputExists(output);
        await FfmpegAssert.HasFormatTag(output, "title", "Test Title", ct);
    }
}
