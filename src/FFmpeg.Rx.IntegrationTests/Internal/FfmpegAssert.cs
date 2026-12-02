namespace FFmpeg.Rx.IntegrationTests.Internal;

internal static class FfmpegAssert
{
    internal static void OutputExists(string path)
    {
        Assert.True(File.Exists(path), $"Output file does not exist: {path}");
        Assert.True(new FileInfo(path).Length > 0, $"Output file is empty: {path}");
    }

    internal static async Task HasVideoStream(string path, string expectedCodec, CancellationToken ct)
    {
        var info = await Ffprobe.AnalyseAsync(path, ct).ConfigureAwait(false);
        Assert.NotNull(info);
        Assert.Contains(info.VideoStreams, v =>
            v.Codec.Contains(expectedCodec, StringComparison.OrdinalIgnoreCase));
    }

    internal static async Task HasAudioStream(string path, string expectedCodec, CancellationToken ct)
    {
        var info = await Ffprobe.AnalyseAsync(path, ct).ConfigureAwait(false);
        Assert.NotNull(info);
        Assert.Contains(info.AudioStreams, a =>
            a.Codec.Contains(expectedCodec, StringComparison.OrdinalIgnoreCase));
    }

    internal static async Task HasResolution(string path, int width, int height, CancellationToken ct)
    {
        var info = await Ffprobe.AnalyseAsync(path, ct).ConfigureAwait(false);
        Assert.NotNull(info);
        var video = info.VideoStreams.First();
        Assert.Equal(width, video.Width);
        Assert.Equal(height, video.Height);
    }

    internal static async Task HasDurationApprox(string path, TimeSpan expected, CancellationToken ct, double toleranceSec = 0.5)
    {
        var info = await Ffprobe.AnalyseAsync(path, ct).ConfigureAwait(false);
        Assert.NotNull(info);
        var diff = Math.Abs(info.Duration.TotalSeconds - expected.TotalSeconds);
        Assert.True(diff <= toleranceSec,
            $"Duration {info.Duration.TotalSeconds:F2}s differs from expected {expected.TotalSeconds:F2}s by {diff:F2}s (tolerance: {toleranceSec}s)");
    }

    internal static async Task HasAudioStreamCount(string path, int count, CancellationToken ct)
    {
        var info = await Ffprobe.AnalyseAsync(path, ct).ConfigureAwait(false);
        Assert.NotNull(info);
        Assert.Equal(count, info.AudioStreams.Count);
    }

    internal static async Task HasSubtitleStream(string path, CancellationToken ct)
    {
        var info = await Ffprobe.AnalyseAsync(path, ct).ConfigureAwait(false);
        Assert.NotNull(info);
        Assert.NotEmpty(info.SubtitleStreams);
    }

    internal static async Task HasFormatName(string path, string expectedFormat, CancellationToken ct)
    {
        var info = await Ffprobe.AnalyseAsync(path, ct).ConfigureAwait(false);
        Assert.Contains(expectedFormat, info.FormatName.Split(','));
    }

    internal static async Task HasFormatTag(string path, string key, string expectedValue, CancellationToken ct)
    {
        var tags = await ReadFormatTags(path, ct).ConfigureAwait(false);
        Assert.True(tags.TryGetValue(key, out var actual), $"Format tag '{key}' not found in {path}");
        Assert.Equal(expectedValue, actual);
    }

    internal static async Task HasNoFormatTag(string path, string key, CancellationToken ct)
    {
        var tags = await ReadFormatTags(path, ct).ConfigureAwait(false);
        Assert.DoesNotContain(key, tags.Keys);
    }

    private static async Task<Dictionary<string, string>> ReadFormatTags(string path, CancellationToken ct)
    {
        var info = await Ffprobe.AnalyseAsync(path, ct).ConfigureAwait(false);
        using var doc = System.Text.Json.JsonDocument.Parse(info.RawJson);
        var tags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (doc.RootElement.GetProperty("format").TryGetProperty("tags", out var element))
        {
            foreach (var tag in element.EnumerateObject())
            {
                tags[tag.Name] = tag.Value.GetString() ?? string.Empty;
            }
        }

        return tags;
    }

    internal static async Task<IReadOnlyList<ProbedStream>> ReadStreams(string path, string codecType, CancellationToken ct)
    {
        var info = await Ffprobe.AnalyseAsync(path, ct).ConfigureAwait(false);
        using var doc = System.Text.Json.JsonDocument.Parse(info.RawJson);
        var result = new List<ProbedStream>();
        foreach (var stream in doc.RootElement.GetProperty("streams").EnumerateArray())
        {
            if (stream.GetProperty("codec_type").GetString() != codecType)
            {
                continue;
            }

            var tags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (stream.TryGetProperty("tags", out var tagElement))
            {
                foreach (var tag in tagElement.EnumerateObject())
                {
                    tags[tag.Name] = tag.Value.GetString() ?? string.Empty;
                }
            }

            var dispositions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var flag in stream.GetProperty("disposition").EnumerateObject())
            {
                dispositions[flag.Name] = flag.Value.GetInt32();
            }

            result.Add(new ProbedStream(tags, dispositions));
        }

        return result;
    }
}

internal sealed record ProbedStream(
    IReadOnlyDictionary<string, string> Tags,
    IReadOnlyDictionary<string, int> Dispositions);
