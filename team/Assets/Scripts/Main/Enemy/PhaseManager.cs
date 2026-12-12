using UnityEngine;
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

    [Header("フェーズ設定")]
    [SerializeField] private PhaseData[] phases;

    [Header("Wave演出")]
    [SerializeField] private WaveTransitionUI waveTransitionUI;

    [Header("プレイヤー設定")]
    [SerializeField] private GameObject playerVisualRoot;

    [Header("パリィ設定")]
    [SerializeField] private ParryComboManager parryComboManager;


    // 現在のフェーズ
    private int currentPhase = 1;

    // 残りの敵数
    private int remainingEnemies = 0;

    // フェーズ移行中か
    private bool isChangingPhase = false;

    // ゲームクリア状態
    public bool IsGameClear { get; private set; }

    // 現在戦闘中の敵
    public EnemyStaminaController CurrentEnemy { get; private set; }

    // 現在戦闘中の敵のパリィReceiver
    public EnemyParryReceiver CurrentEnemyParryReceiver { get; private set; }

    // 現在戦闘中の敵の攻撃コントローラー
    public EnemyAttackController CurrentEnemyAttackController { get; private set; }

    // SpriteRendererの元の状態を保存
    private Dictionary<SpriteRenderer, bool> spriteRendererStates =
        new Dictionary<SpriteRenderer, bool>();


    // ゲーム開始
    private void Start()
    {
        if (phases == null || phases.Length == 0)
        {
            Debug.LogError("フェーズが設定されていません！");
            return;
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
        // プレイヤーと敵の見た目を非表示
        SetBattleVisualsVisible(false);

        // WAVE 1 / 3 を表示
        yield return waveTransitionUI.PlayWave(
            currentPhase,
            phases.Length
        );

        // 最初のフェーズ開始
        StartPhase(currentPhase);

        // キャラクターの見た目を表示
        SetBattleVisualsVisible(true);
    }


    // フェーズ開始
    private void StartPhase(int phase)
    {
        if (phase < 1 || phase > phases.Length)
            return;

        PhaseData data = phases[phase - 1];

        // 背景をすべて非表示
        foreach (PhaseData p in phases)
        {
            if (p.background != null)
                p.background.SetActive(false);
        }

        // 現在の背景を表示
        if (data.background != null)
            data.background.SetActive(true);


        // 全敵を非表示
        foreach (PhaseData p in phases)
        {
            foreach (GameObject enemy in p.enemies)
            {
                if (enemy != null)
                    enemy.SetActive(false);
            }
        }


        // 全敵UIを非表示
        foreach (PhaseData p in phases)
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
                    enemy.name +
                    " にEnemyStaminaControllerがありません"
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


        // 対応する敵UIを表示
        if (data.enemyUI != null)
        {
            data.enemyUI.SetActive(true);
        }


        Debug.Log(data.phaseName + " 開始！");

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


    // フェーズ移行
    private IEnumerator ChangePhase()
    {
        isChangingPhase = true;

        // 最終フェーズ確認
        if (currentPhase >= phases.Length)
        {
            Debug.Log("全フェーズ終了！ゲームクリア！");

            IsGameClear = true;

            yield break;
        }


        // プレイヤーと敵の見た目を非表示
        SetBattleVisualsVisible(false);


        // 次のフェーズへ
        currentPhase++;

        Debug.Log("次のWaveへ移行します");


        // 次のWave表示
        yield return waveTransitionUI.PlayWave(
            currentPhase,
            phases.Length
        );

        // バナーが消えた後に次の敵を出現
        StartPhase(currentPhase);


        // プレイヤーと敵の見た目を表示
        SetBattleVisualsVisible(true);


        Debug.Log("WAVE " + currentPhase + " 開始！");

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

            // 全フェーズの敵のスプライトを取得
            foreach (PhaseData phase in phases)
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
        if (phases == null)
            return;

        foreach (PhaseData phase in phases)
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
