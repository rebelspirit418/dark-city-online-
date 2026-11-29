using System.Text.Json;

namespace DarkCity.Server;

/// <summary>System.Text.Json configured to match Unity's JsonUtility (public fields, exact names).</summary>
public static class Json
{
    public static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = true,
        PropertyNameCaseInsensitive = false,
        WriteIndented = false,
    };

    public static readonly JsonSerializerOptions Pretty = new() { IncludeFields = true, WriteIndented = true };

    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);
    public static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);
}
