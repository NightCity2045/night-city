// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

namespace Content.Server._NC.Combat.Morale;

/// <summary>
/// Fighting spirit of a street NPC. Pain, shock, a hand that can no longer fight and fallen allies add up to stress:
/// enough stress makes the NPC fall back from its attacker, and too much breaks it for good, so it either throws
/// down its weapon and surrenders or runs. Values are set per gang or corporation on the mob prototype.
/// </summary>
[RegisterComponent, Access(typeof(NCMoraleSystem))]
public sealed partial class NCMoraleComponent : Component
{
    /// <summary>Stress at which the NPC falls back from its attacker while still shooting from range.</summary>
    [DataField]
    public int RetreatStress = 3;

    /// <summary>Stress at which the NPC breaks for the rest of its life.</summary>
    [DataField]
    public int BreakStress = 5;

    /// <summary>A broken NPC surrenders; otherwise it runs from its attackers.</summary>
    [DataField]
    public bool Surrenders = true;

    /// <summary>Allies of the same faction falling within this range shake the NPC.</summary>
    [DataField]
    public float AllyRadius = 8f;

    /// <summary>Most stress fallen allies can add.</summary>
    [DataField]
    public int MaxAllyStress = 3;

    /// <summary>How far a retreating NPC tries to get from the threat, in tiles.</summary>
    [DataField]
    public float RetreatDistance = 7f;

    [ViewVariables]
    public NCMoraleState State;

    [ViewVariables]
    public int Stress;

    [ViewVariables]
    public int AlliesDown;

    /// <summary>Whoever last hurt the NPC; the one it falls back or runs from.</summary>
    [ViewVariables]
    public EntityUid? Threat;

    [ViewVariables]
    public TimeSpan NextUpdate;
}

public enum NCMoraleState : byte
{
    Steady,
    Retreating,
    Fleeing,
    Surrendered,
}
