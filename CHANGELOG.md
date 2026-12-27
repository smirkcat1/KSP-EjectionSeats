# Changelog

## 1.4.1

Fixed

* The K-36D and KM-1 seats gave a kerbal three parachutes at once with ReStock installed, because its Mk16-XL opens a
  cluster of three. A kerbal now always gets a single canopy.

## 1.4.0

New

* Presets: pick a set of seat settings from the right-click menu in the VAB/SPH. Six are included (Standard, Gentle,
  Fast jet, Low level, High altitude, Passenger cabin). Change one and press "Save changes to ...", or make your own
  with "Save as new preset...". Your presets are kept outside GameData, so updating the mod doesn't lose them.
* Fast chute when low: close to the ground, the kerbal leaves the seat and the parachute opens almost at once
  instead of after the normal delays. On by default; can be switched off per cockpit.
* Crew ejection order: front or rear seats first, the time between seats, and a wait before a cockpit fires, so
  several cockpits or cabins can leave in turn from one Abort press.
* Eject one kerbal: with more than one aboard, pick who leaves from the right-click menu, or use the new
  "Eject next kerbal" action. The others keep flying and can still eject later.
* Four new seats: Stencel S-III-S (AV-8B), Douglas ESCAPAC (A-4, A-7), Lockheed C-2 (F-104) and Saab 21.

Changed

* All the seats are remodelled after museum photos: rounded, bevelled metalwork, stitched cushions, proper buckles and
  hoses, and shapes much closer to the real seats.
* Every seat now has its own ReStock version, with ReStock-style paint and extra panels, bolts, cables and boxes. Before,
  most of them were just the stock seat made darker.
* Seats in a cockpit now fire 0.2 s apart by default (was 0.35 s). "Time between seats" still sets it, and 0 sends
  everyone at the same moment.
* Much lighter with many ejections at once: only a few rocket motors light up their surroundings, each parachute's
  lines are one object instead of 18, kerbals and seats are created spread over several frames, and collision checks
  no longer grow with the square of the number of kerbals.
* Much quicker ejections: the seats fire as soon as the canopy is out of their way, instead of always waiting about
  0.8 s after pressing Abort.
* Rocket burn can be set from 0.01 s (was 0.2 s), in steps of 0.01 s.

Fixed

* Ejecting kerbals knocking the craft off course or spinning it, worst in pods with several crew. KSP switched
  collisions between the kerbal and the hull around them back on a moment after they left the crew list.
* Kerbals hanging beside the cockpit for up to a second before flying off. KSP holds a kerbal at the hatch for a second
  after they go outside, which stopped the seat just after it had fired.
* The canopy or hatch opening failing to blow off when ejecting from a moving craft (since 1.3.0): the hole was cut
  where the cockpit had been a frame earlier.
* Crew cabins were cut open from wall to wall, so from the side you looked straight through them instead of at the
  interior. Now only the roof comes off, and the walls are solid from the inside.
* Parachutes staying in the sky after the kerbal under them died. They now disappear with the kerbal.
* The jettisoned canopy or hatch was invisible from below. It now has an inside and solid edges.
* Some tubes on the seats were partly see-through from certain sides.
* A seat whose motor burns out before leaving the rail no longer keeps a full load of solid fuel.

## 1.3.1

