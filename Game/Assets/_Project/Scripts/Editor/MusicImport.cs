using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// How music is brought in (0.13.2). Long pieces are streamed, so none is ever unpacked all at once and a new piece
    /// can't hold up a frame. The fight layers stay in memory, so that all three can start on the same instant.
    /// </summary>
    public sealed class MusicImport : AssetPostprocessor
    {
        private const string Folder = "/Resources/Music/";

        public override uint GetVersion() => 4;

        private void OnPreprocessAudio()
        {
            if (assetPath.Contains("/Resources/Sounds/"))
            {
                // Every effect is unpacked before it is needed, off the main thread; the loops are kept exactly as long as they were made.
                var effect = (AudioImporter)assetImporter;
                effect.loadInBackground = true;
                AudioImporterSampleSettings kept = effect.defaultSampleSettings;
                kept.loadType = AudioClipLoadType.DecompressOnLoad;
                kept.preloadAudioData = false;
                effect.defaultSampleSettings = kept;
                return;
            }

            if (!assetPath.Contains(Folder))
            {
                return;
            }

            var importer = (AudioImporter)assetImporter;
            bool layer = assetPath.Contains("/Fight_");
            importer.loadInBackground = true;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = layer ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.Streaming;
            // Kept as they are, so that all three stay exactly as long as each other.
            settings.compressionFormat = layer ? AudioCompressionFormat.PCM : AudioCompressionFormat.Vorbis;
            settings.quality = 0.75f;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
        }
    }
}
