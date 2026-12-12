using UnityEngine;
using UnityEngine.SceneManagement;

public class ResultSceneController : MonoBehaviour
{
    [Header("シーン設定")]
    [SerializeField] private string _retrySceneName = "Test Scene 5";
    [SerializeField] private string _titleSceneName = "TitleScene";

    // 連続クリックによるシーン読み込みの重複を防ぐ
    private bool _isTransitioning;

    // 現在の難易度を維持したままゲームを最初から開始する
    public void Retry()
    {
        LoadScene(_retrySceneName);
    }

    // タイトル画面に戻り、再び難易度を選択できるようにする
    public void ReturnToTitle()
    {
        LoadScene(_titleSceneName);
    }

    // シーン遷移に共通する処理をまとめる
    private void LoadScene(string sceneName)
    {
        if (_isTransitioning)
        {
            return;
        }

        // 存在しないシーンへの遷移を防ぐ
        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("遷移先のシーンが登録されていません：" + sceneName);
            return;
        }

        _isTransitioning = true;

        // ゲームオーバー時のスロー演出が次のシーンに残らないようにする
        Time.timeScale = 1f;

        Debug.Log("シーン遷移：" + sceneName);

        SceneManager.LoadScene(sceneName);
    }
}