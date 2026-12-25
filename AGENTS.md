# Gameplay design

- Minimize HUD and prioritize immersion. Communicate through physical objects, sights, animation and sound.
- Never display aiming, firing, reload instructions, crosshairs, magazine or reserve ammo counts in gameplay UI. Keep contextual interaction prompts brief.

# Code rules

- Maximum 499 lines per handwritten source file. Aim for 150–300.
- Review responsibilities when a file reaches 400 lines.
- Split by responsibility. Existing Unity components may use partial classes.
- Preserve Unity GUIDs, serialized fields, RPC signatures, NetworkVariable order and execution order.
- Exclude generated files, vendor assets and Unity YAML.
- Compile after each refactor and check line counts.
- Preserve existing uncommitted changes. Keep refactors separate from feature changes.
- Read only task-relevant files. Report results briefly.

## Refactor order

1. PickupSystem — Targeting, Hud, Actions, Doors, Seats, Driving, Items.
2. PlayerController — Movement, Camera, Seating, Visuals, Network.
3. PlayerWalkAnimation — Avatar, Rig.
4. MixamoLocomotionSetup — Import, Controller.

## Workflow

- Work solo, including UnityMCP, builds and console checks, unless the user explicitly requests delegation.
- Keep tool output concise and avoid repeated reads.
