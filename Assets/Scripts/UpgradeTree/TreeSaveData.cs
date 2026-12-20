using System;
using System.Collections.Generic;

[Serializable]
public class TreeSaveData
{
    public int treeVersion = 1;
    public List<NodeProgressEntry> entries = new();
}