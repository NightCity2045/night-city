// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Client.Lobby;
using Content.Client.Players.PlayTimeTracking;
using Content.Shared._NC.Skill;
using Content.Shared.CCVar;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.Weapons.Ranged.Events;
using Robust.Client.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._NC.Skill;

public sealed partial class NCSkillClientSystem : EntitySystem
{
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IClientPreferencesManager _preferences = default!;
    [Dependency] private JobRequirementsManager _requirements = default!;

    private Dictionary<int, string[]> _characterSkills = new();

    public event Action? ProgressChanged;

    public override void Initialize()
    {
        SubscribeLocalEvent<NCRequiredSkillComponent, ShotAttemptedEvent>(OnShootAttempt);
        SubscribeLocalEvent<NCRequiredSkillComponent, NCWeaponUseAttemptEvent>(OnWeaponUseAttempt);
        SubscribeLocalEvent<NCSkillPermissionsComponent, AfterAutoHandleStateEvent>(OnSkillState);
        SubscribeNetworkEvent<NCCharacterSkillsEvent>(OnCharacterSkills);
    }

    private void OnCharacterSkills(NCCharacterSkillsEvent msg)
    {
        _characterSkills = msg.Learned;
        _requirements.NCRefresh();
    }

    /// <summary>Opens the skill window for the character in the slot, from the character editor.</summary>
    public void OpenLobbySkills(int slot)
    {
        RaiseNetworkEvent(new NCOpenLobbySkillsRequestEvent(slot));
    }

    /// <summary>
    /// Whether the character has the skills the job needs. A character whose skills are not known yet (unsaved, or
    /// still loading) is not locked here; the server checks again when the round starts.
    /// </summary>
    public bool CheckJob(JobPrototype job, HumanoidCharacterProfile? profile, [NotNullWhen(false)] out FormattedMessage? reason)
    {
        reason = null;
        if (!_config.GetCVar(CCVars.NCSkillsEnforced) || _preferences.Preferences is not { } preferences)
            return true;

        var slot = profile != null && preferences.TryIndexOfCharacter(profile, out var index)
            ? index
            : preferences.SelectedCharacterIndex;
        if (!_characterSkills.TryGetValue(slot, out var learned))
            return true;

        var missing = NCJobSkillRules.Missing(_prototypes, job.ID, learned);
        if (missing.Count == 0)
            return true;

        reason = FormattedMessage.FromUnformatted(Loc.GetString("nc-skill-job-locked",
            ("skills", NCJobSkillRules.Names(_prototypes, missing))));
        return false;
    }

    private void OnSkillState(Entity<NCSkillPermissionsComponent> character, ref AfterAutoHandleStateEvent args)
    {
        if (_player.LocalEntity == character.Owner)
            ProgressChanged?.Invoke();
    }

    private bool ShouldBlock(Entity<NCRequiredSkillComponent> weapon, EntityUid user) =>
        _config.GetCVar(CCVars.NCSkillsEnforced) &&
        _player.LocalEntity == user && (!TryComp<NCSkillPermissionsComponent>(user, out var skills) ||
            !skills.Learned.Contains(weapon.Comp.Skill.Id));

    private void OnShootAttempt(Entity<NCRequiredSkillComponent> weapon, ref ShotAttemptedEvent args)
    {
        if (ShouldBlock(weapon, args.User))
            args.Cancel();
    }

    private void OnWeaponUseAttempt(Entity<NCRequiredSkillComponent> weapon, ref NCWeaponUseAttemptEvent args)
    {
        if (ShouldBlock(weapon, args.User))
            args.Cancelled = true;
    }
}
