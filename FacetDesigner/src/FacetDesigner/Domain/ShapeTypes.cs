namespace FacetDesigner.Domain;

public enum ShapeType
{
    Start,
    Task,
    SubProcess,
    Gateway,
    Event,
    End,
    Connector,
}

public enum ShapeSubType
{
    Task,
    User,
    Service,
    BusinessRule,
    Script,
    And,
    Or,
    Xor,
}

public static class ShapeTypes
{
    public static IReadOnlyList<ShapeSubType> SubTypesOf(ShapeType type) => type switch
    {
        ShapeType.Task =>
            [ShapeSubType.Task, ShapeSubType.User, ShapeSubType.Service, ShapeSubType.BusinessRule, ShapeSubType.Script],
        ShapeType.Gateway => [ShapeSubType.And, ShapeSubType.Or, ShapeSubType.Xor],
        _ => [],
    };
}
