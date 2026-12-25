using System;
using UnityEngine;

namespace EchoRunner
{
    public enum AchievementId { FirstEcho, Ghost, PhotographicMemory, MasterOfDistraction, Collector, IntoTheAbyss }

    [Serializable] public class SettingsData { public float music = .8f, sfx = 1f; public bool vibration = true, reducedEffects, leftHanded; }

    [Serializable]
    public class SaveData
    {
        public int version = 1; public int[] stars = Array.Empty<int>(); public float[] bestTimes = Array.Empty<float>();
        public int xp, shards, abyssBest, achievements; public SettingsData settings = new();
    }

    /// <summary>Guardado local: estrellas, experiencia, logros y ajustes.</summary>
    public static class ProgressService
    {
        const string DefaultKey = "EchoRunner.Save"; static string Key = DefaultKey;
        /// <summary>Las pruebas automáticas usan una partida aparte para no tocar el progreso real.</summary>
        public static void UseSlot(string suffix) { Key = DefaultKey + suffix; data = null; }
        static SaveData data;

        public static readonly (string title, string text)[] AchievementTexts =
        {
            ("Primer eco", "Completa tu primer laberinto"), ("Fantasma", "Completa un nivel con enemigos sin que te detecten"), ("Memoria fotográfica", "Completa un nivel usando un pulso como máximo"),
            ("Maestro del engaño", "Atrae a un enemigo con un señuelo"), ("Coleccionista", "Reúne 25 fragmentos de eco"), ("Hacia el Abismo", "Alcanza la profundidad 5 del Abismo")
        };
        static readonly (string name, int xp)[] Ranks = { ("Susurro", 0), ("Murmullo", 400), ("Eco", 1000), ("Resonancia", 2000), ("Onda de choque", 3500), ("Leyenda sónica", 5500) };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { data = null; Key = DefaultKey; }

        public static SaveData Data
        {
            get
            {
                if (data != null) return data;
                try { data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key, "")); } catch { data = null; }
                data ??= new SaveData(); data.settings ??= new SettingsData();
                return data;
            }
        }

        public static SettingsData Settings => Data.settings;
        public static void Save() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data)); PlayerPrefs.Save(); }
        public static void ResetAll() { var s = Settings; data = new SaveData { settings = s }; Save(); }

        public static int Stars(int level) => level < Data.stars.Length ? Data.stars[level] : 0;
        public static float BestTime(int level) => level < Data.bestTimes.Length ? Data.bestTimes[level] : 0f;
        public static bool IsUnlocked(int level) => level == 0 || Stars(level - 1) > 0;
        public static int TotalStars { get { int n = 0; foreach (int s in Data.stars) n += s; return n; } }
        public static int NextLevel(int count) { for (int i = 0; i < count; i++) if (Stars(i) == 0) return i; return count - 1; }

        public static void RecordLevel(int level, int stars, float time)
        {
            if (Data.stars.Length <= level) { Array.Resize(ref Data.stars, level + 1); Array.Resize(ref Data.bestTimes, level + 1); }
            Data.stars[level] = Mathf.Max(Data.stars[level], stars); Data.bestTimes[level] = Data.bestTimes[level] <= 0f ? time : Mathf.Min(Data.bestTimes[level], time); Save();
        }

        public static void AddXp(int amount)
        {
            string before = Rank(Data.xp).name; Data.xp += amount; string after = Rank(Data.xp).name; Save();
            if (before != after) GameEvents.Toast?.Invoke("¡Nuevo rango!", after);
        }

        /// <summary>Rango actual, avance (0..1) hacia el siguiente y experiencia que falta.</summary>
        public static (string name, float progress, int missing) Rank(int xp)
        {
            int i = 0; while (i + 1 < Ranks.Length && xp >= Ranks[i + 1].xp) i++;
            if (i + 1 == Ranks.Length) return (Ranks[i].name, 1f, 0);
            return (Ranks[i].name, Mathf.InverseLerp(Ranks[i].xp, Ranks[i + 1].xp, xp), Ranks[i + 1].xp - xp);
        }

        public static bool Has(AchievementId id) => (Data.achievements >> (int)id & 1) != 0;

        public static void Unlock(AchievementId id)
        {
            if (Has(id)) return;
            Data.achievements |= 1 << (int)id; Data.xp += 150; Save();
            GameEvents.Toast?.Invoke("Logro: " + AchievementTexts[(int)id].title, AchievementTexts[(int)id].text);
        }
    }
}
