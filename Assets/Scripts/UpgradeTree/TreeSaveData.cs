using System;
using System.Collections.Generic;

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

[Serializable]
public class TreeSaveData
{
    public int treeVersion = 1;
    public List<NodeProgressEntry> entries = new();
}