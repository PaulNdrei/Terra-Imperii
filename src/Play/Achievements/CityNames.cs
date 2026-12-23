namespace Terra.Play.Achievements;

/// <summary>A Roman name for each city, such as "Aurelia Valentia". It comes from the number of the city.</summary>
public static class CityNames
{
    private static readonly string[] First =
    [
        "Aelia", "Aemilia", "Antonia", "Aurelia", "Caecilia", "Claudia", "Cornelia", "Domitia", "Fabia", "Flavia", "Horatia", "Iulia",
        "Livia", "Marcia", "Octavia", "Pompeia", "Sempronia", "Tullia", "Ulpia", "Valeria",
    ];

    private static readonly string[] Second =
    [
        "Alba", "Augusta", "Aurea", "Clara", "Concordia", "Copia", "Felix", "Firma", "Florentia", "Fortuna", "Pacata", "Pia",
        "Placentia", "Potentia", "Prima", "Salutaris", "Serena", "Silvana", "Tranquilla", "Valentia",
    ];

    /// <param name="city">The number that all saves of the city share.</param>
    public static string Of(long city)
    {
        var number = (ulong)city;
        var first = number % (ulong)First.Length;
        var second = number / (ulong)First.Length % (ulong)Second.Length;
        return $"{First[first]} {Second[second]}";
    }
}
