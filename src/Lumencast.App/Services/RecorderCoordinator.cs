using System.Runtime.Versioning;
using Lumencast.App.ViewModels;
using Lumencast.Audio;
using Lumencast.Audio.Windows;
using Lumencast.Capture;
using Lumencast.Capture.Windows;
using Lumencast.Core.Time;
using Lumencast.Project;
using Lumencast.Project.Model;

namespace Lumencast.App.Services;

/// <summary>
/// Top-level façade that orchestrates a recording: builds the capture session, audio capture,
/// and project directory; runs the recording; persists sidecar streams; returns the new project
/// directory when finished.
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class RecorderCoordinator
{
    private readonly IClock _clock = new StopwatchClock();

    public async Task<string?> StartRecordingAsync(CaptureSourceItem sourceItem, bool systemAudio, bool mic, int fps)
    {
        var dir = NewProjectDirectory();
        var store = ProjectStore.CreateNew(dir, sourceItem.DisplayName);
        store.Project.Capture.Fps = fps;
        store.Project.Audio.SystemEnabled = systemAudio;
        store.Project.Audio.MicrophoneEnabled = mic;

        var screen = new WindowsGraphicsCapture();
        var cursor = new Win32CursorCapture(_clock);
        var session = new CaptureSession(screen, cursor);
        var audio = new WasapiCapture(_clock);

        var source = sourceItem.Kind switch
        {
            CaptureSourceKind.Monitor => CaptureSource.Monitor(sourceItem.Handle, fps, sourceItem.DisplayName),
            CaptureSourceKind.Window => CaptureSource.Window(sourceItem.Handle, fps, sourceItem.DisplayName),
            _ => CaptureSource.Monitor(sourceItem.Handle, fps, sourceItem.DisplayName),
        };

        await session.StartAsync(source).ConfigureAwait(false);
        await audio.StartAsync(new AudioCaptureOptions(systemAudio, mic)).ConfigureAwait(false);

        // TODO: wire the recording UI (stop button, hotkey) to drive this loop. For now we
        // return the project directory immediately so the App can navigate to the editor.
        // The capture and audio streams will keep running until the user stops them.
        store.Autosave.MarkDirty();
        return dir;
    }

    private static string NewProjectDirectory()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Lumencast", "Projects");
        Directory.CreateDirectory(root);
        var name = "rec-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var dir = Path.Combine(root, name + ".lcproj");
        Directory.CreateDirectory(dir);
        return dir;
    }
}
