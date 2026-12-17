using UnityEngine;

public static class PlayerProfile
{
    const string Key = "SlimeDodge.Profile";
    public static bool Chosen => PlayerPrefs.HasKey(Key);
    public static string Name => PlayerPrefs.GetString(Key, "");
    public static bool Guest => string.IsNullOrEmpty(Name);
    static string BestKey => Guest ? Key + ".guest" : Key + ".best." + Name.ToUpperInvariant();
    public static int Best => PlayerPrefs.GetInt(BestKey, 0);

    public static void Select(string name)
    {
        PlayerPrefs.SetString(Key, name.Trim());
        PlayerPrefs.Save();
    }

    public static void Record(int score)
    {
        if (score <= Best) return;
        PlayerPrefs.SetInt(BestKey, score);
        PlayerPrefs.Save();
    }
}
