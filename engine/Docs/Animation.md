# Animation (M7)

Animation moves the game's Blender models: clips made in Blender and exported in the .glb files,
sampled as glTF specifies, shared between models of one rig family by bone names, stacked in layers
and cross-faded as Blender's NLA does, with events at marked frames, state machines that pick the
clips, and gear that follows the bones. It fills the `ModelPose` that M6's renderer draws
(`Docs/Renderer-3D.md`, "GPU skinning").

## Decisions (user, 2026-10-31)

Asked before the milestone started; the answers are also in `Docs/Engine-Plan.md`, "Decisions for M7".

- **Clip set** (what the system and the real models must cover): every pose the old battle stage
  plays, per rig, with the melee swing split into weapon families.
  - Humanoids (players, companions, humanoid enemies): idle and stunned loops; advance and return
    (the lunge), flee; attacks: one-handed swing (sword, axe, mace, club, hammer), two-handed swing
    (greatsword, greataxe, two-handed hammer), thrust (spear, trident, rapier), dagger stab,
    staff/wand strike, unarmed punch, off-hand swing; shooting: bow (bow, longbow, greatbow),
    crossbow; cast, skill, item, drink, meditate; guard and evade (enter, then hold); hurt,
    critical hurt, stumble; death, victory.
  - Quadrupeds (wolf, bear, boar, stag, ram): idle, bite/pounce, horn charge, hurt, stumble,
    stunned, death, victory. Griffon and dragon: the quadruped set and a wing attack. Wisp and core:
    idle (float), attack pulse, hurt, death.
  - Bosses: their rig's set plus phase change, transform, an intro entrance and their specials
    (asked per boss at port time).
- **No root motion.** Clips animate in place (the model's origin stays; hips may bob, hop or fall).
  The game moves whole models for lunges, knock-backs and fleeing, as the old game moves its
  sprites, so a lunge reaches any target whatever the distance.
- **Clip events** (a hit landing, a bow's release, a footstep) are pose markers in each Blender
  action. Blender's glTF exporter writes no markers, but it writes an action's custom properties as
  the glTF animation's extras (checked in its 5.2 source, `blender/exp/animation/action.py`); the
  export script copies the markers into such a property and the engine reads them.
- **State machines are data:** per rig a graph of states (clip, speed, loop), transitions (conditions
  on parameters, triggers, cross-fade time) and any-state entries (hurt, death). M7 builds the
  format, the runtime and a C# builder; the packs carry it (M9), the editor edits it (M11); the game
  sets parameters and triggers.
- **Layers and cross-fades follow Blender's NLA:** layers stack like NLA tracks; each replaces only
  the channels its clip keys, by its influence; additive layers combine on top as NLA's Combine mode
  does; a cross-fade is a linear influence ramp (an NLA strip's blend in/out). Tested against
  Blender's NLA evaluation. Clips are exported with the exporter's "Force keeping channels for bones"
  off: by default it writes every bone into every clip (constant ones as two keys), with it off a
  clip's glTF channels are the ones its action keys (checked in
  `blender/exp/animation/sampled/armature/keyframes.py`).
- **Clip data is glTF's sampled animation:** clips are animated at 60 fps in Blender (the game's frame
  rate) and exported sampled every frame (the exporter's default, which bakes constraints, IK and
  drivers into keys); the engine interpolates as glTF specifies. Checked against Blender's own
  evaluation of the actions: exactly at frames, within a measured tolerance between them.
- **Clips are shared by bone names**, as Blender applies an action to another armature: one clip set
  per rig family (humanoid, quadruped, griffon, dragon, wisp, core); models of a family share bone
  names and differ in proportions (races, sexes, builds); a clip plays on any of them with each
  channel taken relative to that bone's rest pose (since GM2-P22 a bone's place scaled by the body's measure, and since
  GM2-P37 its contacts with the ground kept, "How it's done"). Bosses and odd enemies can add clips of their own.
- **Gear:** rigid items (weapons, shields, helmets, quivers) are their own models attached to socket
  bones in the rig (hand.R, hand.L, back, head …); armour and clothing that bends are meshes skinned
  to the wearer's skeleton by bone names.
- **Secondary motion** (capes, tails, hair, banners, wings) is keyed in each clip; no simulation.
- **Bones only:** no shape keys (glTF morph targets); a jaw or eyelids are bones.
- **Fades of rotations** (asked during step 3): the engine blends the clips' unit quaternions by
  Blender's component rule. Blender's NLA mixes its quaternion F-curves' raw values, which aren't
  unit length between an action's keys (each component is interpolated: halfway through the test
  swing's first turn they're 0.79 long), so mid-fade, where both clips turn the same bone, Blender's
  NLA preview can differ from the game by a few degrees (4° on the test swing's 0.15 s fade). The
  layer tests bake the reference actions' rotation curves to a unit key per frame before Blender
  evaluates them, and check the NLA rule exactly. (Not exporting the raw lengths as extras, not
  slerp fades.)
- **Clip events** (asked during step 4): every acting strip fires its markers (influence above 0,
  also while fading in or out; held strips fire nothing); events are queued while the frame's
  animations update (in time order, every marker a long frame passes, each loop included) and
  dispatched in the same frame step as CSS animation events, also awaitable as Tasks; jumping a
  strip's time (seeking, restarting) fires nothing. A marker's name is the event, nothing more
  (the game's data decides what each name does).
- **State machines in detail** (asked during step 5): a machine has layers, each with its own
  states and transitions on its own NLA tracks (Replace or Combine per layer; a layer can be empty
  and play nothing). Changing state cross-fades within the layer; the outgoing clip fades out
  fully, so channels only it keyed go back to what the layers below give (Blender's NLA transition
  rule). Conditions: bool, int, float and trigger parameters (a trigger is used up by the
  transition that uses it, otherwise kept until used or reset); a transition's conditions compare
  them (==, !=, <, >, ≤, ≥) and must all hold, optionally only after the state's clip has played to
  a point (its end or a share of it); any-state transitions are checked before the current state's;
  the first that holds wins; a transition restarts the state its layer is already in only if its
  "may restart" flag is set (off by default). A transition starting during another cross-fade on
  the same layer fades over the current blend. A state's speed is a number or a float parameter's
  value, times the animator's rate. Cross-fade times are seconds of the animator's clock. The game
  also hears each layer's state entered (when its transition starts) and left (when the outgoing
  clip has faded out), delivered and awaitable like clip events. M7 defines the graph as data
  records built with a C# builder; M9 adds the pack form and loader, M11 the editor.
- **Clips during state machine fades** (asked during step 5): both play through (the outgoing
  keeps playing as it fades out, the incoming plays as it fades in), mixed by Blender's transition
  rule; Blender's transition strips apply that rule to held poses, and the tests check the rule
  against them with held clips. (Not frozen as Blender's transitions.)
- **Gear in detail** (asked during step 6): sockets are dedicated non-deforming bones named
  `socket.<slot>` (socket.hand.R, socket.hand.L, socket.back, socket.head, socket.hip.L …) parented to
  the bone that carries them; an item's origin is its grip and its axes line up with the socket's;
  clips may key a socket. Clothing worn by a body of other proportions deforms as Blender's
  Armature modifier deforms it (by the wearer's bones relative to the wearer's rest), so it fits
  only the body it was made on: garments are made per body type. Items may have their own bones and
  clips: when the wearer's state machine enters a state, the item plays its clip of the same name
  (if it has one) on the same clock.
- **Model approval (port time):** the user approves the first model of each rig (the first humanoid
  with gear and its full clip set, as renders and a playing view; then the first quadruped, griffon,
  dragon, wisp and core) before the rest of that rig is made. M7 itself animates test models only.

## Method

As in M6 (`Docs/Renderer-3D.md`, "Method"), Blender 5.2 is the reference:
1. **Reference first.** The test models and their actions are built by
   `Tools/BlenderReference/make_models.py` (the script is their source) and exported with their
   clips. The tests describe animation scenes (which clips play on which model, in which layers,
   when, how fast, with what influence) and write them to `Tests/Statventure.Tests/Reference/
   anim-scenes.json`; a Blender script rebuilds the models with their original actions (from
   `make_models.py`, not from the .glb, so Blender evaluates its own F-curves), sets up the same NLA
   tracks and strips, evaluates them at the listed times and writes every bone's pose into
   `Tests/Statventure.Tests/Golden/anim-<scene>.json`. Both are committed, so the tests run where
   there's no Blender.
2. **Port the rule** from Blender's source (`~/.cache/stat-fick-build/reference-src/blender-anim/`,
   Blender 5.2.0: `blenkernel/intern/anim_sys.cc` for the NLA, `nla.cc` for strip time,
   `armature.cc` for pose channels) and the glTF specification (`reference-src/gltf/
   Specification.adoc`, Appendix C), rather than tuning numbers until poses match.
3. **Test against the reference:** poses are compared as each bone's deformation in model space
   (its posed transform after the inverse of its rest transform, the same quantity the M6 pose
   references use), which doesn't depend on how either side orients a bone's own axes. Exact (to
   float precision) where both sides evaluate the same keys; within a measured tolerance where
   Blender evaluates its curves between the exported frames. Every rule gets a test that fails when
   the rule is broken (checked by breaking it).

## Rules from Blender and glTF (to port)

- **Sampling (glTF 2.0, Appendix C):** times in seconds from the animation's start; before the first
  and after the last key the output is clamped; a time equal to a key uses its value as is. STEP:
  the key before. LINEAR: per-component lerp, except rotations: slerp with a = arccos(|q_k · q_k+1|)
  and the next quaternion multiplied by the dot product's sign (the short way). CUBICSPLINE: three
  values per key (in-tangent a, value v, out-tangent b), v_t = (2t³ − 3t² + 1) v_k + t_d (t³ − 2t² + t)
  b_k + (−2t³ + 3t²) v_k+1 + t_d (t³ − t²) a_k+1, rotations normalised after. `weights` channels
  target morph targets, which the engine doesn't have (decision: bones only).
- **Pose channels** (`armature.cc`, `BKE_pchan_to_mat4`): a bone's pose is location, rotation and
  scale relative to its rest pose; its matrix is T(location) · R · S, the quaternion normalised before
  use (the stored value isn't). The rest-relative ("basis") value of a glTF channel is the node's
  local transform after the inverse of its rest transform; Blender's exporter writes local = rest ·
  basis (`blender/exp/animation/sampled/armature/sampler.py`, `correction_matrix_local`).
- **NLA blending** (`anim_sys.cc`): tracks are evaluated bottom first, each channel starting from its
  default (location 0, the unit quaternion, scale 1: the rest pose). A strip changes only the
  channels its action keys (the blend domain); the others pass through. Replace: lower·(1 − i) +
  strip·i per component, quaternions included (normalised only when the pose is built). Combine:
  locations lower + (strip − 0)·i; scales (proportional) lower · (strip / 1)^i; quaternions
  normalise(lower) · normalise(strip)^i (`pow_qt_fl_normalized`). Influence 0 copies the lower values.
- **Strip influence** (`nlastrip_get_influence`): linear ramps: (t − start) / blend-in while t ≤ start
  + blend-in, then (end − t) / blend-out from end − blend-out on, else 1 (unless the influence is set).
- **Strip time** (`nla.cc`, `nlastrip_get_frame_actionclip`): action frame = action start + fmod(t −
  start, action length · scale) / scale; at the strip's very end with a whole number of repeats it is
  the action's end (not its start). Reversed strips count back from the end.

## How it's done

- **Clips** (`Animation/AnimationClip.cs`): `GltfImport` reads each glTF animation into
  `ModelData.Animations` (`ModelAnimation`: channels with their node, path, interpolation, key times
  and values as the file stores them; morph target weights skipped). `AnimationClip.From` groups the
  channels by node into `AnimationTrack`s named after the node. A channel on a skin joint (a Blender
  bone) is turned into its rest-relative value at load (`Relative`): t_b = S⁻¹·R⁻¹·(t − t_rest),
  q_b = q_rest⁻¹·q, s_b = s / s_rest (cubic tangents through the linear part only); this commutes
  with sampling, as the rest is fixed. Other nodes' channels stay their local transform (Blender's
  objects have no rest). `AnimationCurve.Evaluate` samples Appendix C in double precision.
- **Skeletons and poses** (`Animation/Skeleton.cs`): a `Skeleton` finds a model's nodes by name
  (joints before other nodes of the same name); a `ClipBinding` binds a clip's tracks to them (tracks
  for missing nodes are left out); `PoseBuffer` holds each node's channel values and which are set
  (Blender's blend domain), rotations as four free numbers; `ToPose` builds the `ModelPose`: a bone's
  local transform is rest · T(t_b)·R(q_b normalised)·S(s_b), composed as translation, rotation and
  scale (exact while the rest scale is uniform; Blender's bones have none); unset channels are rest.
- **A clip's translations follow the body's size** (GM2-P22, "the figure's ground"; 2026-11-20, the branch
  `gm2-figure-ground`; `Docs/Game/Hero.md`, "How it works", "The figure's ground"). A bone's place in a clip is metres
  keyed on one body, its legs keyed as rotations: on a body with shorter legs the hips would drop by the keyed body's
  centimetres while the legs fold by its own, the feet sinking (longer legs: floating). So a clip may carry its **measure**
  (`ModelAnimation.Measure`, version 2 of `model.animation`: a chain of joints by name, top first; from the animation's
  extras `"measure"`, the action's custom property, which a family's clip library sets; anything but a list of names
  refused at import; the model's check wants two joints or more, each a node of the model). Its length at rest is the
  distances from joint to joint, added, in double (`Skeleton.ChainLength`); `AnimationClip.Measure` holds the chain and its
  length on the model the clip was read from, the body it was keyed on (a library's `.glb` carries that skeleton: no
  number is stored). A `ClipBinding` on a skeleton whose chain is another length has `Scale` = its length over the keyed
  one, and every **bone's** sampled place (a rest-relative track's translation) is multiplied by it before it goes into
  the buffer; rotations and scales are never touched, nor a plain node's place (its local transform itself, not a
  bone's place from its rest). Exactly 1 on the body the clip was keyed on (the same numbers give the same length, and
  the product is skipped at 1: the man's poses and references the same to the bit); 1 for a clip without a measure (M7's
  test figures, Ji'ruan's acting, an item's own clips: everything made before plays as before) and on a skeleton without
  the chain (a rig with no legs: such a family plays unscaled, or names another chain). Every path binds clips through
  `ClipBinding`, so it holds in layers (a stance over the idle: the idle's hips scaled), fades (a mix of scaled places is
  the scaled mix), state machines, sequences and the editor's preview, and for the gear (garments and items read the
  posed skeleton). The humanoid family's measure is its left leg, `thigh.L` → `shin.L` → `foot.L` (the hip joint to the
  knee and the knee to the ankle: the bones that fold under the hips; the bodies are symmetric): the woman's is 0.968 of
  the man's. A body uniformly k times the man's below the hips plays every clip as k times his pose, feet included (0.6
  and 1.2 within 0.3 µm). Blender's side is `Tools/BlenderReference/clip_measure.py`: wherever Blender evaluates or
  renders a clip on another body (the reference evaluation, `render.py --clip`, `assemble.py`) the action's location
  F-curves' keys and handles are multiplied by the same ratio (a Bézier curve whose control points are scaled is the curve
  scaled).
