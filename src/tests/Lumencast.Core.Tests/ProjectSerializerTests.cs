using Lumencast.Project.IO;
using Lumencast.Project.Model;
using Xunit;

namespace Lumencast.Core.Tests;

public class ProjectSerializerTests
{
    [Fact]
    public void RoundTripPreservesFields()
    {
        var p = new ProjectModel
        {
            Name = "demo",
        };
        p.Capture.Width = 1920;
        p.Capture.Height = 1080;
        p.Capture.DurationSeconds = 12.5;
        p.SmartZoom.Strength = 0.7;
        p.Trims.Add(new TrimRange { StartUs = 100_000, EndUs = 200_000 });

        var json = ProjectSerializer.ToJson(p);
        var q = ProjectSerializer.FromJson(json);

        Assert.Equal("demo", q.Name);
        Assert.Equal(1920, q.Capture.Width);
        Assert.Equal(1080, q.Capture.Height);
        Assert.Equal(12.5, q.Capture.DurationSeconds);
        Assert.Equal(0.7, q.SmartZoom.Strength);
        Assert.Single(q.Trims);
        Assert.Equal(100_000, q.Trims[0].StartUs);
    }

    [Fact]
    public void SaveAtomicWritesAndIsReloadable()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "lumencast-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var path = Path.Combine(tempDir, "project.json");
            var p = new ProjectModel { Name = "atomic-write" };
            ProjectSerializer.SaveAtomic(p, path);
            var q = ProjectSerializer.Load(path);
            Assert.Equal("atomic-write", q.Name);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
