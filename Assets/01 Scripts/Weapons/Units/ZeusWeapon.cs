using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 제우스: 고대타입 / 지속피해를 입히는 관통광선 발사.
/// 광선은 Duration 동안 유지되며 TickInterval 마다 광선에 닿은 모든 적에게 피해 (관통).
/// 광선은 가장 가까운 적을 부드럽게 따라가고, 화면 좌우 벽에서 반사될 수 있다.
///
/// 카드 대응:
///  광선 정렬        Duration +40%
///  반사광선         Bounce +1 (반사마다 피해 -20%)
///  출력 증폭        Damage +50%
///  와이퍼광선       Special: WiperBeam (좌우로 쓸고 지나가는 광선 추가)
///  과출력(진급)     Duration +100%, FireRate +20%
///  출력 강화(진급)  Area +100% (너비)
///  보조광선         SubProjectileCount +1 (다른 적을 노리는 약한 광선 추가)
/// </summary>
public class ZeusWeapon : WeaponBase
{
    [Header("Beam")]
    [Tooltip("광선이 나가는 위치 (없으면 이 오브젝트 위치)")]
    [SerializeField] private Transform firePoint;
    [Tooltip("광선을 그릴 머티리얼 (비우면 Sprites/Default 사용)")]
    [SerializeField] private Material beamMaterial;
    [SerializeField] private Color beamColor = new(0.55f, 0.85f, 1f, 1f);
    [SerializeField] private Color subBeamColor = new(0.55f, 0.85f, 1f, 0.6f);
    [SerializeField] private int sortingOrder = 50;
    [Tooltip("Area 1 일 때 광선 너비")]
    [SerializeField] private float baseWidth = 0.35f;
    [SerializeField] private float maxLength = 30f;
    [Tooltip("광선이 타겟을 따라가는 속도")]
    [SerializeField] private float trackSharpness = 6f;
    [Tooltip("적 판정 반경 (적 크기의 절반 정도)")]
    [SerializeField] private float enemyRadius = 0.45f;

    [Header("Bounce")]
    [Tooltip("반사될 때마다 피해 감소 비율")]
    [SerializeField] private float bounceDamagePenalty = 0.2f;

    [Header("Wiper")]
    [Tooltip("와이퍼광선이 위쪽 기준 좌우로 움직이는 각도")]
    [SerializeField] private float wiperSweepAngle = 60f;
    [Tooltip("광선 유지 시간 동안 왕복 횟수")]
    [SerializeField] private float wiperSweepsPerDuration = 1f;
    [SerializeField] private float wiperDamageRatio = 0.7f;

    [Header("Sub Beam")]
    [SerializeField] private float subBeamDamageRatio = 0.5f;
    [SerializeField] private float subBeamWidthRatio = 0.6f;

    [Tooltip("광선 방향으로 회전시킬 오브젝트 (선택)")]
    [SerializeField] private Transform rotateToBeam;

    private enum BeamKind { Main, Sub, Wiper }

    private class Beam
    {
        public LineRenderer line;
        public BeamKind kind;
        public Enemy target;
        public Vector2 direction;
        public float damageRatio;
        public readonly List<Vector2> points = new();
    }

    private readonly List<Beam> beams = new();   // 생성해 둔 전체 (재사용)
    private int activeBeamCount;
    private float cooldown = 0.5f;
    private float activeTimer;     // 남은 광선 유지 시간
    private float activeDuration;  // 이번 발사의 전체 유지 시간
    private float tickTimer;

    private float minX, maxX, maxY;

    private readonly HashSet<Enemy> hitThisTick = new();
    private static readonly List<Enemy> tempEnemies = new();

    public bool IsFiring => activeTimer > 0f;

    protected override void SetupDefaultStats()
    {
        stats.EnsureBase(StatType.Damage, 3f);           // 틱당 피해
        stats.EnsureBase(StatType.TickInterval, 0.2f);
        stats.EnsureBase(StatType.Duration, 1.5f);
        stats.EnsureBase(StatType.FireRate, 0.4f);        // 광선 종료 후 2.5초 쿨타임
        stats.EnsureBase(StatType.Area, 1f);
        stats.EnsureBase(StatType.Bounce, 0f);
        stats.EnsureBase(StatType.SubProjectileCount, 0f);
    }

