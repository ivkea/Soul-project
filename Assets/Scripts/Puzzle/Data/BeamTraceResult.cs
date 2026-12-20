using System.Collections.Generic;

public class BeamTraceResult
{
    public List<BeamSegment> Segments { get; } = new();
    public Dictionary<string, float> TargetPowers { get; } = new();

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

    public float GetTargetPower(string targetId)
    {
        if (string.IsNullOrEmpty(targetId)) return 0f;
        return TargetPowers.TryGetValue(targetId, out var power) ? power : 0f;
    }
}