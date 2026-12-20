public readonly struct PlacedModuleRecord
{
    public HexCoords Coords { get; }
    public OpticalModuleSO ModuleData { get; }
    public int RotationStep { get; }

    public PlacedModuleRecord(HexCoords coords, OpticalModuleSO moduleData, int rotationStep)
    {
        Coords = coords;
        ModuleData = moduleData;
        RotationStep = rotationStep;
    }
}