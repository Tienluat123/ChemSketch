namespace ChemSketch.Domain.Chemistry;

/// <summary>IUPAC element symbols, in atomic-number order. No inferred valence for metals.</summary>
public static class ElementCatalog
{
    private const string Symbols = "H He Li Be B C N O F Ne Na Mg Al Si P S Cl Ar K Ca Sc Ti V Cr Mn Fe Co Ni Cu Zn Ga Ge As Se Br Kr Rb Sr Y Zr Nb Mo Tc Ru Rh Pd Ag Cd In Sn Sb Te I Xe Cs Ba La Ce Pr Nd Pm Sm Eu Gd Tb Dy Ho Er Tm Yb Lu Hf Ta W Re Os Ir Pt Au Hg Tl Pb Bi Po At Rn Fr Ra Ac Th Pa U Np Pu Am Cm Bk Cf Es Fm Md No Lr Rf Db Sg Bh Hs Mt Ds Rg Cn Nh Fl Mc Lv Ts Og";
    public static IReadOnlyList<Element> All { get; } = Array.AsReadOnly(Symbols.Split(' ').Select((symbol, index) => new Element(symbol, index + 1)).ToArray());
    public static Element? Find(string symbol) => All.FirstOrDefault(element => element.Symbol.Equals(symbol.Trim(), StringComparison.OrdinalIgnoreCase)) is { AtomicNumber: > 0 } found ? found : null;
}
