using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

// エンディングシーンの演出全体を制御するマネージャー
// 流れ：①ビルが遠のいて宇宙空間になる → ②花火＋動画ウインドウのズームイン
//       → ③ツァラトゥストラのフェードアウト → ④お祝い動画再生 → ⑤戻るボタン表示
public class EndingManager : MonoBehaviour
{
    [Header("BGM・効果音")]
    public AudioSource endingBgmSource;               // ツァラトゥストラ再生用
    public AudioSource seAudioSource;                 // 花火SE専用（PlayOneShot用）
    public AudioClip zarathustraClip;                 // ツァラトゥストラはかく語りき
    public AudioClip fireworksSe;                     // 花火SE（任意）
    public AudioClip clickSe;                         // 「ピロ！」のクリックSE（戻るボタン用）
    public float bgmFadeOutDuration = 0.5f;           // 動画再生前のBGMフェードアウト秒数

    [Header("背景・演出UI")]
    public CanvasGroup buildingPhotoGroup;            // ジェムシティビル写真（Image + CanvasGroup）
    public CanvasGroup spaceBackgroundGroup;          // 宇宙空間背景（Image + CanvasGroup）

    [Header("花火画像（4枚を順番に設定）")]
    public CanvasGroup[] fireworkImages;                // 4枚のUI画像（各CanvasGroup）
    public float fireworkFadeOutDuration = 0.8f;        // 1発あたりのフェードアウト秒数
    public float fireworkInterval = 1.1f;               // 次の花火が出るまでの間隔（秒）
    public bool overlapFireworks = true;                // true: 前の花火が消えきる前に次を重ねる

    [Header("動画再生")]
    public RectTransform videoWindowRect;             // ズームインする動画枠（初期Scale = 0,0,0）
    public VideoPlayer endingVideoPlayer;             // RenderTexture出力に設定
    public AudioSource videoAudioSource;              // 任意（Audio Output ModeをAudio Sourceにする場合）
    public GameObject returnButton;                   // 動画終了後に表示する戻るボタン
    public GameObject videoPoster;                    // 任意（VideoWindow内、VideoScreenより手前に置く1フレーム目の静止画）

    [Header("遷移先シーン名")]
    public string mainMenuSceneName = "MainMenuScene";

    [Header("タイミング調整（秒）")]
    public float buildingToSpaceDuration = 10.0f;     // ① ビルが遠のく〜宇宙空間になるまで
    public float fireworksAndZoomDuration = 7.0f;     // ② 花火と同時に動画ウインドウがズームインする時間

    private bool isVideoFinished = false;
    private bool isFirstFramePrimed = false;
    private Vector3 buildingStartScale;

    // シーン開始時の初期化。各要素を演出開始前の状態にそろえてから本編コルーチンを始める
    private void Start()
    {
        // メインメニュー等から引き継いだBGMを止める（このシーンはツァラトゥストラで始まる）
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopBGM();
        }

        // 花火SE用AudioSourceの初期設定（音量0のままになっていたら1に戻す）
        if (seAudioSource != null)
        {
            seAudioSource.playOnAwake = false;
            seAudioSource.loop = false;
            if (seAudioSource.volume <= 0f)
            {
                seAudioSource.volume = 1f;
            }
        }

        // ビル写真を表示状態にし、縮小アニメーションの開始スケールを覚えておく
        if (buildingPhotoGroup != null)
        {
            buildingPhotoGroup.gameObject.SetActive(true);
            buildingPhotoGroup.alpha = 1f;
            buildingStartScale = buildingPhotoGroup.transform.localScale;
        }

        // 宇宙背景は透明の状態で待機（①の後半でフェードインする）
        if (spaceBackgroundGroup != null)
        {
            spaceBackgroundGroup.gameObject.SetActive(true);
            spaceBackgroundGroup.alpha = 0f;
        }

        // 花火画像はすべて非表示にしておく
        if (fireworkImages != null)
        {
            for (int i = 0; i < fireworkImages.Length; i++)
            {
                if (fireworkImages[i] == null) continue;
                fireworkImages[i].alpha = 0f;
                fireworkImages[i].gameObject.SetActive(false);
            }
        }

        // 動画ウインドウはスケール0・非表示で待機（②でズームインする）
        if (videoWindowRect != null)
        {
            videoWindowRect.localScale = Vector3.zero;
            videoWindowRect.gameObject.SetActive(false);
        }

        // 動画の音声出力先を専用AudioSourceに設定する
        if (endingVideoPlayer != null && videoAudioSource != null)
        {
            endingVideoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            endingVideoPlayer.SetTargetAudioSource(0, videoAudioSource);
        }

        // 戻るボタンは動画終了まで隠しておく
        if (returnButton != null)
        {
            returnButton.SetActive(false);
        }

        // ポスター静止画（任意）があれば最初から表示しておく
        if (videoPoster != null)
        {
            videoPoster.SetActive(true);
        }