    private void Update()
    {
        UpdateBounds();

        if (IsFiring)
        {
            UpdateBeams();
            activeTimer -= Time.deltaTime;
            if (activeTimer <= 0f)
                StopFiring();
            return;
        }

        cooldown -= Time.deltaTime;
        if (cooldown <= 0f && Enemy.FindNearest(Origin) != null)
            StartFiring();
    }

    private Vector2 Origin => firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;

    // ---------------- 발사 / 종료 ----------------

    private void StartFiring()
    {
        activeDuration = Mathf.Max(0.1f, stats.Get(StatType.Duration));
        activeTimer = activeDuration;
        tickTimer = 0f; // 시작하자마자 첫 틱
        activeBeamCount = 0;

        Vector2 origin = Origin;

        // 메인 광선
        Enemy main = Enemy.FindNearest(origin);
        AddBeam(BeamKind.Main, main, 1f, origin);

        // 보조광선: 메인과 다른 가까운 적들
        int subCount = stats.GetInt(StatType.SubProjectileCount);
        if (subCount > 0)
        {
            List<Enemy> others = FindNearestEnemies(origin, subCount + 1);
            others.Remove(main);
            for (int i = 0; i < subCount; i++)
            {
                Enemy t = i < others.Count ? others[i] : null;
                AddBeam(BeamKind.Sub, t, subBeamDamageRatio, origin);
            }
        }

        // 와이퍼광선
        if (HasSpecial(SpecialEffect.WiperBeam))
            AddBeam(BeamKind.Wiper, null, wiperDamageRatio, origin);

        UpdateBeams();
    }

    private void StopFiring()
    {
        activeTimer = 0f;
        for (int i = 0; i < beams.Count; i++)
            beams[i].line.enabled = false;
        activeBeamCount = 0;

        cooldown = 1f / Mathf.Max(0.01f, stats.Get(StatType.FireRate));
    }

    private void AddBeam(BeamKind kind, Enemy target, float damageRatio, Vector2 origin)
    {
        if (activeBeamCount >= beams.Count)
            beams.Add(new Beam { line = CreateLine() });

        Beam b = beams[activeBeamCount++];
        b.kind = kind;
        b.target = target;
        b.damageRatio = damageRatio;
        b.direction = target != null
            ? ((Vector2)target.transform.position - origin).normalized
            : PlayerWeapon.Rotate(Vector2.up, Random.Range(-30f, 30f));
        b.line.enabled = true;

        Color c = kind == BeamKind.Main ? beamColor : subBeamColor;
        b.line.startColor = c;
        b.line.endColor = c;
    }

    // ---------------- 매 프레임 ----------------

    private void UpdateBeams()
    {
        Vector2 origin = Origin;
        float width = baseWidth * stats.Get(StatType.Area);
        float t = Time.deltaTime;
        float follow = 1f - Mathf.Exp(-trackSharpness * t);
        int bounces = stats.GetInt(StatType.Bounce);

        for (int i = 0; i < activeBeamCount; i++)
        {
            Beam b = beams[i];

            if (b.kind == BeamKind.Wiper)
            {
                // 위쪽 기준으로 좌우 왕복
                float progress = 1f - activeTimer / activeDuration;
                float angle = Mathf.Sin(progress * Mathf.PI * 2f * wiperSweepsPerDuration) * wiperSweepAngle;
                b.direction = PlayerWeapon.Rotate(Vector2.up, angle);
            }
            else
            {
                // 타겟이 죽으면 다음 가까운 적으로 갈아탐
                if (b.target == null || !b.target.IsAlive || !b.target.isActiveAndEnabled)
                    b.target = b.kind == BeamKind.Main ? Enemy.FindNearest(origin) : null;

                if (b.target != null)
                {
                    Vector2 want = ((Vector2)b.target.transform.position - origin).normalized;
                    b.direction = Vector3.Slerp(b.direction, want, follow).normalized;
                }
            }

            BuildPath(origin, b.direction, bounces, b.points);

            float w = b.kind == BeamKind.Sub ? width * subBeamWidthRatio : width;
            b.line.startWidth = w;
            b.line.endWidth = w;
            b.line.positionCount = b.points.Count;
            for (int p = 0; p < b.points.Count; p++)
                b.line.SetPosition(p, b.points[p]);
        }

        if (rotateToBeam != null && activeBeamCount > 0)
            rotateToBeam.up = beams[0].direction;

        tickTimer -= t;
        if (tickTimer <= 0f)
        {
            tickTimer += Mathf.Max(0.02f, stats.Get(StatType.TickInterval));
            ApplyTickDamage(width);
        }
    }

