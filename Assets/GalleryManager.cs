
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GalleryManager : MonoBehaviour
{
    private const int PhotoCount = 8;
    private const int CaptainIndex = 4;

    // CharacterManager と同じ表示名リスト
    private readonly string[] characterNames = { "がっちゃん", "おーるばっく", "ねえさん", "ゆいまーる", "キャプテン" };

    [Header("ご褒美スチル写真（5キャラ × 各8枚）")]
    // CharacterManager.characterRewardPhotos と同じ型・同じ並びで割り当てる
    public CharacterRewardPhotoGroup[] characterRewardPhotos = new CharacterRewardPhotoGroup[5];
    public Sprite lockedSprite; // 未解放時の画像（任意。未設定ならグレー表示）

    [Header("UI")]
    public GalleryTab[] tabButtons; // 5個（左パネルに縦並び想定、Image＋レイキャスト方式）
    public Text characterNameText;
    public Text collectionCountText;
    public Transform photoGridParent; // GridLayoutGroup（4列×2行想定）
    public GameObject photoSlotPrefab;
    public GalleryTab endingTab; // エンディング再視聴タブ（キャラタブと同じImage＋レイキャスト方式）
    public Button backButton;

    [Header("拡大プレビュー")]
    public GameObject previewPanel;
    public Image previewImage;
    public Text previewTitleText;
    public Text previewTitleTextBack;
    public Button previewCloseButton;
    public Button previewPrevButton;
    public Button previewNextButton;

    [Header("効果音（任意）")]
    public AudioClip clickSe; // タブ・写真タップ時のSE（未設定なら無音）

    [Header("BGM（任意）")]
    public AudioClip bgmClip; // ギャラリー滞在中ずっとループ再生（未設定なら前の曲のまま）

    [Header("遷移先シーン名")]
    public string mainMenuSceneName = "MainMenuScene";
    public string endingSceneName = "EndingScene";

    private int currentCharacterIndex;
    private int currentPhotoIndex;

    private void Start()
    {
        // ギャラリー用BGMをループ再生（同じ曲が既に流れていれば頭出ししない）
        if (bgmClip != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBGM(bgmClip);
        }

        for (int i = 0; i < tabButtons.Length; i++)
        {
            int index = i;
            tabButtons[i].onClick.AddListener(() =>
            {
                if (index == currentCharacterIndex) return; // 選択中タブの再タップは無視
                PlayClickSe();
                SelectCharacter(index);
            });
        }

        // キャプテンのタブは、解放済み＆登場演出済みの場合のみ表示
        // （MainMenuManager.UpdateCaptainVisibility と同じ条件）
        if (tabButtons.Length > CaptainIndex)
        {
            bool shouldShowCaptain = SaveData.IsCaptainUnlocked && SaveData.IsCaptainAppearShown;
            tabButtons[CaptainIndex].gameObject.SetActive(shouldShowCaptain);
        }

        // エンディング再視聴タブは、エンディング視聴済みの場合のみ表示
        // ※視聴後は EndingManager 側の戻るボタンで MainMenu に戻る（ギャラリーには戻らない）
        if (endingTab != null)
        {
            endingTab.gameObject.SetActive(SaveData.IsCaptainEndingShown);
            endingTab.SetAlwaysBright(true); // エンディングタブは選択状態にせず常時明るく表示
            endingTab.onClick.AddListener(() => { PlayClickSe(); SceneManager.LoadScene(endingSceneName); });
        }

        if (backButton != null)
        {
            backButton.onClick.AddListener(() => { PlayClickSe(); SceneManager.LoadScene(mainMenuSceneName); });
        }

        previewCloseButton.onClick.AddListener(() => { PlayClickSe(); previewPanel.SetActive(false); });
        previewPrevButton.onClick.AddListener(() => { PlayClickSe(); MovePreview(-1); });
        previewNextButton.onClick.AddListener(() => { PlayClickSe(); MovePreview(+1); });
        previewPanel.SetActive(false);

        SelectCharacter(0);
    }

    private void SelectCharacter(int characterIndex)
    {
        currentCharacterIndex = characterIndex;
        CharacterType type = (CharacterType)characterIndex;

        if (characterNameText != null)
            characterNameText.text = characterNames[characterIndex];
        if (collectionCountText != null)
            collectionCountText.text = $"Photo:{SaveData.GetCollectionCount(type)}/8";

        for (int i = 0; i < tabButtons.Length; i++)
        {
            tabButtons[i].SetSelected(i == characterIndex);
        }

        foreach (Transform child in photoGridParent)
        {
            Destroy(child.gameObject);
        }

        Sprite[] photos = characterRewardPhotos[characterIndex].photos;

        for (int i = 0; i < PhotoCount; i++)
        {
            int photoIndex = i;
            var slot = Instantiate(photoSlotPrefab, photoGridParent);
            var image = slot.transform.Find("PhotoImage").GetComponent<Image>();
            var button = slot.GetComponent<Button>();
            if (button == null)
            {
                // プレハブのルートにButtonが無い場合は自動で付ける
                button = slot.AddComponent<Button>();
                button.targetGraphic = slot.GetComponent<Image>();
            }
            var lockOverlay = slot.transform.Find("LockOverlay").gameObject;
            var numberText = slot.transform.Find("NumberText").GetComponent<Text>();
            numberText.text = $"No.{photoIndex + 1}";

            bool unlocked = SaveData.IsPhotoUnlocked(type, photoIndex);
            image.preserveAspect = true;

            if (unlocked)
            {
                image.sprite = photos[photoIndex];
                image.color = Color.white;
                lockOverlay.SetActive(false);
                button.interactable = true;
                button.onClick.AddListener(() =>
                {
                    PlayClickSe();
                    OpenPreview(photoIndex);
                });
            }
            else
            {
                image.sprite = lockedSprite;
                // 未解放は半透明にして、背景の看板が透けて見えるようにする
                image.color = lockedSprite != null ? new Color(1f, 1f, 1f, 0.5f) : new Color(0.25f, 0.25f, 0.25f, 0.5f);
                lockOverlay.SetActive(true);
                // LockOverlay配下まとめて半透明にする（CanvasGroupのalphaは子に効く）
                var lockGroup = lockOverlay.GetComponent<CanvasGroup>();
                if (lockGroup == null) lockGroup = lockOverlay.AddComponent<CanvasGroup>();
                lockGroup.alpha = 0.5f;
                button.interactable = false;
            }
        }
    }

    private void OpenPreview(int photoIndex)
    {
        currentPhotoIndex = photoIndex;
        previewImage.sprite = characterRewardPhotos[currentCharacterIndex].photos[photoIndex];
        previewImage.preserveAspect = true;
        previewTitleText.text = $"{characterNames[currentCharacterIndex]} No.{photoIndex + 1}";
        previewTitleTextBack.text = $"{characterNames[currentCharacterIndex]} No.{photoIndex + 1}";
        previewPanel.SetActive(true);
    }

    private void PlayClickSe()
    {
        // ギャラリーシーン単体で再生テストした場合など、AudioManagerがいなくても落ちないように
        if (clickSe != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySE(clickSe);
        }
    }

    private void MovePreview(int direction)
    {
        CharacterType type = (CharacterType)currentCharacterIndex;
        for (int step = 1; step <= PhotoCount; step++)
        {
            int next = (currentPhotoIndex + direction * step % PhotoCount + PhotoCount) % PhotoCount;
            if (SaveData.IsPhotoUnlocked(type, next))
            {
                OpenPreview(next);
                return;
            }
        }
    }
}
