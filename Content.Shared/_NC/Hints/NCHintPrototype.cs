// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared.Roles;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._NC.Hints;

/// <summary>
/// A short in-game hint card for new players: a title and two or three lines, shown once when the player does
/// something for the first time. <see cref="Keys"/> names the bound keys the text mentions (text argument name to key
/// function); the client puts the player's own binding in.
/// </summary>
[Prototype("ncHint")]
public sealed partial class NCHintPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Title;

    [DataField(required: true)]
    public LocId Text;

    [DataField]
    public Dictionary<string, string> Keys = new();

    /// <summary>When not empty, only staff of one of these departments get the hint.</summary>
    [DataField]
    public List<ProtoId<DepartmentPrototype>> Departments = new();
}

/// <summary>Picking this entity up into the hands shows its hint to whoever picked it up.</summary>
[RegisterComponent]
public sealed partial class NCHintOnPickupComponent : Component
{
    [DataField(required: true)]
    public ProtoId<NCHintPrototype> Hint;
}

/// <summary>Opening this entity's interface shows its hint to whoever opened it.</summary>
[RegisterComponent]
public sealed partial class NCHintOnOpenComponent : Component
{
    [DataField(required: true)]
    public ProtoId<NCHintPrototype> Hint;
}

/// <summary>Server to one client: show this hint card.</summary>
[Serializable, NetSerializable]
public sealed class NCHintShowEvent(string hint) : EntityEventArgs
{
    public readonly string Hint = hint;
}