* Seat parachutes now use the real parachute model with RealChute installed. RealChute replaces the stock parachute
  module on every parachute, so the mod couldn't read any parachute and fell back to its built-in striped canopy
  (GitHub issue #3).
* ReStock's skinned parachute canopies are baked correctly, including the radial one, which opens sideways in its
  model and used to come out as a small, flat canopy on very long lines.
* The parachute's opening stage no longer looks like a collapsed canopy: the streamer is shorter and the reefed
  canopy is now a partly open bell instead of a long, narrow tube.
* Fixed kerbals sometimes looping a parachute animation forever after landing. If they touched down just as the
  mod handed them back to KSP, a parachute clip could replace KSP's landing animation, and KSP never restarted its
  own. The mod now never starts a clip after the handover, checks after landing that KSP's idle is playing, and puts
  back the loop settings it changed on KSP's clips.
* The main-menu warm-up message in KSP.log now reports the mod's own work time, not the time the menu took to load.

## 1.3.0: Major optimization

Measured in a test ejection (two-seat Mk2 cockpit, 10 seconds from the eject button): the longest freeze when you
press eject is about half as long (around 85 ms instead of 175 ms), the hitch at seat separation is gone, and the
mod makes about 70% less garbage for the game to clean up (13 MB instead of 45 MB), so there are fewer GC stutters.

* Seat meshes, materials, textures and parachute canopies are now made once while the main menu loads, instead of
  on the spot during your first ejection. Seat meshes are shared by every copy of a seat instead of being rebuilt.
* The cockpit interior is cut once instead of twice, its props are merged into a few draw calls, and the ejection
  work is spread over two frames.
* Each kerbal's seat fit is worked out once per kerbal model and reused.
* Collision handling between ejecting kerbals and the craft only re-applies when something changes, and only for
  nearby parts, instead of pairing every collider of the craft on every physics step (a large saving on big craft).
* Lighter smoke trails: about half the particles, slightly larger, with cheaper turbulence. They look the same.
* Parachute lines and the kerbals seen through an open cockpit stop updating when the camera is far away.
* Cockpits without seats installed no longer run anything per frame, and installed ones no longer make garbage
  every frame. Settings.cfg is only re-read when it changes, rather than every couple of seconds.

Fixes

* Seat parachutes could show a collapsed canopy with parachute parts whose deploy animation the mod couldn't find
  (GitHub issue #3). The deploy animation is now found wherever it is on the part, clips with other names are
  recognised, and a canopy that still isn't open is never used: the built-in canopy is used instead, with a
  warning in KSP.log.

## 1.2.0

* Fixed the ejection seat (and the kerbal in it) starting about 20 cm below the cockpit's own seat. The kerbal now
  starts exactly where they were sitting in the IVA, in any cockpit.
* The jettisoned canopy no longer has its cabin lights on.
* Ejection seats can now be installed in crew cabins too (Mk1 Crew Cabin, Mk3 Passenger Module and the like),
  not just cockpits and command pods.
* Ejecting kerbals no longer knock the craft into a spin.
* Kerbals no longer collide with ejection seats (their own or a crewmate's) while riding one and for 2 seconds after
  separating, which sometimes killed them or flung them off at seat separation. The spent seat has no collisions
  at all until it is clear of the kerbal.
* You can cut the seat parachute away: right-click the kerbal and press "Cut parachute" (no keybind, so it never
  clashes with other keys or mods). The kerbal can still open their own EVA parachute afterwards.
* The seat rocket now looks like a solid rocket motor: a thick, bright yellow-white flame with churning fire and
  sparks instead of a liquid-engine flame with shock diamonds.
* Seat plumes can be tuned per seat with EJECTION_PLUME configs in `GameData/EjectionSeats/Plumes` (flame size and
  colour, fire, sparks, smoke, light, and the nozzle's position and angle). They are re-read without restarting.
* Each seat now has its own plume, modelled on real seat-test footage: a short white-hot jet with a big glow, sparks
  and a thick smoke trail, tan on modern seats, grey-brown on Cold War seats and dark grey on the WWII cartridges.

## 1.1.0

* Kerbals now ride the seat in a braced ejecting pose, with the arms solved so the hands stay clear of the body.
  Under the canopy they use KSP's own parachute animations: braking while it opens, then hanging and looking
  round.
* The jetpack, parachute pack and backpacks are hidden while the kerbal is in the seat, and the seat is fitted to
  the suit's back.
* Crew leave the cockpit the moment Eject is pressed and wait strapped into their seats. A cockpit destroyed during
  the canopy jettison (for example ejecting just before hitting the ground) no longer takes them with it; the
  seats fire straight away instead.
* Kerbals are seated from the first moment of the ejection instead of briefly standing up in the seat.
* New setting `kerbalPoses` to turn the poses off.

## 1.0.0 (first release)

* Ejection seats for any crewed command part from any mod, added from the part's right-click menu in the
  VAB/SPH. No per-part configs.
* Eight seats in three eras: Modern (ACES II, Martin-Baker US16E, Zvezda K-36D), Cold War (Martin-Baker Mk 4/5,
  Martin-Baker Mk 7, KM-1) and World War II (Heinkel He 162, Heinkel He 219). Stock look by default, ReStock look
  when ReStock is installed.
* Adjustable ejection force (5–50 g), rocket burn time, pitch and yaw (±10°), parachute delay and opening time.
* **Eject crew** action, in the Abort group by default.
* Automatic canopy detection and jettison, with an escape hole cut through hulls whose glass is part of the
  hull. The cockpit interior stays visible afterwards, including after a save and reload.
* Animated strap-in, catapult rail, rocket burn, seat/man separation and parachute deployment.
* Layered rocket flames and a thick solid-rocket smoke trail.
* The separated seat becomes a real "Ejection Seat" debris part, with SolidFuel, KSP aerodynamics and crash
  handling, so it breaks up when it hits the ground. It can't be built in the editor.
* Parachutes use the stock canopy models, so mods that retexture stock parachutes change them too.
* Optional support for BDArmory (missile exhaust), ReStock, RealWindows, FreeIVA, TweakScale, StretchScale,
  BetterTimeWarp slow motion and C.A.N.O.P.I.E.S. (cloth canopies).
