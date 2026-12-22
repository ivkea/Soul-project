using System;
using System.Collections.Generic;

[Serializable]
public class CurrencySaveData
{
    public int version = 1;
    public List<CurrencySaveEntry> entries = new();
}