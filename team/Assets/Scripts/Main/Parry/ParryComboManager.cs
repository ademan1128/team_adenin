using UnityEngine;
using UnityEngine.InputSystem;

public class ParryComboManager : MonoBehaviour
{
    [Header("参照")]

    // パリィ判定を管理しているスクリプト
    private EnemyParryReceiver enemyParryReceiver;


    [Header("コンボ設定")]
    // 現在の連続成功回数
    public int ComboCount { get; private set; }


    [Header("必殺ゲージ設定")]
    // 必殺ゲージの最大値
    [SerializeField] private float maxSpecialGauge = 100f;

    // パリィ成功時のゲージ上昇量
    [SerializeField] private float specialGaugeIncrease = 10f;

    // 現在の必殺ゲージ
    public float SpecialGauge { get; private set; }

    // 必殺ゲージの割合（UI表示用）
    public float SpecialGaugeNormalized => SpecialGauge / maxSpecialGauge;

    // ゲージ消費中かどうか
    public bool IsConsumingGauge { get; private set; }

    [Header("デバッグ設定")]
    [SerializeField] private float debugGaugeIncrease = 20f;

    // オブジェクトが有効になったとき
    private void OnEnable()
    {
        // パリィ成功・失敗イベントを登録
        if (enemyParryReceiver != null)
        {
            enemyParryReceiver.OnParrySuccess += OnParrySuccess;
            enemyParryReceiver.OnParryFailure += OnParryFailure;
        }
    }

    // PhaseManagerから現在の敵を受け取る
    public void SetEnemyParryReceiver(EnemyParryReceiver receiver)
    {
        // 古い敵のイベント登録を解除
        if (enemyParryReceiver != null)
        {
            enemyParryReceiver.OnParrySuccess -= OnParrySuccess;
            enemyParryReceiver.OnParryFailure -= OnParryFailure;
        }

        // 新しい敵を設定
        enemyParryReceiver = receiver;

        // 新しい敵のイベントを登録
        if (enemyParryReceiver != null)
        {
            enemyParryReceiver.OnParrySuccess += OnParrySuccess;
            enemyParryReceiver.OnParryFailure += OnParryFailure;

            Debug.Log(
                "パリィReceiver更新：" + enemyParryReceiver.name
            );
        }
        else
        {
            Debug.LogWarning(
                "EnemyParryReceiverが設定されていません！"
            );
        }
    }

    // オブジェクトが無効になったとき
    private void OnDisable()
    {
        // イベントの登録を解除
        if (enemyParryReceiver != null)
        {
            enemyParryReceiver.OnParrySuccess -= OnParrySuccess;
            enemyParryReceiver.OnParryFailure -= OnParryFailure;
        }
    }

    // パリィ成功時
    private void OnParrySuccess()
    {
        // コンボ数を増やす
        ComboCount++;

        Debug.Log("パリィコンボ：" + ComboCount);

        // 2連続成功から必殺ゲージを増やす
        if (ComboCount >= 2 && !IsConsumingGauge)
        {
            AddSpecialGauge();
        }
    }

    // 必殺ゲージを増やす
    private void AddSpecialGauge()
    {
        // ゲージが最大値を超えないようにする
        SpecialGauge = Mathf.Clamp(
            SpecialGauge + specialGaugeIncrease,
            0f,
            maxSpecialGauge
        );

        Debug.Log("必殺ゲージ：" + SpecialGauge);
    }

    // 必殺技用：ゲージ消費を開始できるか確認
    public bool TryStartGaugeConsumption()
    {
        if (IsConsumingGauge || SpecialGauge < maxSpecialGauge)
        {
            return false;
        }

        IsConsumingGauge = true;
        return true;
    }

    // ゲージを更新
    public void SetSpecialGauge(float value)
    {
        SpecialGauge = Mathf.Clamp(value, 0f, maxSpecialGauge);
    }

    // ゲージ消費終了
    public void FinishGaugeConsumption()
    {
        SpecialGauge = 0f;
        IsConsumingGauge = false;
    }

    // パリィ失敗時
    private void OnParryFailure()
    {
        ResetCombo();
    }

    // コンボリセット
    public void ResetCombo()
    {
        ComboCount = 0;

        Debug.Log("コンボリセット！");
    }

    //private void Update()
    //{
    //    // Hキーで必殺ゲージを増やす
    //    if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
    //    {
    //        SetSpecialGauge(SpecialGauge + debugGaugeIncrease);

    //        Debug.Log("デバッグ用ゲージ増加：" + SpecialGauge);
    //    }
    //}
}
