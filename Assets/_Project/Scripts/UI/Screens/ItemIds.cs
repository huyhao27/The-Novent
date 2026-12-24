using System;

namespace Novent.UI.Screens
{
    /// <summary>List ids where stacks and single specimens stand in the same list.</summary>
    public static class ItemIds
    {
        private const string Specimen = "specimen:";
        private const string Item = "item:";

        public static string OfItem(string itemId)
        {
            return Item + itemId;
        }

        public static string OfSpecimen(string specimenId)
        {
            return Specimen + specimenId;
        }

        /// <summary>Splits a list id back; exactly one of the two results is set.</summary>
        public static void Read(string id, out string itemId, out string specimenId)
        {
            var isSpecimen = id.StartsWith(Specimen, StringComparison.Ordinal);
            itemId = isSpecimen ? null : id.Substring(Item.Length);
            specimenId = isSpecimen ? id.Substring(Specimen.Length) : null;
        }
    }
}
