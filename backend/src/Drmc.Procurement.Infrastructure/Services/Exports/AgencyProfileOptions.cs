namespace Drmc.Procurement.Infrastructure.Services.Exports;

public sealed class AgencyProfileOptions
{
    public const string SectionName = "AgencyProfile";

    public string Name { get; set; } = "Davao Regional Medical Center";
    public string CompleteAddress { get; set; } = "Apokon, Tagum City, Davao del Norte";
    public string ContactPerson { get; set; } = "BAC Secretariat / Procurement Unit";
    public string ContactNumber { get; set; } = "";
    public string EmailAddress { get; set; } = "";
    public string Classification { get; set; } = "National Government Agency (DOH Hospital)";
}
