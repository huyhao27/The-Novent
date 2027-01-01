using System.Collections.Generic;
using System.IO;
using Novent.Gameplay.Audio;
using UnityEditor;
using UnityEngine;

namespace Novent.Editor.Audio
{
    /// <summary>
    /// Fills Resources/SoundCatalog from the exported files. Sounds already listed keep the volume and
    /// priority tuned there; new ones start from SoundTable.
    /// </summary>
    public static class SoundCatalogBuilder
    {
        private const string ResourcesFolder = "Assets/_Project/Resources";
        private const string ManifestPath = SoundFileImporter.Root + "audio-manifest.json";

        [MenuItem("Novent/Audio/Rebuild Sound Catalog")]
        public static void Rebuild()
        {
            if (!File.Exists(ManifestPath))
            {
                Debug.LogError($"No {ManifestPath}. Update the NoventAssets submodule, or run Tools/Audio/export-audio.mjs.");
                return;
            }
            var manifest = JsonUtility.FromJson<AudioManifest>(File.ReadAllText(ManifestPath));
            var catalog = LoadOrCreate();
            var missing = new List<string>();

            catalog.SetGenerated(Sounds(manifest, catalog, missing), Phrases(manifest, missing), Stems(manifest, missing));
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);

            if (missing.Count > 0)
            {
                Debug.LogWarning($"Sound catalog: {missing.Count} files are missing and stay silent: {string.Join(", ", missing)}.");
            }
            Debug.Log($"Sound catalog rebuilt: {catalog.Sounds.Count} sounds, {catalog.Phrases.Count} phrases, " +
                $"{catalog.Stems.Count} stems.", catalog);
        }

        private static SoundCatalog LoadOrCreate()
        {
            var path = $"{ResourcesFolder}/{SoundCatalog.ResourcesPath}.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<SoundCatalog>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<SoundCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }
            return catalog;
        }

        private static List<SoundDef> Sounds(AudioManifest manifest, SoundCatalog catalog, List<string> missing)
        {
            var known = new Dictionary<string, SoundDef>();
            foreach (var sound in SoundTable.All)
            {
                known[sound.Id] = sound;
            }
            foreach (var sound in catalog.Sounds)
            {
                known[sound.Id] = sound;
            }

            var sounds = new List<SoundDef>();
            foreach (var row in manifest.sounds)
            {
                if (!known.TryGetValue(row.id, out var sound))
                {
                    Debug.LogWarning($"Sound catalog: {row.id} has files but no row in SoundTable; skipped.");
                    continue;
                }
                sounds.Add(sound.With(Load("Sfx", row.files, missing)));
            }
            foreach (var voice in manifest.voices)
            {
                var line = known.TryGetValue(voice, out var tuned)
                    ? tuned
                    : new SoundDef(voice, SoundGroup.Voice, 1f, SoundTable.VoicePriority, true);
                sounds.Add(line.With(Load("Voice", new[] { voice }, missing)));
            }
            AddOpeningFilm(sounds, known);
            return sounds;
        }

        private static void AddOpeningFilm(List<SoundDef> sounds, Dictionary<string, SoundDef> known)
        {
            Add("MUS_Phim_1", "Music", SoundGroup.Music);
            Add("MUS_Phim_5", "Music", SoundGroup.Music);
            Add("SFX_Phim_1", "Sfx", SoundGroup.Effects);
            for (var scene = 3; scene <= 8; scene++)
            {
                Add($"SFX_Phim_{scene}", "Sfx", SoundGroup.Effects);
            }
            for (var line = 1; line <= 6; line++)
            {
                Add($"intro.k{line}", "Voice", SoundGroup.Voice);
            }

            void Add(string id, string folder, SoundGroup group)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundFileImporter.Root}{folder}/{id}.wav");
                if (clip != null && !sounds.Exists(sound => sound.Id == id))
                {
                    var def = known.TryGetValue(id, out var tuned)
                        ? tuned
                        : new SoundDef(id, group, 1f, SoundTable.VoicePriority, hasSteadyPitch: true);
                    sounds.Add(def.With(new[] { clip }));
                }
            }
        }

        private static List<SoundDef> Phrases(AudioManifest manifest, List<string> missing)
        {
            var phrases = new List<SoundDef>();
            foreach (var row in manifest.music.phrases)
            {
                phrases.Add(new SoundDef(row.id, SoundGroup.Music, row.gain, 0, true).With(Load("Music", row.files, missing)));
            }
            return phrases;
        }

        private static List<MusicStem> Stems(AudioManifest manifest, List<string> missing)
        {
            var stems = new List<MusicStem>();
            foreach (var row in manifest.music.stems)
            {
                stems.Add(new MusicStem(row.song, row.layer, row.gain, Load("Music", new[] { row.id }, missing)[0]));
            }
            return stems;
        }

        // A missing file keeps its place, because variants are chosen by index.
        private static AudioClip[] Load(string folder, IReadOnlyList<string> files, List<string> missing)
        {
            var clips = new AudioClip[files.Count];
            for (var i = 0; i < clips.Length; i++)
            {
                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundFileImporter.Root}{folder}/{files[i]}.wav");
                if (clips[i] == null)
                {
                    missing.Add(files[i]);
                }
            }
            return clips;
        }
    }
}
