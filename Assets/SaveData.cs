using UnityEngine;
using System;
#if UNITY_EDITOR
using UnityEditor;
#endif

public static class SaveData
{
    private const string KEY_MANA = "Mana";
    private const string KEY_LAST_RECOVERY = "LastRecoveryTicks";
    private const string KEY_LAST_AFFECTION_DECAY = "LastAffectionDecayTicks";
    private const string KEY_CAPTAIN_UNLOCKED = "CaptainUnlocked";
    private const string KEY_BGM_ENABLED = "BgmEnabled";
    private const string KEY_BGM_VOLUME = "BgmVolume";
    private const string KEY_SE_ENABLED = "SeEnabled";
    private const string KEY_SE_VOLUME = "SeVolume";
    private const string KEY_SELECTED_CHARACTER = "SelectedCharacter";

    public static int GetAffection(CharacterType type)
    {
        return PlayerPrefs.GetInt($"Affection_{(int)type}", 0);
    }

    public static void SetAffection(CharacterType type, int value)
    {
        PlayerPrefs.SetInt($"Affection_{(int)type}", Mathf.Clamp(value, 0, 100));
    }

    public static int GetCollectionCount(CharacterType type)
    {
        return PlayerPrefs.GetInt($"Collection_{(int)type}", 0);
    }

    public static void SetCollectionCount(CharacterType type, int value)
    {
        PlayerPrefs.SetInt($"Collection_{(int)type}", value);
    }

    public static int Mana
    {
        get => PlayerPrefs.GetInt(KEY_MANA, 10);
        set => PlayerPrefs.SetInt(KEY_MANA, Mathf.Clamp(value, 0, 10));
    }

    // マナ最終回復時間
    public static DateTime LastRecoveryTime
    {
        get
        {
            string str = PlayerPrefs.GetString(KEY_LAST_RECOVERY, "");
            if (long.TryParse(str, out long ticks))
                return new DateTime(ticks);
            
            // 未保存の場合は、現在の時間をセーブしてそれを基準にする
            DateTime now = DateTime.Now;
            LastRecoveryTime = now;
            return now;
        }
        set => PlayerPrefs.SetString(KEY_LAST_RECOVERY, value.Ticks.ToString());
    }

    // 好感度最終低下計算時間
    public static DateTime LastAffectionDecayTime
    {
        get
        {
            string str = PlayerPrefs.GetString(KEY_LAST_AFFECTION_DECAY, "");
            if (long.TryParse(str, out long ticks))
                return new DateTime(ticks);
            
            // 未保存の場合は、現在の時間をセーブしてそれを基準にする
            DateTime now = DateTime.Now;
            LastAffectionDecayTime = now;
            return now;
        }
        set => PlayerPrefs.SetString(KEY_LAST_AFFECTION_DECAY, value.Ticks.ToString());
    }

    // 時間経過による好感度低下処理
    public static bool ApplyAffectionDecay()
    {
        DateTime last = LastAffectionDecayTime;
        TimeSpan elapsed = DateTime.Now - last;

        // 2時間（7200秒）経過した回数を計算
        int decayCount = (int)(elapsed.TotalHours / 2.0);

        if (decayCount > 0)
        {
            for (int i = 0; i < 5; i++)
            {
                CharacterType type = (CharacterType)i;

                // 8枚コンプリート済みのキャラは好感度が下がらない
                if (GetCollectionCount(type) >= 8) continue;

                int current = GetAffection(type);
                int newAffection = Mathf.Max(0, current - decayCount); // 0未満にはならない
                SetAffection(type, newAffection);
            }

            // 経過した時間分だけ記録日時を進める
            LastAffectionDecayTime = last.AddHours(decayCount * 2);
            Save();
            return true; // 変化があった場合trueを返す
        }
        return false;
    }

    // キャプテンの解放条件を満たしたかをチェック
    public static bool CheckAndUnlockCaptain()
    {
        if (IsCaptainUnlocked) return false; // 既に解放済みなら何もしない

        for (int i = 0; i < 4; i++)
        {
            if (GetCollectionCount((CharacterType)i) < 8)
            {
                return false; // 1人でも8枚未満なら解放しない
            }
        }

        IsCaptainUnlocked = true; // キャプテン解放！
        Save();
        return true; // 今回初めて解放された
    }    

    // 既にキャプテンが解放されているかをチェック
    public static bool IsCaptainUnlocked
    {
        get => PlayerPrefs.GetInt(KEY_CAPTAIN_UNLOCKED, 0) == 1;
        set => PlayerPrefs.SetInt(KEY_CAPTAIN_UNLOCKED, value ? 1 : 0);
    }

