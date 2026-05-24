using Lumencast.Core.Time;
using Lumencast.Project.Model;

namespace Lumencast.Render;

public sealed record RenderTarget(int Width, int Height, nint D3D11Texture);

public interface IRenderer : IAsyncDisposable
{
    /// <summary>
    /// Compose a single frame at the given timestamp into the target texture. Implementations must
    /// be re-entrant safe with respect to the renderer's own state but are NOT expected to be
    /// thread-safe across multiple concurrent calls (preview and export should not share a single
    /// instance).
    /// </summary>
    Task RenderAsync(ProjectModel project, Timestamp t, RenderTarget target, CancellationToken ct = default);

    /// <summary>Build any GPU resources needed for the project (textures, brushes, sprites).</summary>
    Task PrepareAsync(ProjectModel project, CancellationToken ct = default);
}
