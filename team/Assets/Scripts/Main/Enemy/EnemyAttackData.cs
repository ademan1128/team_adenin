using UnityEngine;

[CreateAssetMenu(fileName = "EnemyAttackData", menuName = "Game/Enemy Attack Data")]
public class EnemyAttackData : ScriptableObject
{
    [Header("ƒtƒŒ[ƒ€ƒŒ[ƒg")]
    public float frameRate;

    [Header("’ÊíUŒ‚")]
    public int attackParryFrames;

    [Header("”ò‚Ñ‚©‚©‚èUŒ‚")]
    public int pounceAttackParryFrames;

    [Header("‰º’iUŒ‚")]
    public int downAttackParryFrames;

    [Header("’Ç‰ÁUŒ‚")]
    [SerializeField] private string _additionalAttackTrigger;
    [SerializeField, Min(0)] private int _additionalAttackParryFrames;

    [Header("•KŽE‹Z")]
    [SerializeField] private string _specialAttackTrigger;
    [SerializeField, Min(0)] private int _specialAttackParryFrames;

    [Header("5˜A‘±UŒ‚")]
    [SerializeField] private string _multiHitAttackTrigger = "MultiHitAttack";

    [SerializeField, Min(1)]private int _multiHitAttackParryCount = 5;
    [SerializeField, Min(0.1f)]private float _multiHitAttackTimeLimit = 3;
    [SerializeField, Min(0.01f)]private float _multiHitParryWindow = 0.2f;

    public float MultiHitParryWindow => _multiHitParryWindow;

    public string MultiHitAttackTrigger => _multiHitAttackTrigger;
    public int MultiHitAttackParryCount => _multiHitAttackParryCount;
    public float MultiHitAttackTimeLimit => _multiHitAttackTimeLimit;

    // “G‚²‚Æ‚ÉˆÙ‚È‚é’Ç‰Á‹Z‚ðÝ’è‚Å‚«‚é‚æ‚¤‚É‚·‚é
    public string AdditionalAttackTrigger => _additionalAttackTrigger;
    public int AdditionalAttackParryFrames => _additionalAttackParryFrames;

    public string SpecialAttackTrigger => _specialAttackTrigger;
    public int SpecialAttackParryFrames => _specialAttackParryFrames;
}