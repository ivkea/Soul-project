using System;

[Serializable]
public struct CurrencySaveEntry
{
    public CurrencyType type;
    public int amount;

    public CurrencySaveEntry(CurrencyType type, int amount)
    {
        this.type = type;
        this.amount = amount;
    }
}