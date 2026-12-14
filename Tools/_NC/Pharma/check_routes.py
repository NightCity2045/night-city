#!/usr/bin/env python3
# SPDX-FileCopyrightText: 2026 Astro
# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
# SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.
"""
Checks the hand-made pharmacology routes (Resources/Prototypes/_NC/Medical/Pharmacology/routes.yml) against every
other reaction of the game. A reaction fires when every reactant it needs is in the beaker, the beaker is in its
temperature window and the mixer is right, so a step is only safe when no other reaction can fire on what the step
puts in the beaker (its reactants, its products and its by-products) at the same temperature.

Run from the repository root: python3 Tools/_NC/Pharma/check_routes.py
Exits with 1 and lists the clashes when there are any.
"""
import glob
import math
import sys

import yaml


class Loader(yaml.SafeLoader):
    pass


Loader.add_multi_constructor('!', lambda loader, suffix, node: None)

ROUTES = 'Resources/Prototypes/_NC/Medical/Pharmacology/routes.yml'


def load():
    reagents, reactions = set(), {}
    for path in glob.glob('Resources/Prototypes/**/*.yml', recursive=True):
        try:
            docs = yaml.load(open(path, encoding='utf-8-sig'), Loader) or []
        except yaml.YAMLError:
            continue
        for doc in docs:
            if not isinstance(doc, dict):
                continue
            if doc.get('type') == 'reagent':
                reagents.add(doc['id'])
            elif doc.get('type') == 'reaction':
                reactions[doc['id']] = (doc, path)
    return reagents, reactions


def window(doc):
    return float(doc.get('minTemp', 0)), float(doc.get('maxTemp', math.inf))


def mixers(doc):
    return set(doc.get('requiredMixerCategories') or [])


def main():
    reagents, reactions = load()
    problems = []
    routes = {rid: doc for rid, (doc, path) in reactions.items() if path.endswith('routes.yml')}
    for rid, doc in routes.items():
        for name in list(doc.get('reactants', {})) + list(doc.get('products', {})):
            if name not in reagents:
                problems.append(f'{rid}: unknown reagent {name}')

    for rid, doc in routes.items():
        if not rid.startswith('NCPharmaMake'):
            continue
        beaker = set(doc['reactants']) | set(doc.get('products', {}))
        lo, hi = window(doc)
        mix = mixers(doc)
        for other_id, (other, _) in reactions.items():
            if other_id == rid:
                continue
            needs = set(other.get('reactants', {}))
            if not needs or not needs <= beaker:
                continue
            olo, ohi = window(other)
            if olo > hi or ohi < lo:
                continue
            omix = mixers(other)
            if omix and not omix <= mix:
                continue
            # A step that decays or eats what it made is expected only outside the window it was given.
            problems.append(f'{rid} ({lo:.0f}-{hi:.0f} K) also fires {other_id} ({olo:.0f}-{ohi:.0f} K)')

    for line in problems:
        print(line)
    print(f'{len(routes)} route reactions checked, {len(problems)} problems')
    return 1 if problems else 0


if __name__ == '__main__':
    sys.exit(main())
