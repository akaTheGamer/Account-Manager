using System.Text.Json.Serialization;

namespace AccountManager.Models;

public sealed class VaultEnvelope
{
    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("kdf")]
    public string Kdf { get; set; } = "PBKDF2-HMAC-SHA256";

    [JsonPropertyName("iterations")]
    public int Iterations { get; set; } = 600_000;

    [JsonPropertyName("salt")]
    public string Salt { get; set; } = string.Empty;

    [JsonPropertyName("nonce")]
    public string Nonce { get; set; } = string.Empty;

    [JsonPropertyName("tag")]
    public string Tag { get; set; } = string.Empty;

    [JsonPropertyName("ciphertext")]
    public string Ciphertext { get; set; } = string.Empty;
}
