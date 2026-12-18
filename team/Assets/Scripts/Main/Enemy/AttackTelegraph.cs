using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// ゼンレスゾーンゼロ風の「攻撃予兆ライン」。
/// 金色のラインが太くパッと出て、攻撃タイミングに向けて細くなっていく。
/// 使い方: 空のGameObjectにアタッチしてPrefab化 → EnemyAttackControllerのattackEffectPrefabに設定。
/// Instantiateされると自動再生し、終わったら自分で消える。
/// 総再生時間 = duration + fadeOutTime なので、EnemyAttackControllerのeffectDurationはそれ以上にする。
/// </summary>
public class AttackTelegraph : MonoBehaviour
{
    [Header("タイミング")]
    [Tooltip("出現してから攻撃が当たるまでの秒数")]
    public float duration = 1.0f;
    [Tooltip("ヒット後にフェードアウトする秒数")]
    public float fadeOutTime = 0.12f;
    [Tooltip("出現時にフェードインする秒数(パッと出すなら小さく)")]
    public float fadeInTime = 0.04f;

    [Header("線の形")]
    [Tooltip("各ラインの角度(度)。0=横, 90=縦。十字なら 0,90")]
    public float[] lineAngles = { 0f, 90f };
    [Tooltip("ラインの全長")]
    public float length = 20f;
    [Tooltip("最初の太さ")]
    public float startWidth = 0.35f;
    [Tooltip("攻撃直前の太さ(髪の毛くらい細く)")]
    public float endWidth = 0.01f;
    [Tooltip("太さの変化カーブ。横軸=経過(0-1) 縦軸=0で太い,1で細い。最初に急に細くなるイーズアウトが近い")]
    public AnimationCurve thinCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 3f),
        new Keyframe(1f, 1f, 0f, 0f));

    [Header("見た目")]
    public Color glowColor = new Color(1f, 0.62f, 0.05f, 1f);   // 外側の金色
    public Color coreColor = new Color(1f, 0.95f, 0.7f, 1f);    // 中心の白っぽい光
    [Tooltip("Bloomを効かせたい時に上げる(HDR)")]
    public float intensity = 1.5f;
    [Tooltip("外側グローの太さ倍率")]
    public float glowWidthScale = 2.2f;
    [Tooltip("空ならSprites/Defaultを自動使用。加算合成のマテリアルを入れると光っぽくなる")]
    public Material material;

    [Header("プレハブ用")]
    [Tooltip("生成された瞬間に自動で再生する(Instantiateで使うならON)")]
    public bool playOnStart = true;
    [Tooltip("演出が終わったら自分自身を削除する")]
    public bool destroyOnFinished = true;

    [Header("追従")]
    public Transform followTarget;   // 設定すると、その位置を中心にラインが追従
    public Vector3 offset;

    [Header("イベント")]
    public UnityEvent onHitTiming;   // 攻撃が当たる瞬間(ここでダメージ判定や攻撃アニメを呼ぶ)
    public UnityEvent onFinished;

    class Line { public LineRenderer glow, core; public float angle; }
    Line[] lines;
    Coroutine running;

    void Awake()
    {
        BuildLines();
        SetVisible(false);
    }

    void Start()
    {
        if (playOnStart) Play();
    }

    void BuildLines()
    {
        if (material == null)
            material = new Material(Shader.Find("Sprites/Default")); // 頂点カラーが効く

        lines = new Line[lineAngles.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            lines[i] = new Line
            {
                angle = lineAngles[i],
                glow = CreateRenderer("Glow" + i, 0),
                core = CreateRenderer("Core" + i, 1)
            };
        }
    }

    LineRenderer CreateRenderer(string n, int order)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.sharedMaterial = material;
        lr.alignment = LineAlignment.View;     // 常にカメラの方を向く
        lr.numCapVertices = 4;
        lr.sortingOrder = 100 + order;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        return lr;
    }

    /// <summary>生成直後(Startより前)に呼ぶと、予兆の長さを上書きできる</summary>
    public void Initialize(float telegraphDuration)
    {
        duration = Mathf.Max(0.05f, telegraphDuration);
    }

    [ContextMenu("Play")]
    public void Play()
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Run());
    }

    public void Play(Transform target)
    {
        followTarget = target;
        Play();
    }

    IEnumerator Run()
    {
        SetVisible(true);
        float t = 0f;

        // ① 予兆フェーズ: 太い → 細い
        while (t < duration)
        {
            t += Time.deltaTime;
            float n = Mathf.Clamp01(t / duration);
            float thin = thinCurve.Evaluate(n);
            float width = Mathf.Lerp(startWidth, endWidth, thin);
            float alpha = fadeInTime > 0f ? Mathf.Clamp01(t / fadeInTime) : 1f;
            Apply(width, alpha);
            yield return null;
        }

        // ② ヒットの瞬間
        onHitTiming?.Invoke();

        // ③ フェードアウト
        float f = 0f;
        while (f < fadeOutTime)
        {
            f += Time.deltaTime;
            Apply(endWidth, 1f - Mathf.Clamp01(f / fadeOutTime));
            yield return null;
        }

        SetVisible(false);
        running = null;
        onFinished?.Invoke();
        if (destroyOnFinished) Destroy(gameObject);
    }

    void Apply(float width, float alpha)
    {
        Vector3 center = (followTarget != null ? followTarget.position : transform.position) + offset;

        foreach (var l in lines)
        {
            // ラインの向き(ローカルのXY平面上で回転)
            Vector3 dir = Quaternion.AngleAxis(l.angle, transform.forward) * transform.right;
            Vector3 a = center - dir * (length * 0.5f);
            Vector3 b = center + dir * (length * 0.5f);

            Style(l.glow, a, b, width * glowWidthScale, glowColor, alpha * 0.55f);
            Style(l.core, a, b, width, coreColor, alpha);
        }
    }

    void Style(LineRenderer lr, Vector3 a, Vector3 b, float width, Color c, float alpha)
    {
        lr.SetPosition(0, a);
        lr.SetPosition(1, b);
        lr.startWidth = lr.endWidth = width;

        Color col = c * intensity;
        col.a = alpha;
        lr.startColor = lr.endColor = col;
    }

    void SetVisible(bool v)
    {
        if (lines == null) return;
        foreach (var l in lines) { l.glow.enabled = v; l.core.enabled = v; }
    }
}