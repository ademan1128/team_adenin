using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class PhaseManager : MonoBehaviour
{
    [System.Serializable]
    public class PhaseData
    {
        [Header("フェーズ名")]
        public string phaseName;

        [Header("出現する敵")]
        public GameObject[] enemies;

        [Header("背景")]
        public GameObject background;

        [Header("敵専用UI")]
        public GameObject enemyUI;
    }

    // ステージ（フェーズの集まり）
    [System.Serializable]
    public class StageData
    {
        [Header("ステージ名")]
        public string stageName;

        [Header("このステージのフェーズ（Wave）")]
        public PhaseData[] phases;
    }

    [Header("ステージ設定")]
    [SerializeField] private StageData[] stages;   // 変更 sphases → stages

    // Wave切り替え前の待ち時間
    [Header("Wave移行設定")]
    [SerializeField] private float waveChangeDelay = 1f;   // 敵を倒してから次のWaveパネルが出るまでの待ち時間（秒）

    [Header("ステージ移行設定")]
    [SerializeField] public float stageChangeDelay = 5f;   // 次のステージまでの待ち時間（秒）

    // ゲームクリア時の設定
    [Header("ゲームクリア設定")]
    [SerializeField] private string clearSceneName = "ClearScene";   // クリア後に移動するシーン名
    [SerializeField] private float clearSceneDelay = 1f;             // 移動までの待ち時間（秒）

    [Header("Wave演出")]
    [SerializeField] private WaveTransitionUI waveTransitionUI;

    [Header("プレイヤー設定")]
    [SerializeField] private GameObject playerVisualRoot;

    // ステージ移行時にHPを回復する
    [SerializeField] private HealthGauge healthGauge;

    [Header("パリィ設定")]
    [SerializeField] private ParryComboManager parryComboManager;
    // プレイヤーのパリィモーション用
    [SerializeField] private PlayerAnimationController playerAnimationController;


    // 現在のステージ（1始まり）
    private int currentStage = 1;

    // 現在のフェーズ（ステージ内で1始まり）
    private int currentPhase = 1;

    // 残りの敵数
    private int remainingEnemies = 0;

    // フェーズ移行中か
    private bool isChangingPhase = false;

    // ゲームクリア状態
    public bool IsGameClear { get; private set; }

    // Wave・ステージ移行中（バナー表示中・待機中）か。プレイヤー操作・敵攻撃の停止に使う
    public bool IsTransitioning { get; private set; }

    // 外部（UIなど）から現在位置を見られるようにする
    public int CurrentStage => currentStage;
    public int CurrentPhase => currentPhase;

    // 現在戦闘中の敵
    public EnemyStaminaController CurrentEnemy { get; private set; }

    // 現在戦闘中の敵のパリィReceiver
    public EnemyParryReceiver CurrentEnemyParryReceiver { get; private set; }

    // 現在戦闘中の敵の攻撃コントローラー
    public EnemyAttackController CurrentEnemyAttackController { get; private set; }

    // SpriteRendererの元の状態を保存
    private Dictionary<SpriteRenderer, bool> spriteRendererStates =
        new Dictionary<SpriteRenderer, bool>();


    // 現在のステージのフェーズ一覧
    private PhaseData[] CurrentPhases => stages[currentStage - 1].phases;

    // 全ステージの全フェーズを順に返す（背景・敵・UIの一括非表示などに使う）
    private IEnumerable<PhaseData> AllPhases()
    {
        foreach (StageData stage in stages)
        {
            if (stage == null || stage.phases == null)
                continue;

            foreach (PhaseData phase in stage.phases)
            {
                if (phase != null)
                    yield return phase;
            }
        }
    }


    // ゲーム開始
    private void Start()
    {
        // 未設定ならシーンからHealthGaugeを探す
        if (healthGauge == null)
        {
            healthGauge = FindFirstObjectByType<HealthGauge>();
        }

        if (stages == null || stages.Length == 0)
        {
            Debug.LogError("ステージが設定されていません！");
            return;
        }

        foreach (StageData stage in stages)
        {
            if (stage == null || stage.phases == null || stage.phases.Length == 0)
            {
                Debug.LogError("フェーズが設定されていないステージがあります！");
                return;
            }
        }

        if (waveTransitionUI == null)
        {
            Debug.LogError("WaveTransitionUIが設定されていません！");
            return;
        }

        // 最初のWave表示から開始
        StartCoroutine(StartGame());
    }


    // ゲーム開始処理
    private IEnumerator StartGame()
    {
        IsTransitioning = true;

        // プレイヤーと敵の見た目を非表示
        SetBattleVisualsVisible(false);

        // WAVE 1 / 3 を表示
        yield return waveTransitionUI.PlayWave(
            currentPhase,
            CurrentPhases.Length
        );

        // 最初のフェーズ開始
        StartPhase(currentPhase);

        // キャラクターの見た目を表示
        SetBattleVisualsVisible(true);

        IsTransitioning = false;
    }


    // フェーズ開始
    private void StartPhase(int phase)
    {
        PhaseData[] phasesInStage = CurrentPhases;

        if (phase < 1 || phase > phasesInStage.Length)
            return;

        PhaseData data = phasesInStage[phase - 1];

        // 背景をすべて非表示（全ステージ分）
        foreach (PhaseData p in AllPhases())
        {
            if (p.background != null)
                p.background.SetActive(false);
        }

        // 現在の背景を表示
        if (data.background != null)
            data.background.SetActive(true);


        // 全敵を非表示（全ステージ分）
        foreach (PhaseData p in AllPhases())
        {
            foreach (GameObject enemy in p.enemies)
            {
                if (enemy != null)
                    enemy.SetActive(false);
            }
        }


        // 全敵UIを非表示（全ステージ分）
        foreach (PhaseData p in AllPhases())
        {
            if (p.enemyUI != null)
                p.enemyUI.SetActive(false);
        }


        // 現在の敵をリセット
        CurrentEnemy = null;
        CurrentEnemyParryReceiver = null;
        CurrentEnemyAttackController = null;

        remainingEnemies = 0;


        // 現在のフェーズの敵を有効化
        foreach (GameObject enemy in data.enemies)
        {
            if (enemy == null)
                continue;

            enemy.SetActive(true);

            EnemyStaminaController controller =
                enemy.GetComponent<EnemyStaminaController>();

            EnemyAttackController attackController =
                enemy.GetComponentInChildren<EnemyAttackController>(true);

            if (CurrentEnemyAttackController == null)
            {
                CurrentEnemyAttackController = attackController;
            }
            if (controller != null)
            {
                // 敵のステータス初期化
                controller.Initialize();

                // 敵を登録
                RegisterEnemy(controller);

                // 現在の敵を設定
                if (CurrentEnemy == null)
                {
                    CurrentEnemy = controller;
                }
            }
            else
            {
                Debug.LogWarning(
                    enemy.name + " にEnemyStaminaControllerがありません"
                );
            }

            // 敵のパリィReceiverを取得
            EnemyParryReceiver receiver =
                enemy.GetComponentInChildren<EnemyParryReceiver>(true);

            // 現在の敵のReceiverを設定
            if (CurrentEnemyParryReceiver == null)
            {
                CurrentEnemyParryReceiver = receiver;
            }
        }


        // ParryComboManagerに現在の敵を渡す
        if (parryComboManager != null)
        {
            parryComboManager.SetEnemyParryReceiver(
                CurrentEnemyParryReceiver
            );
        }

        // PlayerAnimationControllerにも現在の敵を渡す
        if (playerAnimationController != null)
        {
            playerAnimationController.SetEnemyParryReceiver(
                CurrentEnemyParryReceiver
            );
        }


        // 対応する敵UIを表示
        if (data.enemyUI != null)
        {
            data.enemyUI.SetActive(true);
        }


        Debug.Log("ステージ" + currentStage + "：" + data.phaseName + " 開始！");

        if (remainingEnemies == 0)
        {
            Debug.LogWarning(
                "このフェーズには有効な敵が登録されていません！"
            );
        }
    }


    // 敵を登録
    private void RegisterEnemy(EnemyStaminaController enemy)
    {
        // イベントの二重登録防止
        enemy.OnDeath -= EnemyDefeated;
        enemy.OnDeath += EnemyDefeated;

        remainingEnemies++;

        Debug.Log("敵登録：残り敵数 " + remainingEnemies);
    }


    // 敵が倒されたとき
    private void EnemyDefeated()
    {
        if (isChangingPhase || IsGameClear)
            return;

        remainingEnemies--;

        Debug.Log("敵を撃破！残り：" + remainingEnemies);

        // 全敵撃破
        if (remainingEnemies <= 0)
        {
            StartCoroutine(ChangePhase());
        }
    }


    // フェーズ・ステージ移行
    private IEnumerator ChangePhase()
    {
        isChangingPhase = true;

        // ステージ内に次のWaveがある場合
        if (currentPhase < CurrentPhases.Length)
        {
            // 先に移行中にして、待機中も操作・敵攻撃を止める
            IsTransitioning = true;

            // 倒した余韻のための待ち時間（倒れた敵はそのまま見える）
            yield return new WaitForSeconds(waveChangeDelay);

            // プレイヤーと敵の見た目を非表示
            SetBattleVisualsVisible(false);

            // 次のフェーズへ
            currentPhase++;

            Debug.Log("次のWaveへ移行します");

            // 次のWave表示
            yield return waveTransitionUI.PlayWave(
                currentPhase,
                CurrentPhases.Length
            );

            // バナーが消えた後に次の敵を出現
            StartPhase(currentPhase);

            // プレイヤーと敵の見た目を表示
            SetBattleVisualsVisible(true);

            Debug.Log("WAVE " + currentPhase + " 開始！");

            IsTransitioning = false;
            isChangingPhase = false;

            yield break;
        }

        // 最終ステージの最終Wave → ゲームクリア
        if (currentStage >= stages.Length)
        {
            Debug.Log("全ステージ終了！ゲームクリア！");

            IsGameClear = true;

            // 待機中も操作・敵攻撃を止める
            IsTransitioning = true;

            // 指定時間待ってからクリアシーンへ
            yield return new WaitForSeconds(clearSceneDelay);

            SceneManager.LoadScene(clearSceneName);

            yield break;
        }

        // 次のステージへ
        IsTransitioning = true;

        Debug.Log("ステージ" + currentStage + "クリア！" + stageChangeDelay + "秒後に次のステージへ");

        // 待機中は操作・敵攻撃が止まる（倒れた敵はそのまま見える）
        yield return new WaitForSeconds(stageChangeDelay);

        // プレイヤーと敵の見た目を非表示
        SetBattleVisualsVisible(false);

        // 次のステージのWave 1へ
        currentStage++;
        currentPhase = 1;

        // プレイヤーのHPを全回復
        if (healthGauge != null)
        {
            healthGauge.ResetHealth();
        }

        Debug.Log("ステージ" + currentStage + "へ移行します");

        // WAVE 1 / N を表示
        yield return waveTransitionUI.PlayWave(
            currentPhase,
            CurrentPhases.Length
        );

        // バナーが消えた後に次の敵を出現
        StartPhase(currentPhase);

        // プレイヤーと敵の見た目を表示
        SetBattleVisualsVisible(true);

        IsTransitioning = false;
        isChangingPhase = false;
    }

    // キャラクターの見た目を非表示・表示
    private void SetBattleVisualsVisible(bool visible)
    {
        // 非表示にする
        if (!visible)
        {
            spriteRendererStates.Clear();

            // プレイヤーのスプライトを取得
            if (playerVisualRoot != null)
            {
                SpriteRenderer[] playerSprites =
                    playerVisualRoot.GetComponentsInChildren<SpriteRenderer>(true);

                foreach (SpriteRenderer sprite in playerSprites)
                {
                    if (sprite == null)
                        continue;

                    if (spriteRendererStates.ContainsKey(sprite))
                        continue;

                    spriteRendererStates[sprite] = sprite.enabled;

                    sprite.enabled = false;
                }
            }

            // 全ステージ・全フェーズの敵のスプライトを取得
            foreach (PhaseData phase in AllPhases())
            {
                foreach (GameObject enemy in phase.enemies)
                {
                    if (enemy == null)
                        continue;

                    SpriteRenderer[] enemySprites =
                        enemy.GetComponentsInChildren<SpriteRenderer>(true);

                    foreach (SpriteRenderer sprite in enemySprites)
                    {
                        if (sprite == null)
                            continue;

                        if (spriteRendererStates.ContainsKey(sprite))
                            continue;

                        // 元の状態を保存
                        spriteRendererStates[sprite] = sprite.enabled;

                        // 非表示
                        sprite.enabled = false;
                    }
                }
            }
        }

        // 表示する
        else
        {
            foreach (var state in spriteRendererStates)
            {
                if (state.Key != null)
                {
                    // 元の表示状態に戻す
                    state.Key.enabled = state.Value;
                }
            }

            spriteRendererStates.Clear();
        }
    }

    private void OnDestroy()
    {
        // 敵のイベント登録解除
        if (stages == null)
            return;

        foreach (PhaseData phase in AllPhases())
        {
            foreach (GameObject enemy in phase.enemies)
            {
                if (enemy == null)
                    continue;

                EnemyStaminaController controller =
                    enemy.GetComponent<EnemyStaminaController>();

                if (controller != null)
                {
                    controller.OnDeath -= EnemyDefeated;
                }
            }
        }
    }
}