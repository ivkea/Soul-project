using System;
using UnityEngine;

public static class NoiseBus
{
    public static event Action<Vector2, float> OnNoiseEmitted;

    public static void Emit(Vector2 position, float radius)
    {
        if (radius <= 0f) return;
        OnNoiseEmitted?.Invoke(position, radius);
    }
}