        StartCoroutine(PlayEndingRoutine());
    }

    // エンディング演出の本編。①〜⑤の順に進行する
    private IEnumerator PlayEndingRoutine()
    {
        // ツァラトゥストラ再生開始
        if (endingBgmSource != null && zarathustraClip != null)
        {
            endingBgmSource.clip = zarathustraClip;
            endingBgmSource.loop = false;
            endingBgmSource.volume = 1f;
            endingBgmSource.Play();
        }

        // 動画の事前準備（カクつき防止）
        isVideoFinished = false;
        if (endingVideoPlayer != null)
        {

#if UNITY_WEBGL && !UNITY_EDITOR
            // WebGLでは埋め込みVideoClipが再生できないため、GitHub PagesのURL指定にする
            endingVideoPlayer.source = VideoSource.Url;
            endingVideoPlayer.url = "https://ume20s.github.io/PirosCrew/EndingMovie.mp4";
#endif

            endingVideoPlayer.loopPointReached += OnVideoFinished;

            // ズームイン中に1フレーム目が見えるよう、先に1フレームだけ描画して止めておく
            // （PrepareだけではRenderTextureに絵が入らず、ウィンドウが透明に見えてしまうため）
            isFirstFramePrimed = false;
            endingVideoPlayer.sendFrameReadyEvents = true;
            endingVideoPlayer.frameReady += OnFirstFrameReady;
            endingVideoPlayer.Prepare();
            StartCoroutine(PrimeFirstFrameRoutine());
        }

        // ① ビルが遠のく → 宇宙空間になる
        float elapsed = 0f;
        while (elapsed < buildingToSpaceDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / buildingToSpaceDuration);
            float ease = Mathf.SmoothStep(0f, 1f, t);

            // ビルを縮小しながらフェードアウトさせる
            if (buildingPhotoGroup != null)
            {
                buildingPhotoGroup.transform.localScale = Vector3.Lerp(buildingStartScale, Vector3.one * 0.25f, ease);
                buildingPhotoGroup.alpha = Mathf.Lerp(1f, 0f, t);
            }

            // 後半（tが0.5を過ぎたら）宇宙背景をフェードインさせる
            if (spaceBackgroundGroup != null && t > 0.5f)
            {
                float spaceT = (t - 0.5f) / 0.5f;
                spaceBackgroundGroup.alpha = Mathf.Clamp01(spaceT);
            }

            yield return null;
        }

        // ①完了：ビルを消し、宇宙背景を完全表示にする
        if (buildingPhotoGroup != null) buildingPhotoGroup.gameObject.SetActive(false);
        if (spaceBackgroundGroup != null) spaceBackgroundGroup.alpha = 1f;

        // ② 花火画像を連続表示しつつ、動画ウインドウをズームイン
        // 花火シーケンスを別コルーチンで並行して走らせる
        Coroutine fireworksRoutine = null;
        if (fireworkImages != null && fireworkImages.Length > 0)
        {
            fireworksRoutine = StartCoroutine(PlayFireworksSequence());
        }

        // 動画ウインドウをスケール0から1へズームインさせる
        if (videoWindowRect != null)
        {
            videoWindowRect.gameObject.SetActive(true);
            videoWindowRect.localScale = Vector3.zero;

            float zoomElapsed = 0f;
            while (zoomElapsed < fireworksAndZoomDuration)
            {
                zoomElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(zoomElapsed / fireworksAndZoomDuration);
                float ease = Mathf.SmoothStep(0f, 1f, t);
                videoWindowRect.localScale = Vector3.one * ease;
                yield return null;
            }
            videoWindowRect.localScale = Vector3.one;
        }

        // 動画準備完了待ち
        if (endingVideoPlayer != null)
        {
            while (!endingVideoPlayer.isPrepared)
            {
                yield return null;
            }
        }

        // ③ お祝い動画再生前にツァラトゥストラを軽くフェードアウトして停止
        if (endingBgmSource != null && endingBgmSource.isPlaying)
        {
            float startVol = endingBgmSource.volume;
            float fElapsed = 0f;
            while (fElapsed < bgmFadeOutDuration)
            {
                fElapsed += Time.deltaTime;
                endingBgmSource.volume = Mathf.Lerp(startVol, 0f, fElapsed / bgmFadeOutDuration);
                yield return null;
            }
            endingBgmSource.Stop();
            endingBgmSource.volume = startVol;
        }

        // ④ お祝い動画再生
        if (endingVideoPlayer != null)
        {
            endingVideoPlayer.Play();
        }

        // 再生が安定したらポスター静止画を消す
        if (videoPoster != null)
        {
            StartCoroutine(HideVideoPosterRoutine(0.3f));
        }

        // 動画が終わる（OnVideoFinishedが呼ばれる）まで待つ
        while (!isVideoFinished)
        {
            yield return null;
        }

        // 後片付け：終了イベントの登録解除、花火の停止
        if (endingVideoPlayer != null)
        {
            endingVideoPlayer.loopPointReached -= OnVideoFinished;
        }

        if (fireworksRoutine != null)
        {
            StopCoroutine(fireworksRoutine);
        }
        HideAllFireworks();

        // ⑤ 既読保存＆戻るボタン表示
        SaveData.IsCaptainEndingShown = true;
        SaveData.Save();

        // 戻るボタンを表示する（未設定ならそのままメインメニューへ戻る）
        if (returnButton != null)
        {
            returnButton.SetActive(true);
        }
        else
        {
            OnClickReturnToMainMenu();
        }
    }

    // 花火画像を1枚ずつ順番に表示し、SEを鳴らしてフェードアウトさせる
    private IEnumerator PlayFireworksSequence()
    {
        if (fireworkImages == null || fireworkImages.Length == 0) yield break;

        for (int i = 0; i < fireworkImages.Length; i++)
        {
            CanvasGroup cg = fireworkImages[i];
            if (cg == null) continue;

            cg.gameObject.SetActive(true);
            cg.alpha = 1f;

            PlayFireworksSe();

            // 重ね表示：フェードアウトを待たずに間隔だけ空けて次を出す
            if (overlapFireworks)
            {
                StartCoroutine(FadeOutFirework(cg, fireworkFadeOutDuration));
                if (i < fireworkImages.Length - 1)
                {
                    yield return new WaitForSeconds(fireworkInterval);
                }
            }
            // 順番表示：消えきってから、間隔の残り時間だけ待って次を出す
            else
            {
                yield return StartCoroutine(FadeOutFirework(cg, fireworkFadeOutDuration));
                if (i < fireworkImages.Length - 1)
                {
                    float waitTime = Mathf.Max(0f, fireworkInterval - fireworkFadeOutDuration);
                    if (waitTime > 0f) yield return new WaitForSeconds(waitTime);
                }
            }
        }
    }

    // 花火SEを1回鳴らす。専用AudioSourceがあればそちら、無ければAudioManager経由
    private void PlayFireworksSe()
    {
        if (fireworksSe == null) return;

        if (seAudioSource != null)
        {
            seAudioSource.PlayOneShot(fireworksSe);
        }
        else if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySE(fireworksSe);
        }
    }

    // 花火1枚をduration秒かけてフェードアウトし、最後に非表示にする
    private IEnumerator FadeOutFirework(CanvasGroup cg, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        cg.alpha = 0f;
        cg.gameObject.SetActive(false);
    }

    // すべての花火画像を即座に非表示にする（動画終了後の後片付け用）
    private void HideAllFireworks()
    {
        if (fireworkImages == null) return;
        for (int i = 0; i < fireworkImages.Length; i++)
        {
            if (fireworkImages[i] == null) continue;
            fireworkImages[i].alpha = 0f;
            fireworkImages[i].gameObject.SetActive(false);
        }
    }

    // 準備完了後に一瞬だけ再生して1フレーム目をRenderTextureへ描画し、すぐ止める
    private IEnumerator PrimeFirstFrameRoutine()
    {
        while (endingVideoPlayer != null && !endingVideoPlayer.isPrepared)
        {
            yield return null;
        }
        if (endingVideoPlayer == null) yield break;

        // 1フレーム分の音が漏れないようミュートしてから再生
        if (videoAudioSource != null) videoAudioSource.mute = true;
        endingVideoPlayer.Play();

        float elapsed = 0f;
        while (!isFirstFramePrimed && elapsed < 2.0f)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        // フレームがRenderTextureへ描き終わるのを待ってから止める
        yield return new WaitForEndOfFrame();
        endingVideoPlayer.Pause();

        if (videoAudioSource != null) videoAudioSource.mute = false;
    }

    // 1フレーム目が描画されたら知らせるコールバック（PrimeFirstFrameRoutineが待っている）
    private void OnFirstFrameReady(VideoPlayer vp, long frameIndex)
    {
        isFirstFramePrimed = true;
        vp.frameReady -= OnFirstFrameReady;
        vp.sendFrameReadyEvents = false;
    }

    // 指定秒数待ってからポスター静止画を消す
    private IEnumerator HideVideoPosterRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (videoPoster != null) videoPoster.SetActive(false);
    }

    // 動画再生終了のコールバック。本編コルーチンの待ちを解く
    private void OnVideoFinished(VideoPlayer vp)
    {
        isVideoFinished = true;
    }

    // 戻るボタンが押されたら、音まわりを止めてメインメニューへ戻る
    public void OnClickReturnToMainMenu()
    {
        if (clickSe != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySE(clickSe);
        }
        if (endingBgmSource != null) endingBgmSource.Stop();
        if (seAudioSource != null) seAudioSource.Stop();
        if (endingVideoPlayer != null) endingVideoPlayer.Stop();
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
