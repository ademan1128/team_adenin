using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class EnemyAttackController : MonoBehaviour
{
    [Header("攻撃設定")]
    [SerializeField] private float attackInterval;

    [Header("参照")]
    [SerializeField] private EnemyParryReceiver parryReceiver;
    [SerializeField] private Animator animator;

    [Header("攻撃データ")]
    [SerializeField] private EnemyAttackData attackData;

    [Header("攻撃エフェクト")]
    [SerializeField] private GameObject attackEffectPrefab;
    [SerializeField] private Transform effectSpawnPoint;
    [SerializeField] private float effectDuration;

    // 現在の攻撃のパリィ受付フレーム数
    private int currentParryFrames;

    // 攻撃までの経過時間
    private float timer;

    // 現在攻撃中か
    private bool isAttacking;

    private float normalAnimatorSpeed;

    private void Start()
    {
        // DifficultyManagerの初期化完了後に難易度データを取得する
        normalAnimatorSpeed = animator.speed;

        if (DifficultyManager.Instance != null && DifficultyManager.Instance.CurrentData != null)
        {
            normalAnimatorSpeed *= DifficultyManager.Instance.CurrentData.EnemyMotionSpeed;
        }

        // 必殺技終了後も難易度に応じた速度へ戻せるようにする
        animator.speed = normalAnimatorSpeed;

        Debug.Log("敵の通常モーション速度：" + normalAnimatorSpeed);
    }

    private void Update()
    {
        // 攻撃中は次の攻撃を開始しない
        if (isAttacking)
        {
            return;
        }

        // 次の攻撃までタイマーを進める
        timer += Time.deltaTime;

        // 攻撃間隔に達したら攻撃開始
        if (timer >= attackInterval)
        {
            StartAttack();
        }
    }

    // 攻撃開始
    private void StartAttack()
    {
        isAttacking = true;
        timer = 0f;

        SpawnAttackEffect();

        // 全難易度で使用可能な基本攻撃を登録する
        List<(string Trigger, int ParryFrames)> availableAttacks = new List<(string Trigger, int ParryFrames)>
    {
        ("Attack", attackData.attackParryFrames),
        ("PounceAttack", attackData.pounceAttackParryFrames),
        ("DownAttack", attackData.downAttackParryFrames)
    };

        DifficultyData difficultyData = DifficultyManager.Instance != null ? DifficultyManager.Instance.CurrentData : null;

        if (difficultyData != null)
        {
            // 難易度で解放され、攻撃データも設定済みの場合だけ追加する
            if (difficultyData.EnableAdditionalAttack && !string.IsNullOrWhiteSpace(attackData.AdditionalAttackTrigger) && attackData.AdditionalAttackParryFrames > 0)
            {
                availableAttacks.Add((attackData.AdditionalAttackTrigger, attackData.AdditionalAttackParryFrames));
            }

            // 必殺技が未設定の敵でも正常に戦闘できるようにする
            if (difficultyData.EnableSpecialAttack && !string.IsNullOrWhiteSpace(attackData.SpecialAttackTrigger) && attackData.SpecialAttackParryFrames > 0)
            {
                availableAttacks.Add((attackData.SpecialAttackTrigger, attackData.SpecialAttackParryFrames));
            }
        }

        // 難易度によって攻撃数が変わるため、Listの要素数を使用する
        int randomIndex = Random.Range(0, availableAttacks.Count);
        var selectedAttack = availableAttacks[randomIndex];

        // 選ばれた攻撃に対応するパリィ受付フレーム数を設定する
        currentParryFrames = selectedAttack.ParryFrames;

        animator.SetTrigger(selectedAttack.Trigger);

        Debug.Log("使用可能な攻撃数：" + availableAttacks.Count);
        Debug.Log("敵の攻撃：" + selectedAttack.Trigger);
    }

    // Animation Event：パリィ受付開始
    public void StartParryEvent()
    {
        parryReceiver.StartParryWindow();

        // 指定時間後にパリィ受付を終了する
        StartCoroutine(EndParryAfterTime());
    }

    // パリィ受付時間を管理
    private IEnumerator EndParryAfterTime()
    {
        // フレーム数から基準となる受付時間を求める
        float remainingTime = currentParryFrames / attackData.frameRate;

        // 難易度に応じてパリィの受付時間を調整する
        if (DifficultyManager.Instance != null && DifficultyManager.Instance.CurrentData != null)
        {
            remainingTime *= DifficultyManager.Instance.CurrentData.ParryWindowMultiplier;
        }

        // 現在のモーション速度での予定受付時間を確認する
        if (animator.speed > 0f)
        {
            Debug.Log("パリィ受付時間：" + (remainingTime / animator.speed).ToString("F3") + "秒");
        }

        // 受付中に必殺技が発動しても、速度の変化に対応できるようにする
        while (remainingTime > 0f)
        {
            yield return null;
            remainingTime -= Time.deltaTime * Mathf.Max(0f, animator.speed);
        }

        parryReceiver.EndParryWindow();
    }

    // Animation Event：攻撃アニメーション終了
    public void FinishAttackEvent()
    {
        isAttacking = false;

        Debug.Log("敵の攻撃終了！");
    }

    // 敵のアニメーションをスローにする
    public void SetSlowMotion(bool isSlow, float slowSpeed = 0.5f)
    {
        if (isSlow)
        {
            // 難易度によって異なる通常速度を基準にスロー演出を行う
            animator.speed = normalAnimatorSpeed * slowSpeed;
        }
        else
        {
            // 必殺技終了後は難易度に応じた通常速度へ戻す
            animator.speed = normalAnimatorSpeed;
        }
    }

    [ContextMenu("Test/Start Slow")]
    private void TestStartSlow()
    {
        SetSlowMotion(true);  // スロー開始
    }
    [ContextMenu("Test/Finish Slow")]
    private void TestFinishSlow()
    {
        SetSlowMotion(false); // スロー終了
    }

    // 攻撃エフェクトを生成する
    private void SpawnAttackEffect()
    {
        // エフェクトを生成
        GameObject effect = Instantiate(
            attackEffectPrefab,
            effectSpawnPoint.position,
            effectSpawnPoint.rotation
        );

        // 指定時間後に削除
        Destroy(effect, effectDuration);
    }
}