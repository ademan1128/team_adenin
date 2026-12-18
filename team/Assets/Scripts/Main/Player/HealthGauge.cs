using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using DG.Tweening;
using UnityEngine.SceneManagement;
using System.Collections;

public class HealthGauge : MonoBehaviour
{
    [SerializeField] private Image healthImage;
    [SerializeField] private Image burnImage;

    public float duration = 0.5f;
    public float strength = 20f;
    public int vibrate = 100;

    public float debugDamageRate = 0.1f;

    private float currentRate = 1f;

    [Header("パリィ失敗時のダメージ")]
    [SerializeField] private PhaseManager phaseManager;

    [Header("連続攻撃失敗時のダメージ")]
    [SerializeField] private float missedMultiHitDamageRate = 0.3f;

    [SerializeField] private float missedParryDamageRate = 0.1f;

    [Header("撃破後のシーン設定")]
    [SerializeField] private string nextScene = "GameOverScene";

    [Header("ゲームオーバー設定")]
    [SerializeField] private float gameOverDelay = 3f;

    private bool isGameOver = false;

    // 現在イベント登録しているReceiver
    private EnemyParryReceiver currentReceiver;

    // 現在イベント登録している敵の攻撃コントローラー
    private EnemyAttackController currentAttackController;

    private void Start()
    {
        SetGauge(1f);

        if (phaseManager == null)
        {
            phaseManager = FindFirstObjectByType<PhaseManager>();
        }

        UpdateReceiver();
    }

    private void Update()
    {
        //if (Keyboard.current != null &&
        //    Keyboard.current.jKey.wasPressedThisFrame)
        //{
        //    TakeDamage(debugDamageRate);
        //}

        // 現在の敵のReceiverを確認
        UpdateReceiver();
    }

    // Receiverの切り替え
    // ReceiverとAttackControllerの切り替え
    private void UpdateReceiver()
    {
        if (phaseManager == null)
            return;

        // 現在の敵からReceiverを取得
        EnemyParryReceiver newReceiver = phaseManager.CurrentEnemyParryReceiver;

        // 現在の敵からAttackControllerを取得
        EnemyAttackController newAttackController =
            phaseManager.CurrentEnemyAttackController;

        // Receiverが変わった場合
        if (currentReceiver != newReceiver)
        {
            // 古いイベント登録を解除
            if (currentReceiver != null)
            {
                currentReceiver.OnParryFailure -= OnParryFailure;
            }

            currentReceiver = newReceiver;

            // 新しいイベントを登録
            if (currentReceiver != null)
            {
                currentReceiver.OnParryFailure += OnParryFailure;
            }
        }

        // AttackControllerが変わった場合
        if (currentAttackController != newAttackController)
        {
            // 古いイベント登録を解除
            if (currentAttackController != null)
            {
                currentAttackController.OnMultiHitFailure -= OnMultiHitFailure;
            }

            currentAttackController = newAttackController;

            // 新しいイベントを登録
            if (currentAttackController != null)
            {
                currentAttackController.OnMultiHitFailure += OnMultiHitFailure;
            }
        }
    }

    // パリィを見逃したとき
    private void OnMultiHitFailure()
    {
        Debug.Log("HealthGauge：連続攻撃失敗イベントを受信！");

        ApplyDamage(
            missedMultiHitDamageRate,
            "連続パリィ失敗"
        );
    }
    // 通常パリィの失敗
    private void OnParryFailure()
    {
        ApplyDamage(missedParryDamageRate, "通常パリィ失敗");
    }

    // ダメージ処理
    private void ApplyDamage(float baseDamageRate, string failureType)
    {
        float damageRate = baseDamageRate;

        // 難易度によるダメージ倍率
        if (DifficultyManager.Instance != null &&
            DifficultyManager.Instance.CurrentData != null)
        {
            damageRate *=
                DifficultyManager.Instance.CurrentData.EnemyDamageMultiplier;
        }

        TakeDamage(damageRate);

        Debug.Log(failureType + "！Playerが受けたダメージ：" + damageRate);
    }

    // HPゲージの変動
    public void SetGauge(float value)
    {
        value = Mathf.Clamp01(value);

        healthImage.DOFillAmount(value, duration)
            .OnComplete(() =>
            {
                burnImage
                    .DOFillAmount(value, duration / 2f)
                    .SetDelay(0.5f);
            });

        transform.DOShakePosition(
            duration / 2f,
            strength,
            vibrate
        );

        currentRate = value;
    }

    // HPを全回復する（ステージ移行時など）。揺れ演出なし
    public void ResetHealth()
    {
        // ゲージの途中アニメーションを止める
        healthImage.DOKill();
        burnImage.DOKill();

        currentRate = 1f;

        // 赤ゲージ・黄色ゲージ（burn）をなめらかに満タンへ
        healthImage.DOFillAmount(1f, duration);
        burnImage.DOFillAmount(1f, duration);

        Debug.Log("HPを全回復しました");
    }

    // ダメージを受ける
    public void TakeDamage(float rate)
    {
        if (isGameOver)
            return;

        SetGauge(currentRate - rate);

        if (currentRate <= 0f)
        {
            isGameOver = true;

            StartCoroutine(GameOver());
        }
    }

    // ゲームオーバー処理
    private IEnumerator GameOver()
    {
        Debug.Log("プレイヤーが倒れた！");

        yield return new WaitForSeconds(gameOverDelay);

        SceneManager.LoadScene(nextScene);
    }

    private void OnDestroy()
    {
        if (currentReceiver != null)
        {
            currentReceiver.OnParryFailure -= OnParryFailure;
        }

        if (currentAttackController != null)
        {
            currentAttackController.OnMultiHitFailure -= OnMultiHitFailure;
        }

        healthImage?.DOKill();
        burnImage?.DOKill();
        transform.DOKill();
    }
}