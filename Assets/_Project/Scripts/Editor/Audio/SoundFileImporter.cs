using System;
using UnityEditor;
using UnityEngine;

namespace Novent.Editor.Audio
{
    /// <summary>Import settings of the exported sounds: songs are streamed, everything else stays compressed in memory.</summary>
    public sealed class SoundFileImporter : AssetPostprocessor
    {
        public const string Root = "Assets/NoventAssets/Audio/";

        /// <summary>Short answers of the music, unlike the stems next to them.</summary>
        private const string PhrasePrefix = Root + "Music/MUS_Phrase_";
        private const string MusicFolder = Root + "Music/";
        private const float Quality = 0.7f;

        // Raise to reimport the folder after changing these settings.
        public override uint GetVersion()
        {
            return 1;
        }

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal))
            {
                return;
            }
            var isStem = assetPath.StartsWith(MusicFolder, StringComparison.Ordinal)
                && !assetPath.StartsWith(PhrasePrefix, StringComparison.Ordinal);
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = false;
            importer.loadInBackground = false;
            var settings = importer.defaultSampleSettings;
            settings.loadType = isStem ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
            // Vorbis loops without a gap; MP3 would not.
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = Quality;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = !isStem;
            importer.defaultSampleSettings = settings;
        }
    }
}
