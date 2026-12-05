
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class EnemyStaminaUI : MonoBehaviour
{
    [Header("参照")]

    [SerializeField] private Slider staminaSlider;
    [SerializeField] private EnemyStaminaController staminaController;
    [SerializeField] private Image[] phaseIcons;

    [Header("アニメーション")]

    [SerializeField] private float animationDuration = 0.2f;

    private Tween staminaTween;

    private void OnEnable()
    {
        if (staminaController == null)
        {
            Debug.LogError(name + " にEnemyStaminaControllerが設定されていません！");
            return;
        }

        staminaController.OnStaminaChanged += UpdateStaminaUI;
        staminaController.OnPhaseChanged += OnPhaseChanged;

        RefreshUI();
    }

    // 現在のスタミナと段階を反映
    private void RefreshUI()
    {
        if (staminaController == null)
            return;

        if (staminaSlider != null)
        {
            staminaSlider.minValue = 0f;
            staminaSlider.maxValue = 1f;

            staminaTween?.Kill();
            staminaSlider.value = staminaController.StaminaNormalized;
        }

        UpdatePhaseUI();
    }

    // スタミナゲージの更新
    private void UpdateStaminaUI(float stamina)
    {
        if (staminaSlider == null || staminaController == null)
            return;

        float targetValue = staminaController.StaminaNormalized;

        staminaTween?.Kill();

        staminaTween = staminaSlider
            .DOValue(targetValue, animationDuration)
            .SetEase(Ease.OutQuad);
    }

    // 段階変更時の処理
    private void OnPhaseChanged(int phase)
    {
        UpdatePhaseUI();
    }

    // 段階表示の更新
    private void UpdatePhaseUI()
    {
        if (staminaController == null || phaseIcons == null)
            return;

        int remainingPhases = staminaController.RemainingPhases;

        for (int i = 0; i < phaseIcons.Length; i++)
        {
            if (phaseIcons[i] != null)
            {
                phaseIcons[i].enabled = i < remainingPhases;
            }
        }
    }

    private void OnDisable()
    {
        staminaTween?.Kill();

        if (staminaController != null)
        {
            staminaController.OnStaminaChanged -= UpdateStaminaUI;
            staminaController.OnPhaseChanged -= OnPhaseChanged;
        }
    }
}
