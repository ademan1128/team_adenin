using Cysharp.Threading.Tasks;
using UnityEngine;

public class SpecialMoveController : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private ParryComboManager parryComboManager;
    [SerializeField] private PhaseManager phaseManager;   // 敵の直接参照をやめてPhaseManagerを参照

    [Header("必殺技設定")]
    [SerializeField] private float consumeDuration = 3f;

    [Header("スロー設定")]
    [SerializeField] private float slowSpeed = 0.5f;

    [SerializeField] private RevealEffect revealEffect;
    // 未設定ならシーンから探す
    private void Start()
    {
        if (phaseManager == null)
        {
            phaseManager = FindFirstObjectByType<PhaseManager>();
        }
    }

    // 必殺技発動
    public bool TryActivateSpecialMove()
    {
        // 現在戦闘中の敵を取得（先に確認する）
        EnemyAttackController target =
            phaseManager != null ? phaseManager.CurrentEnemyAttackController : null;

        if (target == null)
        {
            Debug.LogWarning("現在の敵が取得できないため、必殺技を発動できません");
            return false;
        }

        // ゲージが足りなければ発動しない
        if (!parryComboManager.TryStartGaugeConsumption())
        {
            return false;
        }
        revealEffect.Play();
        Debug.Log("必殺技発動！");

        // 敵をスローにする
        target.SetSlowMotion(true, slowSpeed);

        // ゲージ消費開始（スローにした敵を渡す）
        ConsumeSPOverTime(target).Forget();

        return true;
    }

    // 時間をかけてゲージを減らす
    private async UniTaskVoid ConsumeSPOverTime(EnemyAttackController target)
    {
        float startGauge = parryComboManager.SpecialGauge;
        float elapsedTime = 0f;

        while (elapsedTime < consumeDuration)
        {
            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsedTime / consumeDuration
            );

            float currentGauge = Mathf.Lerp(
                startGauge,
                0f,
                t
            );

            parryComboManager.SetSpecialGauge(currentGauge);

            await UniTask.Yield(PlayerLoopTiming.Update);
        }

        // ゲージを0にする
        parryComboManager.FinishGaugeConsumption();

        // スローにした敵の速度を元に戻す（敵が壊れていたら何もしない）
        if (target != null)
        {
            target.SetSlowMotion(false);
        }

        revealEffect.Back();

        Debug.Log("必殺技終了！");
    }
}