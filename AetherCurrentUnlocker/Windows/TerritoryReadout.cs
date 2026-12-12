using AetherCurrentUnlocker.Models;

namespace AetherCurrentUnlocker.Windows;

// Reuse the buffers, never a previous frame's answers. Both the header and
// its optional detail rows consume the same read of each game flag.
internal sealed class TerritoryReadout(TerritoryProgress territory)
{
    public bool[] Fields { get; } = new bool[territory.FieldCurrents.Count];
    public bool[] Quests { get; } = new bool[territory.QuestIds.Count];
    public int FieldDone { get; private set; }
    public int QuestDone { get; private set; }

    public void Refresh(Func<uint, bool> unlocked, Func<ushort, bool> completed)
    {
        FieldDone = QuestDone = 0;
        for (int i = 0; i < Fields.Length; i++)
        {
            Fields[i] = unlocked(territory.FieldCurrents[i].CurrentId);
            if (Fields[i]) FieldDone++;
        }
        for (int i = 0; i < Quests.Length; i++)
        {
            Quests[i] = completed(territory.QuestIds[i]);
            if (Quests[i]) QuestDone++;
        }
    }
}
