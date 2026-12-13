# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

nc-identity-stranger = { $age } { $gender }
nc-identity-voice = { $age } { $voice }
nc-identity-voice-masculine = male voice
nc-identity-voice-feminine = female voice
nc-identity-voice-person = voice
nc-identity-numbered = { $name } ({ $number })

nc-identity-introduce-verb = Introduce yourself
nc-identity-introduce-all-verb = Introduce yourself to everyone nearby
nc-identity-introduce-title = Introduce yourself
nc-identity-introduce-dialog-title = Introduce yourself (your real name: { $name })
nc-identity-introduce-prompt = Name:
nc-identity-introduce-invalid = A name has to be 1 to { $max } characters long.
nc-identity-introduce-nobody = Nobody close enough can catch your name.
nc-identity-introduced = You introduce yourself as { $name }.
nc-identity-introduced-to-you = { CAPITALIZE($who) } introduces themselves as { $name }.
nc-identity-renamed-to-you = The person you know as { $old } now calls themselves { $name }. Examine them to remember the new name.
nc-identity-accept-verb = Remember as { $name }
nc-identity-accepted = From now on you know them as { $name }.
nc-identity-examine-pending = [color=#B0B0B0]Introduced themselves to you as [bold]{ $name }[/bold].[/color]

nc-id-scanner-target = Someone is scanning your ID and your eyes.
nc-id-scanner-header = [bold]NorCal Identity Database[/bold]
nc-id-scanner-card = Card: { $card } — [bold]{ $name }[/bold]
nc-id-scanner-card-blank = no name
nc-id-scanner-card-no-record = [color=#E3A59F]The card's number is not on record.[/color]
nc-id-scanner-no-card = [color=#B0B0B0]No identity card on them.[/color]
nc-id-scanner-no-biometrics = [color=#E3A59F]No biometrics: the eyes and the hands are covered.[/color]
nc-id-scanner-retina = Retina on record: [bold]{ $name }[/bold]
nc-id-scanner-fingerprints = Fingerprints on record: [bold]{ $name }[/bold]
nc-id-scanner-match = [color=#8FD18F]The card belongs to its holder.[/color]
nc-id-scanner-mismatch = [color=#E3A59F]The card does not belong to its holder.[/color]
nc-id-scanner-face = Face code: [bold]{ $code }[/bold]
nc-forged-id-title = Forged SIN card
nc-forged-id-prompt = The name to write into the card (only once):
nc-forged-id-named = The card now reads { $name }.
nc-forged-id-blank = [color=#B0B0B0]The name field is blank.[/color]
nc-forensic-lookup-face = The face belongs to {$name}.
