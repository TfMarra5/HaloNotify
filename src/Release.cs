using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Threading.Tasks;

// Download only the executable published by this repository. A release cannot
// supply a script, an arbitrary URL, a different package identity or new capabilities.
[DataContract]
sealed class Release
{
    const string Api = "https://api.github.com/repos/TfMarra5/HaloNotify/releases/latest";
    const string Downloads = "https://github.com/TfMarra5/HaloNotify/releases/download/";
    const string AssetName = "HaloNotify.exe";

    [DataContract]
    sealed class Asset
    {
        [DataMember(Name = "name")] public string Name = "";
        [DataMember(Name = "digest")] public string Digest = "";
        [DataMember(Name = "size")] public long Size = 0;
    }

    [DataMember(Name = "tag_name", IsRequired = true)] string tag = "";
    [DataMember(Name = "draft", IsRequired = true)] bool draft = false;
    [DataMember(Name = "prerelease", IsRequired = true)] bool prerelease = false;
    [DataMember(Name = "assets", IsRequired = true)] Asset[] assets = Array.Empty<Asset>();
    public Version Version { get; private set; } = new Version();

    public static Release Parse(Stream stream)
    {
        var release = (Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(stream);
        if (release == null || release.draft || release.prerelease ||
            string.IsNullOrEmpty(release.tag) ||
            !Version.TryParse(release.tag.Substring(1) + ".0", out var version) ||
            version.Revision != 0 || release.tag != "v" + version.ToString(3) ||
            version.Major > 65535 || version.Minor > 65535 || version.Build > 65535)
            throw new InvalidDataException("Expected a stable vX.Y.Z release.");
        release.Version = version;
        return release;
    }

    public static async Task<Release?> Latest(HttpClient client)
    {
        using var response = await client.GetAsync(Api);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        using var data = await response.Content.ReadAsStreamAsync();
        return Parse(data);
    }

    public void Verify(byte[] bytes)
    {
        var asset = assets.SingleOrDefault(a => a.Name == AssetName);
        if (asset == null || asset.Size != bytes.Length || bytes.Length < 2 ||
            bytes[0] != 'M' || bytes[1] != 'Z')
            throw new InvalidDataException("Invalid release executable.");
        using var hash = SHA256.Create();
        string digest = BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        if (asset.Digest != "sha256:" + digest)
            throw new InvalidDataException("Release checksum mismatch.");
    }

    public async Task<byte[]> Download(HttpClient client)
    {
        byte[] bytes = await client.GetByteArrayAsync(Downloads + tag + "/" + AssetName);
        Verify(bytes);
        return bytes;
    }
}
