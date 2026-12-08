using System;
using UnityEngine;

/// <summary>
/// Chỗ gắn quảng cáo có thưởng. Khi có SDK quảng cáo, gán RewardedAd.Provider
/// = (done) => { hiện QC; xem xong gọi done(true), bỏ ngang gọi done(false) }.
/// Chưa gắn SDK: trong Editor coi như xem xong (để test), bản build thì báo không có QC.
/// </summary>
public static class RewardedAd
{
    public static Action<Action<bool>> Provider;

    public static bool IsAvailable => Provider != null || Application.isEditor;

    /// <summary>Hiện QC kèm tên vị trí để thống kê (vd "lose_continue").</summary>
    public static void Show(string placement, Action<bool> done)
    {
        GameAnalytics.AdRewardStart(placement);
        Show(ok =>
        {
            if (ok) GameAnalytics.AdRewardComplete(placement); else GameAnalytics.AdRewardFailed(placement);
            done?.Invoke(ok);
        });
    }

    public static void Show(Action<bool> done)
    {
        // xem hết QC thì tính cho nhiệm vụ hằng ngày "Watch 2 videos"
        var inner = done;
        done = ok => { if (ok) DailyTaskPopup.AddProgress(DailyTaskPopup.WatchAds); inner?.Invoke(ok); };
        if (Provider != null) { Provider(done); return; }
        if (Application.isEditor)
        {
            Debug.Log("[RewardedAd] Chưa gắn SDK quảng cáo – Editor coi như đã xem xong.");
            done?.Invoke(true);
            return;
        }
        done?.Invoke(false);
    }
}
