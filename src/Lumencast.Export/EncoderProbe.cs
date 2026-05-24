using System.Runtime.Versioning;

namespace Lumencast.Export;

public sealed record EncoderCapability(string Backend, VideoCodec Codec, bool Hardware);

/// <summary>
/// At first run, probes the machine's available H.264/H.265 encoders by enumerating Media
/// Foundation Transforms with MFT_CATEGORY_VIDEO_ENCODER and checking for hardware flags. The
/// result is cached per machine in <c>%LOCALAPPDATA%\Lumencast\encoders.json</c> so subsequent
/// launches don't pay the enumeration cost.
///
/// Skeleton: the enumeration logic is the same shape OBS uses for its MFT path. The probe also
/// optionally runs a 1-second synthetic encode to verify the backend can actually accept frames
/// (some QSV configurations advertise capability but fail at SinkWriter.WriteSample under remote
/// sessions; see RISKS R6).
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public static class EncoderProbe
{
    public static IReadOnlyList<EncoderCapability> Probe()
    {
        // TODO: MFTEnumEx(MFT_CATEGORY_VIDEO_ENCODER, MFT_ENUM_FLAG_HARDWARE | MFT_ENUM_FLAG_SORTANDFILTER,
        //                  inputType: null, outputType: { MFVideoFormat_H264 / _HEVC }).
        // TODO: For each MFT, read MFT_ENUM_HARDWARE_URL_Attribute to identify NVENC / AMF / QSV.
        // TODO: Optionally encode a 1-second synthetic frame to ensure the backend works under
        //       the current session state.
        return new[]
        {
            new EncoderCapability("Software", VideoCodec.H264, Hardware: false),
        };
    }

    public static EncoderCapability ChooseBest(IReadOnlyList<EncoderCapability> caps, VideoCodec desired)
    {
        return caps
            .Where(c => c.Codec == desired)
            .OrderByDescending(c => c.Hardware)
            .FirstOrDefault()
            ?? caps.First(c => !c.Hardware);
    }
}
