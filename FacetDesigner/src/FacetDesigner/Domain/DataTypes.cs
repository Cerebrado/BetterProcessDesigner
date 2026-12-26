namespace FacetDesigner.Domain;

public enum DataType
{
    SingleLineText,
    MultiLineText,
    Html,
    Email,
    Link,
    Color,
    Password,
    Boolean,
    Integer,
    Decimal,
    DateTime,
    Date,
    Time,
    SingleSelectionValue,
    MultiSelectionValues,
    CascadingValues,
    SingleSelectionEntity,
    MultiSelectionEntity,
    DocumentsAndImages,
}

public enum SourceKind
{
    None,
    Values,
    Tree,
    Facet,
}

public static class DataTypes
{
    /// <summary>What the screens call a type. The JSON keeps the enum's name.</summary>
    public static string Label(DataType type) => type switch
    {
        DataType.SingleLineText => "Single line text",
        DataType.MultiLineText => "Multi-line text",
        DataType.Html => "HTML",
        DataType.Email => "Email",
        DataType.Link => "Link",
        DataType.Color => "Color",
        DataType.Password => "Password",
        DataType.Boolean => "Yes/No",
        DataType.Integer => "Whole number",
        DataType.Decimal => "Decimal number",
        DataType.DateTime => "Date and time",
        DataType.Date => "Date",
        DataType.Time => "Time",
        DataType.SingleSelectionValue => "Single choice",
        DataType.MultiSelectionValues => "Multiple choice",
        DataType.CascadingValues => "Cascading choice",
        DataType.SingleSelectionEntity => "Single Facet item",
        DataType.MultiSelectionEntity => "Multiple Facet items",
        DataType.DocumentsAndImages => "Documents and images",
        _ => type.ToString(),
    };

    public static bool CanBeMultiCulture(DataType type) =>
        type is DataType.SingleLineText or DataType.MultiLineText or DataType.Html;

    public static SourceKind SourceOf(DataType type) => type switch
    {
        DataType.SingleSelectionValue or DataType.MultiSelectionValues => SourceKind.Values,
        DataType.CascadingValues => SourceKind.Tree,
        DataType.SingleSelectionEntity or DataType.MultiSelectionEntity => SourceKind.Facet,
        _ => SourceKind.None,
    };
}
