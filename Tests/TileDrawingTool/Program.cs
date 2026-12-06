using Sachssoft.Sasogine.TileDrawingToolTests;

if (args.Contains("--performance"))
{
    PerformanceChecks.Run();
    return;
}

GeometryChecks.Run();
BrushChecks.Run();
FillChecks.Run();
InteractionChecks.Run();
Console.WriteLine("All tile drawing regression checks passed.");
