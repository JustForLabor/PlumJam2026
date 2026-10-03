using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public static class VerifyT05Audio
{
    public static readonly string[] Names = { "BossKill", "GameOver", "GameStart", "MergeBig", "UiBack", "WaveStart" };
    private const string Root = "Assets/_Game/Art/T05/Audio/";
    public static object Import()
    {
        AssetDatabase.Refresh();
        var results = new List<object>();
        foreach (string name in Names)
        {
            string path = Root + name + ".wav";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            Require(clip != null && clip.channels == 1 && clip.frequency == 44100 && clip.length > 0 && clip.length < 1, "clip format: " + name);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var settings = importer.defaultSampleSettings;
            Require(importer.forceToMono && !importer.loadInBackground && !importer.ambisonic && settings.loadType == AudioClipLoadType.DecompressOnLoad && settings.compressionFormat == AudioCompressionFormat.PCM, "import settings: " + name);
            var samples = new float[clip.samples];
            Require(clip.GetData(samples, 0), "decode: " + name);
            float peak = 0; double sum = 0;
            foreach (float value in samples) { Require(!float.IsNaN(value) && !float.IsInfinity(value), "finite PCM"); peak = Mathf.Max(peak, Mathf.Abs(value)); sum += value * value; }
            // PCM16 quantization can round a nominal 0.95 peak up by one sample unit.
            Require(peak > 0.05f && peak <= 0.95f + 1f / 32768f, "silent/clipped: " + name);
            string guid = AssetDatabase.AssetPathToGUID(path);
            Require(guid.Length == 32 && File.Exists(path + ".meta"), "meta: " + name);
            int matches = 0;
            foreach (string meta in Directory.GetFiles("Assets", "*.meta", SearchOption.AllDirectories))
                foreach (string line in File.ReadLines(meta)) if (line == "guid: " + guid) matches++;
            Require(matches == 1 && AssetDatabase.GUIDToAssetPath(guid) == path, "unique GUID: " + name);
            results.Add(new { name, guid, seconds = clip.length, peak, rms = Math.Sqrt(sum / samples.Length) });
        }
        return new { success = true, clips = results };
    }
    public static async Task<object> Playback()
    {
        Require(Application.isPlaying, "Play required");
        var go = new GameObject("T05 temporary audio verification");
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false; source.spatialBlend = 0; source.volume = 1; source.loop = false;
        bool oldPause = AudioListener.pause; float oldVolume = AudioListener.volume;
        var results = new List<object>();
        try
        {
            AudioListener.pause = false; AudioListener.volume = 1;
            Require(UnityEngine.Object.FindFirstObjectByType<AudioListener>() != null, "AudioListener required");
            foreach (string name in Names)
            {
                source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + name + ".wav");
                Require(source.clip.LoadAudioData(), "load: " + name);
                source.Play();
                float peak = 0; bool playing = false; int position = 0; double end = EditorApplication.timeSinceStartup + source.clip.length + 0.2;
                var output = new float[256];
                while (EditorApplication.timeSinceStartup < end)
                {
                    playing |= source.isPlaying; position = Math.Max(position, source.timeSamples);
                    source.GetOutputData(output, 0);
                    foreach (float value in output) peak = Mathf.Max(peak, Mathf.Abs(value));
                    await Task.Delay(10);
                }
                Require(playing && position > 0 && peak > 0.001f && !source.isPlaying, "audible advancing playback: " + name);
                results.Add(new { name, outputPeak = peak, advancedSamples = position, completed = !source.isPlaying });
            }
            return new { success = true, clips = results };
        }
        finally { source.Stop(); UnityEngine.Object.Destroy(go); AudioListener.pause = oldPause; AudioListener.volume = oldVolume; }
    }
    public static bool RemoveComparison()
    {
        string path = Root + "UiBack_2x.wav";
        return !File.Exists(path) || AssetDatabase.DeleteAsset(path);
    }
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException("T05 audio: " + message); }
}
