using UnityEngine;

public interface IBurnable
{
    Vector2 BurnTargetPosition { get; }
    bool CanBeBurned { get; }
    void ApplyLightBurn(float amount);
}