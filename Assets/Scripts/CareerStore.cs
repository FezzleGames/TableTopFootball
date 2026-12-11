using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Keeps the career (Career.cs) between screens and sessions: one save, in
// the player's own save folder, written after every match. Also holds
// what's going on across the scene reload after a career match: the
// match being played, the result to show, and achievements to announce.
public static class CareerStore
{
    const string FileName = "career.json";
    const string AchievementsKey = "TabletopFootball.Achievements";

    // The career, once loaded or started (null: none)
    public static CareerData Data { get; private set; }

    // The career match being played (null in a quick match)
    public static CareerFixture Match;

    // The last result, for the screen after the match
    public static Career.RoundReport LastReport;

    // The last season's review, for the end-of-season screen
    public static Career.SeasonReport LastSeason;

    // Achievements just unlocked, waiting to be shown
    public static readonly Queue<string> Announcements = new Queue<string>();

    static bool listening;

    // Static values survive between plays in the editor, so start fresh
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Data = null;
        Match = null;
        LastReport = null;
        LastSeason = null;
        Announcements.Clear();
        listening = false;
    }

    static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

    // The saved career (loading it the first time), or null if there isn't
    // one. A match left part-way last time is finished by simulation, and
    // its result kept in LastReport.
    public static CareerData Load()
    {
        Listen();

        if (Data != null)
            return Data;

        string path = SavePath;

        if (!File.Exists(path))
            return null;

        try
        {
            Data = JsonUtility.FromJson<CareerData>(File.ReadAllText(path));
        }
        catch (Exception e)
        {
            Debug.LogWarning("Couldn't read the career save: " + e.Message);
            Data = null;
        }

        if (Data == null || string.IsNullOrEmpty(Data.code) || Data.clubs == null || Data.clubs.Count == 0)
        {
            Data = null;
            return null;
        }

        if (Data.inProgress >= 0)
        {
            Career.RoundReport report = Career.FinishInProgress(Data);

            if (report != null)
                LastReport = report;

            Save();
        }

        return Data;
    }

    // Whether there's a career to carry on (or one that's over to see)
    public static bool HasCareer => Load() != null;

    // A new career takes the place of any old one
    public static void Begin(CareerData data)
    {
        Listen();

        Data = data;
        Match = null;
        LastReport = null;
        LastSeason = null;

        Save();
    }

    // Written to a new file first, then swapped in, so a crash part-way
    // never leaves half a save
    public static void Save()
    {
        if (Data == null)
            return;

        string path = SavePath;
        string temp = path + ".new";

        try
        {
            File.WriteAllText(temp, JsonUtility.ToJson(Data));

            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Couldn't save the career: " + e.Message);

            try
            {
                File.Copy(temp, path, true);
                File.Delete(temp);
            }
            catch (Exception)
            {
                // Nothing more to try: the last good save stays
            }
        }
    }

    // Keeps the score of the match being played, so if the game closes
    // part-way only the rest of it is simulated
    public static void SnapshotMatch(int homeGoals, int awayGoals, float shareLeft)
    {
        if (Data == null || Match == null || Data.inProgress != Match.id)
            return;

        Data.inProgressHome = homeGoals;
        Data.inProgressAway = awayGoals;
        Data.inProgressLeft = Mathf.Clamp01(shareLeft);

        Save();
    }

    // ---------------- Achievements ----------------

    // Unlocked in any career, for good (as Steam keeps them)
    public static bool Unlocked(string id)
    {
        return Array.IndexOf(UnlockedList(), id) >= 0;
    }

    public static string[] UnlockedList()
    {
        string saved = PlayerPrefs.GetString(AchievementsKey, "");

        return saved.Length == 0 ? new string[0] : saved.Split(',');
    }

    static void Listen()
    {
        if (listening)
            return;

        listening = true;
        Career.AchievementUnlocked += OnUnlocked;
    }

    static void OnUnlocked(string id)
    {
        if (Unlocked(id))
            return;

        string saved = PlayerPrefs.GetString(AchievementsKey, "");
        PlayerPrefs.SetString(AchievementsKey, saved.Length == 0 ? id : saved + "," + id);
        PlayerPrefs.Save();

        Announcements.Enqueue(Career.AchievementName(id));

        // Once the game is on Steamworks, pass it on here:
        //   SteamUserStats.SetAchievement(id); SteamUserStats.StoreStats();
        // (the ids are the first column of Career.Achievements)
    }
}
