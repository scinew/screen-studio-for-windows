using System.Text.Json.Serialization;
using Lumencast.Core.Camera;
using Lumencast.Core.Geometry;
using Lumencast.Core.Time;

namespace Lumencast.Project.Model;

public sealed class ProjectModel
{
    public int Version { get; set; } = 1;
    public string Id { get; set; } = Guid.NewGuid().ToString("D");
    public string Name { get; set; } = "Untitled recording";
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ModifiedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CaptureMetadata Capture { get; set; } = new();
    public AudioSettings Audio { get; set; } = new();
    public WebcamSettings? Webcam { get; set; }
    public CompositionSettings Composition { get; set; } = new();
    public SmartZoomState SmartZoom { get; set; } = new();
    public ExportSettings ExportDefaults { get; set; } = new();

    public List<ManualKeyframeOverride> ManualKeyframes { get; set; } = new();
    public List<TrimRange> Trims { get; set; } = new();
}

public sealed class CaptureMetadata
{
    public string Source { get; set; } = "screen";   // "screen" | "window" | "region"
    public int Width { get; set; }
    public int Height { get; set; }
    public int Fps { get; set; } = 60;
    public double DurationSeconds { get; set; }
    public string CapturedVideoPath { get; set; } = "capture.mp4";
    public string CursorBinPath { get; set; } = "cursor.bin";
    public string? FocusEventsPath { get; set; }
    public string? KeystrokesPath { get; set; }
}

public sealed class AudioSettings
{
    public bool SystemEnabled { get; set; } = true;
    public bool MicrophoneEnabled { get; set; } = false;
    public double SystemGain { get; set; } = 1.0;
    public double MicrophoneGain { get; set; } = 1.0;
    public string SystemAudioPath { get; set; } = "audio_system.wav";
    public string MicrophoneAudioPath { get; set; } = "audio_mic.wav";
}

public sealed class WebcamSettings
{
    public bool Enabled { get; set; }
    public string Path { get; set; } = "webcam.mp4";
    public WebcamShape Shape { get; set; } = WebcamShape.Circle;
    public WebcamPosition Position { get; set; } = WebcamPosition.BottomRight;
    public double SizePx { get; set; } = 220;
    public double Margin { get; set; } = 32;
}

public enum WebcamShape { Circle, RoundedRect }
public enum WebcamPosition { BottomRight, BottomLeft, TopRight, TopLeft, Custom }

public sealed class CompositionSettings
{
    public AspectRatio AspectRatio { get; set; } = AspectRatio.Widescreen16x9;
    public BackgroundKind Background { get; set; } = BackgroundKind.Solid;
    public string BackgroundColorHex { get; set; } = "#101418";
    public string? BackgroundGradientStopsCsv { get; set; }
    public string? BackgroundImagePath { get; set; }
    public double PaddingPct { get; set; } = 0.06;
    public double CornerRadiusPct { get; set; } = 0.02;
    public double ShadowStrength { get; set; } = 0.6;
    public bool ShowCursor { get; set; } = true;
    public bool ShowClickEffects { get; set; } = true;
    public bool ShowKeyboardOverlay { get; set; } = false;
    public string ClickEffectStyle { get; set; } = "Default";
}

public enum AspectRatio { Widescreen16x9, Vertical9x16, Square1x1, Portrait4x5, Custom }
public enum BackgroundKind { Solid, Gradient, Blur, Image }

public sealed class SmartZoomState
{
    public bool AutoEnabled { get; set; } = true;
    public double Strength { get; set; } = 1.0;   // multiplier on Default config
    public double MaxScale { get; set; } = 2.0;
    public double FollowLagSeconds { get; set; } = 0.18;
}

public sealed class ExportSettings
{
    public string Preset { get; set; } = "Standard";      // Draft | Standard | High | Ultra
    public string Codec { get; set; } = "H264";           // H264 | H265
    public int Fps { get; set; } = 60;
    public int Width { get; set; } = 1920;
    public int Height { get; set; } = 1080;
    public int? AudioBitrateKbps { get; set; }
    public int? VideoBitrateKbps { get; set; }
}

public sealed class ManualKeyframeOverride
{
    public long TUs { get; set; }
    public double CenterX { get; set; }
    public double CenterY { get; set; }
    public double Scale { get; set; } = 1.0;
    public string Easing { get; set; } = "Smootherstep";
    public string Action { get; set; } = "set";  // "set" | "remove"

    [JsonIgnore]
    public Timestamp T => new(TUs);
}

public sealed class TrimRange
{
    public long StartUs { get; set; }
    public long EndUs { get; set; }
}
