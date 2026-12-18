using UnityEngine;
using UnityEngine.InputSystem;

public class MouseInputDetector : MonoBehaviour
{
    [Header("マウスの振り判定")]
    [SerializeField] private float swingSpeedThreshold;

    [Header("パリィ受付時間")]
    [SerializeField] private float parryWindow;

    [Header("スイング再判定までの時間")]
    [SerializeField] private float swingCooldown;

    private float nextSwingTime;

    [Header("スタミナ管理")]
    [SerializeField] private StaminaController staminaController;

    [Header("フェーズ管理")]
    [SerializeField] private PhaseManager phaseManager;

    [Header("アニメーター同期")]
    [SerializeField] private PlayerAnimationController playerAnimationController;

    private Vector2 currentMousePosition;
    private Vector2 previousMousePosition;
    private Vector2 mouseDelta;
    private Vector2 mouseDirection;

    private float mouseSpeed;

    private bool wasSwinging;

    public bool IsSwinging { get; private set; }

    private float lastSwingTime = float.NegativeInfinity;

    public Vector2 MouseDirection => mouseDirection;

    public float MouseSpeed => mouseSpeed;

    public bool IsParryWindowActive =>
        Time.time - lastSwingTime <= parryWindow;

    [Header("SP管理")]
    [SerializeField] private SpecialMoveController specialMoveController;

    [Header("デバッグ専用")]
    [SerializeField] private GameObject debugbox;


    private void Start()
    {
        if (Mouse.current == null)
        {
            Debug.LogWarning("マウスが認識されていません");
            return;
        }

        if (phaseManager == null)
        {
            phaseManager = FindFirstObjectByType<PhaseManager>();
        }

        previousMousePosition = Mouse.current.position.ReadValue();
    }

    private void OnGUI()
    {
        GUI.Label(new Rect(10, 10, 400, 30), $"Speed: {mouseSpeed:F2}  FPS: {1f / Time.deltaTime:F0}");
    }

    private void Update()
    {
        if (Mouse.current == null)
            return;

        // Wave移行中は操作を受け付けない
        // マウス位置だけは更新し続ける（移行終了直後に誤ってスイング判定されるのを防ぐ）
        if (phaseManager != null && phaseManager.IsTransitioning)
        {
            previousMousePosition = Mouse.current.position.ReadValue();
            IsSwinging = false;
            wasSwinging = false;

            //if (debugbox != null)
            //{
            //    debugbox.SetActive(false);
            //}

            return;
        }

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            specialMoveController.TryActivateSpecialMove();
        }

        currentMousePosition = Mouse.current.position.ReadValue();

        mouseDelta = currentMousePosition - previousMousePosition;

        mouseSpeed = (mouseDelta.magnitude / Screen.height) /
            Mathf.Max(Time.deltaTime, 0.0001f);

        if (mouseDelta.sqrMagnitude > 0f)
        {
            mouseDirection = mouseDelta.normalized;
        }
        else
        {
            mouseDirection = Vector2.zero;
        }

        IsSwinging = mouseSpeed >= swingSpeedThreshold;

        if (IsSwinging && !wasSwinging && Time.time >= nextSwingTime)
        {

            float currentCooldown = swingCooldown;

            if (phaseManager != null &&
                phaseManager.CurrentEnemyAttackController != null &&
                phaseManager.CurrentEnemyAttackController.IsMultiHitAttack)
            {
                currentCooldown = 0.05f;
            }

            nextSwingTime = Time.time + currentCooldown;

            if (staminaController.ConsumeStamina())
            {
                //ここでアニメーションを再生する
                playerAnimationController.OnMouseSwing();

                lastSwingTime = Time.time;

                Debug.Log("マウススイング成功！");

                EnemyAttackController attackController = null;

                if (phaseManager != null)
                {
                    attackController = phaseManager.CurrentEnemyAttackController;
                }

                // 連続攻撃中なら専用カウント
                if (attackController != null && attackController.IsMultiHitAttack)
                {
                    attackController.RegisterMultiHitSwing();
                }
                else
                {
                    // 通常攻撃なら今まで通りパリィ判定
                    EnemyParryReceiver receiver = null;

                    if (phaseManager != null)
                    {
                        receiver = phaseManager.CurrentEnemyParryReceiver;
                    }

                    if (receiver != null)
                    {
                        if (receiver.TryParry())
                            Debug.Log("敵へのパリィ成功");
                    }
                    else
                    {
                        Debug.LogWarning("Receiverがnullです");
                    }
                }
            }
        }

        // 毎フレームマウス位置を更新
        previousMousePosition = currentMousePosition;
        wasSwinging = IsSwinging;

        //if (debugbox != null)
        //{
        //    debugbox.SetActive(IsParryWindowActive);
        //}
    }
}