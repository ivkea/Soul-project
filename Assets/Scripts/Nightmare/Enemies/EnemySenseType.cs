using System;

[Flags]
public enum EnemySenseType
{
    None = 0,
    Vision = 1 << 0,
    Hearing = 1 << 1
}