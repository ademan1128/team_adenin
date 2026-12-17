using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    [Header("Animator")]
    [SerializeField] private Animator animator;

    [Header("受け流せたか判定")]
    [SerializeField] private EnemyParryReceiver enemyParryReceiver;

    [Header("Tail")]
    [SerializeField] private GameObject tail;


    private void Start()
    {
        // イベントを登録（購読）
        enemyParryReceiver.OnStartParryAnime += PlayParry;
        tail.SetActive(false);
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
