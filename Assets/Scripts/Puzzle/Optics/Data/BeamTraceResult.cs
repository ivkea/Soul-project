using System.Collections.Generic;

public class BeamTraceResult
{
    public List<BeamSegment> Segments { get; } = new();
    public Dictionary<HexCoords, float> TargetPowers { get; } = new();

    public void Clear()
    {
        Segments.Clear();
        TargetPowers.Clear();
    }

    public void CopyFrom(BeamTraceResult source)
    {
        Clear();
        if (source == null) return;

        for (var i = 0; i < source.Segments.Count; i++)
            Segments.Add(source.Segments[i]);

        foreach (var pair in source.TargetPowers)
            TargetPowers[pair.Key] = pair.Value;
    }

    public float GetTargetPower(HexCoords coords) =>
        TargetPowers.TryGetValue(coords, out var power) ? power : 0f;
}