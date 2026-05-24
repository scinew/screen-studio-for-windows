using System.Text.Json;
using System.Text.Json.Serialization;
using Lumencast.Project.Model;

namespace Lumencast.Project.IO;

public static class ProjectSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase),
        },
        // Preserve unknown fields across load/save by reading-then-writing through a JsonNode
        // when we need the raw document; for the typed model we accept-and-drop, the canonical
        // round-trip happens through Load → Save without intermediate edits.
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static string ToJson(ProjectModel project) => JsonSerializer.Serialize(project, Options);

    public static ProjectModel FromJson(string json) =>
        JsonSerializer.Deserialize<ProjectModel>(json, Options)
        ?? throw new InvalidDataException("Project document was empty or malformed.");

    /// <summary>
    /// Save atomically: write to a temp file in the same directory then rename. This guarantees we
    /// never leave a half-written project.json on a crash.
    /// </summary>
    public static void SaveAtomic(ProjectModel project, string projectJsonPath)
    {
        var dir = Path.GetDirectoryName(projectJsonPath)
                  ?? throw new ArgumentException("projectJsonPath must include a directory.");
        Directory.CreateDirectory(dir);

        project.ModifiedAtUtc = DateTimeOffset.UtcNow;
        var json = ToJson(project);

        var tmp = projectJsonPath + ".tmp." + Guid.NewGuid().ToString("N");
        File.WriteAllText(tmp, json);
        if (File.Exists(projectJsonPath))
        {
            File.Replace(tmp, projectJsonPath, destinationBackupFileName: null, ignoreMetadataErrors: true);
        }
        else
        {
            File.Move(tmp, projectJsonPath);
        }
    }

    public static ProjectModel Load(string projectJsonPath)
    {
        var json = File.ReadAllText(projectJsonPath);
        return FromJson(json);
    }
}
