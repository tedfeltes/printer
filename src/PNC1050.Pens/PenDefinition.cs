namespace PNC1050.Pens;

public sealed class PenDefinition
{
    public int Number { get; set; }
    public string Description { get; set; } = "";
    public double WidthMm { get; set; }
    public string Color { get; set; } = "Black";
    public bool Enabled { get; set; } = true;
}
