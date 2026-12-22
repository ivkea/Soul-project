public enum StatType
{
    MoveSpeed = 0,
    StealthNoiseReduction = 1,
    ResourceMultiplier = 2,
    CollectRadius = 3,
    BackpackRank = 4,
    // [INDROWSE-20]
    RightPouchUnlock = 5,
    // Числа 0–5 уже записаны в ассетах. Новые значения добавляются только в конец.
    OilCapacity = 6,             // 11, дополнительные единицы
    RootBurnRangeBonus = 7,      // 12, доля от расстояния
    PassiveDrainReduction = 8,   // 13, доля
    HitOilLossReduction = 9,     // 14, доля
    RootOilSaving = 10,          // 15, единицы за весь Корень
    LightPulseSeconds = 11,      // 16, секунды оглушения
    DetectionRateReduction = 12, // 22, доля
    SilentHideout = 13,          // 24, флаг
    SearchTimeReduction = 14,    // 25, доля
    CatStep = 15,                // 26, флаг парного эффекта
    SightRadiusBonus = 16,       // 31, доля
    HearingRangeBonus = 17,      // 32, доля
    AfterimageSeconds = 18,      // 33, секунды
    AmberSenseRange = 19,        // 34, метры за краем света
    HideoutMemoryRange = 20,     // 35, метры
    SixthSense = 21,             // 36, флаг
    ShopDiscount = 22,           // 42, доля
    DefeatAmberShare = 23,       // 44, доля
    FlaskOilBonus = 24,          // 45, единицы
    StormReserve = 25            // 46, флаг
    // [/INDROWSE-20]
}