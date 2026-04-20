using System.Linq;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
[RequireComponent(typeof(Renderer))]
public class FishingLine : MonoBehaviour
{
    [Header("References")]
    public RodLogic fishingRod;
    public Transform rodTip;
    public Rigidbody bobber;
    public Transform bobberTip;
    public Gradient ropeColorMap;

    [Header("Rope")]
    public int segmentCount = 24;
    public float minY = 0f;
    [Tooltip("Distance from total line length at which the line is considered taut.")]
    public float tautThreshold = 0.05f;

    [Header("Simulation")]
    public float gravity = 9.8f;
    public int solverIterations = 24;
    [Range(0f, 1f)] public float damping = 0.02f;

    [Header("Bobber Coupling")]
    [Tooltip("Extra apparent weight on the final rope particle.")]
    public float bobberGravityMultiplier = 1.2f;
    [Tooltip("How much the taut line suppresses outward bobber velocity.")]
    public float tautVelocityDamping = 1f;

    private LineRenderer line;
    private Material mat;
    private int lastSegmentCount;
    private Vector3 previousRodTipPosition;
    private Vector3 previousEndpointPosition;

    private class LineParticle
    {
        public Vector3 Pos;
        public Vector3 OldPos;
        public Vector3 Acceleration;
        public bool Pinned;
    }

    private LineParticle[] particles;
    public Vector3 secondLastPos;

    void Start()
    {
        line = GetComponent<LineRenderer>();
        mat = GetComponent<Renderer>().material;

        lastSegmentCount = Mathf.Max(2, segmentCount);
        InitializeSegments();

        if (rodTip != null)
        {
            previousRodTipPosition = rodTip.position;
        }

        previousEndpointPosition = GetBobberAnchorPosition();
    }

    void FixedUpdate()
    {
        if (fishingRod == null || rodTip == null || bobber == null)
        {
            return;
        }

        if (segmentCount != lastSegmentCount)
        {
            lastSegmentCount = Mathf.Max(2, segmentCount);
            InitializeSegments();
        }

        fishingRod.SyncReleasedLineLengthToDistance();
        SimulateRope(Time.fixedDeltaTime);
        ApplyBobberFromRope(Time.fixedDeltaTime);
    }

    void LateUpdate()
    {
        if (fishingRod == null || rodTip == null || bobber == null || particles == null)
        {
            return;
        }

        UpdateRopeColor();
        UpdateLineRenderer();
    }

    void InitializeSegments()
    {
        segmentCount = Mathf.Max(2, segmentCount);
        particles = new LineParticle[segmentCount];

        Vector3 start = rodTip != null ? rodTip.position : transform.position;
        Vector3 end = GetBobberAnchorPosition();

        for (int i = 0; i < segmentCount; i++)
        {
            float t = i / (segmentCount - 1f);
            Vector3 pos = Vector3.Lerp(start, end, t);
            particles[i] = new LineParticle
            {
                Pos = pos,
                OldPos = pos,
                Acceleration = Vector3.zero,
                Pinned = false
            };
        }

        particles[0].Pinned = true;
        line.positionCount = segmentCount;
    }

    void UpdateRopeColor()
    {
        float realLength = Vector3.Distance(rodTip.position, GetBobberAnchorPosition());
        float maxLength = Mathf.Max(0.0001f, fishingRod.lineLength);
        float ratio = Mathf.Clamp01(realLength / maxLength);

        if (mat != null && ropeColorMap != null)
        {
            mat.SetColor("_BaseColor", ropeColorMap.Evaluate(ratio));
        }
    }

