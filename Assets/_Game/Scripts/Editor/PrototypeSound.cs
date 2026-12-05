using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace FamilyPortrait.Editor
{
    internal sealed class PrototypeSound
    {
        private const string Root = InitialPrototypeBuilder.Root;
        public readonly AudioMixer Mixer;
        public readonly AudioClip Hum, Tv, Murmurs, Score, Footstep, Click, Scrape, Hinge;

        public PrototypeSound()
        {
            Mixer = CreateMixer();
            Hum = Clip("Ambience", "Refrigerator and pipes", 8f, Sound.Hum);
            Tv = Clip("Ambience", "Distant television", 4f, Sound.Tv);
            Murmurs = Clip("Voice", "Indistinct family murmurs", 12f, Sound.Murmur);
            Score = Clip("Music", "Detuned strings", 16f, Sound.Strings);
            Footstep = Clip("SFX", "Linoleum footstep", 0.30f, Sound.Step);
            Click = Clip("SFX", "Menu contact", 0.17f, Sound.Click);
            Scrape = Clip("SFX", "Chair dragged back", 0.79f, Sound.Scrape);
            Hinge = Clip("SFX", "Dry door hinge", 0.94f, Sound.Hinge);
        }

        public AudioSource Source(Transform parent, string name, string bus, AudioClip clip, float volume,
            bool loop = true, bool playOnAwake = true)
        {
            var source = ApartmentSet.Group(parent, name).gameObject.AddComponent<AudioSource>();
            AudioMixerGroup[] groups = Mixer.FindMatchingGroups(bus);
            if (groups.Length != 1)
                throw new InvalidOperationException($"Expected one AudioMixer group named {bus}.");

            source.outputAudioMixerGroup = groups[0];
            source.clip = clip;
            source.volume = volume;
            source.loop = loop;
            source.playOnAwake = playOnAwake;
            return source;
        }

        private enum Sound { Hum, Tv, Murmur, Strings, Step, Click, Scrape, Hinge }

        private static AudioMixer CreateMixer()
        {
            string path = $"{Root}/Audio/Mixers/Apartment.mixer";
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
            if (existing != null)
                return existing;

            // Unity exposes Mixer playback publicly. Authoring groups is editor-internal in this version.
            Assembly editor = typeof(AudioImporter).Assembly;
            Type controller = editor.GetType("UnityEditor.Audio.AudioMixerController", true);
            const BindingFlags members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            var mixer = (AudioMixer)controller.GetMethod("CreateMixerControllerAtPath", members).Invoke(null, new object[] { path });
            var master = (AudioMixerGroup)controller.GetProperty("masterGroup", members).GetValue(mixer);
            MethodInfo create = controller.GetMethod("CreateNewGroup", members);
            MethodInfo attach = controller.GetMethod("AddChildToParent", members);

            AudioMixerGroup MakeGroup(string name)
            {
                var group = (AudioMixerGroup)create.Invoke(mixer, new object[] { name, false });
                attach.Invoke(mixer, new object[] { group, master });
                return group;
            }

            var music = MakeGroup("Music");
            var effects = MakeGroup("SFX");
            var ambience = MakeGroup("Ambience");
            var voice = MakeGroup("Voice");
            var ui = MakeGroup("UI");

            PropertyInfo views = controller.GetProperty("views", members);
            Type viewType = views.PropertyType.GetElementType();
            object view = Activator.CreateInstance(viewType);
            FieldInfo viewGroups = viewType.GetFields(members).Single(field => field.FieldType.IsArray);
            AudioMixerGroup[] groups = { master, music, effects, ambience, voice, ui };
            Array groupIds = Array.CreateInstance(viewGroups.FieldType.GetElementType(), groups.Length);
            for (int i = 0; i < groups.Length; i++)
                groupIds.SetValue(groups[i].GetType().GetProperty("groupID", members).GetValue(groups[i]), i);
            viewType.GetFields(members).Single(field => field.FieldType == typeof(string)).SetValue(view, "All groups");
            viewGroups.SetValue(view, groupIds);
            Array mixerViews = Array.CreateInstance(viewType, 1);
            mixerViews.SetValue(view, 0);
            views.SetValue(mixer, mixerViews);

            PropertyInfo exposed = controller.GetProperty("exposedParameters", members);
            Type parameterType = exposed.PropertyType.GetElementType();
            var parameters = Array.CreateInstance(parameterType, 4);

            void Expose(AudioMixerGroup group, string name, int slot)
            {
                object parameter = Activator.CreateInstance(parameterType);
                object guid = group.GetType().GetMethod("GetGUIDForVolume", members).Invoke(group, null);
                parameterType.GetField("guid", members).SetValue(parameter, guid);
                parameterType.GetField("name", members).SetValue(parameter, name);
                parameters.SetValue(parameter, slot);
            }

            Expose(master, "MasterVolume", 0);
            Expose(music, "MusicVolume", 1);
            Expose(effects, "SfxVolume", 2);
            Expose(ui, "UiVolume", 3);
            exposed.SetValue(mixer, parameters);
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            return mixer;
        }

        private static AudioClip Clip(string directory, string title, float seconds, Sound sound)
        {
            string path = $"{Root}/Audio/{directory}/{title}.wav";
            AudioClip existing = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (existing != null)
                return existing;

            const int sampleRate = 22050;
            int samples = Mathf.RoundToInt(seconds * sampleRate);
            var random = new System.Random((int)sound * 1357 + 34);
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(0x46464952); // RIFF
                writer.Write(samples * 2 + 36);
                writer.Write(0x45564157); // WAVE
                writer.Write(0x20746d66); // fmt
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(sampleRate);
                writer.Write(sampleRate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(0x61746164); // data
                writer.Write(samples * 2);

                float filtered = 0f;
                for (int i = 0; i < samples; i++)
                {
                    float time = i / (float)sampleRate;
                    float noise = (float)random.NextDouble() * 2f - 1f;
                    filtered = Mathf.Lerp(filtered, noise, 0.04f);
                    float sample = Wave(sound, time, noise, filtered);
                    float edge = Mathf.Min(Mathf.Clamp01(time * 100f), Mathf.Clamp01((seconds - time) * 100f));
                    writer.Write((short)(Mathf.Clamp(sample * edge, -1f, 1f) * 32767f));
                }
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            importer.userData = "Family Portrait Stage 01 temporary synthesized audio";
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static float Wave(Sound sound, float time, float noise, float filtered)
        {
            float Sin(float hz) => Mathf.Sin(2f * Mathf.PI * time * hz);
            float voiceA = Mathf.Pow(0.5f + 0.5f * Sin(1.75f), 3f) * (0.36f + 0.64f * Mathf.Abs(Sin(0.29f)));
            float voiceB = Mathf.Pow(0.5f + 0.5f * Sin(2.42f), 4f) * (0.27f + 0.73f * Mathf.Abs(Sin(0.21f)));
            float pluck = Mathf.Exp(-Mathf.Repeat(time, 4f) * 0.71f) * Mathf.SmoothStep(0f, 1f, Mathf.Repeat(time, 4f) * 24f);
            return sound switch
            {
                Sound.Hum => 0.064f * (Sin(50f) + 0.41f * Sin(100f)) * (0.85f + 0.15f * Sin(0.25f)) + 0.07f * filtered,
                Sound.Tv => (0.10f * noise + 0.25f * filtered + 0.018f * Sin(782f)) * (0.8f + 0.2f * Sin(1.5f)),
                Sound.Murmur => voiceA * (0.13f * Sin(120f + 0.26f * Sin(1.4f)) + 0.063f * Sin(366f) + 0.27f * filtered)
                    + voiceB * (0.085f * Sin(171f + 0.42f * Sin(1.65f)) + 0.043f * Sin(520f) + 0.22f * filtered),
                Sound.Strings => 0.073f * (Sin(55f) + 0.56f * Sin(55.2f) + 0.27f * Sin(82.5f)) * (0.75f + 0.25f * Sin(0.5f))
                    + pluck * 0.18f * (Sin(73.5f) + 0.31f * Sin(146.9f) + 0.18f * Sin(221f) + 0.09f * Sin(293f)),
                Sound.Step => Mathf.Exp(-time * 20f) * (0.28f * Sin(75f - 72f * time) + 0.32f * filtered + 0.067f * noise),
                Sound.Click => Mathf.Exp(-time * 41f) * (0.19f * Sin(385f) + 0.17f * noise),
                Sound.Scrape => Mathf.Sin(Mathf.PI * time / 0.79f) * (0.48f * filtered + 0.07f * (Sin(128f) + Sin(61f))),
                _ => Mathf.Sin(Mathf.PI * time / 0.94f) * (0.17f * Sin(620f - 204f * time) * (0.66f + 0.34f * Sin(12f)) + 0.18f * filtered)
            };
        }
    }
}
