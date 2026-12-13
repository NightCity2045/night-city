// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.Client._NC.Hints;

/// <summary>The hints this player has already been shown, kept on their machine across rounds and servers.</summary>
public static class NCHintSeenStore
{
    private static readonly ResPath Path = new("/nc_hints_seen.txt");
    private static HashSet<string>? _seen;

    public static bool Contains(string hint) => Load().Contains(hint);

    public static void Add(string hint)
    {
        if (Load().Add(hint))
            Save();
    }

    /// <summary>Forgets what was shown, so every hint can appear again.</summary>
    public static void Reset()
    {
        Load().Clear();
        Save();
    }

    private static HashSet<string> Load()
    {
        if (_seen != null)
            return _seen;

        _seen = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            var resources = IoCManager.Resolve<IResourceManager>();
            if (!resources.UserData.Exists(Path))
                return _seen;

            using var reader = resources.UserData.OpenText(Path);
            while (reader.ReadLine() is { } line)
            {
                if (!string.IsNullOrWhiteSpace(line))
                    _seen.Add(line.Trim());
            }
        }
        catch (Exception exception)
        {
            Logger.GetSawmill("nc.hints").Warning($"Could not read the seen hints: {exception.Message}");
        }

        return _seen;
    }

    private static void Save()
    {
        try
        {
            var resources = IoCManager.Resolve<IResourceManager>();
            using var writer = resources.UserData.OpenWriteText(Path);
            foreach (var hint in Load())
                writer.WriteLine(hint);
        }
        catch (Exception exception)
        {
            Logger.GetSawmill("nc.hints").Warning($"Could not save the seen hints: {exception.Message}");
        }
    }
}
