// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using System.Threading.Tasks;
using Content.Server.Database;
using Content.Shared._NC.Skill;
using Robust.Shared.Player;

namespace Content.Server._NC.Skill;

/// <summary>Admin tools: set a character's level and grant or take back skills, for players in the round or the lobby.</summary>
public sealed partial class NCSkillSystem
{
    /// <summary>The progress of the character the player plays now, or has selected in the lobby.</summary>
    private Progress? GetAdminProgress(ICommonSession player)
    {
        if (player.AttachedEntity is { } body && _bodies.TryGetValue(body, out var bound))
            return bound.Ready ? bound : null;

        if (!_preferences.TryGetSelectedNCCharacterId(player.UserId, out var id))
            return null;

        var progress = GetOrCreateProgress(id);
        if (!progress.Ready && !progress.Loading)
            Track(LoadThenRefresh(progress));

        return progress.Ready ? progress : null;
    }

    /// <summary>Sets the character's level by giving it the play time that level needs.</summary>
    public async Task<bool> TrySetLevel(ICommonSession player, int level)
    {
        if (level < 1 || level > NCSkillProgression.MaxLevel || GetAdminProgress(player) is not { } progress ||
            progress.Dead)
        {
            return false;
        }

        var now = _timing.RealTime;
        Accrue(progress, now);
        progress.ActiveTicks = NCSkillProgression.LevelThreshold(level) * TimeSpan.TicksPerHour;
        if (progress.ActiveSince != null)
            progress.ActiveSince = now;

        return await WriteNow(progress);
    }

    /// <summary>Grants a skill outright: no point is spent and its prerequisites are not checked.</summary>
    public async Task<bool> TryGrantSkill(ICommonSession player, string skill)
    {
        if (!_prototypes.HasIndex<NCSkillPrototype>(skill) || GetAdminProgress(player) is not { } progress ||
            progress.Dead || !progress.Learned.Add(skill))
        {
            return false;
        }

        return await WriteNow(progress);
    }

    /// <summary>Takes a learned skill back.</summary>
    public async Task<bool> TryTakeSkill(ICommonSession player, string skill)
    {
        if (GetAdminProgress(player) is not { } progress || progress.Dead || !progress.Learned.Remove(skill))
            return false;

        return await WriteNow(progress);
    }

    /// <summary>Writes the whole progress at once and tells the body, the windows and the lobby.</summary>
    private async Task<bool> WriteNow(Progress progress)
    {
        var snapshot = new NCSkillProgressData(progress.ActiveTicks, progress.Learned.ToArray(),
            progress.SurvivedRounds, progress.LastSurvivedRound);
        if (_persistence.Enabled && !await _database.SaveNCSkillProgressAsync(progress.Id, snapshot))
            return false;

        progress.SavedTicks = snapshot.ActiveTicks;
        UpdatePermissions(progress);
        RefreshLobby(progress.Id);
        SendCharacterSkills(progress.Id);
        return true;
    }
}
