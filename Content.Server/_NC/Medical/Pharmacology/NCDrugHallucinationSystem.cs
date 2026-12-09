// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Numerics;
using Content.Shared._NC.Medical.Pharmacology;
using Content.Shared.Popups;
using Robust.Server.Audio;
using Robust.Shared.Audio;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Random;

namespace Content.Server._NC.Medical.Pharmacology;

/// <summary>
/// Things only a drugged mind perceives: shots and steps nobody else hears, voices, dread and bliss. Everything is
/// sent to the user alone; the world around them is unchanged.
/// </summary>
public sealed partial class NCDrugHallucinationSystem : EntitySystem
{
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private static readonly SoundSpecifier Gunfire = new SoundCollectionSpecifier("NCHallucinationGunfire");
    private static readonly SoundSpecifier Footsteps = new SoundCollectionSpecifier("FootstepFloor");

    /// <summary>Lines of each kind of voice or feeling, numbered from 1 in the locale.</summary>
    private const int WhisperLines = 8;
    private const int ParanoiaLines = 6;
    private const int ElationLines = 6;

    /// <summary>Rolls each hallucination for the time that passed and plays the ones that strike.</summary>
    public void Advance(EntityUid body, IReadOnlyDictionary<NCDrugHallucination, float> perMinute, float seconds)
    {
        if (perMinute.Count == 0 || seconds <= 0f || !TryComp<ActorComponent>(body, out var actor))
            return;

        foreach (var (hallucination, rate) in perMinute)
        {
            if (rate <= 0f || !_random.Prob(Math.Clamp(rate * seconds / 60f, 0f, 1f)))
                continue;

            Strike(body, actor.PlayerSession, hallucination);
        }
    }

    private void Strike(EntityUid body, ICommonSession session, NCDrugHallucination hallucination)
    {
        var only = Filter.SinglePlayer(session);
        switch (hallucination)
        {
            case NCDrugHallucination.Gunfire:
                _audio.PlayStatic(Gunfire, only, AroundUser(body, 6f, 14f), true, AudioParams.Default.WithVolume(-4f));
                break;
            case NCDrugHallucination.Footsteps:
                _audio.PlayStatic(Footsteps, only, AroundUser(body, 1f, 2.5f), true, AudioParams.Default.WithVolume(-2f));
                break;
            case NCDrugHallucination.Whispers:
                _popup.PopupEntity(() => Loc.GetString($"nc-hallucination-whisper-{_random.Next(1, WhisperLines + 1)}"),
                    body, body, PopupType.Small);
                break;
            case NCDrugHallucination.Paranoia:
                _popup.PopupEntity(() => Loc.GetString($"nc-hallucination-paranoia-{_random.Next(1, ParanoiaLines + 1)}"),
                    body, body, PopupType.MediumCaution);
                break;
            case NCDrugHallucination.Elation:
                _popup.PopupEntity(() => Loc.GetString($"nc-hallucination-elation-{_random.Next(1, ElationLines + 1)}"),
                    body, body, PopupType.Medium);
                break;
        }
    }

    /// <summary>A spot at a random bearing around the user, between the two distances.</summary>
    private EntityCoordinates AroundUser(EntityUid body, float minimum, float maximum)
    {
        var angle = _random.NextFloat(MathF.Tau);
        var distance = _random.NextFloat(minimum, maximum);
        var offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
        return _transform.GetMoverCoordinates(body).Offset(offset);
    }
}
