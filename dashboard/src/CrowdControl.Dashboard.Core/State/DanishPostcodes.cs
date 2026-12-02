namespace CrowdControl.Dashboard.Core.State;

/// <summary>A Danish postcode with its town and the centre of its area.</summary>
public sealed record Postcode(string Code, string Town, double Latitude, double Longitude)
{
    /// <summary>"8000 Aarhus C", as the map's search field lists it.</summary>
    public string Label => $"{Code} {Town}";
}

/// <summary>
/// The towns and postcodes the map can zoom to (Create Event's search field). The list itself is
/// in DanishPostcodes.Data.cs, generated from GeoNames (CC BY 4.0).
/// </summary>
public static partial class DanishPostcodes
{
    /// <summary>
    /// The postcode for what was typed or picked: a label such as "8000 Aarhus C", a postcode
    /// ("8000"), or a town ("Aarhus C", the lowest postcode of that town), ignoring case and the
    /// spaces around it. Null when nothing matches exactly.
    /// </summary>
    public static Postcode? Find(string? text)
    {
        string query = text?.Trim() ?? "";
        if (query.Length == 0)
        {
            return null;
        }

        return All.FirstOrDefault(postcode => string.Equals(postcode.Label, query, StringComparison.OrdinalIgnoreCase))
            ?? All.FirstOrDefault(postcode => postcode.Code == query)
            ?? All.FirstOrDefault(postcode => string.Equals(postcode.Town, query, StringComparison.OrdinalIgnoreCase));
    }
}
