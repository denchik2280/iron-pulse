using System.Collections.Generic;
using UnityEngine;

namespace IronPulse
{
    /// <summary>Licensed firearm recordings and foley. Complete source/edit credits live beside the clips.</summary>
    public static class IPAudio
    {
        public const string LibraryResourcePath = "Audio/IronPulse/Revision6";
        const string Root = LibraryResourcePath + "/";
        const int MaxVoices = 48;
        static readonly Dictionary<string, AudioClip[]> banks = new Dictionary<string, AudioClip[]>();
        static readonly Dictionary<string, int> previous = new Dictionary<string, int>();
        static readonly HashSet<string> missing = new HashSet<string>();
        static readonly List<AudioSource> voices = new List<AudioSource>();
        static readonly List<string> lastCueBanks = new List<string>();
        static readonly string[] bankNames = {
            "pistol", "rifle", "shotgun", "shotgun_tail", "mechanism_open", "mechanism_shell", "mechanism_close",
            "metal", "plate", "punch", "body", "wet", "break", "steps", "steps_city",
            "jump_takeoff", "jump_air", "dash_air", "jump_land", "cloth_move",
            "swish", "blade_draw", "blade_swing", "bell", "ambience_wind", "ambience_fire"
        };
        static GameObject environmentRoot;
        static bool cityEnvironment;