    // キャプテンの初登場演出をメインメニューで再生済みか
    public static bool IsCaptainAppearShown
    {
        get => PlayerPrefs.GetInt("CaptainAppearShown", 0) == 1;
        set => PlayerPrefs.SetInt("CaptainAppearShown", value ? 1 : 0);
    }

    // BGMオン/オフ（true = オン）
    public static bool BgmEnabled
    {
        get => PlayerPrefs.GetInt(KEY_BGM_ENABLED, 1) == 1; // デフォルトオン
        set => PlayerPrefs.SetInt(KEY_BGM_ENABLED, value ? 1 : 0);
    }

    // BGM音量（0.0f 〜 1.0f）
    public static float BgmVolume
    {
        get => PlayerPrefs.GetFloat(KEY_BGM_VOLUME, 0.8f); // デフォルト0.8
        set => PlayerPrefs.SetFloat(KEY_BGM_VOLUME, Mathf.Clamp01(value));
    }

    // 音声/SEオン/オフ（true = オン）
    public static bool SeEnabled
    {
        get => PlayerPrefs.GetInt(KEY_SE_ENABLED, 1) == 1; // デフォルトオン
        set => PlayerPrefs.SetInt(KEY_SE_ENABLED, value ? 1 : 0);
    }

    // 音声/SE音量（0.0f 〜 1.0f）
    public static float SeVolume
    {
        get => PlayerPrefs.GetFloat(KEY_SE_VOLUME, 1.0f); // デフォルト1.0
        set => PlayerPrefs.SetFloat(KEY_SE_VOLUME, Mathf.Clamp01(value));
    }

    // 選択中のキャラクター（メニュー → Characterシーン受け渡し用）
    public static CharacterType SelectedCharacter
    {
        get => (CharacterType)PlayerPrefs.GetInt(KEY_SELECTED_CHARACTER, 0);
        set => PlayerPrefs.SetInt(KEY_SELECTED_CHARACTER, (int)value);
    }

    // 指定した写真（0〜7）が解放されているか
    public static bool IsPhotoUnlocked(CharacterType type, int photoIndex)
    {
        return PlayerPrefs.GetInt($"PhotoUnlocked_{(int)type}_{photoIndex}", 0) == 1;
    }

    // 写真を解放し、CollectionCountを自動同期する
    public static void UnlockPhoto(CharacterType type, int photoIndex)
    {
        PlayerPrefs.SetInt($"PhotoUnlocked_{(int)type}_{photoIndex}", 1);

        // 解放済み枚数をカウントして更新
        int count = 0;
        for (int i = 0; i < 8; i++)
        {
            if (IsPhotoUnlocked(type, i)) count++;
        }
        SetCollectionCount(type, count); // コレクション枚数を保存[cite: 7]
        Save();
    }

    // まだ解放されていない最初の写真インデックス（0〜7）を取得（全解放時は -1）
    public static int GetNextPhotoToUnlock(CharacterType type)
    {
        for (int i = 0; i < 8; i++)
        {
            if (!IsPhotoUnlocked(type, i)) return i;
        }
        return -1; // 8枚すべて解放済み
    }

    // キャラクターのコンプリート演出をメインメニューで再生済みか
    public static bool IsCompletionEffectShown(CharacterType type)
    {
        return PlayerPrefs.GetInt($"CompletionEffectShown_{(int)type}", 0) == 1;
    }

    public static void SetCompletionEffectShown(CharacterType type, bool shown)
    {
        PlayerPrefs.SetInt($"CompletionEffectShown_{(int)type}", shown ? 1 : 0);
        Save();
    }

    // キャプテン8枚コンプリート（全クリア）演出を再生済みか
    public static bool IsCaptainEndingShown
    {
        get => PlayerPrefs.GetInt("CaptainEndingShown", 0) == 1;
        set => PlayerPrefs.SetInt("CaptainEndingShown", value ? 1 : 0);
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }

    // セーブデータを全削除する処理
    public static void ClearAllData()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Debug.Log("<color=red>【デバッグ】すべてのセーブデータを全初期化しました。</color>");
    }
}

#if UNITY_EDITOR
public class SaveDataEditor
{
    // 既存メニューの「ウィンドウ」内に追加したい場合は "Window/Reset Save Data" に変更も可能です
    [MenuItem("Tools/Reset Save Data")]
    public static void ResetDataFromMenu()
    {
        SaveData.ClearAllData();
        EditorUtility.DisplayDialog("データ初期化", "セーブデータをすべて初期化しました。", "OK");
    }
}
#endif
