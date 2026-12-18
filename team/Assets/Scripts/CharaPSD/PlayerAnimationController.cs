using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    [Header("Animator")]
    [SerializeField] private Animator animator;

    // PhaseManagerから現在の敵を受け取る
    private EnemyParryReceiver enemyParryReceiver;

    [Header("Tail")]
    [SerializeField] private GameObject tail;


    private void Start()
    {
        tail.SetActive(false);
    }

    // 有効になったときにイベント登録
    private void OnEnable()
    {
        if (enemyParryReceiver != null)
        {
            enemyParryReceiver.OnStartParryAnime -= PlayParry;
            enemyParryReceiver.OnStartParryAnime += PlayParry;
        }
    }

    // 無効になったときにイベント解除
    private void OnDisable()
    {
        if (enemyParryReceiver != null)
        {
            enemyParryReceiver.OnStartParryAnime -= PlayParry;
        }
    }

    // PhaseManagerから現在の敵を受け取る
    public void SetEnemyParryReceiver(EnemyParryReceiver receiver)
    {
        // 古い敵のイベント登録を解除
        if (enemyParryReceiver != null)
        {
            enemyParryReceiver.OnStartParryAnime -= PlayParry;
        }

        // 新しい敵を設定
        enemyParryReceiver = receiver;

        // 新しい敵のイベントを登録
        if (enemyParryReceiver != null)
        {
            enemyParryReceiver.OnStartParryAnime += PlayParry;
        }
    }

    public void StartGuard()
    {
        animator.SetTrigger("kamae");
    }

    public void PlayParry()
    {
        tail.SetActive(true);
        animator.SetTrigger("ukenagasi");
    }

    public void ReturnToGuard()
    {
        tail.SetActive(false);

        animator.SetTrigger("zansinkarakamae");
    }

    public void OnMouseSwing()
    {
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        // Idle
        if (state.IsName("待機"))
        {

            StartGuard();
        }
        if (state.IsName("残心") || (state.IsName("受け流し")))
        {
            ReturnToGuard();
        }
    }
}