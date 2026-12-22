# Dystopian

**[Download Dystopian v1.5.2 for Windows](https://github.com/CryptZ7/dystopian/releases/download/v1.5.2/Dystopian-Windows.zip)** · [Release notes](https://github.com/CryptZ7/dystopian/releases/tag/v1.5.2)

Dystopian is a standalone Windows game inspired by the **Mantis Lords boss fight in Hollow Knight**. Fight android sentinels on a broken railway above an abandoned city. Watch the rings around the androids to time your dodges. Their bodies deal contact damage even as they recover. Dash through them or keep your distance and strike with the tip of your blade.

## Play on Windows

Extract the ZIP, open **Dystopian.exe**, and press **Space**. The game runs offline and contains its own graphics and audio. It requires a Windows PC with .NET Framework 4.8, a keyboard and a mouse. The executable is unsigned.

Choose **Challenge** on the main menu to watch the walk onto the bridge. Press **Space** or **Enter** during the entrance to skip it. Retries go straight to combat. To replay the entrance, return to the main menu and start a new challenge.

## Controls

| Input | Action |
| --- | --- |
| 3 | Start Phase 3 Practice from the main menu. Retries stay in Phase 3 until you return to the menu. |
| C | Open Controls from the main or pause menu. Press Esc to go back. |
| A / D or left / right arrows | Move |
| Space | Jump. Hold for height and press again in the air to double jump. Landing restores your second jump. |
| Left click + direction | Slash. Aim up with W or down with S in midair. |
| Right click | Dash through an attack |
| E | Fire the laser pistol at the nearest visible android for 2 energy bars |
| X | Activate Overdrive for four seconds of combat |
| Hold F while standing still or airborne | Heal one heart in 0.42 seconds for 3 energy bars |
| Esc or P | Pause or resume |
| F11 | Toggle fullscreen |
| M | Toggle sound |
| R | Restart from the pause or results screen |

Each hit restores half an energy bar. A downward strike lets you bounce off an android and dash again. Clear the second phase without taking damage to face all three sentinels together. The purple android deals two hearts of damage on contact and with every attack.

**Overdrive** starts ready on every attempt, including Phase 3 Practice. Press **X** to turn your suit lights red. For four seconds, hold left click to fire free sword lasers at the nearest visible android. These replace melee swings. All attacks deal 10% more damage, including the two-bar pistol. A shield absorbs one hit of any strength and expires when Overdrive ends. A blocked hit preserves your hitless run.

After Overdrive ends, land 12 hits to recharge it. Hits during Overdrive restore energy but give no ultimate charge. The meter below the energy bars shows your progress, then switches to the countdown and shield status during Overdrive. Pausing or watching a phase transition stops the countdown.

Both electric gates deal one heart of damage and knock you back. Dashing into a gate still triggers the shock.

All three androids can dash low and swing their blades upward in a curve. Watch for a lowered blade during the windup. Dash through the rush or move away from where you were standing when the android lowered its blade. A double jump leaves your air dash available.

## Build from source

Run `build.cmd` from the project folder on Windows with the .NET Framework C# compiler installed. It builds `bin\Dystopian.exe` from the C# files and embeds the assets in `art`. No package restore is necessary.

Run `build.cmd test` to exercise the combat simulation and render test frames in `bin`. The test build plays through both victory paths. The automated player is excluded from the release executable.
