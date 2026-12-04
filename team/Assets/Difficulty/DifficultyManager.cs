using UnityEngine;

public class DifficultyManager : MonoBehaviour
{
    public enum Difficulty
    {
        Easy,
        Normal,
        Hard
    }

    [Header("難易度データ")]
    [SerializeField] private DifficultyData _easyData;
    [SerializeField] private DifficultyData _normalData;
    [SerializeField] private DifficultyData _hardData;

    [Header("初期難易度")]
    [SerializeField] private Difficulty _defaultDifficulty = Difficulty.Normal;

    public static DifficultyManager Instance { get; private set; }

    public Difficulty CurrentDifficulty { get; private set; }
    public DifficultyData CurrentData { get; private set; }

    private void Awake()
    {
        // シーン移動時に管理オブジェクトが重複しないようにする
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // タイトル画面で選択した難易度をゲーム本編でも使用する
        DontDestroyOnLoad(gameObject);

        SetDifficulty(_defaultDifficulty);
    }

    public void SetDifficulty(Difficulty difficulty)
    {
        DifficultyData selectedData;

        switch (difficulty)
        {
            case Difficulty.Easy:
                selectedData = _easyData;
                break;

            case Difficulty.Normal:
                selectedData = _normalData;
                break;

            case Difficulty.Hard:
                selectedData = _hardData;
                break;

            default:
                Debug.LogError("存在しない難易度です。");
                return;
        }

        if (selectedData == null)
        {
            Debug.LogError("難易度データが設定されていません。");
            return;
        }

        CurrentDifficulty = difficulty;
        CurrentData = selectedData;

        Debug.Log("現在の難易度：" + CurrentDifficulty);
    }

    // UIボタンから直接難易度を変更できるようにする
    public void SetEasy()
    {
        SetDifficulty(Difficulty.Easy);
    }

    public void SetNormal()
    {
        SetDifficulty(Difficulty.Normal);
    }

    public void SetHard()
    {
        SetDifficulty(Difficulty.Hard);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}