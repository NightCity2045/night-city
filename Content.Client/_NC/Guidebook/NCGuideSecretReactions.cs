// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Shared.Chemistry.Reaction;
using Content.Shared.Chemistry.Reagent;
using Robust.Shared.Prototypes;

namespace Content.Client._NC.Guidebook;

/// <summary>
/// The hand-made pharmacology routes are secret: a reaction that makes or uses a reagent of the route group is never
/// shown in the guidebook, not even under an ordinary reagent such as water that a step gives off.
/// </summary>
public static class NCGuideSecretReactions
{
    public const string SecretGroup = "NCPharma";

    public static bool IsSecret(ReactionPrototype reaction, IPrototypeManager prototypes)
    {
        return reaction.Reactants.Keys.Select(id => id.Id).Concat(reaction.Products.Keys.Select(id => id.Id))
            .Any(id => prototypes.TryIndex<ReagentPrototype>(id, out var reagent) && reagent.Group == SecretGroup);
    }
}
