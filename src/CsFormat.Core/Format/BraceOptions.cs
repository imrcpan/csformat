namespace CsFormat.Core.Format;

public enum BracePlacement
{
    Preserve,
    SameLine,
    NextLine
}

public sealed record BraceOptions
{
    public BracePlacement Types { get; init; } = BracePlacement.NextLine;

    public BracePlacement Methods { get; init; } = BracePlacement.NextLine;

    public BracePlacement Accessors { get; init; } = BracePlacement.NextLine;

    public BracePlacement ControlBlocks { get; init; } = BracePlacement.NextLine;

    public BracePlacement Initializers { get; init; } = BracePlacement.NextLine;

    public BracePlacement Namespaces { get; init; } = BracePlacement.NextLine;

    public BracePlacement Lambdas { get; init; } = BracePlacement.NextLine;

    public BracePlacement AnonymousMethods { get; init; } = BracePlacement.NextLine;

    public BracePlacement? IfStatements { get; init; }

    public BracePlacement? Loops { get; init; }

    public BracePlacement? SwitchStatements { get; init; }
}
