using System.Collections;
using UnityEngine;
using TMPro;

public class WaveTransitionUI : MonoBehaviour
{
    [Header("UI設定")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform banner;
    [SerializeField] private TMP_Text waveText;

    [Header("アニメーション設定")]
    [SerializeField] private float slideDistance = 1200f;
    [SerializeField] private float slideDuration = 0.5f;
    [SerializeField] private float displayDuration = 1.5f;

    private Vector2 centerPosition;

    private void Awake()
    {
        // バナーの初期位置を保存
        centerPosition = banner.anchoredPosition;

        // 最初は非表示
        canvasGroup.alpha = 0f;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        banner.anchoredPosition =
            centerPosition + Vector2.left * slideDistance;
    }

    // Wave表示アニメーション
    public IEnumerator PlayWave(int currentWave, int maxWave)
    {
        // 表示する文字
        waveText.text = $"WAVE {currentWave} / {maxWave}";

        // バナーを表示
        canvasGroup.alpha = 1f;

        // 左から中央へ移動
        yield return StartCoroutine(
            SlideBanner(
                centerPosition + Vector2.left * slideDistance,
                centerPosition
            )
        );

        // 少し待機
        yield return new WaitForSecondsRealtime(displayDuration);

        // 中央から右へ移動
        yield return StartCoroutine(
            SlideBanner(
                centerPosition,
                centerPosition + Vector2.right * slideDistance
            )
        );

        // 完全に非表示
        canvasGroup.alpha = 0f;

        // 初期位置に戻す
        banner.anchoredPosition =
            centerPosition + Vector2.left * slideDistance;
    }

    // スライド処理
    private IEnumerator SlideBanner(Vector2 start, Vector2 end)
    {
        float time = 0f;

        while (time < slideDuration)
        {
            time += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(time / slideDuration);

            // 滑らかな移動
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            banner.anchoredPosition =
                Vector2.Lerp(start, end, smoothT);

            yield return null;
        }

        banner.anchoredPosition = end;
    }
}
