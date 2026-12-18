using UnityEngine;

public class TutorialStaminaController : MonoBehaviour
{
    [Header("スタミナ設定")]
    [SerializeField] private float _maxStamina = 100f;
    [SerializeField] private float _swingCost = 10f;
    [SerializeField] private float _recoverySpeed = 5f;

    public float CurrentStamina { get; private set; }
    public float StaminaNormalized => CurrentStamina / _maxStamina;

    private void Start()
    {
        CurrentStamina = _maxStamina;
    }

    private void Update()
    {
        CurrentStamina += _recoverySpeed * Time.deltaTime;
        CurrentStamina = Mathf.Clamp(CurrentStamina, 0f, _maxStamina);
    }

    public bool ConsumeStamina()
    {
        float cost = GetStaminaCost();

        if (CurrentStamina < cost)
        {
            return false;
        }

        CurrentStamina -= cost;

        Debug.Log("スタミナ消費量：" + cost);

        return true;
    }

    private float GetStaminaCost()
    {
        // 難易度データが存在しない場合でも通常の消費量で動作させる
        if (DifficultyManager.Instance == null || DifficultyManager.Instance.CurrentData == null)
        {
            return _swingCost;
        }

        // 難易度ごとの補正値を反映する
        return _swingCost * DifficultyManager.Instance.CurrentData.StaminaCostMultiplier;
    }
}