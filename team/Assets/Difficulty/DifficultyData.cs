using UnityEngine;

[CreateAssetMenu(fileName = "DifficultyData", menuName = "Game/Difficulty Data")]
public class DifficultyData : ScriptableObject
{
    [Header("難易度名")]
    [SerializeField] private string _difficultyName = "Normal";

    [Header("スタミナ設定")]
    [SerializeField, Min(0f)] private float _staminaCostMultiplier = 1f;

    [Header("モーション設定")]
    [SerializeField, Min(0.01f)] private float _enemyMotionSpeed = 1f;

    [Header("ダメージ設定")]
    [SerializeField, Min(0f)] private float _enemyDamageMultiplier = 1f;
    [SerializeField, Min(0f)] private float _playerDamageMultiplier = 1f;

    [Header("パリィ設定")]
    [SerializeField, Min(0.01f)] private float _parryWindowMultiplier = 1f;

    [Header("追加攻撃設定")]
    [SerializeField] private bool _enableAdditionalAttack;
    [SerializeField] private bool _enableSpecialAttack;

    public string DifficultyName => _difficultyName;
    public float StaminaCostMultiplier => _staminaCostMultiplier;
    public float EnemyMotionSpeed => _enemyMotionSpeed;
    public float EnemyDamageMultiplier => _enemyDamageMultiplier;
    public float PlayerDamageMultiplier => _playerDamageMultiplier;
    public float ParryWindowMultiplier => _parryWindowMultiplier;
    public bool EnableAdditionalAttack => _enableAdditionalAttack;
    public bool EnableSpecialAttack => _enableSpecialAttack;
}