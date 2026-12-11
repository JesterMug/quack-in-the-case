using UnityEditor;
using UnityEngine;

// Keeps the web build light: music is compressed (Vorbis), mono and loaded in the background;
// short sound effects stay uncompressed so they play instantly.
public class AudioImportSettings : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Audio/")) return;
        AudioImporter importer = (AudioImporter)assetImporter;
        bool music = assetPath.Contains("/8Bit Music") || assetPath.Contains("/Retro Synth/") || assetPath.EndsWith("_theme.wav") || assetPath.EndsWith("sunrise_on_the_pond.wav");

        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        if (music)
        {
            importer.forceToMono = true;
            importer.loadInBackground = true;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.45f;
        }
        else
        {
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
        }
        importer.defaultSampleSettings = settings;
    }
}
