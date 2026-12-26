using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

/// <summary>The design that spec 004 shows as a file.</summary>
public static class ExampleDesign
{
    public const string Version = "2026.12.26-15.30.00.000";

    public static string Json => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Expected", "design.json"));

    private static Guid Id(string end) => Guid.Parse($"0193f1c2-0000-7000-8000-0000000000{end}");

    public static Design Create()
    {
        var priority = new FacetAttribute(Id("31"), 1, Id("10"), "Priority", En("Priority").Add("es", "Prioridad"),
            En("How important the process is"), DataType.SingleSelectionValue,
            new AttributeSource(null, [new("Low", []), new("Medium", []), new("High", [])]), false, false, true);
        var processes = new Facet(Id("21"), 1, "Processes", En("Processes").Add("es", "Procesos"), true, true, true,
            [new AttributeGroup(Id("10"), 1, "General", En("General"))],
            [priority],
            [new HierarchyLevel(Id("40"), 1, "Process area", En("Process area"), En("The highest level"), "AccountTree", "#1976D2")],
            [new Shape(Id("50"), 1, "User task", En("User task"), ShapeType.Task, ShapeSubType.User, "Person", "#388E3C")]);
        return new Design(0, ["en", "es"], [processes]);
    }
}
