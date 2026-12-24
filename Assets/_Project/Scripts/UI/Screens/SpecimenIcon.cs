using Novent.Gameplay.Shared.Storage;

namespace Novent.UI.Screens
{
    /// <summary>Icon id of a specimen. The theme's icon aliases map it to the drawn item.</summary>
    public static class SpecimenIcon
    {
        public static string Of(in Specimen specimen)
        {
            return Of(specimen.SpeciesId, specimen.IsLive);
        }

        public static string Of(string speciesId, bool isLive)
        {
            return speciesId + (isLive ? "/live" : "/dead");
        }
    }
}
