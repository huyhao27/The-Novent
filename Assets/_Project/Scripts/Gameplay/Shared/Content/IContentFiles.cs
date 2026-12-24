namespace Novent.Gameplay.Shared.Content
{
    /// <summary>Raw content files that are not tables (maps), for the module that parses them.</summary>
    public interface IContentFiles
    {
        /// <summary>Json text of Content/Maps/&lt;name&gt;.json. Throws when missing.</summary>
        string Map(string name);
    }
}
