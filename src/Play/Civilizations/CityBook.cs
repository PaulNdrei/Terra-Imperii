namespace Terra.Play.Civilizations;

/// <summary>The names of the cities, in two parts, such as "Aurelia Valentia".</summary>
public sealed record CityBook(IReadOnlyList<string> First, IReadOnlyList<string> Second)
{
    /// <param name="city">The number that all saves of the city share, so a city always has the same name.</param>
    public string Of(long city)
    {
        var number = (ulong)city;
        var first = number % (ulong)First.Count;
        var second = number / (ulong)First.Count % (ulong)Second.Count;
        return $"{First[(int)first]} {Second[(int)second]}";
    }
}