        public static int PlayCount { get; private set; }
        public static string LastCue { get; private set; }
        public static string[] LastCueBanks => lastCueBanks.ToArray();
        public static int MissingBankCount => missing.Count;
        public static int LoadedClipCount
        {
            get { int count = 0; foreach (var bank in banks.Values) count += bank.Length; return count; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            banks.Clear(); previous.Clear(); missing.Clear(); voices.Clear(); lastCueBanks.Clear();
            PlayCount = 0; LastCue = null; environmentRoot = null; cityEnvironment = false;
        }

        public static void Warmup()
        {
            foreach (string name in bankNames) Bank(name);
        }

        /// <summary>Scene-local field-recording bed. No music, persistent objects, or synthesized tones.</summary>
        public static void SetEnvironment(bool city)
        {
            cityEnvironment = city;
            if (environmentRoot) Object.Destroy(environmentRoot);
            environmentRoot = null;
            if (!city || !Application.isPlaying) return;
            environmentRoot = new GameObject("Environment ambience");
            EnvironmentLoop("ambience_wind", .065f);
            EnvironmentLoop("ambience_fire", .035f);
        }

        public static bool IsEnvironmentSource(AudioSource source)
        {
            return source && source.transform.root.name == "Environment ambience";
        }

        static void EnvironmentLoop(string bankName, float volume)
        {
            var clips = Bank(bankName);
            if (clips.Length == 0) return;
            var obj = new GameObject("Environment ambience // " + bankName);
            obj.transform.SetParent(environmentRoot.transform, false);
            var source = obj.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clips[0]; source.loop = true;
            source.volume = volume; source.spatialBlend = 0f;
            source.pitch = 1f; source.priority = 220;
            source.dopplerLevel = 0f; source.reverbZoneMix = 0f;
            source.Play();
        }

        static AudioClip[] Bank(string name)
        {
            if (banks.TryGetValue(name, out var loaded)) return loaded;
            loaded = Resources.LoadAll<AudioClip>(Root + name);
            banks[name] = loaded;
            if (loaded.Length == 0 && missing.Add(name))
                Debug.LogWarning("IRON PULSE: recorded audio bank missing: " + Root + name);
            return loaded;
        }

        public static void Play(string cue, Vector3 position, float volume = 1f)
        {
            if (string.IsNullOrEmpty(cue) || volume <= 0f || !Application.isPlaying) return;
            PlayCount++; LastCue = cue; lastCueBanks.Clear();
            float gain = Mathf.Clamp01(volume) * .76f;
            switch (cue)
            {
                case "shotgun":
                    Voice("shotgun", position, gain, .985f, 1.015f, true, 20);
                    Voice("shotgun_tail", position, gain * .22f, .99f, 1.01f, true, 48, .055f);
                    Voice("mechanism_close", position, gain * .10f, .99f, 1.02f, true, 55, .073f);
                    break;
                case "pistol_fire":
                    Voice("pistol", position, gain * .91f, .99f, 1.02f, true, 22); break;
                case "rifle_fire":
                    Voice("rifle", position, gain * .84f, .99f, 1.02f, true, 24); break;
                case "reload": case "weapon_switch":
                    Voice("mechanism_open", position, gain * .55f, .99f, 1.03f, true, 70); break;
                case "reload_open":
                    Voice("mechanism_open", position, gain * .86f, .99f, 1.025f, true, 38); break;
                case "reload_shells":
                    Voice("mechanism_shell", position, gain * .83f, .99f, 1.025f, true, 38); break;
                case "reload_close":
                    Voice("mechanism_close", position, gain * .9f, .99f, 1.02f, true, 38); break;
                case "katana_draw":
                    Voice("blade_draw", position, gain * .86f, .98f, 1.02f, true, 38); break;
                case "katana_swing": case "ultimate_swing":
                    Voice("blade_swing", position, gain * .93f, .96f, 1.04f, true, 32);
                    Voice("swish", position, gain * .19f, .96f, 1.04f, true, 48); break;
                case "melee_swing":
                    Voice("cloth_move", position, gain * .74f, .97f, 1.025f, true, 38); break;
                case "melee_hit": case "punchImpact":
                    Voice("punch", position, gain, .93f, 1.02f, false, 32);
                    Voice("metal", position, gain * .31f, .95f, 1.04f, false, 45, .012f); break;
                case "execute_start": case "execute_grab":
                    Voice("body", position, gain * .69f, .96f, 1.025f, true, 42);
                    Voice("metal", position, gain * .24f, .94f, 1.02f, false, 50); break;
                case "execute": case "execute_hit":
                    Voice("punch", position, gain * .83f, .91f, 1.01f, false, 24);
                    Voice("plate", position, gain * .42f, .93f, 1.02f, false, 38);
                    Voice("wet", position, gain * .55f, .92f, 1.02f, false, 36, .016f); break;
                case "execute_rip": case "metalTear":
                    Voice("break", position, gain * .86f, .91f, 1.01f, false, 26);
                    Voice("plate", position, gain * .54f, .91f, 1.015f, false, 40, .023f);
                    Voice("wet", position, gain * .72f, .91f, 1.02f, false, 34, .04f); break;
                case "enemyWindup":
                    Voice("mechanism_open", position, gain * .7f, .94f, 1.02f, false, 65); break;
                case "enemyShot":
                    Voice("rifle", position, gain * .66f, .97f, 1.025f, false, 46); break;
                case "enemyHit": case "boltImpact":
                    Voice("metal", position, gain * .82f, .96f, 1.04f, false, 55);
                    Voice("punch", position, gain * .25f, .96f, 1.025f, false, 65); break;
                case "enemyDeath":
                    Voice("plate", position, gain * .72f, .94f, 1.025f, false, 52);
                    Voice("wet", position, gain * .34f, .94f, 1.025f, false, 60); break;
                case "damage":
                    Voice("punch", position, gain * .67f, .96f, 1.02f, true, 36); break;
                case "land":
                    Voice("jump_land", position, gain * .88f, .95f, 1.025f, true, 58); break;
                case "footstep":
                    Voice(cityEnvironment ? "steps_city" : "steps", position, gain * .64f, .97f, 1.04f, true, 72); break;
                case "jump":
                    Voice("jump_takeoff", position, gain * .76f, .98f, 1.035f, true, 62); break;
                case "doublejump":
                    Voice("jump_air", position, gain * .72f, .94f, 1.015f, true, 52); break;
                case "dash":
                    Voice("dash_air", position, gain * .94f, .97f, 1.035f, true, 42); break;
                case "stagger":
                    Voice("metal", position, gain * .5f, .91f, .98f, false, 45);
                    Voice("mechanism_close", position, gain * .3f, .94f, 1.01f, false, 52); break;
                case "ultimate_ready":
                    Voice("blade_draw", position, gain * .63f, .94f, 1f, true, 25);
                    Voice("bell", position, gain * .3f, .96f, 1.02f, true, 45, .065f); break;
                case "ultimate_start":
                    Voice("blade_draw", position, gain * .92f, .96f, 1.02f, true, 24);
                    Voice("swish", position, gain * .46f, .95f, 1.02f, true, 40); break;
                case "wave":
                    Voice("mechanism_close", position, gain * .38f, .95f, 1.02f, true, 65); break;
                default:
                    Voice("body", position, gain * .45f, .98f, 1.025f, false, 72); break;
            }
        }

        static void Voice(string bankName, Vector3 position, float gain, float pitchMin, float pitchMax,
            bool playerLocal, int priority, float delay = 0f)
        {
            var clips = Bank(bankName);
            if (clips.Length == 0) return;
            int index = Random.Range(0, clips.Length);
            if (clips.Length > 1 && previous.TryGetValue(bankName, out int last) && index == last)
                index = (index + 1 + Random.Range(0, clips.Length - 1)) % clips.Length;
            previous[bankName] = index;
            for (int i = voices.Count - 1; i >= 0; --i)
                if (!voices[i] || !voices[i].isPlaying && voices[i].time > .01f) voices.RemoveAt(i);
            if (voices.Count >= MaxVoices)
            {
                int oldest = -1;
                for (int i = 0; i < voices.Count; i++)
                    if (voices[i] && voices[i].priority >= priority) { oldest = i; break; }
                if (oldest < 0) return;
                if (voices[oldest]) Object.Destroy(voices[oldest].gameObject);
                voices.RemoveAt(oldest);
            }
            var obj = new GameObject("Recorded SFX // " + bankName);
            obj.transform.position = position;
            var source = obj.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clips[index];
            source.volume = gain;
            source.pitch = Random.Range(pitchMin, pitchMax);
            source.spatialBlend = playerLocal ? 0f : 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 3.5f; source.maxDistance = 48f;
            source.spread = playerLocal ? 0f : 35f;
            source.priority = priority;
            source.reverbZoneMix = playerLocal ? .08f : .2f;
            voices.Add(source);
            if (delay > 0f) source.PlayDelayed(delay); else source.Play();
            lastCueBanks.Add(bankName);
            Object.Destroy(obj, source.clip.length / Mathf.Max(.1f, source.pitch) + delay + .15f);
        }
    }
}
