namespace CRbooru.Models;

public class TagImplication
{
    public int Id { get; init; }
    public Tag Antecedent { get; init; } = null!;
    public int AntecedentId { get; init; }
    public Tag Consequent { get; init; } = null!;
    public int ConsequentId { get; init; }

    public override string ToString() => $"Tag Implication #{Id} {Antecedent.Name} -> {Consequent.Name}";
}
