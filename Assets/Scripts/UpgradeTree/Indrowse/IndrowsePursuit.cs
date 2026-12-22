// [INDROWSE-20] 22, 24, 25, 36. Память и шкала обнаружения у каждого монстра свои.
using UnityEngine;

public sealed class IndrowsePursuit
{
    private readonly IndrowseExpedition expedition;
    private readonly Vector2 initialFacing;
    private Vector2 facing;
    private Vector2 destination;
    private float searchLeft;
    private bool atLastPoint;

    public bool Chasing { get; private set; }
    public float Detection { get; private set; }
    public float SearchLeft => searchLeft;

    public IndrowsePursuit(IndrowseExpedition owner, Vector2 forward)
    {
        expedition = owner;
        initialFacing = forward.sqrMagnitude > 0f ? forward.normalized : Vector2.up;
        Reset();
    }

    public void Reset()
    {
        Chasing = false;
        Detection = 0f;
        searchLeft = 0f;
        atLastPoint = false;
        facing = initialFacing;
        destination = Vector2.zero;
    }

    public void Hear(Vector2 position, Vector2 source, float radius)
    {
        if (Chasing || radius <= 0f || (position - source).sqrMagnitude > radius * radius)
            return;

        destination = source;
        atLastPoint = (source - position).sqrMagnitude <= 0.01f;
        // Шум привлекает внимание, но сам по себе не заполняет шкалу обнаружения.
        searchLeft = expedition.SearchSeconds;
    }

    public void Tick(Vector2 position, Vector2 player, float dt)
    {
        var delta = player - position;
        var sees = !expedition.Hidden && expedition.InView(position, delta, facing);

        if (sees)
        {
            if (!Chasing)
            {
                var rate = 1f - Mathf.Clamp01(expedition.Tree.Bonus(StatType.DetectionRateReduction));
                Detection = Mathf.Clamp01(Detection + dt * rate / expedition.DetectionSeconds);
                if (Detection >= 1f)
                {
                    Chasing = true;
                    expedition.AlertKeeper();
                }
            }

            if (Chasing)
            {
                destination = player;
                searchLeft = 0f;
            }
        }
        else
        {
            Detection = Mathf.Max(0f, Detection - dt / expedition.DetectionSeconds);
            if (Chasing)
            {
                Chasing = false;
                Detection = 0f;
                searchLeft = expedition.SearchSeconds
                    * (1f - Mathf.Clamp01(expedition.Tree.Bonus(StatType.SearchTimeReduction)));
            }
            else
            {
                searchLeft = Mathf.Max(0f, searchLeft - dt);
            }
        }

        if (!Chasing && !expedition.Hidden && searchLeft <= 0f)
            Hear(position, player, expedition.FootstepRadius);

        var toGoal = destination - position;
        if ((Chasing || searchLeft > 0f) && toGoal.sqrMagnitude > 0.001f)
            facing = toGoal.normalized;
        // Дойдя до точки, останавливаемся и ищем до истечения таймера.
        atLastPoint = toGoal.sqrMagnitude <= 0.01f;
    }

    public bool TryDestination(out Vector2 point)
    {
        point = destination;
        return Chasing || (searchLeft > 0f && !atLastPoint);
    }
}
// [/INDROWSE-20]