    void SimulateRope(float dt)
    {
        int last = particles.Length - 1;
        float segmentMaxLength = fishingRod.lineLength / (particles.Length - 1);
        Vector3 bobberAnchorPos = GetBobberAnchorPosition();

        particles[0].Pinned = true;
        particles[0].Pos = rodTip.position;
        particles[0].OldPos = previousRodTipPosition;

        bool lineIsTaut = Vector3.Distance(rodTip.position, bobberAnchorPos) >= fishingRod.lineLength - tautThreshold;

        if (!lineIsTaut)
        {
            particles[last].Pos = bobberAnchorPos;
            particles[last].OldPos = bobberAnchorPos - bobber.linearVelocity * dt;
        }

        for (int i = 1; i < particles.Length; i++)
        {
            particles[i].Pinned = false;
            particles[i].Acceleration = Vector3.down * gravity;

            if (i == last)
            {
                particles[i].Acceleration += Vector3.down * gravity * (bobberGravityMultiplier - 1f);

                Vector3 steerVel = fishingRod.GetSurfaceSteeringVelocity();
                particles[i].Acceleration += steerVel / Mathf.Max(dt, 0.0001f);

                Vector3 ropeDirFromTip = (particles[i].Pos - particles[0].Pos).normalized;
                float rodBoost = fishingRod.GetRodVelocityBoostAlong(ropeDirFromTip);
                particles[i].Acceleration += ropeDirFromTip * rodBoost / Mathf.Max(dt, 0.0001f);
            }

            if (!lineIsTaut && i == last)
            {
                continue;
            }

            Verlet(particles[i], dt);

            Vector3 velocity = particles[i].Pos - particles[i].OldPos;
            velocity *= (1f - damping);
            particles[i].OldPos = particles[i].Pos - velocity;

            if (i != last && particles[i].Pos.y < minY)
            {
                particles[i].Pos.y = minY;
                particles[i].OldPos.y = minY;
            }
        }

        for (int iter = 0; iter < solverIterations; iter++)
        {
            particles[0].Pos = rodTip.position;

            for (int i = 0; i < particles.Length - 1; i++)
            {
                MaxDistanceConstraint(particles[i], particles[i + 1], segmentMaxLength);
            }

            if (!lineIsTaut)
            {
                bobberAnchorPos = GetBobberAnchorPosition();
                particles[last].Pos = bobberAnchorPos;
                particles[last].OldPos = bobberAnchorPos - bobber.linearVelocity * dt;
            }

            if (fishingRod.TryGetWaterSurfaceY(out float surfaceY) && !lineIsTaut)
            {
                Vector3 endPos = particles[last].Pos;
                float offsetY = GetBobberAnchorYOffsetFromBody();
                endPos.y = surfaceY + offsetY;
                particles[last].Pos = endPos;
            }

            particles[0].Pos = rodTip.position;
        }

        previousRodTipPosition = rodTip.position;
        secondLastPos = particles[particles.Count()-2].Pos;
    }

    void ApplyBobberFromRope(float dt)
    {
        int last = particles.Length - 1;
        Vector3 bobberAnchorPos = GetBobberAnchorPosition();
        bool lineIsTaut = Vector3.Distance(rodTip.position, bobberAnchorPos) >= fishingRod.lineLength - tautThreshold;

        if (!lineIsTaut)
        {
            previousEndpointPosition = particles[last].Pos;
            return;
        }

        Vector3 targetAnchorPos = particles[last].Pos;
        Vector3 targetBobberPos = targetAnchorPos - GetBobberAnchorOffsetWorld();
        Vector3 ropeVelocity = (targetAnchorPos - previousEndpointPosition) / Mathf.Max(dt, 0.0001f);

        bobber.MovePosition(targetBobberPos);
        bobber.linearVelocity = ropeVelocity;

        Vector3 ropeDir = (targetAnchorPos - rodTip.position).normalized;
        float outward = Vector3.Dot(bobber.linearVelocity, ropeDir);
        if (outward > 0f)
        {
            bobber.linearVelocity -= ropeDir * outward * tautVelocityDamping;
        }

        if (fishingRod.TryGetWaterSurfaceY(out float surfaceY))
        {
            Vector3 pos = bobber.position;
            pos.y = surfaceY - GetBobberAnchorYOffsetFromBody();
            bobber.MovePosition(pos);
        }

        previousEndpointPosition = targetAnchorPos;
    }

    Vector3 GetBobberAnchorPosition()
    {
        if (bobberTip != null)
        {
            return bobberTip.position;
        }

        return bobber != null ? bobber.position : transform.position;
    }

    Vector3 GetBobberAnchorOffsetWorld()
    {
        if (bobberTip != null && bobber != null)
        {
            return bobberTip.position - bobber.position;
        }

        return Vector3.zero;
    }

    float GetBobberAnchorYOffsetFromBody()
    {
        return GetBobberAnchorOffsetWorld().y;
    }

    private void Verlet(LineParticle p, float dt)
    {
        Vector3 temp = p.Pos;
        p.Pos += p.Pos - p.OldPos + (p.Acceleration * dt * dt);
        p.OldPos = temp;
    }

    private void MaxDistanceConstraint(LineParticle p1, LineParticle p2, float maxLength)
    {
        Vector3 delta = p2.Pos - p1.Pos;
        float dist = delta.magnitude;

        if (dist <= maxLength || dist < 0.0001f)
        {
            return;
        }

        float diff = (dist - maxLength) / dist;

        if (!p1.Pinned && !p2.Pinned)
        {
            p1.Pos += delta * diff * 0.5f;
            p2.Pos -= delta * diff * 0.5f;
        }
        else if (p1.Pinned && !p2.Pinned)
        {
            p2.Pos -= delta * diff;
        }
        else if (!p1.Pinned && p2.Pinned)
        {
            p1.Pos += delta * diff;
        }
    }

    void UpdateLineRenderer()
    {
        line.positionCount = particles.Length;
        for (int i = 0; i < particles.Length; i++)
        {
            line.SetPosition(i, particles[i].Pos);
        }
    }
}
