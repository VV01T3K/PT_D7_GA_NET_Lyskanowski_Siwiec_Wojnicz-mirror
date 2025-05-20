namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;

public class LanguageProficiency : IComparable
{
    public enum Language
    {
        English,
        Polish,
        German,
        French,
        Spanish,
        Italian,
        Russian,
        Chinese,
        Japanese,
        Korean,
    }

    public Language LanguageName { get; init; }
    public int ProficiencyLevel { get; init; }

    public LanguageProficiency(Language languageName, int proficiencyLevel)
    {
        LanguageName = languageName;
        ProficiencyLevel = proficiencyLevel;
    }

    public LanguageProficiency()
    {
        LanguageName = Language.English;
        ProficiencyLevel = 5;
    }

    public override string ToString() => $"{LanguageName} (Level {ProficiencyLevel})";

    public int CompareTo(object? obj)
    {
        if (obj is LanguageProficiency other)
            return ProficiencyLevel.CompareTo(other.ProficiencyLevel);
        else
            throw new ArgumentException("Object is not a LanguageProficiency");
    }

    public override bool Equals(object? obj)
    {
        if (obj is LanguageProficiency other)
            return LanguageName == other.LanguageName && ProficiencyLevel == other.ProficiencyLevel;
        return false;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(LanguageName, ProficiencyLevel);
    }
}
