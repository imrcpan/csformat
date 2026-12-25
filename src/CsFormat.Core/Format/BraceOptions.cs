namespace CsFormat.Core.Format;

public enum BracePlacement
{
    Preserve,
    SameLine,
    NextLine
}

public sealed record BraceOptions
{
    public BracePlacement Types { get; init; } = BracePlacement.SameLine;

    public BracePlacement Methods { get; init; } = BracePlacement.SameLine;

    public BracePlacement Accessors { get; init; } = BracePlacement.SameLine;

    public BracePlacement ControlBlocks { get; init; } = BracePlacement.SameLine;

    public BracePlacement Initializers { get; init; } = BracePlacement.SameLine;

    public BracePlacement Namespaces { get; init; } = BracePlacement.SameLine;

    public BracePlacement Lambdas { get; init; } = BracePlacement.SameLine;

    public BracePlacement AnonymousMethods { get; init; } = BracePlacement.SameLine;

    public BracePlacement? IfStatements { get; init; }

    public BracePlacement? Loops { get; init; }

    public BracePlacement? SwitchStatements { get; init; }
}
