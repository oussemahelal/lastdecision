using System;
using LastDecision.Narrative;

namespace LastDecision.Core
{
    /// <summary>
    /// Persistent save file contents. Field names are the on-disk JSON format.
    /// Version history:
    ///   0 = prototype saves (no version field): { player, currentEventId }
    ///   1 = same layout with an explicit version.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        // No initializer on purpose: a prototype save without this field must deserialize as 0.
        public int version;
        public PlayerState player;
        public string currentEventId;
    }
}
