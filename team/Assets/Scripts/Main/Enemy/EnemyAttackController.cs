using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;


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

    [SerializeField] private GameObject multiHitAttackEffectPrefab;

    [SerializeField] private Transform effectSpawnPoint;
    [SerializeField] private float effectDuration;

    [Header("予兆ライン")]
    [Tooltip("通常攻撃で、アニメ開始からパリィ受付(StartParryEvent)までの秒数(速度1倍のとき)")]
    [SerializeField] private float telegraphTime = 1.0f;
    [Tooltip("連続攻撃で、アニメ開始からStartMultiHitSequenceEventまでの秒数(速度1倍のとき)")]
    [SerializeField] private float multiHitTelegraphTime = 1.0f;

    [Header("連続攻撃設定")]
    private bool isMultiHitAttack;
    private int currentMultiHitParryCount;
    private float multiHitTimer;
    private bool isMultiHitFailed;
    private bool multiHitTimerStarted;
    public bool IsMultiHitAttack => isMultiHitAttack;

    // 現在の攻撃のパリィ受付フレーム数
    private int currentParryFrames;

    // 攻撃までの経過時間
    private float timer;

    // 現在攻撃中か
    private bool isAttacking;

    private float normalAnimatorSpeed;

    // Wave移行中かどうかを確認するための参照
    private PhaseManager phaseManager;

    // 連続攻撃成功イベント
    public event Action OnMultiHitSuccess;

    // 連続攻撃失敗イベント
    public event Action OnMultiHitFailure;

    private void Start()
    {
        // PhaseManagerを取得
        phaseManager = FindFirstObjectByType<PhaseManager>();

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
        // 連続攻撃中、制限時間を計測
        if (multiHitTimerStarted && !isMultiHitFailed)
        {
            multiHitTimer += Time.deltaTime;

            // 制限時間を超えたら失敗
            if (multiHitTimer >= attackData.MultiHitAttackTimeLimit)
            {
                multiHitTimerStarted = false;
                isMultiHitFailed = true;

                Debug.Log(
                    $"連続パリィ失敗！回数：{currentMultiHitParryCount}/" +
                    $"{attackData.MultiHitAttackParryCount}"
                );

                OnMultiHitFailure?.Invoke();

                isMultiHitAttack = false;
            }
        }

        // 攻撃中は次の攻撃を開始しない
        if (isAttacking || isMultiHitAttack)
        {
            return;
        }

        // Wave移行中は攻撃タイマーを進めない
        if (phaseManager != null && phaseManager.IsTransitioning)
        {
            return;
        }

        // 次の攻撃までタイマーを進める
        timer += Time.deltaTime;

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

        // 全難易度で使用可能な基本攻撃を登録する
        List<(string Trigger, int ParryFrames)> availableAttacks = new List<(string Trigger, int ParryFrames)>
    {
        ("Attack", attackData.attackParryFrames),
        ("PounceAttack", attackData.pounceAttackParryFrames),
        ("DownAttack", attackData.downAttackParryFrames)
    };

        // 5連続攻撃を候補に追加
        availableAttacks.Add((attackData.MultiHitAttackTrigger, 0));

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
        int randomIndex = UnityEngine.Random.Range(0, availableAttacks.Count);
        var selectedAttack = availableAttacks[randomIndex];

        // 連続攻撃が選択されたか判定
        isMultiHitAttack = selectedAttack.Trigger == attackData.MultiHitAttackTrigger;

        // 攻撃の種類に応じてエフェクトを切り替える
        if (isMultiHitAttack)
        {
            SpawnAttackEffect(multiHitAttackEffectPrefab, multiHitTelegraphTime);
        }
        else
        {
            SpawnAttackEffect(attackEffectPrefab, telegraphTime);
        }
        // 連続攻撃の状態を初期化
        if (isMultiHitAttack)
        {
            currentMultiHitParryCount = 0;
            multiHitTimer = 0f;
            isMultiHitFailed = false;
            multiHitTimerStarted = false;

            Debug.Log("5連続攻撃が選択された");
        }

        // 選ばれた攻撃に対応するパリィ受付フレーム数を設定する
        currentParryFrames = selectedAttack.ParryFrames;

        animator.SetTrigger(selectedAttack.Trigger);

        Debug.Log("使用可能な攻撃数：" + availableAttacks.Count);
        Debug.Log("敵の攻撃：" + selectedAttack.Trigger);
    }

    public void StartMultiHitSequenceEvent()
    {
        if (!isMultiHitAttack)
            return;

        currentMultiHitParryCount = 0;
        multiHitTimer = 0f;
        isMultiHitFailed = false;
        multiHitTimerStarted = true;

        Debug.Log("連続パリィ開始:3秒以内に5回振れ");
    }

    // Animation Event：パリィ受付開始
    public void StartParryEvent()
    {
        // 連続攻撃中は通常のパリィ受付を使わない
        if (isMultiHitAttack)
            return;

        parryReceiver.StartParryWindow();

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
        Debug.Log(
            $"攻撃終了！連続攻撃中：{isMultiHitAttack} / " +
            $"タイマー稼働中：{multiHitTimerStarted} / " +
            $"経過時間：{multiHitTimer:F2}秒"
        );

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
    private void SpawnAttackEffect(GameObject effectPrefab, float baseTelegraphTime)
    {
        if (effectPrefab == null)
        {
            Debug.LogWarning("攻撃エフェクトが設定されていません！");
            return;
        }

        GameObject effect = Instantiate(
            effectPrefab,
            effectSpawnPoint.position,
            effectSpawnPoint.rotation
        );

        // 予兆ラインなら、現在のモーション速度に合わせた長さを渡す
        if (effect.TryGetComponent(out AttackTelegraph telegraph))
        {
            float speed = Mathf.Max(0.01f, animator.speed);
            telegraph.Initialize(baseTelegraphTime / speed);
            return; // 自分で消えるので、Destroyは不要
        }

        Destroy(effect, effectDuration);
    }

    public void RegisterMultiHitSwing()
    {
        // 連続攻撃中でなければ何もしない
        if (!isMultiHitAttack || isMultiHitFailed || !multiHitTimerStarted)
            return;

        currentMultiHitParryCount++;

        Debug.Log(
            $"連続パリィ回数：{currentMultiHitParryCount}/" +
            $"{attackData.MultiHitAttackParryCount}"
        );

        // 必要回数に到達したら成功
        if (currentMultiHitParryCount >= attackData.MultiHitAttackParryCount)
        {
            multiHitTimerStarted = false;
            isMultiHitFailed = false;

            if (phaseManager != null)
            {
                EnemyStaminaController enemy = phaseManager.CurrentEnemy;

                if (enemy != null)
                {
                    enemy.TakeParryDamage();
                }
                else
                {
                    Debug.LogWarning("敵のスタミナ管理クラスが取得できません！");
                }
            }
            OnMultiHitSuccess?.Invoke();

            Debug.Log("5連続パリィ成功！");

            isMultiHitAttack = false;
        }
    }
}