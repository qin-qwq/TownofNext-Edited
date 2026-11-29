using System;
using System.IO;
using UnityEngine;

namespace TONE.Modules;

internal static class AssetLoader
{
    private static readonly Lazy<AssetBundle> Bundle = new(LoadBundle);

    internal static AudioClip LoadClip(string name)
    {
        var bundle = Bundle.Value;
        if (!bundle) return null;

        var path = $"assets/music/{name.ToLowerInvariant()}.wav";
        return bundle.LoadAsset(path)?.TryCast<AudioClip>();
    }

    private static AssetBundle LoadBundle()
    {
        const string resource = "TONE.Resources.Assets.tone_music";
        try
        {
            using var stream = typeof(AssetLoader).Assembly.GetManifestResourceStream(resource);
            if (stream == null)
            {
                Logger.Warn($"Missing resource: {resource}", "AssetLoader");
                return null;
            }

            using var reader = new BinaryReader(stream);
            var bundle = AssetBundle.LoadFromMemory(reader.ReadBytes(checked((int)stream.Length)));
            if (bundle) bundle.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            else Logger.Warn($"Failed to load {resource}", "AssetLoader");
            return bundle;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to load {resource}: {ex.Message}", "AssetLoader");
            return null;
        }
    }
}
