using System.Collections.Generic;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using UnityEngine;

/// <summary>
/// Firebase Analytics cho Mysteryverse: Curious Cases.
/// Tự khởi tạo khi game chạy, không cần kéo vào scene.
/// Gọi ví dụ: GameAnalytics.LevelStart(3);
/// Event gọi trước khi Firebase sẵn sàng sẽ được xếp hàng rồi gửi sau.
/// </summary>
public static class GameAnalytics
{
    static bool _ready;
    static readonly List<System.Action> _pending = new List<System.Action>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.Result != DependencyStatus.Available)
            {
                Debug.LogWarning("[GameAnalytics] Firebase chưa dùng được: " + task.Result);
                return;
            }
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
            _ready = true;
            foreach (var a in _pending) a();
            _pending.Clear();
            Debug.Log("[GameAnalytics] Firebase Analytics sẵn sàng");
        });
    }

    static void Log(string name, params Parameter[] ps)
    {
        System.Action send = () => FirebaseAnalytics.LogEvent(name, ps);
        if (_ready) send(); else _pending.Add(send);
#if UNITY_EDITOR
        Debug.Log("[GameAnalytics] " + name);
#endif
    }

    static void SetProp(string name, string value)
    {
        System.Action send = () => FirebaseAnalytics.SetUserProperty(name, value);
        if (_ready) send(); else _pending.Add(send);
    }

    // ---------- Level (levelId dạng "level_1") ----------
    public static void LevelStart(string levelId)
    {
        Log("level_start", new Parameter("level_id", levelId));
    }

    public static void LevelComplete(string levelId, float timeSec, int boostersUsed, int continues)
    {
        Log("level_complete",
            new Parameter("level_id", levelId),
            new Parameter("time_sec", (long)timeSec),
            new Parameter("boosters_used", boostersUsed),
            new Parameter("continues", continues));
        SetProp("last_cleared_level", levelId);
    }

    /// <summary>Hết giờ (thua).</summary>
    public static void LevelFail(string levelId, float timeSec, int sceneIndex, int stepsDone, int stepsTotal)
    {
        Log("level_fail",
            new Parameter("level_id", levelId),
            new Parameter("time_sec", (long)timeSec),
            new Parameter("scene_index", sceneIndex),
            new Parameter("steps_done", stepsDone),
            new Parameter("steps_total", stepsTotal));
    }

    /// <summary>Chơi tiếp sau khi thua. via = "gem" / "ad" / "booster".</summary>
    public static void LevelContinue(string levelId, string via)
    {
        Log("level_continue", new Parameter("level_id", levelId), new Parameter("via", via));
    }

    /// <summary>Thoát giữa chừng (về Home / chơi lại khi chưa thắng hay thua).</summary>
    public static void LevelQuit(string levelId, float timeSec, int sceneIndex)
    {
        Log("level_quit",
            new Parameter("level_id", levelId),
            new Parameter("time_sec", (long)timeSec),
            new Parameter("scene_index", sceneIndex));
    }

    /// <summary>Qua màn bằng kim cương.</summary>
    public static void LevelSkip(string levelId)
    {
        Log("level_skip", new Parameter("level_id", levelId));
        SetProp("last_cleared_level", levelId);
    }

    /// <summary>type = "time" / "step" / "hint".</summary>
    public static void BoosterUsed(string levelId, string boosterType)
    {
        Log("booster_used", new Parameter("level_id", levelId), new Parameter("type", boosterType));
    }

    // ---------- Kinh tế (vàng = "gold", kim cương = "gem") ----------
    public static void EarnCurrency(string currency, long amount, string source)
    {
        if (amount <= 0) return;
        Log(FirebaseAnalytics.EventEarnVirtualCurrency,
            new Parameter(FirebaseAnalytics.ParameterVirtualCurrencyName, currency),
            new Parameter(FirebaseAnalytics.ParameterValue, amount),
            new Parameter("source", source));
    }

    public static void SpendCurrency(string currency, long amount, string itemName)
    {
        if (amount <= 0) return;
        Log(FirebaseAnalytics.EventSpendVirtualCurrency,
            new Parameter(FirebaseAnalytics.ParameterVirtualCurrencyName, currency),
            new Parameter(FirebaseAnalytics.ParameterValue, amount),
            new Parameter(FirebaseAnalytics.ParameterItemName, itemName));
    }

    // ---------- Quảng cáo thưởng (gọi tự động trong RewardedAd.Show) ----------
    public static void AdRewardStart(string placement) { Log("ad_reward_start", new Parameter("placement", placement)); }
    public static void AdRewardComplete(string placement)
    {
        Log("ad_reward_complete", new Parameter("placement", placement));
        SetProp("has_watched_ad", "true");
    }
    public static void AdRewardFailed(string placement) { Log("ad_reward_failed", new Parameter("placement", placement)); }

    // ---------- Sưu tầm ----------
    public static void StampEarned(string levelId) { Log("stamp_earned", new Parameter("stamp_id", levelId)); }
    public static void CharacterUnlock(string characterId) { Log("character_unlock", new Parameter("character_id", characterId)); }
    public static void PetUnlock(string petId) { Log("pet_unlock", new Parameter("pet_id", petId)); }
}
