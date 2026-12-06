// Saves how far the child got in each level (and what they made), so a level can be left
// and resumed, and an earlier step shows its finished result when the child goes back to it.
using System.Collections.Generic;
using UnityEngine;

namespace GardenOfLaws
{
    public static class Progress
    {
        const string P = "GardenOfLaws.progress.";
        const string KeysKey = P + "keys";

        /// <summary>Furthest step reached in a level (1 when the level was never played).</summary>
        public static int Furthest(int level) => PlayerPrefs.GetInt(P + level + ".furthest", 1);

        public static void Reach(int level, int step)
        {
            if (step <= Furthest(level)) return;
            SetInt(level, "furthest", step);
        }

        public static string Get(int level, string key, string fallback = "") =>
            PlayerPrefs.GetString(P + level + "." + key, fallback);

        public static int GetInt(int level, string key, int fallback = 0) =>
            PlayerPrefs.GetInt(P + level + "." + key, fallback);

        public static void Set(int level, string key, string value)
        {
            Remember(P + level + "." + key);
            PlayerPrefs.SetString(P + level + "." + key, value ?? "");
            PlayerPrefs.Save();
        }

        public static void SetInt(int level, string key, int value)
        {
            Remember(P + level + "." + key);
            PlayerPrefs.SetInt(P + level + "." + key, value);
            PlayerPrefs.Save();
        }

        static void Remember(string full)
        {
            var keys = new List<string>(PlayerPrefs.GetString(KeysKey, "").Split('|'));
            if (keys.Contains(full)) return;
            keys.Add(full);
            PlayerPrefs.SetString(KeysKey, string.Join("|", keys));
        }

        public static void ResetAll()
        {
            foreach (var k in PlayerPrefs.GetString(KeysKey, "").Split('|'))
                if (k.Length > 0) PlayerPrefs.DeleteKey(k);
            for (int l = 1; l <= 3; l++) PlayerPrefs.DeleteKey(P + l + ".furthest");
            PlayerPrefs.DeleteKey(KeysKey);
            PlayerPrefs.Save();
        }
    }
}
