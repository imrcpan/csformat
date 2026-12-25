namespace CsFormat.Core.Format;

public enum BracePlacement
{
    Preserve,
    SameLine,
    NextLine
}

public sealed record BraceOptions
{
    public BracePlacement Types { get; init; }

    public BracePlacement Methods { get; init; }

    public BracePlacement Accessors { get; init; }

    public BracePlacement ControlBlocks { get; init; }

    public BracePlacement Initializers { get; init; }

    public BracePlacement Namespaces { get; init; }
}
