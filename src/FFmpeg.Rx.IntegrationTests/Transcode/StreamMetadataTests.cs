using FFmpeg.Rx.Codecs;
using FFmpeg.Rx.IntegrationTests.Internal;
using FFmpeg.Rx.Models;

namespace FFmpeg.Rx.IntegrationTests.Transcode;

public sealed class StreamMetadataTests : FfmpegTestBase
{
    [Fact(Timeout = 60000)]
    public async Task Mkv_carries_language_and_disposition_on_video_audio_and_subtitle()
    {
        var ct = TestContext.Current.CancellationToken;
        var output = OutputPath("out.mkv");

        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(TestAsset("video_h264_aac_5s.mp4")),
             new FileInputConfig(TestAsset("subtitle.srt"))],
            [new OutputConfig(
                new FileDestination(output),
                Streams: [
                    new StreamConfig(0, 0, StreamType.Video, new StreamCopy(),
                        Metadata: [new("title", "Picture")]),
                    new StreamConfig(0, 0, StreamType.Audio, new StreamCopy(),
                        Metadata: [new("language", "eng")]),
                    new StreamConfig(1, null, StreamType.Subtitle, new SubtitleEncode(SubtitleCodec.Srt),
                        Metadata: [new("language", "deu")], Disposition: "default")
                ])]));

        var result = await session.RunAsync(ct);

        Assert.True(result.Success, result.Error);
        var video = Assert.Single(await FfmpegAssert.ReadStreams(output, "video", ct));
        Assert.Equal("Picture", video.Tags["title"]);
        var audio = Assert.Single(await FfmpegAssert.ReadStreams(output, "audio", ct));
        Assert.Equal("eng", audio.Tags["language"]);
        var subtitle = Assert.Single(await FfmpegAssert.ReadStreams(output, "subtitle", ct));
        Assert.Equal("deu", subtitle.Tags["language"]);
        Assert.Equal(1, subtitle.Dispositions["default"]);
    }

    [Fact(Timeout = 60000)]
    public async Task Disposition_zero_clears_default_flag_on_subtitle()
    {
        var ct = TestContext.Current.CancellationToken;
        var output = OutputPath("out.mkv");

        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(TestAsset("video_h264_aac_5s.mp4")),
             new FileInputConfig(TestAsset("subtitle.srt"))],
            [new OutputConfig(
                new FileDestination(output),
                Streams: [
                    new StreamConfig(0, 0, StreamType.Video, new StreamCopy()),
                    new StreamConfig(0, 0, StreamType.Audio, new StreamCopy()),
                    new StreamConfig(1, null, StreamType.Subtitle, new SubtitleEncode(SubtitleCodec.Srt),
                        Metadata: [new("language", "deu")], Disposition: "0")
                ])]));

        var result = await session.RunAsync(ct);

        Assert.True(result.Success, result.Error);
        var subtitle = Assert.Single(await FfmpegAssert.ReadStreams(output, "subtitle", ct));
        Assert.Equal("deu", subtitle.Tags["language"]);
        Assert.Equal(0, subtitle.Dispositions["default"]);
    }

    [Fact(Timeout = 60000)]
    public async Task Metadata_targets_each_audio_stream_by_output_index()
    {
        var ct = TestContext.Current.CancellationToken;
        var output = OutputPath("out.mkv");

        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(TestAsset("two_audio_tracks.mkv"))],
            [new OutputConfig(
                new FileDestination(output),
                Streams: [
                    new StreamConfig(0, 0, StreamType.Video, new StreamCopy()),
                    new StreamConfig(0, 0, StreamType.Audio, new StreamCopy(),
                        Metadata: [new("language", "eng")], Disposition: "0"),
                    new StreamConfig(0, 1, StreamType.Audio, new StreamCopy(),
                        Metadata: [new("language", "deu")], Disposition: "default")
                ])]));

        var result = await session.RunAsync(ct);

        Assert.True(result.Success, result.Error);
        var audio = await FfmpegAssert.ReadStreams(output, "audio", ct);
        Assert.Equal(2, audio.Count);
        Assert.Equal("eng", audio[0].Tags["language"]);
        Assert.Equal(0, audio[0].Dispositions["default"]);
        Assert.Equal("deu", audio[1].Tags["language"]);
        Assert.Equal(1, audio[1].Dispositions["default"]);
    }

    [Fact(Timeout = 60000)]
    public async Task Mp4_mov_text_subtitle_carries_language_tag()
    {
        var ct = TestContext.Current.CancellationToken;
        var output = OutputPath("out.mp4");

        await using var session = FfmpegSession.Create(new PipelineConfig(
            [new FileInputConfig(TestAsset("video_h264_aac_5s.mp4")),
             new FileInputConfig(TestAsset("subtitle.srt"))],
            [new OutputConfig(
                new FileDestination(output),
                Streams: [
                    new StreamConfig(0, 0, StreamType.Video, new StreamCopy()),
                    new StreamConfig(0, 0, StreamType.Audio, new StreamCopy(),
                        Metadata: [new("language", "eng")]),
                    new StreamConfig(1, null, StreamType.Subtitle, new SubtitleEncode(SubtitleCodec.MovText),
                        Metadata: [new("language", "deu")], Disposition: "default")
                ])]));

        var result = await session.RunAsync(ct);

        Assert.True(result.Success, result.Error);
        var audio = Assert.Single(await FfmpegAssert.ReadStreams(output, "audio", ct));
        Assert.Equal("eng", audio.Tags["language"]);
        var subtitle = Assert.Single(await FfmpegAssert.ReadStreams(output, "subtitle", ct));
        Assert.Equal("deu", subtitle.Tags["language"]);
        Assert.Equal(1, subtitle.Dispositions["default"]);
    }
}
