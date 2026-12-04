namespace ChemSketch.Domain.Chemistry;

public readonly record struct Element(string Symbol, int AtomicNumber)
{
    public static Element Hydrogen => new("H", 1);
    public static Element Carbon => new("C", 6);
    public static Element Nitrogen => new("N", 7);
    public static Element Oxygen => new("O", 8);
    public static Element Fluorine => new("F", 9);
    public static Element Phosphorus => new("P", 15);
    public static Element Sulfur => new("S", 16);
    public static Element Chlorine => new("Cl", 17);
    public static Element Bromine => new("Br", 35);
    public static Element Iodine => new("I", 53);
}
