using Lumina.Excel.Sheets;
using System.Text;

namespace Phantom;

public sealed class AchievementWeaponHistory
{
    private const string ResourceName = "Phantom.WeaponAchievementIds";
    private static readonly IReadOnlyDictionary<(string SeriesKey, string JobKey, int StageIndex), IReadOnlyList<uint>> AchievementIds = LoadMappings();

    public static bool IsStageOwned(string seriesKey, string jobKey, int stageIndex)
    {
        if (!AchievementIds.TryGetValue((seriesKey, jobKey, stageIndex), out var ids))
        {
            return false;
        }

        var achievements = DalamudApi.DataManager.GetExcelSheet<Achievement>();
        return ids.Any(id => achievements.TryGetRow(id, out var achievement)
            && DalamudApi.UnlockState.IsAchievementComplete(achievement));
    }

    private static IReadOnlyDictionary<(string SeriesKey, string JobKey, int StageIndex), IReadOnlyList<uint>> LoadMappings()
    {
        using var stream = typeof(AchievementWeaponHistory).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' was not found.");
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var mappings = new Dictionary<(string, string, int), List<uint>>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line[0] == '#')
            {
                continue;
            }

            var fields = line.Split('|', 5);
            if (fields.Length < 4
                || !int.TryParse(fields[2], out var stageIndex)
                || !uint.TryParse(fields[3], out var achievementId))
            {
                throw new InvalidOperationException($"Invalid weapon achievement mapping: '{line}'.");
            }

            var key = (fields[0], fields[1], stageIndex);
            if (!mappings.TryGetValue(key, out var ids))
            {
                mappings[key] = ids = new List<uint>();
            }

            ids.Add(achievementId);
        }

        return mappings.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<uint>)pair.Value.Distinct().ToArray());
    }
}