- **A figure stands by its soles** (GM2-P22; the same task): a body's model has its origin where its maker put it (the
  humanoid bodies' at the bare feet's level, their boots' soles 24 mm under it), so placing a figure by its origin puts
  it into the ground or over it. `Actor.Ground` is where the figure's ground is in its model space, the height of its soles
  at rest: `Actor.GroundOf(body, garments)` is the lowest point at rest (`ModelData.LowestAtRest`, the meshes skinned at
  rest as the renderer skins them) of the body and the garments it wears, its rigid items left out (a staff may reach
  lower), to the micrometre (−0.023997 m on both human bodies). A bare sole, a claw or a hoof alike: whatever reaches
  lowest. The actor is drawn by `Actor.Placement`, its node's world after its model space is raised by −Ground, so its node
  is where it stands; 0 (the default) changes nothing. The game's figures (`HeroFigure`) and the sandbox's figure mode set
  it; Blender's side (`render.py`'s `figure_ground`, so `assemble.py`'s) raises its figure by the same rounded number and
  anchors the hatching at the raised origin. A view that frames its figure (every GM2 view) frames it as it stands: the
  same picture.

- **A clip keeps its contacts** (GM2-P37, "contacts kept"; 2026-11-21/22, the branch `gm2-contact`; `Docs/Game/Hero.md`,
  "How it works", "Contacts kept", where the rule is written out in full with its numbers and reasons). GM2-P22 keeps a
  clip's joints in proportion, not a body's own feet and thickness: a long foot toe-down or a heavy thigh lying down went
  into the ground. A clip may carry its **contacts** (`ModelAnimation.Contacts`, version 3 of `model.animation`: the
  `model.contacts` record from the animation's extras `"contacts"`: the body it was keyed on by its data path, the root
  joint whose place carries the body, and chains of three joints, top, middle, end; the model's check wants them nodes the
  clip keys). The keyed body is given when the clips are loaded (`AnimationClip.AllOf(files, path)`, `AllOf(glbFile)`,
  `AllOf(model, models)`: `ClipContacts.KeyedBody`); a clip with contacts bound to a body with a mesh without it is refused.
  A `Skeleton` is a body and what it wears on its bones (`Skeleton(body, worn)`); its vertices and its garments' are grouped
  by the bone each follows most (each chain's end with the bones under it, each chain's top and middle, the rest), a
  group's clearance its lowest point over the body's ground. When a clip is bound (`ClipBinding`, once per skeleton and
  clip, `ContactShape.CorrectionOf`), at each key time the rule (`KeySolve`) moves the root's place up or down and solves
  each chain's end by a two-bone solve (the middle joint about its own X, keeping its side of straight; the chain about its
  top; the end's turn in the world kept), aiming each group at the keyed body's clearance (in a 2 mm band as keyed, above it
  scaled by the measure's ratio) as fully as the keyed group is near the ground (smoothstep to nothing at 150 mm), the
  hips lifting what no end can (a kneeling knee, a lying thigh) and coming down for a straight leg that can't reach, only
  as far as nothing goes under the ground or its goal (up wins, in every round); the root's place and the chains' turns it changed become curves at the key times (straight between) that the
  binding plays instead of the clip's (`ClipBinding.Contacts`: what it changed, clamped and found in conflict). A frame
  costs what it did. On the body the clip was keyed on every goal is the clearance itself: nothing moves, its poses the
  clip's to the bit. Blender's side is `Tools/BlenderReference/clip_contacts.py`: the same groups from the bodies' `.glb`
  files, the same rule on the action's F-curves at every frame, the corrected channels keyed back into the action (linear),
  wherever Blender evaluates or renders a clip on another body (`evaluate_animations.py`, `render.py`'s `pose_at`, so
  `assemble.py`'s).

- **The second hand's grip** (GM3-P51, GM3 step 22; 2026-12-12, the branch `gm3-step22`; `Docs/Game/Arms.md`, "How it
  works", step 22, with its numbers and the user's Q102–Q104). A clip keyed on the man holds a two-handed weapon, a
  crossbow or a bow with both hands where the man's hands are; on a body with other proportions the second hand missed the
  item by up to 14–137 mm a clip (the bow aside), on the body itself, its contacts kept. A clip may carry its **grip** (`ModelAnimation.Grip`, version 4 of `model.animation`: the
  `model.grip` record from the animation's extras `"grip"`: the body it was keyed on, the main hand's socket (which holds
  the item), the second hand's socket, its arm (upper arm, forearm, hand), the event up to which it holds or none, and a
  draw's two key times or none; written by the clip library's `GRIPS`, `Tools/Models/humanoid/clips/library.py`; the
  model's check wants a body named, the sockets and joints nodes of the model, the arm three joints each the child of the
  one before and each turn keyed, the second socket under the hand and the main one off that arm, the event one of the
  clip's and the draw two of its key times, the first before the second). The keyed body is given when the clips are loaded, as for the contacts
  (`ClipGrip.KeyedBody`); the second socket's place and turn in the main socket's frame (X across the item, Y along it,
  Z its edge) are measured on it once, at every key time (`ClipGrip.Keyed`). When a clip is bound (`ClipBinding`, after
  the contacts, once per skeleton, clip and item size: `Skeleton.GripFor`, `GripCorrection.Compute`), at each key time
  the second arm is solved (`GripSolve`): the place's offsets times the item's size in the hand (Q2 of GM3;
  `ClipBinding(clip, skeleton, itemSize)`, 1 by default; the game's figures at the race's, Q82), the hand's world turn
  the one that gives the socket its keyed
  turn, the wrist's place from it, the forearm bent about the normal of the arm's plane (for a straight arm the forearm's
  X made square to the upper arm) and the arm swung about the shoulder; a wrist already in place turns the hand alone,
  a socket within 1 µm and 1e-6 rad of its place moves nothing (`GripRule`). A place out of reach leaves the arm straight
  toward it, counted (`GripCorrection.Clamped`, `LeftOver`). While a bow is drawn (the record's draw, Q102) the string
  hand keeps the keyed place across and along the bow and goes from the keyed distance behind the grip to the body's own
  (where the clip and its contacts put the hand on that body) by the share of the man's draw done; after the event the
  arm's three turns go back to the clip's own over 0.1 s, a slerp by the time's share (`ClipGrip.Weight`, Q103). The
  arm's turns become curves at the key times (straight between) that the binding plays instead of the clip's
  (`ClipBinding.Grip`). On the keyed body nothing moves (no grip at all: its poses the clip's to the bit); a body
  without a mesh is not solved. Blender's side is `Tools/BlenderReference/clip_grips.py`: the same measure on the keyed
  body's `.glb`, the same solve on the action's F-curves at every frame after `clip_contacts.py`, the arm's turns keyed
  back into the action (linear), in `evaluate_animations.py` and `render.py`'s `pose_at`.

- **Layers** (`Animation/AnimationStack.cs`): an `AnimationStack` holds `AnimationLayer`s (NLA
  tracks, bottom first), each a time-ordered list of `AnimationStrip`s (Blender's strip settings in
  seconds: start, the clip's part, scale, repeat, reversed, blend in and out, a fixed influence or
  none, Replace or Combine, extrapolation). `AnimationLayer.StripAt` ports nlastrips_ctime_get_strip
  (ranges with both ends; Hold reaching back only on a layer's first strip; between strips the
  earlier one at its end unless it extrapolates nothing; outside a strip it's evaluated at its
  clamped start or end, so a held strip with a blend there has influence 0);
  `AnimationStrip.InfluenceAt` the linear ramps with Blender's setters' limits (blend-in at most the
  length, blend-out at most what the blend-in leaves); `ClipTimeAt` nlastrip_get_frame_actionclip.
  `Evaluate` clears the buffer to the defaults (rest), then per layer samples the acting strip's
  clip into a scratch buffer and blends it in where it's set: Replace per component, Combine with
  locations added, scales times (s / 1)^i and normalised quaternions times the upper's power. Times
  within 10⁻⁶ s count as one (`AnimationStrip.Epsilon`; Blender compares float frames, clip lengths
  come as float32 seconds). Sampled rotations are taken with w ≥ 0 before blending (glTF keeps no
  sign; Blender's keys within a half turn of rest have w ≥ 0). `AnimationStack.Add` puts a strip on
  a new top layer: a cross-fade is such a strip with a blend-in.
- **Events** (`ModelAnimation.Events`, `AnimationClip.Events`, `AnimationStack.CollectEvents`,
  `Animator`): the export script (`make_models.py`'s `export_markers`, called by `stack_actions`)
  writes each action's pose markers as its custom property `events`, a list of `{name, time}` (time
  in seconds from the action's first frame, where the exporter's slide to zero puts clip time 0),
  which the exporter writes as the animation's extras; `GltfImport` reads them from the JSON (BRUTAL
  drops extras), sorted by time (stable). `CollectEvents(from, to)` finds, per strip, each marker
  of its part once per pass (cycle; reversed strips pass it backwards) at Start + pass · period +
  offset, inside the strip's range (so never while held), where the layer's acting strip is this
  one and its influence is above 0; the interval is (from, to] (times within the epsilon count as
  one, so an event at a frame's time belongs to that frame); sorted by time, events within the
  epsilon of a run's first as one moment ordered by layer (bottom first), pass and marker. An
  `Animator` holds a stack and its clock (`Time`, `Rate`): `Advance(seconds)` queues the events
  passed, `Seek` jumps without, `DispatchEvents` delivers them to `Event` and to `Next(name)` tasks
  (continuations asynchronous: microtasks under a document), each handler called apart: one that
  throws is logged ("Animation") and the other handlers and the waiting tasks still get the event
  (fixed 2026-11-04 in M10 step 4: before, a throwing handler stopped the others and left the `Next`,
  `Entered` and `Left` tasks waiting forever; `AnimationEventTests`). A document runs `IUiFrameClient`s
  (`UiDocument.AddFrameClient`): advanced by the time since their last frame right after the CSS
  animation timing update, their events dispatched right after the frame's CSS animation events
  (before frame callbacks), each delivery as game code (`EnterScript`/`ExitScript`: its microtasks
  run after it).
- **Fade layers** (`FadeLayer`, `FadeEntry`; `AnimationStack.Layers` holds `StackLayer`s: NLA
  `AnimationLayer`s and fade layers): entries oldest first, each a strip (or nothing) fading in
  linearly from `FadeStart` over `FadeDuration`. Evaluation is Blender's transition rule
  (nlastrip_evaluate_transition) applied in turn: each side is a copy of the layers below with
  its strip blended on (its mode; channels it doesn't key keep the lower values), and the running
  mix moves toward it by its weight on every channel either side sets (`PoseBuffer.MixToward`,
  Replace's component mix). Strips are held outside their ranges both ways and play through the
  fade. An entry's share is its weight times what each later entry hasn't covered (`ShareAt`); its
  markers fire while the share is above 0.
- **Bone masks** (GM5 step B1; `BoneMask.cs`, `StackLayer.Mask`): a layer of either kind may name bones, each with
  everything under it (`shoulder.L`: the arm, the hand, the fingers, the sockets there); it then plays on those nodes
  alone. Every other node keeps what the layers below give, to the bit, whatever the layer's clips key there, in its fades
  too. Its markers fire whatever it covers. A bone the skeleton lacks is left out, as a clip's track for it is. A number
  mixed over the layers for a node (`MixAt`, an item's follow of a hand) skips a layer whose mask leaves that node out. An
  item's own clips (`ItemAnimation`) follow the wearer's layers without their masks: those name the wearer's bones. Where
  a layer's clips key nothing but the mask's bones (the humanoids' stance loops), the picture is the same without one; the
  mask makes it a rule for any clip. **Blender's NLA has no masks:** a masked layer's reference is a scene
  whose upper action lacks the other bones' F-curves (`evaluate_animations.py`, the scene key `masks`): `nla-mask` (a strip on a
  masked layer) and `nla-mask-transition` (its transition to one that keys nothing the mask covers). `BoneMaskTests` holds the rest
  to the engine's own evaluation with and without the layer.
- **State machines** (`StateMachineDefinition.cs`: records and `StateMachineBuilder`;
  `StateMachine.cs`): the definition is validated (names resolve, conditions fit their parameters,
  every transition has conditions or an exit time, exit times only from states with clips). The
  runtime puts a fade layer per machine layer on top of the stack, each starting in its entry state
  at full weight. `Update(from, to)`, layer by layer: a changed speed parameter re-times the current
  strip at `from` keeping its place; then transitions in time order: candidates are the any-state
  transitions (not into the current state unless they may restart it), then the state's own; all
  conditions must hold (they're constant within an update); a transition with an exit time is due
  at the exact moment its state reaches it if that falls in the interval, any other (or one whose
  exit time had passed before its conditions held) at `to`, never before the last transition taken;
  the earliest wins, ties by priority; triggers it tests are reset; the new state becomes a fade
  entry (its clip as a strip from that moment: scale 1 / speed, looping forever or played once and
  held, the layer's blend mode) with an entered notice. `Prune(to)` drops entries a later fully
  faded-in entry covers, each with a left notice at the moment it was first covered (that entry's
  fade end). The `Animator` takes a machine: each `Advance` runs `Update`, collects clip events,
  then `Prune`, and queues notices and events together (at one moment: left, entered, clip events);
  `StateChanged`, `Entered(layer, state)` and `Left(layer, state)` deliver and await them like clip
  events. A machine's layer takes its mask from its data (`animation.layer` 2, `mask`; GM5 step B1).
  `Animator.Advanced` comes at the end of each `Advance` that moved the clock, before the frame is posed: for what goes
  with a clip's time rather than its events (a battle figure's leap). `StateMachine.ClipOf(layer, state)` is the clip a state plays, whether or not it was ever entered.
  `StateMachine.AnswersIn` says how long a layer goes on by itself before it would do what it is told now (0: at once), for whoever wants a sound or an effect to begin with the clip (the battle's stage, GM5-197).
- **Gear** (`Animation/Gear.cs`): `Socket` finds a `socket.<slot>` node; an item's transform is
  C⁻¹ (glTF object axes back to Blender's, (x, y, z) → (x, −z, y)), then the socket's posed world,
  then the wearer's transform: Blender's exporter keeps a bone's axes in its joint node but converts
  objects', so an item whose axes line up with its socket in Blender needs the conversion undone.
  `Garment` binds a clothing model's joints to the wearer's nodes by name and gives each matched
  joint its rest world times the wearer bone's deformation (rest⁻¹ · posed): Blender's Armature
  modifier on the wearer (on the body it was made on, glTF's skinning; on another body no refit);
  `Model.Draw(..., world: ...)` draws it from those matrices. `ItemAnimation` mirrors the wearer's
  machine layers into fade layers of the item's own stack: each wearer entry gets an item entry with
  the same fade, playing the item's clip named like the state (start, scale and repeat copied from
  the wearer's strip each time, so speed changes follow) or nothing. Gear is drawn with the wearer's
  owner (one model: one outline, one glow mask) and its hatch anchor (`Model.Draw(..., anchor: ...)`).
- **Composite items** (GM3 step 11; `Docs/Game/Arms.md`, "How it works", step 11; `Animation/Gear.cs`, `Scene/Actor.cs`):
  an item's model is its root, whose model space is the item's frame (origin the grip, Blender's +Y along the weapon,
  glTF's −Z: `ItemAim.Along`), and its `Parts` (`ItemPart`) are models joined at a named node of the root or of an
  earlier part, each an object parented to that node in Blender: at a plain node (an empty) as it is, at a skin's joint
  with C⁻¹ first, as on a socket. Each has a palette of its own (`ItemPart.Palette`, else the item's `ActorItem.Palette`,
  else the actor's; a garment's `ActorGarment.Palette` and its parts placed on its deformed node worlds). The item's
  `Scale` (the race's size in the hand, `race.itemSize`) scales it about its grip under the socket
  (`Socket.ItemTransform(world, transform, scale)` = S · C⁻¹ · socket · placement: Blender's root under the socket
  scaled), its parts and its spring chains with it. An `ItemFollow` moves a part's node toward a socket of the wearer
  (Blender's Copy Location, world space, the place only) by a weight from the wearer's stack (`AnimationStack.MixAt`:
  each acting strip gives 1 while it plays a listed clip before the clip's marker, else 0, mixed over the layers as a
  channel is: a Replace strip by its influence, a Combine strip leaving it, a fade layer's entries by their fades, muted
  layers skipped). An `ItemAim` turns a part as Blender's Damped Track does (`ItemAssembly.DampedTrack`: the least turn,
  after the part's own, pointing its axis at a node of an earlier part; pointing straight away, half a turn about the
  next axis, as `damptrack_do_transform`). A part `WhileFollowed` is drawn only while a follow with a weight above 0
  moves its join (the arrow on the string's nock). `ItemAssembly` places the parts in Blender's order (a part, its
  follows, then the parts joined to it) into an `ItemPlacement`; `Actor.PlaceItem` gives the drawn places. Since GM3
  step 18 Blender's assembly places them the same way on its own (`assemble.py` reads a gear item's `parts` and `tones`
  from an assembly list, `render.py`'s `figure_models` puts the root on its socket at the race's size and each part at
  its join at rest, a part drawn only while followed left out); `ForgedAssemblyTests` holds the engine's places to it.
- **Animated views** (M7 step 7: `Animation/AnimatedView.cs`; since M10 step 1 a scene, `Docs/Scene.md`,
  Q1: `Scene/Actor.cs`, `Scene/SceneView.cs`): an `Actor` is a model with its animator, palette,
  items (`ActorItem`: a model on a socket, optionally an `ItemAnimation`) and garments
  (`ActorGarment`), hanging on a scene node, whose world matrix places it (M7's `Actor.Transform` is
  gone; since GM2-P22 its model space first raised by its `Ground`, "A figure stands by its soles" above); `Refresh` evaluates its pose (and its items') at the animator's time and says whether any
  channel value or its gear changed; drawn, it adds its draw items (the figure, items at their
  sockets, garments from their world matrices, all with the actor as their owner and the node's
  origin as their hatch anchor). A `SceneView` (an `IUiFrameClient` holding a `View3D`, what M7's
  `AnimatedView` was) advances its figures' animators each frame by the time since its last frame
  times its `Rate` (the battle pace; the old game's "slow" stretches durations by 1.5, a rate of
  1 / 1.5) in the frame's animation timing update, so clips run on the clock CSS and Web Animations
  run on; it gives the view new items only when something changed (a held clip or a rate of 0 draws
  nothing new; a node moved, above the figure too, draws again), and dispatches the animators' events
  and notices with the frame's animation events, figures in the tree's order. The host shows the
  view in a `surface` element as any view (`SurfaceViews`).
- **Known differences from Blender's NLA:** fades of hand-keyed rotations (the user's decision
  above: Blender mixes raw, non-unit curve values between keys); rotations more than a half turn
  from rest (Blender blends the stored sign, the engine w ≥ 0; a Combine power of such a quaternion
  turns the long way in Blender); Blender's float32 quaternion power quantises rotations under about
  0.03° (the engine computes in double); constraints are baked into clips, so layering clips with IK
  blends the baked results where Blender would solve the IK again on the blended pose; a plain node's
  (object's) channel that some strip keys but none sets at the moment goes to Blender's defaults
  (location 0) in Blender and to its rest in the engine (game rigs animate bones).

## Reference harness

- **Test models with actions** (`Tools/BlenderReference/make_models.py`): `figure.glb`, a humanoid
  rig like the game's (hips, spine, chest, neck, head; upper arm, forearm, hand, thigh, shin, foot
  per side; a body of tubes skinned with two influences at most), with "idle" (2 s loop: the hips'
  location, the chest's rotation and scale, arm and head rotations), "swing" (0.6 s, fast eased
  rotations; a pose marker "hit") and "twist" (a 270° turn about a bone's axis; the head's keys
  CONSTANT, exported as STEP; the neck nods in the idle too); `stocky.glb`, a stockier model of the
  same rig family without actions (the same bone names, other proportions, the upper arms rolled
  30°, no neck: the head hangs on the chest; a beard bone no clip moves); `reach.glb`, a two-bone arm bent by an IK constraint toward a keyed
  target bone (only the target is keyed; the arm's rotations come from the solver, baked by the
  export). Scene frame rate 60 fps, keys from frame 1. Exported with `ANIMATED`: skins, animations
  in "ACTIONS" mode (each action on an NLA track of its own becomes one glTF animation), always
  sampled, every frame, "Force keeping channels for bones" off, slide to zero (each clip starts at
  0 s).
- **Blender's evaluation** (`Tools/BlenderReference/evaluate_animations.py`, run by
  `make-blender-references.sh` after the renders; scene names as extra arguments limit it): reads
  `Reference/anim-scenes.json` (written by `AnimationReferenceTests.TheSceneFileIsUpToDate` from
  `Animation/AnimationScenes.cs`), builds each scene's model again with `make_models.py`'s builder
  (imported as a module; a path of None skips the export), mutes the NLA tracks, makes the scene's
  action the active one and evaluates it at each time (`frame_set` with a subframe; frame = the
  action's first frame + time × 60). A scene with a `target` builds that model too and plays the
  model's action on the target's armature (its slot assigned explicitly); Blender finds each
  F-curve's bone by name (`pose.bones["name"]`) and applies the channels on that bone's own rest. Writes `Golden/anim-<scene>.json`: each bone's rest head and
  tail and, per time, its deformation in model space (posed after the inverse of rest, the armature
  object's world included) converted to glTF's coordinates (C·D·C⁻¹ with C: (x, y, z) → (x, z, −y);
  joint nodes keep Blender's bone axes, so a joint's glTF world is C times its Blender world).
- **Layered scenes** (`AnimationScenes`: `Layers`, lists of `StripScene`s): the harness removes the
  builder's NLA tracks and builds the scene's (`build_layers`: each strip created at its start frame,
  its action range from the clip's part, then scale, repeat, `frame_start_ui` to its exact start
  (`frame_start` would change its length), direction, blend type, extrapolation, blend in and out
  after the length, and a fixed influence by setting the one key of the influence F-curve that
  `use_animated_influence` creates, which otherwise holds 0). Before that, `bake_rotations` replaces
  every used action's quaternion curves by a unit key per frame (the "Fades of rotations" decision).
  Scene time 0 is scene frame 0. The test compares only the times where every acting strip samples
  its clip on a frame (within 10⁻⁴ of one), at least a third of the scene's; Replace stacks within
  the on-frame tolerance, joints a Combine strip rotates also within Blender's float32 quantum
  (2·√(2·2⁻²⁴) ≈ 6.9·10⁻⁴ rad times the point's distance from the joint: acosf near w = 1).
  `STATVENTURE_ANIM_DETAIL=1` prints every larger error.
- **Gear scenes** (`AnimationScenes`: `Items`, `Clothing`): the harness builds the items and parents
  each of their root objects to its socket bone as an artist would (Blender places a bone's children
  at its tail, so the parent inverse moves back by the bone's length; the root's own transform in
  the item is its `matrix_basis`, as `matrix_world` isn't updated until the depsgraph runs), and the
  tabard bound to the wearer's armature by its Armature modifier (made on the figure, also on the
  stocky armature: Blender's rule). Written per time: each item root's world as a glTF object
  (C · M · C⁻¹) and the tabard's evaluated vertices; `GearReferenceTests` compares item origins and
  axes and every tabard vertex (CPU skinning with the garment's matrices, matched by rest position).
- **Composite gear scenes** (GM3 step 11; `AnimationScenes`' `Composites`: `gear-composite`, `gear-bow-hold`,
  `gear-bow-shoot`, `gear-bow-fades`, `gear-hobbit`, `gear-goliath`): `attach_composites` builds each part (its objects
  renamed `c<item>.p<part>|<name>`, so two copies of a model don't collide), parents the root to its socket as above,
  scaled by the item's size, and each part to its join (a bone parent for a joint); a follow is a Copy Location (world
  space) whose influence a driver reads from a rig property `follow.<item>.<follow>` keyed constant in each clip's action
  (1, then 0 at the marker), so the NLA mixes the weight as it mixes a channel; an aim is a Damped Track (`TRACK_Y`).
  Written per time: each part's root world, each followed bone's world and each weight; `GearReferenceTests` holds the
  parts and bones within the items' tolerance and the weights within 10⁻⁶ (the float32 property), and checks the arrow
  is drawn exactly while its weight is above 0 (measured: within 0.0047 mm, the weights within 6·10⁻⁸).
- **Rendered gear** (`Scenes3D` "gear-swing", `GearedFigure`): placed models now take a placement
  matrix, node world matrices instead of a pose (written to the scene file as each joint's
  deformation) and a group; `render_scenes.py` joins a group's models for the glow mask and the
  ink and anchors their hatching at the group's first model's origin, and clears imported animation
  data (the importer's active action would override the scene's pose).
- **Times** (`AnimationScenes.TimesFor`): every other frame, the middle of every frame, a quarter
  into every fifth, and one time before the start and one after the end (clamping).
- **Comparison** (`AnimationReferenceTests.Compare`): on frames, every bone's rest head and tail
  through the engine's and Blender's deformations within 2·10⁻⁵ m (measured: under 6·10⁻⁷ m).
  Between frames Blender evaluates its curves and the engine interpolates samples h apart, which
  errs by at most h²/8 · f'': each bone's head and tail in its parent's posed frame (moved only by
  its own channels) may be off by 1.5/8 of the larger second difference of those points at the
  frames around, plus 2·10⁻⁵ m. Points in model space would mix a chain's bones, whose curvatures
  can cancel (an IK chain's end follows its smooth target while each bone's rotation bends), so the
  measure is per bone.
- **The game's humanoid clips** (GM2 step 4a; `Tools/Models/humanoid/clips/library.py`, `Docs/Game/Hero.md`, "How it
  works", step 4a): a clip is a JSON file (its frames at 60 fps, loop, markers, keys of XYZ Euler degrees and metres in
  each bone's own axes, bezier or linear), checked, then keyed on the human man's skeleton as the manager's previews key
  it (quaternions with the sign nearer the previous key, data frame n at Blender frame n + 1, the action's range the
  clip's length, markers as events) and exported with `ANIMATED`. The evaluation builds a model named `humanoid/<name>`
  through the family's manifest; three scenes play the frame's test clip `rest-sway` (the tests' data) on its own
  skeleton and on the two bodies. A location is applied from each body's own rest, scaled by its legs since GM2-P22's
  task (every clip's action carries `measure`, library.py's `MEASURE`; "A clip's translations follow the body's size"
  above): the evaluation (`evaluate_animations.py`) scales the action's locations on a target whose chain differs from
  the model's own armature's, as the engine does, and since GM2-P37 keeps a clip's contacts on the target's body (its
  `.glb`, the manifest's `out`; `clip_contacts.py`): the woman's scenes and four on the strong man (`humanoid-death|meditate|
  advance|flee-male-strong`) hold the engine's correction to Blender's within the limits below. Since GM3 step 22 the
  second hand's grip too (`clip_grips.py`, after the contacts): the woman's six gripped scenes (`humanoid-hold-two-handed|
  swing-two-handed|hold-crossbow|crossbow|hold-bow|bow-female`) were made again with it, on frames within 0.004 mm of the
  engine's; the man's, the keyed body, came out the same bytes. A scene binds its clips at its size in the hand
  (`AnimationScene.ItemSize`, the scenes file's `itemSize`, 1 when not given), the size `evaluate_animations.py` holds
  the grip at: step 11's `gear-hobbit` and `gear-goliath` at their races' 0.773 and 1.162, made again so (the manager's
  GM3-P72, 2026-12-13; `Docs/Game/Arms.md`), within 0.0012 mm of the engine's.
- **The family's clips** (GM2 step 4b; `Docs/Game/Hero.md`, "How it works", step 4b): the 34 approved clips
  (`Tools/Models/humanoid/clips/`, their library `Assets/Models/humanoid/clips.glb`, models.pak's `models/humanoid/clips`)
  each played on the man's and the woman's bodies, 68 scenes (`humanoid-<clip>-male|female`) at lighter times than
  `TimesFor` (every other frame and the last, each marker's frame, the middle of every other frame, one before and one
  after): on frames within 0.005 mm, between frames within the rule above. Learned there: **a clip keyed at every frame
  must be keyed linear.** With Bézier keys at every frame Blender's auto-clamped handles flatten each quaternion component
  at its turning points, so its curve bends inside a frame where the engine draws the exported samples straight; the
  rule's allowance (from the second differences at the frames around) fell short by up to 2.42 times (44 of 68 scenes).
  The game only ever sees the frame samples, so linear keys change nothing it shows and make Blender's in-betweens the
  engine's (the manager's choice, 2026-11-18: every clip keyed at every frame is `"ease": "linear"`, the sparse ones
  Bézier). **Layering over the arms:** a stance loop keys the arms alone, so a Replace layer above the idle changes the
  arms and leaves the rest to it, Blender's blend domain, with no engine code (the figure mode's `--play idle+hold-bow`);
  the battle's machine lays them over the arms of every clip (GM5 step B1; "Bone masks" above).
- **The figure mode's play list** (GM2 step 4b; `Samples/Statventure.Sandbox/Figure/`): `--play <clip>[+<clip>][:times],…`
  plays the named clips in turn, each `times` in a row (one strip with that many repeats, its time round the clip as
  Blender's strip counts it, its very end the clip's end), a `+<clip>` laid over it on a layer above for the turn's length
  (`Extrapolation.Nothing` outside it); `--label` names the clip, its time and the view on a dump's frames.
- **Hand-written files** (`AnimationClipTests`): what Blender's sampled export doesn't produce and
  the formulas themselves, against values worked out by hand: STEP holding, slerp the short way and
  exactly (24° a fifth of the way through 120°, which a normalised lerp misses by 2°), CUBICSPLINE
  with tangents times the segment's duration and rotations normalised, clamping to the first value
  (not its in-tangent), snorm16 rotations, a joint resting turned and scaled 2, a plain node's
  absolute channel, channels for nodes a model lacks.

## Spring bones

GM3 step 1 (2026-12-04 and 2026-12-05, the branch `gm3-springs`). The design and its decisions are in
`Docs/Game/Arms.md`, "The springs" (GM3-P2–GM3-P10, GM3-P39–GM3-P43, GM3-P47, GM3-P48); this is how they are built and
what was measured. Hair, cloth, tails and a little soft body swing on chains of bones that a simulation moves after the
clips and before skinning. The algorithm is `VRMC_springBone` 1.0 with `VRMC_springBone_limit` 1.0 (the cone and the
hinge) and `VRMC_springBone_extended_collider` 1.0's plane (the ground), held to pixiv's three-vrm run in Node, and then
a last pass of the engine's own (GM3-P48). The code is in `Animation/SpringMath.cs`, `SpringSolver.cs`,
`SpringPreset.cs` and `FigureSprings.cs`; the joins are in `Render3D/ModelData.cs`, `Render3D/GltfImport.cs`,
`Animation/Skeleton.cs`, `Contacts.cs`, `Gear.cs`, `Animator.cs`, `Scene/Actor.cs` and `Scene/SceneView.cs`.

- **The data** (GM3-P4, GM3-P8). The chains and the colliders are geometry in the model; their numbers are presets.
  - Blender 5.2's exporter writes custom properties of the armature's data bones (not pose bones) as the joints' glTF
    extras (`export_extras`). `GltfImport` reads its keys strictly (exactly the keys named, else the file is refused
    with the form spelled out) into `ModelNode` version 4:
    - `spring` on a chain's root: `{"preset": "<name>", "colliders": ["<group>", …]}` (`ModelSpring`), and since
      GM3-P66 (`model.spring` 2) `"ties": ["<root>", …]`, the chains of its model it is tied to;
    - `colliders` on a body bone (GM3-P62, 2026-12-06): a list of colliders, each `{"shape": "sphere", "radius": r,
      "offset": [x, y, z], "group": "<group>"}`, a capsule with `"tail": [x, y, z]` too (`ModelCollider`; the offset and
      the tail in the bone's space, the radius in metres in the world, as VRM's). Several colliders may name one node,
      as VRM's spring bone colliders do (GM3-P2 holds us to three-vrm), so a body's trunk is covered by many on few
      bones, no helper bones. Step 1's form, `collider` (one, the same object), still reads as a list of one; a bone
      with both is refused. `ModelNode` 3 had the one `Collider`; its upgrade makes it the list (`ModelNode.V3`);
    - `limit` on a chain's joint: `{"shape": "cone" | "hinge", "rotation": [x, y, z, w]}` (`ModelLimit`, GM3-P47).
  - `make_models.py`'s `spring`, `collider` and `limit` write them (the test models keep step 1's `collider`, which
    proves it still reads); the game's models' one writer is `Tools/Models/humanoid/springs.py` (GM3 step 5:
    `colliders`, the trunk's and the thighs' bands fitted to the body's outside; `Docs/Game/Arms.md`, "How it works",
    step 5). A chain is the root and its line of single children down to a leaf. The leaf is the chain's tail (the
    last bone's end, a Blender `<name>.end` bone that deforms nothing); the joints are the root and every bone below it
    but the leaf (`ModelData.SpringChains`). `SpringMoved` marks the root and everything below it.
  - `"ground"` among a chain's groups is the figure's ground: a plane at the figure's node, normal up (its y 0 is where
    the figure stands, `Actor.Placement` having raised the model by its `Ground`).
  - The model's rules (`SpringRules`, each its own problem at its path):
    - a chain: a root naming no preset; a group without a name or named twice; a chain starting inside another; a
      chain that branches or has no tail; a bone of no length;
    - a collider (each of a node's): one on a chain's bone or tail; a radius not finite or below 0; an offset or tail
      not three finite numbers; a sphere with a tail; a collider in no group or in `ground`;
    - a limit: one not on a chain's joint; a rotation not four finite numbers of length 1 (within 0.001; the engine
      makes it exactly unit in double);
    - a tie (GM3-P66): to a name that starts no chain of the model, to its own chain, a pair named twice (each pair is
      named once, by either chain), to a chain of another number of joints.
  - The presets: the record `spring.preset` 1, the kind "Spring preset" at `data/springs/<name>`. Its fields, with their
    defaults:
    - `stiffness` (1), `gravityPower` (0), `gravityDirection` ([0, −1, 0], any length but 0), `drag` (0.4, 0 to 1);
    - `hitRadius` (0 m), `limitAngle` (180°, 0 to 180; GM3-P47).

    Its rules are its limits in the record's own words. `SpringPreset.LoadAll(folder)` loads a data folder's presets by
    name, and a broken one names its file. One preset holds for all of a chain's joints.
  - A worn model's chain (a garment's, a hair part's) hangs from the body's bone of its root's parent's name
    (`Garment`'s seam; `Garment.WearerNodeOf`). A worn chain hanging from a bone the body's springs move is refused, and
    a chain the body already has by that name is the body's.
- **The step** (`SpringSolver.Step`; GM3-P2, GM3-P3, GM3-P39). Each chain is stepped from root to tip, each joint in
  turn:
  - **The forces.** The next tail is the current tail plus `(current − previous)·(1 − drag)` plus
    `axis·stiffness·dt` plus `gravity·power·dt`. The axis is the bone's rest direction under its parent as the parent is
    now.
  - **The length and the limit.** The tail is put back at the joint's length from its head, its direction held by the
    limit.
  - **The colliders.** The tail is pushed out of each collider in the joint's groups in turn: a sphere and a capsule
    (its nearest point on the segment) by their radius plus the hit radius, the ground's plane to the hit radius above
    it. After each push the length and the limit are kept again.
  - **The last pass**, unless it is off (below).
  - **The turn.** The joint is turned from its rest so its bone points at the tail.

  Per the specification, **a joint's length is taken once, at rest, in the world** (GM3-P39). three-vrm 3.6.1 takes it
  again at every update from the child's world place as the last update left it, before the child itself has moved
  (`_calcWorldSpaceBoneLength`). In a moving chain its length so follows the frame's movement, and so the frame rate:
  settled states matched, fast moves didn't, by millimetres. The reference harness makes three-vrm take the
  specification's length (below).

  The numbers are `SpringMath`'s `DVector3`, `DQuaternion` and `DAffine` in double precision, each operation in
  three.js's order. Inside the step there are only +, −, ×, ÷ and √ (a turn from one direction to another needs no
  trigonometry, GM3-P3), so the trajectories are the same bits on every machine (the recorded hashes, below).
- **The limits** (GM3-P47): `VRMC_springBone_limit` 1.0's cone and hinge, as three-vrm 3.6.1's
  `VRMSpringBoneLimitCone` and `VRMSpringBoneLimitHinge` do them.
  - **The space.** A limit's space is the joint's rest turn under its parent as the parent is now. It is turned so its Y
    is the bone's rest axis (about X for an axis straight down, three-vrm's special case; the shortest way otherwise),
    then by the limit's `rotation`.
  - **The two shapes.** A cone keeps the bone within the angle of that Y. A hinge keeps it in the space's YZ plane,
    within the angle of Y either way; the identity hinge bends about the bone's own X.
  - **The angle.** The angle is the preset's `limitAngle` (degrees, so step 5 tunes the bust's cone by its variants
    without rebuilding a model), turned to radians as `limitAngle · (π / 180)` and held from 0 to π.
  - **The cosine.** It is taken once, when the chain is set up, by `SpringMath.Cos`: + − × ÷ alone, so the same bits on
    Linux and Windows, where the C runtimes' cosines may differ in the last bit.
    - Up to π/2 it uses the cosine's series, nested from its 13th term down.
    - Past π/2 it takes −cos(π − x), with π − x worked out exactly as (π's double − x) + 1.2246467991473532e-16 (π's
      remainder).
    - It is within 2.64e-16 of `Math.Cos` over 0 to π, and exactly 1 at 0 and −1 at π.
  - **Not taken.** The specification's spherical limit is left out: it needs atan2, asin, sine and cosine inside the
    step.
- **The last pass** (GM3-P48: `SpringSolver.TurnOut`, `LastPass`). three-vrm's step leaves a tail inside a collider
  while a body drives a chain into it; the pass takes it out.
  - **When.** After the joint's step (the forces, the length, the collisions, each push's length and limit) and before
    its turn is written. A tail still inside a collider of its own groups, or under the ground when the chain names it,
    is turned out by the smallest turn of its bone about its head, and the length is kept exactly.
  - **The closed forms** (+ − × ÷ √): the bone's direction d must satisfy n·d ≥ c.
    - For the ground, n is the plane's normal and c = (hit radius + clearance − the head's height over the plane) /
      length.
    - For a sphere, n is the unit from its centre to the head and c = (r² − D² − L²) / (2·L·D), where r is the radius
      plus the hit radius plus the clearance, D the head's distance from the centre and L the length.
    - A capsule is taken as a sphere at its nearest point to the tail, taken again in each round, as it moves while the
      bone turns.
  - **The smallest turn.** The bone keeps its direction across n and takes n·d = c exactly. A head farther inside than
    the bone is long (c ≥ 1) points straight out along n.
  - **The straight-on rule.** Where the bone points straight into the collider (the squared sine under 1e-12), no turn
    is the smallest. It turns toward its rest direction across n; if that too is straight on, toward the world's X (Z
    where n leans more to X than to Z).
  - **The rounds.** 16 rounds over the joint's colliders in order, then the limit after each round. The limit wins: a
    limit is never exceeded, even where that leaves the tail inside. The pass stops at the first round that leaves no
    tail inside. Otherwise it keeps the least deep of three-vrm's tail and each round's end (the first of equals), so
    the pass never leaves a tail deeper than it found it.
  - **The clearance.** It is 1e-12 m, past the distance's rounding, so a tail turned out tests outside.
  - **Same bits.** A tail inside nothing is returned untouched: with no tail inside, the states are the same bits as
    without the pass (tested on every scene, step by step).
  - **Where it runs.** The pass is on in the figures, the sandbox and the game. It is off only to hold the step to
    three-vrm, which has no such pass (the reference is made and compared with it off and is unchanged).
  - **The cases it can't clear**, measured in `SpringPassTests` (Arms.md's test line names them):
    - **A head deeper inside than the bone is long:** a head 0.3 m under the ground, a bone of 0.2 m, points straight up
      and its tail stays 0.1200 m inside.
    - **Colliders that leave no free direction:** a skirt panel between two thighs is left 0.0398 m inside one,
      three-vrm's own depth (the pass keeps the least deep).
    - **A limit that holds the bone inside:** a 10° cone pointed into a ball leaves the tail 0.0366 m inside it.
    - **A narrow corner:** two colliders meeting at a narrow angle that 16 rounds don't close on. Of the scenes, only
      the tail's: 7.40e-6 m into a shin's capsule at step 133 (joint 3), while it lies on the ground. 64 rounds clear
      it; 4 leave the tail 3.5e-3 m inside and the rope 4e-5 m.

    The largest depth into a collider and under the ground (the hit radius counted) over every step and joint of each
    reference scene, without the pass (three-vrm's step) and with it:

    | Scene | Into a collider, without | Under the ground, without | Into a collider, with | Under the ground, with |
    | --- | --- | --- | --- | --- |
    | pendulum | 0 | 0 | 0 | 0 |
    | rope | 0.0139 m | 0.110 m | 0 | 0 |
    | tail | 0.0253 m | 0.0512 m | 7.40e-6 m (the corner) | 0 |
    | skirt | 0.0120 m | 0 | 0 | 0 |
    | hair | 0.00267 m | 0 | 0 | 0 |
    | cape | 0.00033 m | 0 | 0 | 0 |
    | limits | 0.00324 m | 0 | 0 | 0 |

  - **At rest on the ground.** A chain lying at rest on the ground lies on the surface: the tail's lowest point is
    1.0e-12 m outside its hit radius with the pass, and 1.008 cm inside it without.
- **On a figure** (`FigureSprings`; GM3-P3, GM3-P5, GM3-P40–GM3-P43, GM3-P65). `Actor.Refresh(seconds)` evaluates the clips'
  pose and their contacts, then brings the springs up to the frame; `Actor.Draw` sets the chain joints' turns into the
  pose (and each worn model's into `Garment.WorldMatrices(rest, posed, own)`) before skinning.
  - **On and off.** `Actor.SpringPresets` turns the springs on. Null (the default) leaves the chain joints at their
    rest: the figure comparisons with Blender run so (GM3-P6). Setting the presets, or putting on or taking off a
    garment, finds the chains again; the chains it had keep their state.
  - **The clock.** Each chain steps at a fixed 1/60 s, the time left over carried to the next frame. A frame takes at
    most 6 steps; a longer gap drops the rest of its time. The step count is floored with 1e-9 of a step to spare, so a
    clock adding 1/60 a frame steps once a frame.
  - **The frame's own time.** `SceneView` gives the figures the frame's own seconds, not the battle pace's: a held
    animator's springs still settle. A paused or hidden live view gets no frames, so its springs freeze with it.
  - **Settled.** A chain whose every tail moved less than 1e-6 m in its last step asks for no redraw.
  - **The body between frames** (GM3-P42). Each step takes the body at its own time, the slots' places, turns and sizes
    mixed between the frame before and this one by the step's fraction of the frame. Chains that started together step
    at the same times, and each fraction's slots are worked out once.
  - **Two parts a step** (GM3-P65, the user's Q43). Each 1/60 s step is two steps of the solver (`FigureSprings.Parts`),
    so the chains move as at 120 Hz: the first with the slots halfway between the last step's and this one's (places and
    sizes by lerp, turns by nlerp, once a step for the chains that step together), the second with this step's. A part
    keeps (1 − drag)^(1/2) of the last part's move and pulls for s·(1 − keep)/(2·drag) (`SpringSolver.PartOf`, by square
    roots), so a tail's drag and pull a second are a whole step's; a step of one part is the whole step to the bit (the
    reference scenes step whole). A figure carried (GM3-P40) takes its parts as if it stayed; a seek's replay takes them
    from the rise's slots.
  - **The drawn turns** (GM3-P41). They are the last two steps' turns blended by the time left over (a normalised lerp,
    at most a step behind), so above 60 Hz the chains move every frame. The blend is drawn only and never fed back into
    the state.
  - **A large jump is carried** (GM3-P40). If the figure's node moves faster than `CarrySpeed` (15 m/s) or turns faster
    than `CarryTurns` (2 turns a second) since the frame before, the chains' current and previous tails are moved with
    it, and so is the body's last frame (so the frame's steps take a body that moved only by its clips), and the step
    goes on from there. The figure's node is the placement game code gives the figure (the scene node's
    world, `Actor.Node`), not the clips' hips: a lunge in a clip swings the hair, a figure set down 3 m away carries it.
    Both thresholds are tuned when battles move figures (GM5). They are named constants.
  - **A seek and a new chain are replayed** (GM3-P5, GM3-P43, GM3-P61). After a jump of the clips' clock
    (`Animator.Seeks` counts them: a sequence's restart, a cutscene sought in the editor) every chain is put at rest
    `ReplaySeconds` (1.25 s, GM3-P5 as amended for the two parts) before the clips' time, with the body at its own rest
    (where its garments were made to fit it), and stepped through that time: over its first `RiseSeconds` (0.25 s) the
    body comes from its rest into the clips' pose (the
    nodes the chains and colliders hang from blended from their rest worlds to the pose's, places by lerp and turns by
    nlerp, eased by smoothstep), then each step takes the pose at its time; a time before the
    clips' clock began (under 0) is taken at 0 (the figure where it is now). A chain met for the first time (a figure
    built, a garment put on, the maker's hair swapped) is replayed alike, while the others keep their state. Nothing of
    the rise shows: after a seek into a still pose far from rest the tails move under 1 mm a frame and under 2 mm over
    the half second after (`SpringRuleTests`; 0.204 mm and 0.663 mm in two parts after 1.25 s, where 1 s left 1.722 mm
    and 5.084 mm).
  - **Worn chains.** They are stepped after the body's, their roots under the body's bones.
  - **Ties** (GM3-P66, the user's Q44: `SpringTies`). A garment's chains tied together, directly or through others, are
    one unit: one clock (time left over, started, the last step's slots), stepped a joint at a time across them, each
    part of a step as `SpringSolver.Step` takes it but split at each joint (`Begin` once, then per joint `Advance` for
    every chain, the ties, `Settle` for every chain). The ties at a joint: **the lift**, breadth first from the tails
    their colliders pushed out or the last pass turned out (`Pushed`), which lead: a neighbour farther from a leader than
    its rest distance × (1 + `Slack`, 0.15) is moved to that distance along the line between them, the whole move its
    own, and held again (`Hold`: its length, its limit, its colliders and the last pass, as the step holds a tail), and
    leads in turn; then `Rounds` (one) over every pair still too far, a leader staying and two alike halving the move,
    each moved tail held again. A pair within the slack is never moved, so ties that never stretch change no bit. The rest
    distances are measured when the unit is put at rest at the body's rest in each replay (`MeasureRest`), and carried
    with the state when the springs are found again (`CopyRestFrom`). A hinged chain is moved only within its plane, so
    the tie brings a neighbour only as near as its hinge allows. `FigureSprings.Ties` gives the units' ties (for tests
    and measures; `On` off steps them untied).
  - **An item's own chains** (GM3 step 5, for the flail's chain, the user's Q18): an item held on a socket brings its
    chains in its own model (`HeldItem`: its model, its socket and its own clips' pose at a time). They hang from the
    item's node as the item hangs on its socket, in its clips' pose, after the body's and the worn models' chains, and
    meet the body's colliders of the groups they name and the ground like any chain; their drawn turns go into the
    item's pose (`FigureSprings.ApplyItem`). `Actor` passes its items; the test item is `springs-flail.glb`
    (`make_models.py`, preset `test-flail` in `Tests/Statventure.Tests/Data/Springs`).
- **What the springs leave alone** (GM3-P7):
  - **The clips.** A clip's tracks on chain joints are not bound (`Skeleton`'s binding leaves them out), so a clip never
    moves a bone the springs move.
  - **The figure's ground.** `ModelData.LowestAtRest` leaves out the vertices weighted to anything a chain moves.
    `Actor.GroundOf` leaves out a garment's vertices on its own chains and on bones named like the body's chain bones
    (`Skeleton.SpringMovedOf`), so a tail's lowest point no longer lifts the figure.
  - **The contacts.** `Contacts.cs` leaves the same vertices out of the contact shapes.
- **The sandbox.** The figure mode's `--springs <data folder>` swings the figure's chains by that folder's presets
  (`Tools/Scripts/play-figure.sh … --springs Tests/Statventure.Tests/Data/Springs`).
- **The reference** (GM3-P2, GM3-P39):
  - **The harness.** `Tools/SpringReference/harness.mjs` runs pixiv's `@pixiv/three-vrm-springbone` 3.6.1 on three.js
    0.187.0 (both MIT; the versions pinned by its `package-lock.json`, installed once into the build cache's
    `spring-reference` as Node is). It runs on the test scenes the tests write (`Reference/spring-scenes.json`), one
    `update` per fixed step, and writes every joint's tail after each step to `Reference/spring-reference.json`.
    `Tools/Scripts/make-spring-references.sh` makes both (a minute).
  - **The licence** (GM3-P53, GM3-P57, GM3-P58). The engine's step is a port of three-vrm's order of operations, so its
    MIT notice travels with every copy. In the source: `SpringSolver.cs` opens with three-vrm's copyright line and
    permission notice in full (its `LICENSE` at `v3.6.1`) and which of its functions follow which of three-vrm's files;
    `length.mjs`, which quotes one three-vrm function, carries the same notice. `SpringMath.cs`'s formulas are three.js's
    (`Vector3`, `Quaternion`, `Matrix4` at `r187`, the 0.187.0 the reference runs on), so it opens with three.js's MIT
    licence in full ("Copyright © 2010-2026 three.js authors"; GM3-P58). Since GM3 step 23 both texts ship with the
    packages (`licenses/three-vrm-LICENSE.txt`, `licenses/three.js-LICENSE.txt`, covering `Statventure.dll`) and both
    are rows of the credits, last after Chromium's (`Docs/Packaging.md`, "How it works", step 4).
  - **The length patch.** `length.mjs` replaces three-vrm's `_calcWorldSpaceBoneLength` by the specification's length
    (GM3-P39). It checks the packages' versions and the replaced function's source text, so a changed three-vrm fails
    loudly. The limits are three-vrm's own classes.
  - **The scenes.** The test models are made by `make_models.py` (`springs.glb`: a figure with a rope, a tail, a skirt
    ring and hair on chains, colliders on its head, chest, hips, thighs and shins; `springs-cape.glb`, a worn cape;
    `springs-pendulum.glb`; `springs-limits.glb`, a post with a chain on cone limits and one on hinge limits beside a
    ball). Under scripted motions built from + − × ÷ √ alone (`SpringTesting.cs`) they make seven scenes:
    - a pendulum;
    - the rope on a 3.6 m/s lunge, the thigh swung into it, then the hips dropped so it meets the ground;
    - the tail spun a turn a second, then laid on the ground;
    - the skirt on walking legs;
    - the hair on a shaking head;
    - the cape on a run;
    - the limits on a shaken, turned post.
  - **Held.** The engine (the pass off) is held to three-vrm within 1e-9 m at every step. The largest gap is 8.38e-14 m
    (the rope), the others under 4e-15 m. Each scene moves, and each kind of collider and limit in it moves its tails
    (without the cone limits the tails go 0.25 m elsewhere, without the hinge 0.23 m).
  - **Recorded.** The engine's own trajectories are the recorded SHA-256 of their bytes, with the pass off and with it
    on: the same on the GPU's machine and on lavapipe (and so on Windows, GM3-P3).
  - **The licence.** three-vrm and three run only in the harness and are not shipped. The engine's step is written from
    the specification and follows three-vrm's order of operations.
- **The tests** (`Tests/Statventure.Tests/Animation/Spring*.cs`), each shown able to fail by the mutations:
  - **Against three-vrm** (`SpringReferenceTests`).
  - **The step's rules** (`SpringRuleTests`): the length kept (the largest change 5.0e-16 m on the cape's run); gravity
    alone hangs a chain straight down; stiffness alone keeps its shape; drag loses energy (a pendulum's end travels 2.52
    m in two seconds without drag, 0.10 m with 0.1).
  - **The clock's rules**, on a figure driven as an actor drives it:
    - frames of 1/30, 1/60, 1/144 s and uneven ones give the same states on a still figure, exactly;
    - on the rope's lunge, 144 Hz and 30 Hz draw the same path within 3° (measured 1.490° in two parts a step, 2.220°
      in whole steps, where the lunge speeds up most). A chain thrown onto the ground can come to lie otherwise: a
      collision is all or nothing;
    - above 60 Hz the drawn turns move every frame;
    - a long gap takes 6 steps; frames of no time change nothing;
    - settled chains ask for no redraw (the test figure's 67 frames after it stops);
    - a 3 m jump is carried (6.5e-16 m on the figure), while a move just under the speed swings the rope 0.25 m;
    - a fast turn is carried;
    - a seek's replay equals continuous playback (0 m apart in two parts; 8.3e-17 m in whole steps);
    - a new chain replays while the others keep their state; a second item of the same model brings its own chain (a
      chain is known by its owner, its root and its item);
    - two parts a step (`SpringPartsTests`): a part's keep and pull a second as a whole step's, every figure step two
      parts, a carried figure's parts as if it stayed, a seek's parts from rest, a seek's replay done by hand (from
      the rest pose, rising over 15 steps, two parts a step) bit for bit.
  - **The ties** (`SpringTiesTests`, GM3-P66): three chains in a row, the first pushed by a ball, tied: within the
    slack (1.1595 at most) and the slack given, the middle chain coming forward with the first (56 mm) and the last
    with the middle (5.6 mm), every length kept (1e-16 m); untied the ball parts them to 3.33; two chains whose roots
    are pulled apart, neither pushed: the round brings them together halfway (mirror images, within the slack), untied
    they hang as far apart as their roots; ties that never stretch step the same bits, on or off; a tie is two of the
    chains of as many joints; the fit woman's test skirt and cape with her thigh kicked through them, tied at most 1.95
    and 3.23 times their rest apart, untied 6.16 and 8.46 (the hinges allow no nearer), every length kept; the skirt's
    ties keeping their rest distances when her springs are found again, the skirt going on bit for bit.
  - **The limits** (`SpringLimitTests`): never exceeded, with the pass and without (at most 1.0e-15 past an angle in
    its cosine, a hinge 4.7e-16 out of its plane, all four limits reached); a bone straight down its parent's −Y turns
    its limit about X; the cosine.
  - **The pass** (`SpringPassTests`): no tail left inside in any scene but the named corner; the same bits wherever
    nothing is inside; the straight-on rule; and the cases it can't clear.
  - **The data** (`SpringModelTests`):
    - the import, its refusals and the model's rules (the ties too: a skirt's ring read in, ties not a list of names
      refused, each tie rule broken);
    - `model.node` 3 and its fixtures, the older versions reading without springs; `model.spring` 2's fixture
      `model/ties`, version 1's reading without ties;
    - the presets and their rules;
    - the ground, the contacts and the clips leaving the chains out;
    - worn chains joined by name.
  - **The actor** (`SpringActorTests`, drawn on the GPU and on lavapipe): a figure's chains and its cape swing only with
    presets; a held item's chain hangs from the item as it is drawn and swings, in the item's own clips' pose too,
    every chain drawn where its springs put it; a seek gives the springs of what it replays, whatever came before.
  - **The cost**: `SpringCostTests` (output only).
- **The cost** (GM3-P3, GM3-P43; `SpringCostTests`, measured alone under the shared lock on 2026-12-05 on the PC's GPU
  and on lavapipe, in the Debug build the tests run and in a Release build as the game ships; the springs are the CPU's
  work, so the drivers differ only in the drawing):
  - **Each frame**, the springs' test figure (13 chains, 34 chain bones) walking:
    - Debug: the springs 137–172 µs a frame, 4.0–5.1 µs a chain bone; three of them (102 chain bones) 416–417 µs,
      4.1 µs a chain bone.
    - Release: 28 µs a frame for 34 chain bones and 54–55 µs for 102, 0.53–0.83 µs a chain bone. With the runtime's
      tiered compilation off (every method optimized from its first call) 28 µs and 83 µs, 0.81–0.83 µs a chain bone on
      both drivers. With it on, lavapipe's first measurement (one figure, 158 µs) came before the runtime had optimized
      the step, as tiering off shows.
    - So the design's about 80 chain joints a figure (`Docs/Game/Arms.md`, "Colliders") cost 42–66 µs in Release,
      0.7–1.1 ms for a stage's 16, and about 0.33 ms a figure in Debug.
  - **A chain met mid-scene** replays its last second (60 steps; 1.25 s in two parts since GM3-P65, below) in the
    frame it appears:
    - Debug: 7.7–9.8 ms of animation work for 34 chain bones and 23.0 ms for 102, against 0.1–0.5 ms in the frames
      around. With a 480 × 600 view drawn each frame, that frame takes on the GPU 9.3 ms against 0.4–0.6 ms (34 bones)
      and 23.7–24.1 ms against 0.4–1.0 ms (102); on lavapipe 15.5–16.4 ms against about 8 ms (34) and 34.6–35.5 ms
      against about 12 ms (102).
    - Release: 1.5–1.6 ms of animation work for 34 chain bones and 3.0–4.5 ms for 102, against 0.01–0.08 ms in the
      frames around. With the view drawn, on the GPU 1.8–1.9 ms against 0.25–0.36 ms (34) and 3.5–5.0 ms against
      0.3–0.6 ms (102); on lavapipe 9.1–10.3 ms against about 8 ms (34) and 15.1–18.4 ms against about 12 ms (102).
    - So in the game about 100 chain bones put on at once (the maker swapping a hair style) stay within a 60 Hz frame
      on the GPU; in Debug about 30 do, and about 100 take one frame of 24 ms on the GPU and 35 ms on lavapipe, a hitch
      of one or two frames. The rule is kept (GM3-P43).
  - **In two parts a step with a replay of 1.25 s** (GM3-P65, GM3-P5 as amended; measured 2026-12-11 on the PC, alone,
    in Debug, `SpringCostTests` before and after in the same session):
    - Each frame, 34 chain bones walking: the springs 230 µs on the GPU (127 whole) and 235 µs on lavapipe (160), 6.8
      µs a chain bone; 102 chain bones 681 µs (370) and 692 µs (370).
    - A chain met mid-scene: the animation work of that frame 17.4–17.5 ms for 34 chain bones (7.6–7.7 ms before) and
      49.2–49.8 ms for 102 (20.8–21.0); with the view drawn, on the GPU 17.8–18.0 ms (8.0–8.1) and 49.9–50.7 ms
      (21.3–21.6), on lavapipe 26.8–29.4 ms (14.7–19.3) and 62.0–63.8 ms (33.8–38.2). In Release, the fit woman in the
      test skirt (130 chain joints) replays a seek in 108 ms (42 ms whole, 1 s), about seven 60 Hz frames where it was
      under three. The live views' frames: "With the bodies' colliders" below.
  - **With the bodies' colliders** (GM3 step 5: GM3-P62's colliders a bone, hundreds a body; measured 2026-12-11 on the
    PC, alone, springs on against off in the same run, the game's own views in the Debug build the tests run, medians
    of 300 frames at scale 1 and 1.65; the numbers are "springs on (off)"):
    - Without a broad phase every tail joint was tested against every collider of its groups each step: in the
      sheet, the carousel and the maker the animation work of a frame took 0.88–0.89 ms (0.09) with the lizardman's
      tail (6 joints, 299 colliders met) and 0.76–0.77 ms (0.10) with the Half-Beast's fox tail (5 joints, 246), a whole
      frame on the GPU 1.13–1.34 ms (0.33–0.53) and 1.08–1.27 ms (0.36–0.59), past GM2's 0.34–0.56 ms; on lavapipe the
      animation work 0.93–0.97 ms (0.12–0.17) and 0.84–0.93 ms (0.15–0.22), the whole frame 23–84 ms either way.
    - **With the broad phase** (GM3-P64: a bone's colliders looked at only when the tail is within reach of the sphere
      about them all, the results the same to the bit): the animation work 0.31–0.32 ms (0.09) with the lizardman's tail
      and 0.52 ms (0.10) with the fox tail, a whole frame on the GPU 0.55–0.76 ms (0.32–0.53) and 0.79–1.13 ms
      (0.36–0.61); on lavapipe 0.39–0.46 ms (0.15–0.20) and 0.63–0.68 ms (0.19–0.24), the whole frame 27–84 ms, on and
      off within its noise. So a tailed figure costs about 0.2–0.5 ms more a frame than a figure without springs in
      the Debug build, against about 0.8 ms before.
    - One step of the solver alone (warmed up, nine rounds each way; the fit woman's pieces are not in the game's
      views until her family is packed, Docs/Game/Arms.md GM3-P50): the lizardman's tail 39 µs in Release (81 µs
      without the broad phase) and 219 µs in Debug (815); the fox tail 50 (71) and 352 (714); the fit woman's long hair
      (7 chains, 26 joints, 265 colliders met) 282 (532) and 1596 (5062); the springs' test cape (9 chains, 63 joints)
      330 (608) and 1430 (8349); the test skirt (32 chains, 128 joints, every one near the hips and the thighs, so the
      broad phase skips least) 1610 (2208) and 11347 (22000).
    - **In two parts a step** (GM3-P65; 2026-12-11, the same views at scale 1 in Debug, before and after in one session,
      "springs on (off)"): a whole frame on the GPU 0.86–0.99 ms (0.35–0.43) with the lizardman's tail, where it was
      0.58–0.73, and 1.19–1.35 ms (0.35–0.41) with the fox tail, where it was 0.82–0.84; the frame the springs come back
      on (a replay) 33–52 ms with the lizardman (14–17 before) and 60–61 ms with the fox (25). On lavapipe the whole
      frame 27.5–41.9 ms (24.9–40.8) and 54.9–84.1 ms (53.5–82.8), within its noise of before; the replay's frame 56–90 ms
      (37–57) and 114–142 ms (76–104).
- **On the game's figures** (GM3 step 5, `Docs/Game/Arms.md`, "How it works", step 5):
  - **The real chains.** The fit woman's long hair and bust, the test skirt and cape on her, and the 72 tails carry
    chains, presets and the bodies' colliders, written by one writer (`Tools/Models/humanoid/springs.py`). A garment's
    chains are hinged at every joint (`VRMC_springBone_limit`'s hinge, the identity turn, its plane straight out from
    the body: the user's Q31), so a leg or the seat pushes a chain out and never round it; collisions move joints only,
    and a free chain slid round a leg let the cloth between two chains cut through it.
  - **Blender's side.** `Tools/Models/humanoid/render.py`'s `figure_ground` and `Tools/BlenderReference/
    clip_contacts.py` leave the vertices a chain moves out as the engine does, so both sides stand a chained figure on
    the same ground and keep the same contacts.
  - **The game.** The game's figures swing (`HeroFigure.Build` sets `Actor.SpringPresets` from the data's
    `data/springs`, the tails' five presets in `data.pak`; the live views' figures take the built figure's presets):
    the sheet, the carousel and the maker.
  - **Held to Blender.** The figure comparisons run with the springs off (`AssemblyTests`, `LiveViewReferenceTests` set
    `SpringPresets` to null; GM3-P6). The one skinning check on a simulated pose: the sandbox's figure mode writes the
    pose it draws into the scene (`Actor.Drawn`: the body's pose and each garment's node worlds with the chains' turns;
    `FigureView.SceneOf` adds a garment's own chain joints to its pose), so Blender skins the same turns:
    `HumanoidReferenceTests`' `humanoid-lizardman-tail-swung`, the lizardman with the lizard tail swung by the game's
    preset in evade's leap, from the side, under `ReferenceLimits.DetailedFigure`.
  - **The sandbox.** The figure mode's `--floor <glb>` (a floor drawn as scenery), `--turn at:seconds:degrees` (timed
    turns of the figure) and `--measure <file>` (`FigureMeasure.cs`: per frame each chain's depth into the colliders and
    under the ground, the skin's too, its angles from rest and per frame, each banded bone's cover, and the body through
    each worn garment with chains: the skin the cloth covers at rest, each vertex's side of the part of the cloth that
    covered it, the vertices more than 1 mm outside it counted, the farthest and the bones they follow; step 5's
    "vertex-frames" sum the counts over a film's frames).

## Steps

1. **Clips from glTF.** `GltfImport` reads the animations (channels, samplers; STEP, LINEAR,
   CUBICSPLINE) into clips; sampling per Appendix C into a `ModelPose`. A test figure with a rig like
   the game's (hips, spine, head, arms with hand sockets, legs) and actions animated at 60 fps with
   eased keys (and one using an IK constraint, baked by the export), exported sampled with unkeyed
   channels dropped. The Blender evaluation harness. Tests: poses at frames exact, between frames
   within the measured tolerance; hand-written files for STEP, CUBICSPLINE, clamping and channels on
   plain nodes.
2. **Rest-relative clips shared by bone names.** Clips hold rest-relative channels bound by node
   name; any model of the family plays them on its own rest pose. A second figure with other
   proportions and the same bone names; Blender plays the first figure's actions on it.
3. **Layers and cross-fades (Blender's NLA).** Tracks of strips (clip, start, speed, repeats or
   loop, hold, blend in/out, influence, Replace or Combine); keyed channels only; the engine's
   cross-fade is a strip blending in over the one below. Reference: the same NLA tracks in Blender.
4. **Events.** Pose markers exported as animation extras; events fired as playing strips pass them
   (loops, speed, blending). Firing rules Blender doesn't define are asked first.
5. **State machines.** The graph as data (parameters, layers, states, transitions, any-state, exit
   times, cross-fades), the runtime that turns it into NLA strips, a C# builder; transition logic
   unit-tested, a scripted run's strips checked against Blender.
6. **Gear.** Socket nodes; items drawn at a socket's posed transform; clothing skinned to the
   wearer's skeleton by bone names, deformed as Blender's Armature modifier deforms a mesh bound to
   another armature. Rendered references of an animated, geared figure (shading and ink) at a few
   times.
7. **Animated views.** Animators driven by the UI's frame clock (the same time as CSS and Web
   Animations, so battle choreography stays in step), a playback rate (the old game's battle pace),
   views redrawn only when a pose changed; a playing figure in a `surface` element against direct
   renders; cost per figure measured.

## Status

Started 2026-10-31 (decisions asked and recorded); done 2026-10-31.

- **Step 1, clips from glTF (2026-10-31, 584 tests): done.** `ModelAnimation` in `GltfImport`,
  `AnimationClip`/`AnimationCurve`/`AnimationTrack`, `Skeleton`/`PoseBuffer`/`ClipBinding`;
  `figure.glb` and `reach.glb` with actions, `evaluate_animations.py`; scenes `figure-idle`,
  `figure-swing`, `figure-twist`, `reach-reach` and `AnimationClipTests`. Measured: on frames every
  bone within 0.0006 mm of Blender (the baked IK included); between frames up to 3.6 mm in the
  parent's frame (the swing's forearm, 9 mm at the hand in model space), at most 0.73 of the
  interpolation allowance. Found on the way: the exporter writes every quaternion with w ≥ 0, so
  samples change sign where a local rotation passes 180° (the swing's upper arm, the IK arm), which
  only the short-way slerp follows; Blender's IK solution moves like the square root of the
  target's motion where the chain starts fully stretched, which no sampling follows between frames
  (the test arm's target now starts within reach); judging between-frame errors by points in model
  space failed the IK arm, whose bones bend more than its end. Checked by breaking: slerp the long
  way, a normalised lerp, STEP interpolated, cubic tangents unscaled or rotations unnormalised,
  joint channels kept absolute, plain nodes made relative, the basis before the rest, translations
  not divided by the rest scale, no clamping and an off segment search each fail a test.
- **Step 2, clips shared by bone names (2026-10-31, 586 tests): done.** The binding by name and the
  channels on each model's own rest came with step 1; this step checks them against Blender:
  `stocky.glb` and the scenes `stocky-idle` and `stocky-swing` (the figure's actions on the stocky
  armature). On frames within 0.0005 mm, between frames at most 0.72 of the allowance. Checked by
  breaking: channels played as absolute local transforms (a naive by-name playback) pass every
  same-model scene and fail both stocky scenes; ignoring the target's rest rotation (its roll) fails
  them all.
- **Step 3, layers and cross-fades (2026-10-31, 592 tests): done.** User decision during the step:
  fades blend unit samples (Blender's NLA mixes raw, non-unit quaternion curve values between keys:
  4° apart mid-fade on the test swing; exporting the lengths or slerp fades were not chosen).
  `AnimationStack`, `AnimationLayer`, `AnimationStrip`, `ClipBinding.NodesDriving`; the figure's
  fourth action "pulse"; scenes `nla-replace` (an idle under a swing blending in and out),
  `nla-combine` (an idle and a pulse added over a held swing at fixed influences), `nla-timing`
  (parts, half and double speed, fractional and reversed repeats, holds both ways, blends on held
  strips, a part's end at a strip's end), `stocky-nla`; `AnimationStackTests` (blend limits, a
  cross-fade). Measured: Replace stacks within 0.001 mm of Blender, Combine within half its float32
  quantum (0.4 mm at the head where Blender drops a 0.01° rotation). Found on the way: Blender's
  quaternion curves aren't unit between keys (the decision above); its float32 power drops tiny
  rotations; frame classification and strip ends need a tolerance (float32 clip lengths); test
  clips that end where they start hide the strip-end rule, and blends only on unheld strips hide
  where held strips are evaluated (both scenes extended). Checked by breaking: Combine mixed like
  Replace, its rotation order swapped, scales added, locations mixed, influence ignored; Replace
  rotations slerped, smoothstep ramps, every channel replaced, Hold Forward reaching back, no Hold
  before a first strip, reversal ignored, the scale inverted, no strip-end case, the influence at
  the unclamped time, rotations taken with w ≤ 0 each fail a scene.
- **Step 4, events (2026-10-31, 609 tests): done.** User decisions: every acting strip fires,
  queued like CSS animation events (awaitable), names only. Markers exported as extras, read into
  clips; `CollectEvents`, `Animator`, `IUiFrameClient` in `UiDocument`'s frame steps. The figure's
  actions carry markers (the swing's whoosh and hit, two at one frame in the idle, the pulse's first
  and last frame); Blender's markers are written to the single-clip references and the clips'
  events must be them (`ClipEventsAreTheActionsMarkers`); `AnimationEventTests` covers the rules.
  Found on the way: a check that held strips don't fire was redundant (events lie inside the strip,
  where it's never held), and so is the end-of-strip check unless one step spans the end; events "at
  one time" differ by float32 noise, so same-moment ordering needs the epsilon. Checked by
  breaking: influence 0 firing, events at the previous frame's time firing again, reversed strips
  passing markers forwards, unsorted events, same-moment passes or layers out of order, markers past
  a fractional last pass, clip events before CSS animation events, deliveries not run as game code
  and seeking that fires each fail a test.
- **Step 5, state machines (2026-10-31, 622 tests): done.** User decisions (two rounds and two
  follow-ups): layers of states, Blender's transition rule for cross-fades, parameters with exit
  times, fades over the current blend, speeds from numbers or parameters, state notices, data
  records now, fades in seconds, restarts per transition (off by default), triggers kept until used,
  both clips playing through fades. `FadeLayer`, `StackLayer`, `PoseBuffer.CopyFrom`/`MixToward`,
  `StateMachineDefinition`/`Builder`, `StateMachine`, the `Animator`'s notices. Blender: transition
  strips made headless with the NLA editor's operator (the factory startup has a window; its largest
  area turned into an NLA editor), scenes `nla-transition` (Replace sides, the outgoing half a swing
  held mid-swing) and `nla-transition-combine`: within 0.001 mm and within the Combine quantum.
  `StateMachineTests`: validation, entry states, triggers at the update's time, exit times at their
  exact moment (also inside a frame), triggers kept, priority, restarts, all conditions, speed
  parameters re-timing, interrupted fades with every clip playing, notice order and awaiting.
  Found on the way: an outgoing clip held at its last frame was the rest pose, which hid the
  channel-union rule in the Replace scene (now held mid-swing); every exit fell on a frame, which
  hid exact exit moments (a 1.25× swing now exits at 29.8 frames); a transition due at the update's
  time could be placed just before a just-taken exit (now never before it), and notices need a
  stable sort; an entry is left as soon as any later entry is fully in (an interrupted fade's oldest
  side goes first). Checked by breaking: mixing only the incoming side's channels, sides not over the
  layers below, smoothstep fades, unheld strips, shares ignoring later entries, triggers never used
  up, the state's own transitions first, any-state transitions always restarting, exit transitions
  at the update's time, speeds taking effect at the update's end, any condition sufficing, left
  notices at the update's time, entered before left and clip events collected before the
  transitions each fail a test.
- **Step 6, gear (2026-10-31, 631 tests): done.** User decisions: dedicated `socket.<slot>` bones,
  clothing deformed as Blender's Armature modifier (garments per body type), items with bones and
  clips of their own played with the wearer's states. `Socket`, `Garment`, `ItemAnimation`,
  `StateMachine.StateNameOf`, `Model.Draw` world and anchor parameters; test models: socket bones on
  both figures, `sword.glb`, `tabard.glb`, `pennant.glb`; Blender scenes `gear-figure` and
  `gear-stocky` (items within 0.0012 mm, garment vertices within 0.0002 mm) and the rendered
  `gear-swing` (shading and ink match). Found on the way: the exporter converts objects' axes but not
  bones', so items need C⁻¹ at their socket; in the harness a fresh object's `matrix_world` is stale
  (use its basis); the importer's active action overrode the render scene's pose (the M6 models had
  no animations); a character with its gear is one model (M6's outline rule), so gear takes the
  wearer's owner and hatch anchor, and the harness groups them; at 30° the raised arm's top face
  was a sliver (turned to 40°); the flag needed the sun behind it before the hatch anchor could be
  tested. Checked by breaking: items without the axis conversion, garments by glTF's bind (passes
  on the figure, fails on the stocky one), the garment deformation in the other order, item clips
  ignoring the wearer's speed or fades, gear as a model of its own and gear hatched from its own
  origin each fail a test.
- **Step 7, animated views (2026-10-31, 635 tests): done.** `Actor`, `ActorItem`, `ActorGarment`,
  `AnimatedView`, `ItemAnimation.Evaluate`. `AnimatedViewTests`: the view is drawn on every frame a
  pose changes and not after a clip holds its last frame, again when the figure moves, not while the
  rate is 0; its picture is the figure at its clock's time byte for byte; its clock is the document's
  (an element animation started with it reads the same time each frame, and at the slow pace 1 /
  1.5 of it); the cost is measured. Measured on this PC (Ryzen, RX 9070): the frame's animation work
  (advancing, transitions, events, poses, draw items) 45-75 µs per geared figure (sword and tabard,
  two machine layers), 1.1-1.8 ms a frame for 24; a 1080p frame of the 24 figures 1.5 ms on the GPU
  (`STATVENTURE_MEASURE=1` runs that measurement). A 2016-class GPU is untested (as in M6). Checked
  by breaking: items set every frame, a moved figure not seen, the view's rate ignored and the pose
  a frame late each fail a test. (M10 step 1 replaced `AnimatedView` with the scene, `SceneView`, and
  moved these tests to `Tests/Scene/SceneViewTests.cs`: `Docs/Scene.md`, "How it works", step 1.)
- **M7 done (2026-10-31, 635 tests).**
- **2026-11-20, GM2's engine task "the figure's ground" (GM2-P22; the branch `gm2-figure-ground`):** a clip's bone places
  scaled by the playing body's measure over the keyed body's (`model.animation` version 2's `measure`, `ClipBinding.Scale`;
  Blender's side `clip_measure.py`), exactly 1 on the keyed body; an actor drawn standing by its soles (`Actor.Ground`,
  `Actor.GroundOf`, `Actor.Placement`). "How it's done", the two bullets after "Skeletons and poses"; `Docs/Game/Hero.md`,
  "How it works", "The figure's ground".
- **2026-11-22, GM2's engine task "contacts kept" (GM2-P37; the branch `gm2-contact`):** a clip keeps its contacts with the
  ground on a body other than the one it was keyed on (`model.animation` version 3's `contacts`, `ClipContacts`,
  `ContactShape`, `ContactCorrection`, `ClipBinding.Contacts`, `Skeleton(body, worn)`; Blender's side `clip_contacts.py`),
  nothing changed on the keyed body. "How it's done", "A clip keeps its contacts"; `Docs/Game/Hero.md`, "How it works",
  "Contacts kept".
- **2026-12-12, GM3 step 22 "the second hand's grip" (GM3-P51, the user's Q102–Q104; the branch `gm3-step22`):** for the
  six clips that hold an item in both hands the second arm solved at every key time after the contacts, so its socket
  takes the place and turn it has in the main socket's frame on the keyed man, the place times the item's size in the hand
  (`model.animation` version 4's `grip`, `ClipGrip`, `GripSolve`, `GripCorrection`, `ClipBinding.Grip`,
  `ClipBinding(clip, skeleton, itemSize)`, a hero's figure at its race's, Q82; the bow's draw at the body's own distance,
  the string let go over 0.1 s; Blender's side `clip_grips.py`, a scene's `itemSize`), nothing changed on the keyed body.
  "How it's done", "The second hand's grip"; `Docs/Game/Arms.md`, "How it works", step 22.
- **2026-12-05, GM3 step 1 "the springs in the engine" (GM3-P2–GM3-P10, GM3-P39–GM3-P43, GM3-P47, GM3-P48; the branch
  `gm3-springs`):** spring chains swung by `VRMC_springBone` 1.0 with its cone and hinge limits and the ground's plane,
  held to three-vrm within 1e-9 m, with the engine's last pass that turns a tail out of what it is left inside; on a
  figure at a fixed 1/60 s step (`FigureSprings`, `Actor.SpringPresets`), `ModelNode` version 3 with the chains,
  colliders and limits from the joints' extras, the presets as records (`spring.preset`). "Spring bones" above;
  `Docs/Game/Arms.md`, "How it works", step 1.
