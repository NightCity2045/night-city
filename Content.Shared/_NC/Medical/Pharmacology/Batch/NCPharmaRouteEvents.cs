// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.Reaction;

namespace Content.Shared._NC.Medical.Pharmacology.Batch;

/// <summary>
/// Raised broadcast by the chemistry system once a reaction has run in a solution. The pharmacology lab uses it to note
/// the first time a step of a hand-made route is brewed.
/// </summary>
[ByRefEvent]
public readonly record struct NCReactionOccurredEvent(Entity<SolutionComponent> Solution, ReactionPrototype Reaction);
