public enum RunEndType
{
    MainExit,
    EmergencyExit,
    Defeat
}

public struct RunResultData
{
    public RunEndType endType;
    public string reasonText;
    public int savedAmber;
    public int lostAmber;
}
