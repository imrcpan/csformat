namespace CsFormat.Core.Format;

public enum ListWrapStyle
{
    Preserve,
    OnePerLine
}

public sealed record WrappingOptions
{
    public ListWrapStyle Arguments { get; init; }

    public ListWrapStyle Parameters { get; init; }

    public ListWrapStyle ObjectInitializer { get; init; }

    public ListWrapStyle CollectionInitializer { get; init; }
}
