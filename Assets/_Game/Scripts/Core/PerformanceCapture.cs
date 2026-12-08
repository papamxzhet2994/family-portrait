#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Globalization;
using System.IO;
using FamilyPortrait.Childhood;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FamilyPortrait.Core
{
    // Diagnostic-only; a normal launch has no recorder, update or output.
    internal sealed class PerformanceCapture : MonoBehaviour
    {
        private const int MaxSamples = 72000;
        private const string CaptureFlag = "-fp-perf";
        private const string DurationFlag = "-fp-perf-seconds";
        private const string OutputFlag = "-fp-perf-output";

        private struct Sample
        {
            public float Elapsed, FrameMs, MainThreadMs, RenderThreadMs, GpuMs;
            public int Scene, Seed, Room, Enemies;
            public long Draws, SetPass, Batches, GcBytes, ManagedBytes, UsedBytes;
        }

        private readonly FrameTiming[] timing = new FrameTiming[1];
        private Sample[] samples;
        private ProfilerRecorder draws, setPass, batches, gcBytes, managed, memory;
        private Stage02Run run;
        private double start;
        private int count;
        private int duration;
        private string output;
        private bool finished, timingAvailable;
        private ulong lastTimingFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void StartWhenRequested()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, CaptureFlag) < 0)
                return;
            var go = new GameObject("FAMILY PORTRAIT performance capture");
            DontDestroyOnLoad(go);
            var capture = go.AddComponent<PerformanceCapture>();
            int seconds;
            capture.duration = int.TryParse(Value(args, DurationFlag), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out seconds) ? Mathf.Clamp(seconds, 10, 900) : 120;
            capture.output = Value(args, OutputFlag);
            if (string.IsNullOrEmpty(capture.output))
                capture.output = Path.Combine(Application.persistentDataPath, "Performance",
                    "fp-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".csv");
            capture.Begin();
        }

        private static string Value(string[] args, string key)
        {
            int index = Array.IndexOf(args, key);
            return index >= 0 && index < args.Length - 1 &&
                !args[index + 1].StartsWith("-", StringComparison.Ordinal) ? args[index + 1] : null;
        }

        private void Begin()
        {
            samples = new Sample[MaxSamples];
            draws = TryRecord(ProfilerCategory.Render, "Draw Calls Count");
            setPass = TryRecord(ProfilerCategory.Render, "SetPass Calls Count");
            batches = TryRecord(ProfilerCategory.Render, "Batches Count");
            gcBytes = TryRecord(ProfilerCategory.Memory, "GC Allocated In Frame");
            managed = TryRecord(ProfilerCategory.Memory, "GC Used Memory");
            memory = TryRecord(ProfilerCategory.Memory, "Total Used Memory");
            timingAvailable = FrameTimingManager.IsFeatureEnabled();
            SceneManager.sceneLoaded += OnSceneLoaded;
            start = Time.realtimeSinceStartupAsDouble;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) =>
            run = FindFirstObjectByType<Stage02Run>();

        private static ProfilerRecorder TryRecord(ProfilerCategory category, string counter)
        {
            try { return ProfilerRecorder.StartNew(category, counter); }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return default; }
        }

        private static long Read(ProfilerRecorder recorder) =>
            recorder.Valid && recorder.Count > 0 ? recorder.LastValue : -1L;

        private void LateUpdate()
        {
            float elapsed = (float)(Time.realtimeSinceStartupAsDouble - start);
            if (finished || elapsed >= duration || count == samples.Length)
            {
                Finish();
                return;
            }

            var floor = run != null ? run.Floor : null;
            var sample = new Sample
            {
                Elapsed = elapsed,
                FrameMs = Time.unscaledDeltaTime * 1000f,
                MainThreadMs = -1f,
                RenderThreadMs = -1f,
                GpuMs = -1f,
                Scene = SceneManager.GetActiveScene().buildIndex,
                Seed = floor?.Layout?.Seed ?? 0,
                Room = floor?.Current?.Id ?? -1,
                Enemies = run != null ? run.EnemyCount : -1,
                Draws = Read(draws),
                SetPass = Read(setPass),
                Batches = Read(batches),
                GcBytes = Read(gcBytes),
                ManagedBytes = Read(managed),
                UsedBytes = Read(memory)
            };
            if (timingAvailable)
            {
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) != 0 &&
                    timing[0].frameStartTimestamp != lastTimingFrame)
                {
                    lastTimingFrame = timing[0].frameStartTimestamp;
                    sample.MainThreadMs = PositiveTime(timing[0].cpuMainThreadFrameTime);
                    sample.RenderThreadMs = PositiveTime(timing[0].cpuRenderThreadFrameTime);
                    sample.GpuMs = PositiveTime(timing[0].gpuFrameTime);
                }
            }

            samples[count++] = sample;
        }

        private static float PositiveTime(double value) => value > 0.0 && !double.IsInfinity(value)
            ? (float)value : -1f;

        private void Finish()
        {
            if (finished)
                return;
            finished = true;
            enabled = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            draws.Dispose();
            setPass.Dispose();
            batches.Dispose();
            gcBytes.Dispose();
            managed.Dispose();
            memory.Dispose();
            if (count == 0)
            {
                samples = null;
                return;
            }

            try
            {
                string path = Path.GetFullPath(output);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                // No file I/O or string formatting inside the sampled frames. Never overwrite another run.
                using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
                using var writer = new StreamWriter(file);
                writer.WriteLine($"# Unity={Application.unityVersion}, build={Application.version}, " +
                    $"screen={Screen.width}x{Screen.height}, graphics={SystemInfo.graphicsDeviceType}, " +
                    $"vSync={QualitySettings.vSyncCount}, targetFrameRate={Application.targetFrameRate}, samples={count}");
                writer.WriteLine("# CPU=" + SystemInfo.processorType + ", GPU=" + SystemInfo.graphicsDeviceName);
                writer.WriteLine("elapsed_s,frame_ms,main_ms,render_ms,gpu_ms,scene,seed,room,enemies,draw_calls,setpass_calls,batches,gc_bytes,managed_bytes,used_bytes");
                for (int i = 0; i < count; i++)
                {
                    Sample s = samples[i];
                    writer.WriteLine(FormattableString.Invariant(
                        $"{s.Elapsed:F3},{s.FrameMs:F3},{s.MainThreadMs:F3},{s.RenderThreadMs:F3},{s.GpuMs:F3},{s.Scene},{s.Seed},{s.Room},{s.Enemies},{s.Draws},{s.SetPass},{s.Batches},{s.GcBytes},{s.ManagedBytes},{s.UsedBytes}"));
                }
                Debug.Log($"FAMILY PORTRAIT: wrote {count} performance samples to {path}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                Debug.LogWarning("FAMILY PORTRAIT: could not write performance capture: " + ex.Message);
            }
            finally
            {
                samples = null;
            }
        }

        private void OnApplicationQuit() => Finish();
        private void OnDestroy() => Finish();
    }
}
#endif
