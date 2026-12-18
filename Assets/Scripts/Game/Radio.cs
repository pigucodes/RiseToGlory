using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RiseToGlory.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace RiseToGlory.Game
{
    /// <summary>
    /// The in-game radio: plays your own songs (.ogg, .mp3, .wav) from a Radio folder, shuffled.
    /// Folders: Assets/StreamingAssets/Radio in the project, and Radio in the game's save folder.
    /// No songs ship with the game.
    /// </summary>
    public class Radio : MonoBehaviour
    {
        static Radio instance;
        const float RescanSeconds = 4f;   // pick up songs added or removed while the game runs

        AudioSource source;
        readonly List<string> songs = new List<string>();
        int index = -1;
        bool paused;
        bool loading;
        bool ducked;
        bool started;   // the current clip has been heard playing; only then does "not playing" mean "finished"
        string nowPlaying = "";
        readonly System.Random rnd = new System.Random();
        readonly HashSet<string> failed = new HashSet<string>();   // songs Unity couldn't load
        string folderSignature = "";
        float nextRescan;

        public static bool HasSongs => instance != null && instance.songs.Count > 0;
        public static int SongCount => instance == null ? 0 : instance.songs.Count;
        public static IEnumerable<string> FailedTitles => instance == null ? Enumerable.Empty<string>() : instance.failed.Select(RadioFiles.Title);
        public static bool Paused => instance == null || instance.paused;
        public static string NowPlaying => instance == null ? "" : instance.loading ? "Tuning in..." : instance.nowPlaying;

        public static string ProjectFolder => Path.Combine(Application.streamingAssetsPath, "Radio");
        public static string SaveFolder => Path.Combine(Application.persistentDataPath, "Radio");

        public static void Create(GameObject host)
        {
            if (instance != null) return;
            instance = host.AddComponent<Radio>();
            instance.source = host.AddComponent<AudioSource>();
            instance.source.playOnAwake = false;
            instance.source.loop = false;
            instance.source.spatialBlend = 0f;
            instance.Scan();
            ApplyVolume();
            if (instance.songs.Count > 0) instance.Next();
            else instance.paused = true;
        }

        /// <summary>Look for songs again (e.g. after adding files).</summary>
        public static void Rescan()
        {
            if (instance == null) return;
            bool wasEmpty = instance.songs.Count == 0;
            instance.Scan();
            if (wasEmpty && instance.songs.Count > 0) { instance.paused = false; instance.Next(); }
        }

        void Scan()
        {
            songs.Clear();
            failed.Clear();
            songs.AddRange(FindSongs(out folderSignature));
            // Shuffle once; Next() walks the shuffled list and reshuffles at the end.
            Shuffle();
            index = -1;
        }

        static List<string> FindSongs(out string signature)
        {
            var found = new List<string>();
            var sig = new System.Text.StringBuilder();
            foreach (var folder in new[] { ProjectFolder, SaveFolder })
            {
                try
                {
                    if (!Directory.Exists(folder))
                    {
                        if (folder == SaveFolder) Directory.CreateDirectory(folder);
                        continue;
                    }
                    foreach (var f in Directory.GetFiles(folder).Where(RadioFiles.IsSong).OrderBy(f => f))
                    {
                        found.Add(f);
                        sig.Append(f).Append('|').Append(new FileInfo(f).Length).Append(';');
                    }
                }
                catch (Exception e) { Debug.LogWarning($"Radio: could not read {folder}: {e.Message}"); }
            }
            signature = sig.ToString();
            return RadioFiles.Unique(found).ToList();
        }

        /// <summary>Songs added or removed while the game runs: add the new ones later in the queue, drop the gone ones,
        /// and keep the current song playing.</summary>
        void RescanIfChanged()
        {
            var found = FindSongs(out var sig);
            if (sig == folderSignature) return;
            folderSignature = sig;
            var current = index >= 0 && index < songs.Count ? songs[index] : null;
            songs.RemoveAll(f => !found.Contains(f));
            failed.RemoveWhere(f => !found.Contains(f));
            foreach (var f in found.Where(f => !songs.Contains(f)))
                songs.Insert(rnd.Next(songs.Count + 1), f);
            index = current != null ? songs.IndexOf(current) : -1;
            if (songs.Count > 0 && source.clip == null && !loading) { paused = false; Next(); }
        }

        void Shuffle()
        {
            for (int i = songs.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                (songs[i], songs[j]) = (songs[j], songs[i]);
            }
        }

        public static void Toggle()
        {
            if (instance == null || instance.songs.Count == 0) return;
            instance.paused = !instance.paused;
            if (instance.paused) instance.source.Pause();
            else if (instance.source.clip != null) instance.source.UnPause();
            else instance.Next();
        }

        public static void Skip()
        {
            if (instance == null || instance.songs.Count == 0) return;
            instance.paused = false;
            instance.Next();
        }

        /// <summary>Quieter during the match ticker.</summary>
        public static void Duck(bool on)
        {
            if (instance == null || instance.ducked == on) return;
            instance.ducked = on;
            ApplyVolume();
        }

        public static void ApplyVolume()
        {
            if (instance == null) return;
            instance.source.volume = Prefs.Current.Volume(SoundCategory.Radio, false) * (instance.ducked ? 0.3f : 1f);
        }

        void Next()
        {
            if (songs.Count == 0 || loading) return;
            if (failed.Count >= songs.Count) { paused = true; nowPlaying = "Couldn't play these files"; return; }
            do
            {
                index++;
                if (index >= songs.Count) { Shuffle(); index = 0; }
            } while (failed.Contains(songs[index]));
            StartCoroutine(Load(songs[index], 0));
        }

        /// <summary>Unity can't load files whose names need URL escaping, so those play from a plainly named copy
        /// in the cache folder (made once per file version).</summary>
        static string LoadablePath(string path)
        {
            if (!RadioFiles.NeedsSafeCopy(path)) return path;
            var info = new FileInfo(path);
            var copy = Path.Combine(Application.temporaryCachePath, RadioFiles.SafeName(path, info.Length, info.LastWriteTimeUtc.Ticks));
            if (!File.Exists(copy)) File.Copy(path, copy, true);
            return copy;
        }

        IEnumerator Load(string path, int failures)
        {
            loading = true;
            var type = AudioTypeOf(path);
            string loadable;
            try { loadable = LoadablePath(path); }
            catch (Exception e) { Debug.LogWarning($"Radio: could not prepare {Path.GetFileName(path)}: {e.Message}"); loadable = path; }
            using (var req = UnityWebRequestMultimedia.GetAudioClip(new Uri(loadable).AbsoluteUri, type))
            {
                var handler = (DownloadHandlerAudioClip)req.downloadHandler;
                handler.streamAudio = false;   // local files: load whole, so the clip doesn't depend on the disposed request
                handler.compressed = true;     // keep songs compressed in memory
                yield return req.SendWebRequest();
                loading = false;
                AudioClip clip = null;
                if (req.result == UnityWebRequest.Result.Success)
                {
                    try { clip = DownloadHandlerAudioClip.GetContent(req); } catch { clip = null; }
                }
                if (clip == null)
                {
                    Debug.LogWarning($"Radio: could not play {Path.GetFileName(path)} ({req.error}).");
                    failed.Add(path);   // never retried until the file changes
                    Next();             // stops with a message once every song has failed
                    yield break;
                }
                var old = source.clip;
                source.clip = clip;
                started = false;
                nowPlaying = RadioFiles.Title(path);
                if (!paused) source.Play();
                if (old != null) Destroy(old);
            }
        }

        static AudioType AudioTypeOf(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".mp3": return AudioType.MPEG;
                case ".wav": return AudioType.WAV;
                default: return AudioType.OGGVORBIS;
            }
        }

        void Update()
        {
            if (Time.unscaledTime >= nextRescan)
            {
                nextRescan = Time.unscaledTime + RescanSeconds;
                RescanIfChanged();
            }
            // Song finished: next one.
            if (source.isPlaying) { started = true; return; }
            if (started && !paused && !loading && source.clip != null && Application.isFocused)
            {
                started = false;
                Next();
            }
        }
    }
}
