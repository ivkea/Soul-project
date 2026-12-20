using System;

[Serializable]
public struct NodeProgressEntry
{
    public string nodeId;
    public int level;

    public NodeProgressEntry(string nodeId, int level)
    {
        this.nodeId = nodeId;
        this.level = level;
    }
}