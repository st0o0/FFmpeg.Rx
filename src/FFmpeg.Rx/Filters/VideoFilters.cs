using System.Globalization;

namespace FFmpeg.Rx.Filters;

public sealed record ScaleFilter(int Width, int Height) : IVideoFilter
{
    public string Render() => $"scale={Width}:{Height}";
}

public sealed record ScaleDimensionFilter(int Value, ScaleDimension Dimension) : IVideoFilter
{
    public string Render()
    {
        return Dimension switch
        {
            ScaleDimension.Width => $"scale={Value}:-2",
            ScaleDimension.Height => $"scale=-2:{Value}",
            _ => throw new ArgumentOutOfRangeException(nameof(Dimension), Dimension, "Scale dimension must be Width or Height.")
        };
    }
}

public enum ScaleDimension
{
    Unknown = 0,
    Width = 1,
    Height = 2
}

public sealed record CropFilter(int Width, int Height, int X, int Y) : IVideoFilter
{
    public string Render() => $"crop={Width}:{Height}:{X}:{Y}";
}

public sealed record CropExprFilter(string Expression) : IVideoFilter
{
    public string Render() => $"crop={Expression}";
}

public sealed record HFlipFilter : IVideoFilter
{
    public string Render() => "hflip";
}

public sealed record VFlipFilter : IVideoFilter
{
    public string Render() => "vflip";
}

public sealed record TransposeFilter(TransposeMode Mode) : IVideoFilter
{
    public string Render()
    {
        var value = Mode switch
        {
            TransposeMode.CounterClockFlip => 0,
            TransposeMode.Clock => 1,
            TransposeMode.CounterClock => 2,
            TransposeMode.ClockFlip => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(Mode), Mode, "Transpose mode must be a defined, known mode.")
        };
        return $"transpose={value}";
    }
}

public enum TransposeMode
{
    Unknown = 0,
    CounterClockFlip = 1,
    Clock = 2,
    CounterClock = 3,
    ClockFlip = 4
}

public sealed record FadeFilter : IVideoFilter
{
    public FadeType Type { get; init; }
    public int? StartFrame { get; init; }
    public int? Frames { get; init; }
    public TimeSpan? Start { get; init; }
    public TimeSpan? Duration { get; init; }

    public FadeFilter(FadeType type, int startFrame, int frames)
    {
        Type = type;
        StartFrame = startFrame;
        Frames = frames;
    }

    public FadeFilter(FadeType type, TimeSpan start, TimeSpan duration)
    {
        Type = type;
        Start = start;
        Duration = duration;
    }

    public string Render()
    {
        var t = Type switch
        {
            FadeType.In => "in",
            FadeType.Out => "out",
            _ => throw new ArgumentOutOfRangeException(nameof(Type), Type, "Fade type must be In or Out.")
        };
        if (StartFrame.HasValue)
        {
            return $"fade=t={t}:s={StartFrame}:n={Frames}";
        }
        var st = Start!.Value.TotalSeconds.ToString("F3", CultureInfo.InvariantCulture);
        var d = Duration!.Value.TotalSeconds.ToString("F3", CultureInfo.InvariantCulture);
        return $"fade=t={t}:st={st}:d={d}";
    }
}

public enum FadeType
{
    Unknown = 0,
    In = 1,
    Out = 2
}

public sealed record PadFilter(int Width, int Height, int X, int Y, string Color) : IVideoFilter
{
    public string Render() => $"pad={Width}:{Height}:{X}:{Y}:{Color}";
}

public sealed record YadifFilter : IVideoFilter
{
    public string Render() => "yadif";
}
