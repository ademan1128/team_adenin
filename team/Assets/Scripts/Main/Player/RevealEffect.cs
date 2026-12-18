
using UnityEngine;
using DG.Tweening;

public class RevealEffect : MonoBehaviour
{
    [Header("‰~ó‚ÌŠDFƒGƒtƒFƒNƒg")]
    [SerializeField] private Transform circleTransform;
    [SerializeField] private CanvasGroup circleCanvasGroup;

    [Header("Šg‘åÝ’è")]
    [SerializeField] private float startScale = 0f;
    [SerializeField] private float endScale = 40f;
    [SerializeField] private float expandDuration = 0.3f;

    [Header("“§–¾“x")]
    [SerializeField] private float targetAlpha = 0.4f;
    [SerializeField] private float fadeDuration = 0.1f;

    private void Awake()
    {
        circleCanvasGroup.alpha = 0f;
        circleTransform.localScale = Vector3.zero;
    }

    public void Play()
    {
        circleTransform.DOKill();
        circleCanvasGroup.DOKill();

        circleCanvasGroup.alpha = 0f;
        circleTransform.localScale = Vector3.one * startScale;

        circleCanvasGroup.gameObject.SetActive(true);

        Sequence sequence = DOTween.Sequence();

        sequence.Join(
            circleCanvasGroup.DOFade(targetAlpha, fadeDuration)
        );

        sequence.Join(
            circleTransform
                .DOScale(endScale, expandDuration)
                .SetEase(Ease.OutQuad)
        );
    }

    public void Back()
    {
        circleTransform.DOKill();
        circleCanvasGroup.DOKill();

        // ‰æ–Ê‘S‘Ì‚ð•¢‚Á‚½ó‘Ô‚É‚·‚é
        circleCanvasGroup.alpha = targetAlpha;
        circleTransform.localScale = Vector3.one * endScale;

        circleCanvasGroup.gameObject.SetActive(true);

        Sequence sequence = DOTween.Sequence();

        // “§–¾‚É‚È‚è‚È‚ª‚çk¬
        sequence.Join(
            circleCanvasGroup.DOFade(0f, fadeDuration)
        );

        sequence.Join(
            circleTransform
                .DOScale(startScale, expandDuration)
                .SetEase(Ease.InQuad)
        );

        sequence.OnComplete(() =>
        {
            circleCanvasGroup.alpha = 0f;
            circleTransform.localScale = Vector3.zero;
        });
    }
}
