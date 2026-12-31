// Compile with Build-LocalFix.ps1 -Test. Only the Unity callbacks and KSP settings
// adapter are stubbed here. Voice and PluginSettings are the production sources.
using System;
using System.IO;
using System.Linq;
using System.Xml;
using kOS;
using kOS.Sound;
using kOS.Safe.Sound;
using UnityEngine;

namespace UnityEngine
{
    public class NativeObject
    {
        public bool Destroyed;
        private static bool IsNull(NativeObject obj) { return ReferenceEquals(obj, null) || obj.Destroyed; }
        public static bool operator ==(NativeObject a, NativeObject b)
        {
            return (IsNull(a) && IsNull(b)) || ReferenceEquals(a, b);
        }
        public static bool operator !=(NativeObject a, NativeObject b) { return !(a == b); }
        public override bool Equals(object other) { return ReferenceEquals(this, other); }
        public override int GetHashCode() { return base.GetHashCode(); }
    }

    public class MonoBehaviour { public GameObject gameObject = new GameObject(); }
    public class GameObject
    {
        public AudioSource Source = new AudioSource();
        public T AddComponent<T>() where T : class { return Source as T; }
    }

    public static class Time { public static float unscaledTime, timeScale = 1; }
    public class AudioClip : NativeObject { }
    public class AudioSource : NativeObject
    {
        private bool playing;
        private float gain, speed;
        public AudioClip clip;
        public bool loop;
        public void Play() { Check(); if (clip == null) throw new Exception("missing clip"); playing = true; }
        public void Stop() { Check(); playing = false; }
        private void Check() { if (Destroyed) throw new NullReferenceException("native source gone"); }
        public bool isPlaying { get { Check(); return playing; } }
        public float volume { get { Check(); return gain; } set { Check(); gain = value; } }
        public float pitch { get { Check(); return speed; } set { Check(); speed = value; } }
    }
    public static class Debug { public static int Warnings; public static void LogWarning(string msg) { Warnings++; } }
}

public static class GameSettings { public static float UI_VOLUME = 0.5f; }

namespace KSP.IO
{
    public static class IOUtils
    {
        internal static string TestPath;
        public static string GetFilePathFor(Type type, string name) { return TestPath; }
    }

    public class PluginConfiguration
    {
        public static PluginConfiguration CreateForType<T>() { return new PluginConfiguration(); }
        public void load()
        {
            if (File.Exists(IOUtils.TestPath))
                new XmlDocument().Load(IOUtils.TestPath);
        }
        public void save() { File.WriteAllText(IOUtils.TestPath, "<config />"); }
    }
}

class Wave : IProceduralSoundWave
{
    public object Clip { get; set; }
    public int Periods { get; set; }
    public void InitSettings() { }
    public float SampleFunction(float t) { return 0f; }
}

class RegressionTests
{
    private static void Check(bool passed, string test)
    {
        if (!passed) throw new Exception("Failed: " + test);
    }

    private static void Audio()
    {
        var v = new Voice();
        v.Update();
        v.Stop();
        v.ChangeFrequency(100);
        v.Awake();
        var source = v.gameObject.Source;
        Check(!v.BeginProceduralSound(10, 1), "wave is required");
        var wave = new Wave { Clip = new AudioClip(), Periods = 100 };
        v.SetWave(wave);
        v.Update();
        Check(!source.isPlaying, "silent idle voice");
        Check(v.BeginProceduralSound(200, 1), "start");
        v.Update();
        Check(source.isPlaying && source.pitch == 2 && source.volume == 0.5f, "playback");
        Time.timeScale = 0;
        v.Update();
        Check(source.volume == 0, "pause");
        Time.unscaledTime = 2;
        Time.timeScale = 1;
        v.Update();
        Check(source.isPlaying && source.volume == 0.5f && v.noteReleaseStart == 3, "resume");
        Time.unscaledTime = 4;
        v.Update();
        Check(!source.isPlaying, "release");
        v.BeginProceduralSound(200, 1);
        v.Stop();
        v.Update();
        Check(!source.isPlaying, "stop queued note");
        v.BeginProceduralSound(new Wave { Clip = new AudioClip { Destroyed = true }, Periods = 100 }, 100, 1);
        v.Update();
        Check(!source.isPlaying, "destroyed clip");
        v.BeginProceduralSound(wave, 200, 1);
        source.Destroyed = true;
        for (int i = 0; i < 2500000; ++i) v.Update();
        v.Stop();
        v.ChangeFrequency(40);
        Check(!v.BeginProceduralSound(wave, 200, 1), "destroyed source");
        Console.WriteLine("PASS: playback, release, pause, stop, clip, 2,500,000 lost-source callbacks");
    }

    private static void Settings()
    {
        string folder = Path.Combine(Path.GetTempPath(), "kos-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "config.xml");
        KSP.IO.IOUtils.TestPath = path;
        try
        {
            PluginSettings.Load<Voice>();
            Check(!File.Exists(path), "absent settings");
            const string good = "<config><setting>original</setting></config>";
            File.WriteAllText(path, good);
            PluginSettings.Load<Voice>();
            Check(File.ReadAllText(path) == good && Debug.Warnings == 0, "valid settings");
            byte[][] cases = { new byte[523], new byte[0], System.Text.Encoding.UTF8.GetBytes("<config>") };
            foreach (byte[] data in cases)
            {
                File.WriteAllBytes(path, data);
                PluginSettings.Load<Voice>();
                Check(Directory.GetFiles(folder, "*.bak").Any(f => File.ReadAllBytes(f).SequenceEqual(data)), "backup");
                Check(File.ReadAllText(path) == "<config />", "recovery");
                PluginSettings.Load<Voice>();
            }
            Check(Directory.GetFiles(folder, "*.bak").Length == cases.Length && Debug.Warnings == cases.Length, "once per damaged file");
            Console.WriteLine("PASS: missing, valid, 523 NUL bytes, empty, truncated, backup and repeat load");
        }
        finally
        {
            foreach (string f in Directory.GetFiles(folder)) File.Delete(f);
            Directory.Delete(folder);
        }
    }

    public static void Main() { Audio(); Settings(); }
}