    private void ApplyTickDamage(float width)
    {
        float baseDamage = stats.Get(StatType.Damage);

        tempEnemies.Clear();
        tempEnemies.AddRange(Enemy.Active);

        for (int i = 0; i < activeBeamCount; i++)
        {
            Beam b = beams[i];
            float halfWidth = (b.kind == BeamKind.Sub ? width * subBeamWidthRatio : width) * 0.5f;
            float hitDist = halfWidth + enemyRadius;
            float sqrHit = hitDist * hitDist;

            hitThisTick.Clear(); // 같은 광선의 여러 반사 구간에 겹쳐도 한 번만
            for (int s = 0; s < b.points.Count - 1; s++)
            {
                float segDamage = baseDamage * b.damageRatio * Mathf.Pow(1f - bounceDamagePenalty, s);
                Vector2 a = b.points[s];
                Vector2 c = b.points[s + 1];

                foreach (Enemy e in tempEnemies)
                {
                    if (!e.IsAlive || hitThisTick.Contains(e))
                        continue;
                    if (SqrDistanceToSegment(e.transform.position, a, c) <= sqrHit)
                    {
                        hitThisTick.Add(e);
                        e.TakeDamage(segDamage);
                    }
                }
            }
        }
    }

    // ---------------- 경로 계산 (좌우 벽 반사) ----------------

    private void BuildPath(Vector2 origin, Vector2 dir, int bounces, List<Vector2> points)
    {
        points.Clear();
        points.Add(origin);

        Vector2 pos = origin;
        float remaining = maxLength;

        for (int guard = 0; guard < 16; guard++)
        {
            float tWall = float.PositiveInfinity;
            if (dir.x > 0.0001f) tWall = (maxX - pos.x) / dir.x;
            else if (dir.x < -0.0001f) tWall = (minX - pos.x) / dir.x;

            float tTop = dir.y > 0.0001f ? (maxY - pos.y) / dir.y : float.PositiveInfinity;

            // 위쪽 끝에 먼저 닿거나 길이가 다 되면 종료
            float tEnd = Mathf.Min(remaining, tTop);
            if (tWall >= tEnd || bounces <= 0)
            {
                points.Add(pos + dir * Mathf.Max(0f, Mathf.Min(tEnd, tWall)));
                return;
            }

            // 벽에서 반사
            pos += dir * Mathf.Max(0f, tWall);
            points.Add(pos);
            remaining -= tWall;
            dir.x = -dir.x;
            bounces--;
        }
    }

    private void UpdateBounds()
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic)
        {
            minX = -10f; maxX = 10f; maxY = 20f;
            return;
        }

        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        Vector3 c = cam.transform.position;
        minX = c.x - halfW;
        maxX = c.x + halfW;
        maxY = c.y + halfH + 1f;
    }

    // ---------------- 유틸 ----------------

    private LineRenderer CreateLine()
    {
        var go = new GameObject("Beam");
        go.transform.SetParent(transform, false);

        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.numCapVertices = 4;
        lr.sortingOrder = sortingOrder;
        lr.material = beamMaterial != null ? beamMaterial : new Material(Shader.Find("Sprites/Default"));
        lr.enabled = false;
        return lr;
    }

    private static List<Enemy> FindNearestEnemies(Vector2 from, int count)
    {
        tempEnemies.Clear();
        foreach (Enemy e in Enemy.Active)
            if (e.IsAlive)
                tempEnemies.Add(e);

        tempEnemies.Sort((a, b) =>
            ((Vector2)a.transform.position - from).sqrMagnitude
                .CompareTo(((Vector2)b.transform.position - from).sqrMagnitude));

        var result = new List<Enemy>();
        for (int i = 0; i < tempEnemies.Count && i < count; i++)
            result.Add(tempEnemies[i]);
        return result;
    }

    private static float SqrDistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float len = ab.sqrMagnitude;
        float t = len > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len) : 0f;
        return (p - (a + ab * t)).sqrMagnitude;
    }

    private void OnDisable()
    {
        if (IsFiring)
            StopFiring();
    }
}
