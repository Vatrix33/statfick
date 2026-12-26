# Audio (M8)

The game's sound: the old game's music, rebuilt as a game synthesizer whose output matches Chromium
152's Web Audio renders of the old scripts sample for sample, plus synthesized sound effects, played
through OpenAL Soft at the device's rate.

## Decisions (user, 2026-10-31)

Asked before the milestone started; also in `Docs/Engine-Plan.md`, "Decisions for M8".

- **Fidelity:** sample for sample, within float rounding. Chromium 152's Web Audio processing is
  ported (the oscillators' band-limited wavetables, the biquad formulas, the AudioParam automation
  timeline, 128-frame render quanta, the convolver, the compressor, the stereo panner, buffer
  sources) and offline renders of every theme are compared with Chromium's (OfflineAudioContext).
- **A game synthesizer:** the engine offers instruments, voices, a sequencer, effects and buses
  shaped for the game; the old music scripts are rewritten onto it, producing the same sound. (A
  Web Audio-like public API was not chosen.)
- **Private Blink nodes underneath:** the ported processing nodes stay internal; each instrument
  builds the same small graph per note as the old scripts did, so renders match Chromium exactly.
  The game sees themes, cross-fades, effects and bus volumes.
- **Music data:** generated C# data records (a script reads the old JavaScript data in the
  harness's Chromium and writes them into the engine's source); M9 adds the pack form, M11 the editor.
- **The old score engine is dropped:** every one of music.js's 24 original scores is replaced at
  load by a remastered theme from music-composer.js (38 themes and the regional battle
  arrangements); only the composer, its themes and music.js's master chain (master gain, limiter,
  theme fades) are ported. So no DelayNode and no `Math.random` (the composer's randomness is its
  own seeded mulberry32).
- **Sound effects:** synthesized from the same nodes (one-shot patches as data), on an effects bus,
  triggered by the game or by clip events (Docs/Animation.md); no audio files. Which sounds the
  game gets is decided at port time.
- **The port adds sound effects (user decision 2026-11-03):** the finished port has proper sound
  effects. The old game has none (music only), so the port makes them as new work: it asks which
  sounds the game gets and makes them as effect patches. The first one asked for: a small sound
  when a rune is slotted (Docs/Engine-Plan.md, "Decisions for M8").
- **The FFT (asked during step 2):** Chromium 152 computes Web Audio's FFTs (periodic wave tables,
  the convolver) with the RustFFT 6.4.1 crate, which on this PC's CPU (AVX2 + FMA) runs its AVX/FMA
  algorithms; the engine ports exactly those, bit for bit, emulating AVX and FMA on CPUs without
  them. (Not RustFFT's scalar path or pffft within a rounding bound.)
- **The convolver's partitioning (asked during step 4):** always the offline structure (stage FFTs
  doubling from 128 to 32768 points, all on the audio thread), as the references render it; not
  Chromium's live structure (2048-point stages, later ones on a background thread). The big
  stages' cost is measured in step 7.
- **Output:** at the audio device's own rate, as Chromium's AudioContext runs, in 128-frame quanta,
  about 20 ms queued ahead.
- **Step 6 (asked 2026-11-01, before its code):**
  - *Theme data:* records of the authored specs as `MusicThemes.all()` returns them (55 themes, the
    regional battle arrangements expanded, loudness trims applied); `compile()` and `lint()` ported
    and run at load, lint as a test.
  - *Instruments, percussion, rooms:* generated records too; an instrument's kind picks the C# code
    for its per-note graph; modes and chord qualities are constants beside the compiler.
  - *Theme checks:* committed fixtures for every instrument kind, percussion voice, texture, room,
    the master chain and fades; the 55 full themes in an opt-in test (`STATVENTURE_THEMES=1`)
    against four Chromium renders per theme kept in the build cache (first rule: each engine
    sample inside their per-sample min/max widened by their largest spread; changed, see below).
    The full renders are too big to commit (67 minutes, 1.5 GB of float32 per render, gzip 93 %);
    Chromium's own renders differ on almost every sample by up to 2e-4 (its summing order).
  - *exp and pow:* V8 15.2's `Math.exp` is LLVM libc's correctly rounded exp (Chromium 152's pin),
    ported line for line. `Math.pow` and `**` are `std::pow`, the system glibc 2.43 pow (its FMA
    variant on this CPU); re-asked once that was found: glibc's `e_pow.c` is ported as `__pow_fma`
    runs it. Both checked against V8's results.
  - *Theme API:* string ids (`"alder-vale"`, `"combat@alder-vale"`, boss ids), `Play(id)` with
    music.js's fades, `Stop()`; choosing the theme (`desiredTheme`) comes with the game port.
    Since port task 8 (2026-11-07, old game only) music.js crossfades between two region themes: the old one plays on
    while it fades out over 4 seconds and the new one fades in over the same time (`fadeOut`, `scheduleFading`; W14),
    and in the empty regions the last charted region's theme plays on (W28). `Play(id, crossfade)` does the same since
    GM4's step A2 ("The region crossfade" below); without a length it switches as music.js did before task 8.
  - *Voice cleanup:* at the end of the render quantum in which a voice's first source ended; the
    fixtures make Chromium do the same by suspending its render every quantum.
  - *Fixture sums (asked during step 6):* fixtures whose notes sum three or more inputs at a node
    pass if Chromium's render lies inside the per-sample min/max of 16 engine renders with the node
    inputs summed in shuffled orders (a seeded test hook), widened by their largest spread (first 4;
    re-asked when 4 undersampled thunder's 5 summed bursts and the gong's 6 partials). The
    float-rounding bound doesn't survive the IIR filters after such sums (a choir note: Chromium's
    own renders 6.4e-7 apart).
  - *The full themes' rule (asked after the first run):* the engine renders each theme in 4
    shuffled summing orders too; at every sample its range and Chromium's 4-run range must come
    within the larger of the two spreads (the first rule, one engine render inside Chromium's range,
    failed 6 of 55 themes by summing order alone).
- **Step 7 (asked 2026-11-01, before its code):**
  - *Streaming:* an audio thread feeds an OpenAL streaming source queued buffers (4 × 5 ms).
  - *Output path untouched:* direct channels, HRTF off, OpenAL's limiter off, the device's rate.
  - *Volumes:* music = `Soundtrack.Volume` (before the limiter, as music.js); effects on the
    effects bus; master last on the mix; 40 ms ramps.
  - *Headroom:* none; past ±1 the system clips, as with Chromium.
  - *Device changes:* follow the default device, keep the graph's rate (OpenAL resamples).
  - *No device:* keep rendering in real time, silently.
  - *Minimized:* pause all audio, resume where it was (not the old game's restart).
  - *Threading:* game calls queued, applied before the next quantum; no locks while rendering.
  - *Theme starts (asked after measuring):* the 7 rooms' impulse responses and convolver kernels
    are prepared once by a worker when the audio system starts and shared (a theme start had cost
    12–23 ms on the audio thread, about the whole buffer).
- **Step 8 (asked 2026-11-02, before its code):**
  - *Patches:* layers of tones (a wave or harmonics, a frequency sweep) and noise bursts, an
    optional filter, each with its delay, attack, level and decay.
  - *Room:* dry, straight to the effects bus.
  - *Clip events:* a table per actor from event name to patch; `Effects.Play` for game code.
  - *Variation:* optional pitch and level ranges per patch, from a seeded mulberry32.
  - *Position:* pan and volume from the caller (set on the actor for its table).
  - *Voice limits:* per patch (4 by default) and 32 overall; past one, the oldest fades over 5 ms.

## What the old game uses (surveyed 2026-10-31)

- **music.js:** the master chain: a gain of 0.58 × the volume setting (1 for exports) into a
  DynamicsCompressor (threshold −18 dB, knee 18, ratio 3, attack 6 ms, release 220 ms) into the
  destination; theme selection (`desiredTheme`: the region's theme, a battle's regional arrangement
  `combat@<region>` or a boss theme); switching: the old bus `cancelAndHoldAtTime(now)` then a linear
  ramp to 0 over 0.55 s, the new performance's bus from 0 to 1 over 0.8 s; a 45 ms timer scheduling
  steps 0.2 s ahead; stopping when the document is hidden; `renderOffline(theme, rate)` (one pass
  of the form plus 4.5 s of tail, steps at 0.05 + n · stepSeconds) gives the references. The volume
  is one slider, 0–100 %, saved in localStorage.
- **music-composer.js** (`compile`, `perform`, `lint`): themes compiled from specs (forms,
  sections, layers, grooves, palettes) into timed steps; a performance builds per-note graphs:
  oscillators (sine, triangle, sawtooth, square and custom periodic waves from harmonic tables),
  noise and plucked buffers (looping, playbackRate), biquads (lowpass, highpass, bandpass, peaking,
  lowshelf, with Q), gains with setValueAtTime, linear and exponential ramps and setTargetAtTime,
  low-frequency oscillators modulating gains and a frequency, stereo panners, a convolver room per
  theme (an impulse response generated from seeded noise), sends and EQ.
- **music-themes.js:** the theme specs (38, plus the regional battle variations by `arrange`) and
  per-theme gains.

## Method

As M3–M5 did with Chromium:
1. **Reference first.** A harness (`Tools/AudioReference`, an Electron app run by
   `Tools/Scripts/chromium.sh`) renders in Chromium 152's OfflineAudioContext: small fixtures (a
   graph in JavaScript and its C# twin, a fraction of a second each) for each node and rule, and
   the old game's themes through `Music.renderOffline`. Fixture renders are committed as references,
   so the tests run anywhere; the full themes' renders are too big and stay in the build cache
   (step 6's decisions).
2. **Port the rule** from Blink's source (`~/.cache/stat-fick-build/reference-src/chromium-152-source/webaudio/`:
   `modules/webaudio` handlers and `platform/audio` DSP, the x86 vector math and kernels; the
   RustFFT 6.4.1 crate in `~/.cache/stat-fick-build/reference-src/rustfft-6.4.1/`; glibc 2.43's
   float functions in `.../reference-src/glibc-2.43/`),
   in the same float operations and order, rather than tuning until renders match.
3. **Test against the reference** within float rounding (the bound worked out per rule from float32
   precision, not fitted); every rule gets a test that fails when the rule is broken.

## Steps

1. **Harness and the render core:** `Tools/AudioReference` and its capture script, the reference
   file format; the private graph (render quanta of 128 frames, pulling inputs, channel
   up/down-mixing as Blink's AudioBus, summing), AudioParam with Blink's automation timeline (every
   method, a-rate and k-rate, audio-rate inputs to parameters), gain, buffer sources (loop,
   playbackRate, offset, start/stop), offline rendering. Fixtures for each.
2. **Oscillators and periodic waves:** Blink's band-limited wavetables (sine, square, sawtooth,
   triangle, custom harmonics), frequency and detune, start/stop.
3. **Biquad filters:** the coefficient formulas of each type the composer uses (and the rest Blink
   has), parameter automation, the filter state.
4. **Convolver and stereo panner:** Blink's Reverb (normalization, partitioned FFT convolution with
   the Rust FFT, the background stage threading reproduced deterministically), the panner's
   equal-power law.
5. **Dynamics compressor:** Blink's compressor kernel (pre-delay, detector, knee curve, makeup gain).
6. **The game synthesizer:** the composer ported onto the private nodes (instruments, rooms,
   performances, the sequencer), the master chain and theme fades; the theme data generated as C#
   records from music-themes.js; every theme's offline render compared with Chromium's.
7. **Output:** OpenAL Soft streaming at the device's rate, 128-frame quanta, about 20 ms queued, an
   audio thread rendering ahead, buses (master, music, effects) with volumes, device changes and no
   device.
8. **Sound effects:** one-shot patches as data on the effects bus, triggered from game code and clip
   events; tests against Chromium renders of the same patches.

## How it works

### The render core (step 1)

All of it is internal to the engine (`Engine/Statventure/Audio/`); the game will see the synthesizer
of step 6, not these nodes.

- **`AudioGraph.cs`:** `AudioGraph` is the context: a float sample rate (as Blink keeps it), a frame
  clock, the destination (an offline destination: explicit channel count, speakers). `RenderQuantum`
  is OfflineAudioDestinationHandler::RenderIfNotSuspended: the pre-render task finishing sources past
  their end (HandleStoppableSourceNodes, which also finishes sources nothing pulls), the destination's
  input pulled into the bus, the clock advanced, finished sources released and their `Ended`
  callbacks run. `RenderOffline(length)` is an OfflineAudioContext's render. `AudioNode` is Blink's
  AudioHandler: `ProcessIfNecessary` (once per quantum; inputs pulled; silent inputs past the node's
  tail and latency silence its outputs and only advance its parameters, ProcessOnlyAudioParams),
  channel count, mode (max, clamped-max, explicit) and interpretation. `AudioNodeInput` passes one
  connection through in max mode, else zeroes its summing bus and sums each connection into it;
  `AudioNodeOutput` renders into the puller's bus when it's the only connection of matching
  channels (in place), and announces channel count changes to the inputs it feeds.
- **`AudioBus.cs`:** Blink's AudioChannel and AudioBus with the silent flag's rules (zeroing only
  what isn't silent, sums from silent channels skipped, into silent channels copied), speaker and
  discrete mixing for mono and stereo (other layouts are refused: the game is stereo), the gain
  copies; `VectorMath` the element-wise kernels as the x86 SSE code computes them (no fused
  multiply-adds; min and max in SSE's operand order).
- **`AudioParam.cs`:** AudioParamHandler with its automation timeline line for line: every method
  (setValueAtTime, linear and exponential ramps, setTargetAtTime, setValueCurveAtTime,
  cancelScheduledValues, cancelAndHoldAtTime, the value setter), the event list's insertion, overlap
  errors, pruning and clamping of late events to the current time, a-rate values per sample and
  k-rate values at the control rate (rate / 128), the x86 SSE paths of the linear ramp (float lanes),
  setTarget (four steps from one exponential) and the value curve, each float and double conversion
  where Blink has it, inputs to parameters summed in (mixed down to mono; k-rate takes the first
  sample), NaN replaced by the default value, the range applied.
- **`Sources.cs`:** `AudioBuffer`; `AudioScheduledSourceNode` (start, stop, the quantum's playing
  part with times rounded at 1024 times the rate, the start's fraction of a frame, finishing and
  ended callbacks); `AudioBufferSourceNode` (offset, duration, loops and loop points, reverse,
  playback rate and detune as k-rate parameters, the buffer's own rate, the fast copying path and
  the interpolated one, stopping finite sources nothing pulls); `GainNode`.
- **`Fdlibm.cs`:** fdlibm's exp and pow as Blink builds them (`third_party/fdlibm`): Blink computes
  its exponentials, the discrete time constant, detune and exponential ramps with them, and the C
  library's give other results in about 6-7 % of such inputs (an ulp off). Checked bit for bit against
  Blink's own fdlibm, built natively by `Tools/Scripts/make-native-references.sh` from
  `Tools/NativeReference` (Chromium 152's V8 can't be the reference: its `Math.exp` is no longer
  fdlibm, node 24's still is, and V8's `Math.pow` is the C library's).

**Single-threaded:** Blink renders on an audio thread and applies the main thread's changes at the
next quantum; here a change takes effect at once, and a source's `Ended` runs after the quantum in
which it finished (Blink's main thread sees it some time later, at no fixed point).

**Left out because they never change the output:** Blink's copies of the graph for the audio thread
(rendering connections). (Disabled outputs were left out at first too, but they do change the
output: ported in step 4, see "Connection counting".)

**Chromium's summing order is not fixed.** An input sums its connections in the order of a hash set
of pointers, which changes from run to run: seven renders of a three-term mix gave two different
results, seven of a four-input mix six. Fixtures summing three or more terms are compared within
2n · u · M (n terms of total magnitude M, u = 2⁻²⁴: two orders' rounding errors plus one stage
after); with two terms the order doesn't matter. The engine sums in connection order.

**Denormals:** Chromium renders with denormals flushed to zero; the engine doesn't, so samples may
differ by up to the smallest normal float (1.2 · 10⁻³⁸), the comparison's floor.

**The reference:** `Tools/AudioReference` (Electron 44.5.0 = Chromium 152) renders each fixture's
script in an OfflineAudioContext and writes planar little-endian float32, gzipped, to
`Tests/Statventure.Tests/Golden/audio/<name>.f32.gz` (`Tools/Scripts/make-audio-references.sh
[names]`). The fixtures (`Tests/Statventure.Tests/Audio/AudioFixtures.cs`) hold each script and its
C# twin; the tests write `Reference/audio-fixtures.json` for the harness. A script may call
`ctx.suspend(t).then(...)` (the twin's `Suspend`) to change the graph while rendering, as the game's
scheduler and theme fades do. Noise comes from the composer's mulberry32 in both languages.

### Oscillators and periodic waves (step 2)

- **`RustFft.cs`:** Chromium 152 doesn't use pffft for Web Audio: the `WebAudioRustFft` feature is
  stable, so Blink's FFTFrame calls `rustfft_ffi.rs` (RustFFT 6.4.1). Its planner picks the AVX/FMA
  algorithms on this CPU (user decision, "The FFT"): for f32 powers of two, a 256- or 512-point AVX
  butterfly (512 when log2 of the length is a multiple of 3), then MixedRadix 16/8/4/2xn stages
  (`plan_mixed_radix`). Ported: `V8`, one AVX register of four complex floats with the intrinsics
  the code uses (adds and multiplies lane by lane, `fmaddsub`/`fmsubadd` fused, the shuffles as bit
  moves; AVX and FMA instructions when the CPU has them, the same lane arithmetic otherwise);
  RustFFT's column butterflies 2/4/8/16/32 with their rotations and twiddles, Butterfly128/256/512Avx,
  MixedRadix4xn and 8xnAvx (the lengths Web Audio needs: 1024 = 256 × 4, 2048 = 256 × 8, 4096 = 512
  × 8, 8192 = 256 × 8 × 4, 16384 = 256 × 8 × 8); twiddles in double with the C library's cos and sin,
  rounded to float. `RealFft` is Blink's even-size real FFT around a half-size complex one (its
  packing in num-complex's unfused float arithmetic; DC in real[0], Nyquist in imag[0]; the inverse
  scaled by 1 / half size).
- **`Libm.cs`:** glibc 2.43's exp2f and log2f, which Blink calls for detune (std::exp2) and pitch
  ranges (log2f): not correctly rounded (about 20 000 and 45 000 floats differ from a double result
  rounded). x86-64 glibc picks variants built with FMA on CPUs that have it; ported with those fused
  steps, though the unfused SSE2 variants give the same float for every input (counted by the native
  reference), so the CPU's choice doesn't matter. Checked against the system's glibc on all 2³²
  floats (`Tools/Scripts/make-native-references.sh` hashes them; `LibmTests` checks every 4099th,
  all of them with `STATVENTURE_EXHAUSTIVE=1`). On Linux .NET's MathF calls glibc too; the port makes
  Windows give the same results.
- **`PeriodicWave.cs`:** PeriodicWaveImpl: 2048-point tables up to 24 kHz, 4096 up to 88.2 kHz, else
  16384; one table per third of an octave (36 at 48 kHz), each the inverse FFT of the harmonics a
  fundamental in its range keeps below Nyquist (culled by pow(2, −cents/1200)), normalized by the
  first table's peak (unless disabled); the four basic shapes from their Fourier series; the pair
  of tables around a frequency and the factor between them.
- **`Oscillator.cs`:** OscillatorHandler with the SSE2 kernels (`oscillator_kernel_sse2.cc`,
  fetched into the reference sources): phase increments per sample when frequency or detune is
  automated (detune's multipliers, frequency clamped to Nyquist), else one frequency per quantum;
  the k-rate vector path (four float read positions, wrapped in float), its scalar tail and the
  a-rate kernel (positions in double), linear interpolation between table samples and between the
  two ranges' tables, 3- and 5-point Lagrange interpolation for increments under 0.3 and 0.16;
  start between frames; the shape changed while playing; stopping oscillators nothing pulls.
  Blink's quirks kept: k-rate parameters are read twice a quantum; a note starting mid-quantum takes
  the quantum's increments from its first frame; the k-rate path advances its position by n · incr
  as a float product.

**Reading the tables out:** at 16 384, 32 768 and 131 072 Hz an 8 Hz oscillator steps exactly one
sample of the second range's table per frame (no interpolation), and 32 Hz every fourth sample of
the eighth range's; these fixtures (`osc-tables-*`) show Chromium's tables for every shape, one
table size and FFT plan per rate. (Rust can't be installed here to build RustFFT natively, so the
renders are the FFT's reference.)

### Biquad filters (step 3)

- **`Biquad.cs`:** Blink's Biquad (platform/audio/biquad.cc) per channel: the Audio EQ Cookbook
  coefficients of all eight types with fdlibm's sin and cos and its float expf for the decibels
  (`pow10`; Q is in dB for lowpass and highpass), their edge cases (cutoff 0 or Nyquist, Q of 0 or
  below), normalized by multiplying with 1/a0; the direct form I recursion in double over float
  samples, with coefficients per frame while a parameter moves. Chromium renders with denormals
  flushed (FTZ and DAZ): here a denormal input reads as zero and a result below the smallest
  normal float becomes zero, so filter decays match to the bit (a fixture checks it exactly).
  `TailFrame` ports the tail analysis (real, complex and repeated poles, the root finder, until the
  response is below 1/32768, at most 30 s): it decides which quantum a filter whose input has
  fallen silent stops in. libc++'s complex arithmetic is reproduced; its `hypot` is the C
  library's, here .NET's (an ulp at most, which could only move the stop at an exact tie).
- **`BiquadFilterNode`:** BiquadFilterHandler: the four parameters checked for sample-accurate
  values (all a-rate by default; per-frame coefficients when one moves within the quantum, once
  when they hold still), else recomputed only when a value changed (Blink reads k-rate values twice
  then); the input pulled into the output's own bus (in place); a type change or a change of the
  input's channel count clears the filters' state; while silent, the parameters still advance.
- **`Fdlibm.cs`:** now also sin, cos (with their kernels and the argument reduction up to 2¹⁹ · π/2),
  log and expf, checked against Blink's fdlibm by the native reference.

**Summing order through filters:** Chromium's run-to-run summing order (step 1) matters more ahead
of low filters: three notes summed into the composer's master EQ (a 34 Hz highpass, a 140 Hz shelf)
gave differences of 2 · 10⁻⁵ after the filters, not one ulp, because their poles near 1 carry the
last-bit difference along. Fixtures keep to two terms per sum (exact in either order); the theme
comparisons (step 6) need a bound from Chromium's own spread (several renders of the same theme).

### Connection counting (step 4)

Blink counts each node's connections (one per input connection, one while a source plays). After
the quantum in which a source finishes, it releases its count; a node left without any disables its
outputs, and so, down the line, does every node fed only by disabled outputs, except nodes that ring
(biquads, convolvers, compressors), which first finish their tail (the tail-processing list). A
disabled output stays connected but its input doesn't hear or count it: channel counts follow the
enabled connections only, so a stereo convolver whose stereo source has finished rings on in mono,
and a node whose last input is disabled zeroes its output (silent) a quantum earlier than one still
fed silence. A new connection into a disabled node enables it and those after it again. A convolver
starts disabled until something connects into it. Blink disables a node that finished its tail on
the main thread, some time later; the engine does it at once (the only part not at a fixed point).
Garbage collection in Chromium also disconnects nodes no script holds (`AudioNode::Dispose`), at no
fixed time; the engine has no such step (the game's nodes are let go explicitly).

### The convolver and the stereo panner (step 4)

- **`Convolver.cs`:** Blink's Reverb, ReverbConvolver, ReverbConvolverStage, FFTConvolver,
  DirectConvolver and the accumulation buffer: per response channel (at least two convolvers), a
  64-frame direct stage (vector_math::Conv, each output summed in kernel order) and FFT stages of
  128, 256, ... 32768 points (the offline structure, user decision), each staggered by a render
  phase and delayed to its place, overlap-added; the FFT frames are Blink's on the Rust FFT (64- to
  16384-point complex plans: Butterfly64Avx added). The response is normalized by its RMS power
  (Vsvesq's AVX summing order: Chromium's copy of the response sits at a 32-byte boundary, which the
  renders confirm), calibrated to −58 dB at 44.1 kHz with fdlibm's powf. The output is stereo unless
  input and response are both mono; the tail is the response's length. Responses of 4 channels
  aren't supported (the engine's buffers are mono or stereo).
- **`StereoPanner.cs`:** StereoPannerHandler and StereoPanner: the equal-power law with fdlibm's cos
  and sin in double, per sample while the pan moves, else once a quantum; mono inputs spread, stereo
  ones folded toward the panned side.

### The dynamics compressor (step 5)

- **`DynamicsCompressor.cs`:** DynamicsCompressorHandler and DynamicsCompressor: five k-rate
  parameters; a 6 ms look-ahead; per block of 32 frames, the gain the detector wants (fdlibm's
  asinf), the adaptive release (a polynomial over four zones, its constants folded in float as
  Blink's constexpr floats are) or the attack (fdlibm's powf), then per frame the detector, the gain
  warped by sin, the soft knee (an exponential whose curvature is found in 15 bisection steps) and
  the ratio's slope above it, the makeup gain (powf(1/saturate(1), 0.6)), the reduction metered.
  The decibel conversions are Blink's audio_utilities, on the C library's powf and log10f: glibc
  2.43's powf (FMA variant; on x = 10 the unfused one gives the same floats) and log10f
  (CORE-MATH, correctly rounded), ported into `Libm.cs` and checked on all 2³² floats. The knee's
  `exp` and the warp's `sin` are the C library's in double, rounded to float: fdlibm's give the
  same float for every float argument (checked natively), so the port uses those. Also fdlibm's
  asin, checked by the native reference. The tail (5 × 0.325 s) and latency (the look-ahead)
  decide when a silent compressor stops; its state then freezes until the next sound.

### The game synthesizer (step 6)

`Engine/Statventure/Audio/Music/` and three math files; the game sees `Soundtrack`, as `AudioSystem.Music` (step 7).

- **JavaScript's numbers (`JsMath.cs`, `LlvmLibc.cs`, `Libm.Pow.cs`):** the composer's arithmetic is
  JavaScript doubles, so its `Math.exp`, `**`/`Math.pow` and `Math.round` are V8 15.2's.
  `Math.exp` is LLVM libc's correctly rounded exp (`src/__support/math/exp.h` at 3ea89f43, the
  revision Chromium 152 pins; V8's `base::ieee754::exp` calls it), ported with its double pass,
  double-double pass and 128-bit dyadic floats (`DyadicFloat128`, with the multiword
  `quick_mul_hi` that drops the low words' product), built as Chromium builds it for x86-64: no
  FMA, so `multiply_add` is a product and a sum and exact products are Dekker's. `**` and
  `Math.pow` are V8's `math::pow` (`src/numbers/ieee754.cc`: NaN exponents, ±∞ exponents of ±1,
  `x²` and `√(x + 0)` special cases), then `std::pow` (the flag `use_std_math_pow` is on), which in
  Electron on Linux is the system glibc's pow: glibc 2.43's `e_pow.c` as x86-64's FMA variant
  `__ieee754_pow_fma` computes it. Which multiply-adds GCC fused was read from the system
  libm.so.6's machine code (the ifunc resolver picks it on CPUs with FMA and AVX2): every
  single-use `a·b + c`, except in the subnormal branch of the special case, where `scale · tmp`
  has a second use in another block and stays a rounded product. `Math.round` is V8's: the ceiling,
  less one when that is more than half away.
- **The data (`ThemeData.cs`, `MusicLibrary.cs`; since M9 step 6 in `audio.pak`):** records for
  themes, sections, layers, harmonies, doublings, instruments, percussion voices and rooms, each
  property named after the JavaScript key it holds (`t` → `Type`, `dbl` → `Doublings`, a drums
  layer's `p` → `Drums`, in the spec's order, which decides the order of random draws). They are
  read from `engine/Assets/Packs/audio.pak` through a `MusicLibrary` (Docs/Assets.md, step 6), which
  the audio system, the soundtrack and the composer are given. The pack is made by
  `Tools/Scripts/make-music-data.sh`, the music importer: the harness's Chromium loads
  music-composer.js and music-themes.js, and `Tools/AudioReference/music.cjs` writes
  `MusicThemes.all()` (55 themes: 17 regions, the battle theme, its 17 regional arrangements already
  expanded by `arrange`, 20 boss themes, the loudness trims applied) and the composer's 34
  instruments, 21 percussion voices and 7 rooms as their records' JSON forms, plus the theme order,
  then the packer packs them; an unknown key stops it, so nothing is dropped. (Until M9 step 6 the
  script wrote them as C#, `MusicData.g.cs`.)
- **The score (`Score.cs`):** `compile` and `lint` ported: scale degrees, chord numerals with their
  qualities and sevenths, bars (an empty last one dropped), chord lines (held "." chords lengthen
  the entry before; `%` repeats a bar), melodies with ties, rests and accents, sections with `like`
  (one level, key by key), the form and loop point. JavaScript's semantics kept where they show:
  numbers are doubles, `Math.round` is V8's, a held chord shares its chord object (entries merge by
  identity), note steps may be fractional (and then never play), notes by step keep insertion
  order. All themes compile when `Soundtrack` is first used (since M11 step 5 a library loaded from the data
  compiles them as it loads, checking them: "Checks and marks").
- **The composer (`GraphBuilder.cs`, `Composer.cs`):** `Performance` is music-composer.js's
  `perform`: the theme's EQ (34 Hz highpass, 140 Hz shelf, 2.6 kHz presence), dry gain, room
  (`impulse`: smoothed seeded noise decaying over the room's length, darkening, with seven early
  reflections) behind a send, a channel per instrument (and per percussion voice and texture) with
  its send level; the per-note graphs of each instrument kind (bowed and brass voices into a
  lowpass, with a resonance, tremolo and vibrato; a choir's formant bank; organ and wind periodic
  waves, the flute's breath noise and chiff; Karplus-Strong plucks (`pluckBuffer`, cached per
  instrument and note, cleared past 220) at a playback rate through body and highpass filters;
  mallet partials below the clamped Nyquist; glass with tremolo; a sine sub), the percussion
  (pitch sweeps, noise bursts, metal partials, swells, thunder), the textures, and the sequencer
  (`step`: the form looping after its end, swing, dynamics across a section, bar filters, voice-led
  pads (in the theme's own key: "The old themes' chords" below), drones, arpeggio/bass/pulse
  patterns with held steps, strums, melodies and lines with doublings and harmonies, drums with
  rolls and flams, hits tuned to degrees or chords, drips).
  Every random draw (mulberry32 seeded with the theme id's FNV hash), double computation and Web
  Audio call is in the script's order, through `GraphBuilder`: one call each for node creation,
  `param.value =`, the automation calls, connections, starts and stops, types, buffers, loops,
  periodic waves and `onended` cleanups. The builder also holds the per-context kit (two seconds of
  noise, periodic waves by harmonics, plucks, rooms), as the composer's `WeakMap` per context did.
  A cleanup disconnects a finished voice's nodes at the end of the quantum in which its first
  source ended (step 6's decision).
- **The soundtrack (`Soundtrack.cs`):** music.js for the composer's themes: the master gain (0.58 ×
  the volume; 1 for exports) into the limiter (−18 dB, knee 18, ratio 3, attack 6 ms, release
  220 ms); `Play(id)` (sync: the old bus held and ramped to 0 over 0.55 s and disconnected 1.8 s
  later, the new performance's bus from 0 to 1 over 0.8 s, its first step 60 ms ahead; the theme
  playing does nothing); `Play(id, crossfade)` ("The region crossfade" below); `Stop()`; `Volume` (a 40 ms ramp);
  `Schedule()`, to be called before each render quantum (by `AudioSystem`, step 7): due timers at the first
  quantum boundary at or after their time, then every step starting within 0.2 s (music.js's 45 ms timer
  schedules the same notes; a note's nodes being made earlier or later changes nothing heard). music.js's old score engine's
  delay and hall are left out: no theme feeds them (the master fixtures include them in Chromium
  and match). `RenderOffline(id)` is music.js's `renderOffline`.
- **How it is checked:** the math against the system's pow (`Reference/libm.json`, native) and
  against V8 run by Electron as Node (`Reference/v8-math.json`, `make-v8-math-reference.sh`): five
  argument families of 4 Mi each, drawn from mulberry32 the same way in C, JavaScript and C#
  (random doubles, near 1 with large exponents, negative bases, specials, the composer's own
  arguments; for exp also every room response's arguments at 44.1 and 48 kHz), plus exp's slow
  passes on their own. Beside them stands `Math.hypot` of two numbers (`JsMath.Hypot`, GM4 step B1: the world's distances),
  in three families. The score and composer against the old composer in Chromium (its
  pads put into the theme's key since GM4's step B9a, `Tools/AudioReference/old-composer.cjs`)
  (`Reference/music-scores.json`, `music-logs.json`, `make-music-references.sh`): every theme's
  compiled score as a digest, lint's findings (none in the themes; small specs with clashes in
  `Reference/lint-specs.json`), and the whole performance of every theme (renderOffline's steps
  plus 64 past the loop point; at 44.1 kHz, six themes also at 48 kHz) on a recording stand-in
  context, the same lines as `GraphBuilder`'s log, hashed per step: 2.7 million calls, all equal.
  Rendered fixtures (`MusicFixtures.cs`, quanta fixtures: Chromium suspends every quantum so its
  cleanups land where the engine's do; `at(time, fn)` and `quantum(fn)` hooks): every instrument
  kind, every percussion voice, the textures, an ensemble looping past its end, strums and lines, a
  long room at 44.1 kHz, the master chain and switching with fades and a volume change. Those
  without sums of three or more match exactly; the others pass the shuffled-sums rule
  (`AudioGraph.SummingOrder`, a test-only seeded key per node output: inputs sum in key order, as
  Chromium's pointer hash sets order them; 16 orders). The full themes: `test-themes.sh` (Release,
  about 20 minutes) against the build cache's references from `make-theme-references.sh` (four
  renders through music.js's own renderOffline with a suspend every quantum, 2.6 GB): the engine
  renders each theme in four shuffled orders, and at every sample the two sides' ranges must come
  within the larger spread.

### The output (step 7)

`Engine/Statventure/Audio/AudioSystem.cs`, `Audio/Output/AudioOutput.cs`; `Application.Audio`.

- **`AudioSystem` (public):** an audio graph at the output's rate (the device's own, read from
  OpenAL's `ALC_FREQUENCY`; 48 kHz without a device), a master bus (`MasterVolume`, the last gain on
  the mix) with the effects bus (`EffectsVolume`) and the music (`Music`: the `Soundtrack`, music.js's
  master gain and limiter, into the master bus) on it. Every volume ramps as music.js's setVolume
  does (hold the current value, 40 ms linear). The game's calls (`Music.Play`, `Stop`, the volumes)
  are queued and applied by the audio thread before its next quantum, then the soundtrack schedules
  its steps, then the quantum renders; nothing locks while rendering. The audio thread renders
  whole buffers whenever the output can take one; a rendering error is logged once and silence
  follows. `Pause`/`Resume`; `Application` pauses all audio while its window is minimized (step 7's
  decision) and creates the system unless `ApplicationOptions.Audio` is off. `Reload(MusicLibrary)` swaps in
  another library (Docs/Assets.md, S9-D: the theme playing restarts through music.js's switch when its music
  changed, new or changed effect patches registered); public since M11 step 3, for the editor's preview of an
  edited theme (Docs/Editor.md, "How it works", step 3), the same swap the game's Reload makes.
- **`OpenAlOutput`:** OpenAL Soft 1.25.2 (the BRUTAL package's natives): the default device, a
  context with HRTF and OpenAL's output limiter off, a streaming source with direct channels (left
  to left, right to right; on more speakers the others stay silent), 4 queued buffers of whole
  quanta of about 5 ms (256 frames at 44.1 and 48 kHz, 512 at 96 kHz), stereo float32 at the graph's
  rate. OpenAL's buffer-completed event wakes the thread. Its default-device event, or a lost
  connection, reopens the device on the new default, the source carrying on with its queue; the
  graph keeps its rate and OpenAL resamples if the new device's differs. OpenAL has one device-event
  callback for the process, so every live output that looks for a device listens through one shared
  registration (`DefaultDeviceEvents`: its callback tells them all; registered, with the events on,
  while any listens). After an underrun (the source ran dry: the audio thread wasn't in time) it goes
  on with new audio: when the source is first seen stopped, before anything new is written (before each
  write, the restart and resuming), the buffers it played are taken back, as restarted with them
  queued it would play them again from its queue's head; a stopped source reports every queued buffer
  as processed, so it counts as not running, and gives back nothing, until it is started again
  (2026-11-05, the user's decisions). OpenAL Soft's own declick stays: a voice that runs out holds its
  last sample to the end of that mix and fades it out over 64 frames in the next (seen on a loopback
  device). Without a device the buffers are taken at the real-time pace (20 ms
  ahead of a clock) and dropped, and a device is looked for every second. Pausing pauses the
  source: OpenAL Soft declicks, fading the next 64 frames out, and on resuming plays again from the
  paused place with a 64-frame fade-in. Its AL calls are made in its own context, set on the calling
  thread only while it makes them (OpenAL Soft's thread-local contexts), never the process-wide
  current one: a source is a name within its context and a buffer within its device, the first
  ones the same numbers everywhere, so with the process-wide one a second output (another audio
  system, a loopback device) took over the first one's calls, and once it closed the first one's
  graph stopped for good (2026-11-05, Status).
- **Rooms prepared ahead (step 7's decision):** a theme start built its room on the audio thread
  (12–23 ms in one quantum, about the whole buffer). Now a worker thread makes the 7 rooms'
  responses and convolver kernels when the system starts (`PreparedRoom`, `Reverb.Prepared`: each
  response channel's stage kernels, which never change), and every convolver of that room shares
  them, keeping only its own running state; then a second of three themes is rendered into a
  throwaway graph so the JIT has compiled the composer before the first theme change (a cold first
  start had cost about 60 ms). A theme start now costs about 3–7 ms on the audio thread.
- **No garbage on the audio thread's big FFTs:** the FFT's scratch arrays (2 × length floats, 128 KB
  for the 32768-point convolver stage, so large-object-heap ones) come from the shared array pool;
  every one is written before it is read, so no value changes. Full collections during a minute of
  music fell from about 90 to 3.
- **Measured** (`Tools/Scripts/audio-benchmark.sh`, Release, 48 kHz, every theme played live with
  its steps scheduled 0.2 s ahead): 71 minutes of music at a mean of 0.23 ms per quantum of the
  2.67 ms budget (under 9 %), 99th percentile 1.32 ms, 99.9th 2.08 ms, worst 12.9 ms, 478 of 1.6
  million quanta over budget (before the two changes above: 99th percentile 2.2 ms, worst 35–60 ms,
  9927 over). The big convolver stages take up to about 5 ms in one quantum; the worst cases are
  theme starts, within the 21 ms queued. On this PC's headset through PipeWire (`--live`, silent
  master): no underruns over repeated 12–30 s runs with theme switches every 4 s (one, its time not
  logged, in an earlier run before the rooms' worker became a single low-priority thread).
- **How it is checked:** a loopback device (OpenAL mixing into memory, no hardware) gets random
  samples peaking past ±1 and gives them back bit for bit at 48 and 44.1 kHz (so no panning, HRTF,
  limiter or resampling), and pauses and resumes as described; two loopback outputs made one after
  the other and filled from other threads each give back their own samples, also after the other
  is gone, leaving no context set on any thread; after the source runs dry (a loopback device mixed
  past the queue: the audio thread starved), the thread's turn plays new buffers, not the played
  ones, also when it runs dry between `Writable` and the writes or while paused, and what is written
  after an underrun isn't taken back before it plays; the shared device-event registration tells
  every listener, stays while any listens and goes with the last (hooks for OpenAL's two calls), an
  output listens from when it is made until it is disposed (not a silent or loopback one), and the
  pacing test's reopening comes through the callback OpenAL holds (BRUTAL's
  `Alc.SystemEventCallback`, read by reflection); the audio thread's buffers equal the
  same calls rendered directly; a call lands at the next quantum; pausing freezes the graph; without
  a device the frames taken stay a fixed amount ahead of a clock; the default device moves the graph
  and paces it (never far ahead of the clock; under load it may fall behind, so how close it stays
  is measured, not asserted); rooms shared
  sound as rooms made on the spot (two themes in the hall cross-fading); and the `output-buses`
  fixture matches Chromium: music.js's chain into a master bus, a tone on an effects bus, the
  master, effects and music volumes ramped while the music plays. Also OpenAL's reported HRTF
  status (direct channels bypass HRTF, so the sound alone can't show it), left and right in the
  buffers, the buffer sizes, and the reopening path on the same device.
- **Listening:** `Tools/Scripts/play-theme.sh [theme] [--volume 0-100]` (`Tools/PlayTheme`, on the public API
  only, the music from the repo's `audio.pak`) lists the themes or plays one, looping, through the default device; while it plays, type another
  theme to change to it with the game's fades, or a volume; Enter alone quits. It needs a real
  terminal: with no input it quits at once. A theme started right after launch logs one underrun
  (the JIT on first use, while the warm-up still runs), before the first note and so not heard; a
  theme started later (1.5 s in, in the `--live` runs) doesn't.
- **Heard, but not run on Windows:** the user listened with `play-theme.sh` on 2026-11-02: all fine. The noise
  layers many themes open with (`tex`, `swell`, from the old game's theme data) sound a little like a wave; a minor
  nitpick the user chose to keep, so they stay. None of the audio has run on Windows (the package
  ships OpenAL Soft for it; all the math is ported so results should match Linux's).
- **Not checked automatically:** moving to a really different device or rate (it would switch this
  PC's default output; OpenAL resamples since buffers keep the graph's rate), a device lost or
  appearing (the code paths exist, no test machine loses one), and `Application` pausing on a real
  minimize (needs a window manager; the pause itself is tested). Since 2026-11-03 a minimized
  window is also told by GLFW's iconify (X11, Windows; the framebuffer's zero size only told it on
  Windows); a real minimize under Xvfb with openbox now goes through the loop (Docs/Scripting.md,
  "Hidden documents"); Wayland never reports one, so there the sound doesn't pause.

### Audibility (2026-11-03)

Whether the sound is audible, as Chromium 152's audio service decides it for a page's output
stream, so the window's document knows (Blink doesn't throttle a hidden page that is audible or
was in the last 30 s: Docs/Scripting.md, "Hidden documents"; the user's decision to port it by
the output's level). `Audio/Output/Audibility.cs`, ported from `media/base/audio_power_monitor.cc`,
`services/audio/output_stream.cc` (AudibilityHelperImpl) and `output_controller.cc`:
- The power monitor scans what goes to the device: per channel an exponentially weighted average
  of the squared samples from the shared average (sample weight 1 − exp(−1 / (rate · 10 ms))), the
  channels' results averaged and clamped to 0..1; a non-finite channel keeps the old average. The
  reading in dBFS is 10 · log10 of it, −∞ below 1e-10.
- Polled 15 times a second on the audio thread's clock: audible at once at −72.24719896 dBFS or
  more; silent only after 100 ms of polls below (the glitch tolerance). A stream that starts
  (`Start`) is silent and isn't "recently audible" (the forced silence start); one that pauses
  (`Stop`) is silent at once and its power monitor starts over.
- `AudioSystem.Audible` is the last poll's answer; the audio thread scans each buffer it writes,
  polls between buffers, stops polling when paused and starts again when resumed. `UiHost.Audio`
  passes it to the document each update.
- Tests (`Audio/AudibilityTests.cs`): the time constant, the channel average, the threshold on both
  sides, the glitch tolerance, starting and stopping, and the audio system audible while playing a
  theme and silent once paused (an output taking buffers at the real-time pace).

### Sound effects (step 8)

`Engine/Statventure/Audio/Effects/`; the game sees `AudioSystem.Effects` and `Actor.Sounds`. Sounds that are held, faded and
stopped came with GM4's step A8 ("Held sounds" below).

- **Patches (`EffectPatch.cs`):** records: a patch has layers, a level, a voice limit (4 by default)
  and optional pitch and level ranges; a layer is a tone (sine, square, sawtooth, triangle, or
  harmonics as sine terms) with an optional exponential frequency sweep, or looping noise, through
  an optional filter (any of Blink's types, its frequency also sweeping, with Q and gain), with a
  delay, attack, level and length. The envelope is the composer's percussion one: from 0.0001 linearly
  to the level over the attack, then a target of 0 with a time constant of a quarter of the
  length; the layer stops 50 ms after its length. Sweeps take 0.6 of the length by default, as the
  composer's. Frequencies are scaled by the play's pitch (noise itself isn't) and clamped to 30 Hz …
  Nyquist − 200 Hz, as the composer clamps them. M8 made patches as records in code; since M9 step 6
  they are also data (`audio/effects/<name>` in `audio.pak`, the record `audio.effect`), which the
  audio system registers under their names when it starts (Docs/Assets.md, S6-4); M11 edits them.
  Which sounds the game gets is decided at port time.
- **`SoundEffects`:** `Register(id, patch)` (on the game's thread; a harmonics layer's periodic wave is
  made there, not on the audio thread) and `Play(id, volume, pan, pitch)`, queued and applied before
  the next quantum like the music's calls. A play draws the patch's pitch, then its level, then
  each noise layer's start offset (0–1.5 s into the composer's two seconds of noise) from a
  mulberry32 (`Seed` starts it anew, for replays), and builds a voice: layers into a gain into a
  stereo panner into the effects bus, dry. Past the patch's limit, or 32 voices overall, the
  oldest voice (of that patch, or overall) holds its gain, ramps it to 0 over 5 ms and stops its sources,
  no longer counting. The layer that stops last cleans the voice up, its nodes disconnected at the
  end of that quantum, as the composer's notes are.
- **`ActorSounds` (`Actor.Sounds`):** a table from clip event name to effect, with a pan and volume
  the game sets; the actor plays the effect when its animator delivers the event (the markers
  exported from Blender, on the game's thread); events not in the table play nothing.
- **How it is checked:** 12 fixtures against Chromium, with the same graph stated in JavaScript from
  the same patch JSON (the old game has no effects to take it from, so what they show is that
  the engine's nodes render the graph as Chromium's do, including the defaults, written separately
  on each side): tones and sweeps, the other waves, harmonics through a sweeping filter, noise through
  four filter types, a ringing filter cut by the cleanup, noise looping past its end, clamping, the
  caller's volume, pan and pitch, per-play ranges, a patch's limit and the overall one. Unit tests:
  refused calls, voices released, the limits, a stolen voice's sources stopping, repeatable seeds,
  no range meaning no variation, effects through their bus (its volume and the master's scale them,
  the music's doesn't), and an actor's table on the figure's real markers, sample for sample as
  a direct play. Measured (`audio-benchmark.sh --effects`, Release, 48 kHz): 32 two-layer voices with
  a new one every 21 ms add 0.13 ms to a quantum's mean of 0.26 ms, on a battle theme.

### The clock and scheduled calls (M10 step 6, 2026-11-04)

For the sequencer's audio cues (Docs/Scene.md, M10-8, Q27, S6-B, S6-C); the game may use them too.
`Audio/AudioSystem.cs` (`AudioSystem.Time`, `ScheduledSound`, `AudioSchedule`), `Audio/Effects/SoundEffects.cs`,
`Audio/Music/Soundtrack.cs`.

- **The clock:** `AudioSystem.Time` is seconds on the audio clock: the start of the next quantum the audio
  thread renders, the earliest time a call made now takes effect at (as Web Audio's `currentTime`). The
  audio thread publishes it after taking the calls before each quantum; it stands still while the sound
  is paused (a minimized window). It is ahead of what is heard by what is queued (about 20 ms) and the
  device's latency, which nothing corrects (Q27).
- **Calls at a time:** `Effects.PlayAt(time, id, volume, pan, pitch)`, `Music.PlayAt(time, themeId, crossfade)`,
  `Music.StopAt(time)`, each queued like every call and giving a `ScheduledSound` (`Time`, `State`:
  pending, done or cancelled as the audio thread last left it, `Cancel()`, itself queued: it drops the call
  if its time hasn't come when the audio thread takes it). The checks are the immediate calls' (an unknown
  effect or theme, numbers that aren't finite), plus a finite time. Each player (the effects, the music)
  keeps its calls in time order, equal times in the order they came; before each quantum, after the queued
  calls, those whose time is before the next quantum's start (as the graph's clock reads it: a time on a
  quantum's start falls in that quantum) are applied, each at its time, a time already past at the
  quantum's start.
- **An effect at a time** is the play `Play` makes, made in the quantum its time falls in and started at
  its time (S6-C): the limits are counted, the oldest voice stolen (its fade from that time) and the
  pitch, level and noise offsets drawn then, in the order the voices start; until then it counts toward
  nothing. `Play` is the same at the quantum's start.
- **The music at a time** is music.js's switch with "now" its time, in the quantum it falls in: the old bus
  held at that time and ramped to 0 over 0.55 s and let go at the first quantum 1.8 s after, the new
  performance's bus from 0 at it to 1 0.8 s later, its first step 60 ms after it, the steps then scheduled
  0.2 s ahead as always; the theme playing then does nothing; a stop retires the bus at its time. Once
  applied, a switch or stop at a time is what the game asked for as far as a reload is concerned (S9-D:
  a theme switched to restarts when its music changed, one stopped stays stopped); a switch keeps the
  compiled theme of the library it was made with, so a reload before its time doesn't change it.
- **A sequence's calls** (Q27) don't go through these: its playback posts one call to the audio thread
  that anchors every cue to that quantum's start and schedules them through the same schedules, and
  makes its later decisions (which cues happened, which to send again, the end's music cue at a skip) on
  the audio thread (Docs/Scene.md, "How it works", step 6).
- **How it is checked** (`Audio/ScheduledSoundTests.cs`, offline on the audio system's mixer): the clock
  after each quantum and standing still while the audio thread is paused; an effect at times inside quanta
  and on a quantum's start renders sample for sample as the voice's graph built by hand at that time (the
  effect fixtures' graph written again in C#), two at one time in the order asked; at a quantum's start as
  the play made for that quantum; a past time as a play now; the voice made in its quantum (counts before
  and after, the third of a two-voice patch stealing the first at its time, draws in the order of the
  starts, the overall limit's stealing); a cancelled play leaving the rest sample for sample (its draws not
  made) and its states; a switch and a stop inside quanta while a theme fades in, as music.js's switch
  written out by hand at those times; a switch at a quantum's start as the switch made for it, one to the
  theme playing doing nothing, one cancelled; a reload after a switch at a time, a switch now (a skip) and
  a stop at a time; through the audio system with the game's themes.
- **Found:** a switch made at a quantum's start while the old theme is still in its fade-in can cut the old theme at
  once instead of fading it. Not every one does, as this said until 2026-12-22, and the old game does the same: see "The
  region crossfade", "A switch inside a fade-in".

### Checks and marks (M11 step 5, 2026-11-07)

For the editor (Docs/Editor.md, "The engine's kinds: checks and marks", step 5) and the game's loading (the
user's G4 and G5). `Audio/Music/ThemeCheck.cs` (new), `Audio/Music/ThemeData.cs`, `Audio/Music/MusicLibrary.cs`,
`Audio/Effects/EffectPatch.cs`; `Score.cs` and `Composer.cs` only expose what a check needs without playing
(`Score.Bars`, `CompileChords` and `CompileLine` made internal; the composer's texture table internal; the
`ComposerNames` beside the composer: its layer types and what each reads, its textures and instrument kinds,
`MakesSound`). Nothing the music plays changed: no line of the score's or the composer's logic, every music test
as it was (the 61 performances' call logs, the scores and lint, the fixtures).
- **Kinds and names:** `[Kind]` on the record types: "Theme" (`audio/themes`), "Instrument" (`audio/instruments`),
  "Percussion voice" (`audio/percussion`), "Room" (`audio/rooms`), "Sound effect" (`audio/effects`), each with
  `MusicNameRule`, the music's rule (S6-1) as a `NameRule` over `MusicNames.ToPathName` and `FromPathName`, so a tool
  names entries as the library reads them; "Theme order" without a folder (one entry, `audio/theme-order`); the
  nested kinds' names ("EQ", "Section", "Layer", "Harmony", "Doubling", the effect's "Layer", "Filter", "Range").
- **Marks:** a help text on every audio kind and field, for someone making a mod; units (bpm, steps, dB, Hz, s,
  cents, semitones; octaves, velocities, levels and pans have none); choices, each what the engine accepts in its
  order: a theme's mode (`Score.Modes`), a layer's type and texture, an instrument's kind (`ComposerNames`);
  references: a theme's room, a layer's instrument (an instrument for the types that play one, a percussion voice
  for a hit, nothing for tex and drums), the drums' keys (percussion voices), a harmony's and a doubling's
  instrument, the theme order's ids (themes). **Limits (G4):** only the effect patch's, exactly the numbers its
  check held before M11: a voice at least, a layer's delay and attack 0 or more, its length above 0 (NaN never).
- **The effect patch's check** (`EffectPatch`'s `[Check]`): its rules in their order at the path of what each
  names (no layers at `$.layers`, no voices at `$.maxVoices`, a layer's length, attack or delay at that field, a
  harmonics layer's harmonics), in the words the game has always used. `Problem()`, which registering and loading
  call, is now the first problem of `RecordChecks.Check` (its own rules, then the declared limits, which the rules
  already hold): the game refuses what it refused, with the same message, and so enforces the declared limits (G4).
- **The theme's check** (`ThemeCheck`, `ThemeSpec`'s `[Check]`; with the data its room and the names its layers
  play, without it the score and the layers' own rules): what today fails only when the music is compiled (all
  themes at the first one asked for: the audio system's warm-up at the start) or played (on the sound thread), each
  at the path of what it names, in the score's and the composer's words. In order: the room (the rule `Load`
  already had: its room, or the hall to fall back on); the score, compiled once (`Score.Compile`; only when that
  fails is it walked part by part, in the compile's order, to find where: the mode, the meter's two numbers, each
  section the form plays, once, its chords, melody and lines' notes at the section or like that writes them, a
  missing or chordless section, a first bar of `%`, an empty form, a loop point outside it; anything the walk
  doesn't know still fails, reported for the whole theme in the compile's words); then each of those sections'
  layers by the composer's rules for its type: an unknown type, an instrument it plays (a drips layer's kalimba
  when it names none; a melody's doublings and harmony) that isn't there or makes no sound (bowed, brass or choir
  with no voices, or a kind the composer doesn't know), a percussion voice (a hit's, the drums' keys), a texture, an
  arpeggio, bass, pulse or strum without its pattern, an arpeggio, bass or pulse with doublings (the old script's
  "Unknown instrument undefined"), a drone's or hit's scale degree, and a chord line opening with a held chord
  where a layer reads the chords. A section the form doesn't play is never compiled or played, so isn't checked. A
  layer is checked by what its type reads, not by whether a note of it is reached (a pattern of rests, bars it never
  plays in). The theme it compiled comes back with the problems, for the library to keep.
  Not checked, because only playing finds them: arrays of an instrument or percussion voice too short for what the
  composer reads (a mallet partial or metal partial of fewer than three numbers, a peak of fewer than two), a pad's
  voice count below 0, numbers the composer's arithmetic can't use.
- **The theme order's check** (`ThemeOrder`'s `[Check]`): `Load`'s rules at the id each names (once, storable,
  with the data an entry), shared with `Load` (`MusicLibrary.OrderProblems`; the room's rule likewise,
  `RoomProblem`), whose messages are unchanged.
- **Loading (G4, G5; the user's decision of 2026-11-07):** `MusicLibrary.Load` checks what it checked before, first
  and with the same messages, and through the effect patch's `Problem()` the declared limits; then each theme against
  the instruments, percussion voices and rooms it read, in path order, the first problem refusing the data as the
  file system's error naming the pack and entry, its text "message (at path)" ("Unknown instrument theremin (at
  $.sections["A"].layers[3].instrument)"). The themes compiled on the way are the library's (`Compiled` doesn't
  compile them again), so the start's compile moves from the warm-up thread (or the first theme played) to loading,
  and a Reload no longer compiles them a second time. A theme that doesn't compile used to fail the warm-up thread at
  the start (an exception on a background thread ends the process); now loading stops with its entry named, as for a
  damaged pack, and a Reload keeps the music it had ("the music isn't reloaded …"). Measured before it went in, on this
  PC (Release, the committed packs mounted as the game mounts them, `MusicLibrary.Load` alone, no sound device):

  | | Before | With the check |
  | --- | --- | --- |
  | Cold start (15 fresh processes, medians) | 48.9 ms, and 17.2 ms of compiling all 55 themes a moment later (the warm-up thread, or the first theme played) | 69.6 ms, the compile included, none later |
  | Warm (200 loads in one process, each from a collected heap, medians) | 1.4 ms (3.4 ms of compiling later) | 4.5 ms |
  | Reload (remount and load, medians) | 3.8 ms (3.4 ms of compiling again when the theme playing changed) | 8.6 ms |

  At the start that is 20.7 ms more on the game's thread and 3.5 ms more work in all; compiling the 55 themes takes
  1.9 ms warm, the whole check 2.0 ms. The user accepted both of its consequences: a layer that never sounds (no bar
  of its cycle, a pattern of rests) naming an instrument that isn't there is refused too, and the tests' libraries
  whose sample theme doesn't compile (3 steps in a 12-step bar) were given a playable one (`MusicLibraryTests.PlayableTheme`;
  the record fixtures keep the sample, whose refusal a test now shows).
- **How it is checked:** `Tests/Statventure.Tests/Audio/ThemeCheckTests.cs`: every rule broken once on a small theme,
  each verdict the composer's own (the theme compiled and every step of its form played, past its loop point, on a
  graph that doesn't render: a refused theme fails, in the first problem's words where the score or the composer
  has words of its own, and a passed one plays), every instrument kind with no, none and one voice played against
  `MakesSound`, every layer type and texture played, the parts of a like reported where they are written, every
  theme of the game passing (its compiled score the score's) against the library and the committed pack, the data's
  parts read by the music's rule. `AudioMarksTests.cs`: the kinds, folders and rule (every name of the game's music
  both ways), the choices against the score's and composer's lists, the references with their kinds, folders,
  rules and conditions, units, help, the limits against the patch's check value for value, the patch's and the
  order's problems at their paths, the committed `audio.pak`'s 118 records (126 since GM1 step 4's eight sound effects, 145
  with the 20 effects and GM4's seven themes, 163 with the map's 18 sounds) and the proof cutscene's three patches
  passing every check, mark and reference. `MusicLibraryTests`: a theme the composer can't play refused at load
  (a pack, a loose file, a mod) with its entry and field, the older checks' words first, a loaded library's themes
  compiled by its check (equal to the score's) and a library given in code compiling as before.

### The game's sound effects (GM1 step 4, 2026-11-13)

The first sounds the port adds (`Docs/Game/Foundation.md`, "The sounds" and "How it works", step 4; GM1-11, Q13, Q14,
Q22): GM1's eight interface sounds in a "paper and ink" character, each an effect patch made from the nodes and rules
above (nothing new in `Engine/Statventure/Audio/`), chosen by the user by ear from two or three candidates each.
- **Where they are:** the sources are the patches' JSON forms in `engine/Assets/Audio/effects/<name>.json`, each exactly
  as `RecordSerializer.ToJson` writes it (so the pack's extraction gives them back); `make-music-data.sh` copies them
  into the importer's folder as `audio/effects/<name>` and packs them into `audio.pak` with the music (126 entries: the
  118 of the music and the 8; GM1-P16's rule: the importer reruns in about a second, headless, and gives the committed
  pack back byte for byte, so no script of its own). The audio system registers each under its name when it starts
  (S6-4); the game plays them by name (`Game/Statventure.Game/Sounds/SoundNames`, GM1 step 2; wired by step 8).
- **The eight** (levels at the patch; "noise" layers through the filter named; delay, attack and length in ms):

  | Sound | What it is | Layers | Patch level |
  | --- | --- | --- | --- |
  | `ui-press` | a bright, short quill scritch | noise bandpass 6 kHz Q 1.2, 0.5/12; sine 3800→3000 Hz, 0.5/8, level 0.25 | 0.7943 |
  | `ui-toggle` | one soft, low quill stroke | noise bandpass 1.2→2.2 kHz over 50 ms, Q 2, 15/70 | 0.9226 |
  | `ui-open` | a crisp, short paper crinkle | noise bandpass 3.5 kHz Q 0.7, 15/80; three crackles (bandpass 6, 4.5 and 5 kHz) at 8, 30 and 55 ms | 0.3311 |
  | `ui-close` | a crisp, short fold | noise bandpass 4.5→2.2 kHz Q 0.8, 8/70; a crackle (5.5 kHz) at 15 ms; a pat (lowpass 900 Hz) at 50 ms | 0.3981 |
  | `game-saved` | a low seal thump | sine 150→62 Hz, 3/160; noise lowpass 600 Hz, 2/50, level 0.6; a contact (bandpass 1.2 kHz), 1/12, level 0.3 | 0.3846 |
  | `game-opened` | a heavy page turned | noise bandpass 0.7→2.5 kHz over 150 ms, Q 0.9, 70/160; a flap (lowpass 600 Hz) at 160 ms, 3/70, level 1.4 | 0.3467 |
  | `ui-refused` | a tight, muted double knock | two knocks 80 ms apart, each a triangle (300→222 Hz, 2/35) and a contact (lowpass 1.4 kHz, 1/15), the second at 0.85 | 0.4315 |
  | `game-deleted` | a sheet crumpled | five crackles (bandpass 1.8, 3.2, 1.2, 2.6, 1.6 kHz) at 0, 30, 55, 90, 130 ms over a soft bed (lowpass 500 Hz, 10/150, level 0.5) | 0.8318 |

  Every voice ends within 0.3 s (63–283 ms), one sound per action, 4 voices a patch, no per-play ranges (a noise
  layer's start in the noise already differs on every play).
- **GM2's seven** (GM2 step 12, 2026-11-15; `Docs/Game/Hero.md`, "Sounds" and "How it works", step 12; Q38): the hero's
  actions, chosen by the user by ear from three candidates each ("b c b a c b a"), each its own paper-and-ink image, made
  and judged as the eight were (levelled to the same mean of the K- and A-weighted loudness, −31.5 dB, the two heard many
  times in a row 3 dB under as `ui-press`; peaks −14.6 to −24.4 dBFS):

  | Sound | What it is | Layers | Patch level |
  | --- | --- | --- | --- |
  | `race-chosen` | the race's emblem stamped firmly | noise lowpass 1.1 kHz, 2/50; a press (bandpass 330 Hz Q 1.4), 3/80; a peel (bandpass 2→3 kHz Q 1.2) at 120 ms, 8/40, level 0.4 | 0.9943 |
  | `maker-choice` | a pattern book's page flicked | noise bandpass 2.2→3.8 kHz Q 1, 8/35; a snap (bandpass 5 kHz Q 1.5) at 32 ms, 0.5/6, level 0.5 | 0.4467 |
  | `maker-random` | the pounce pot shaken | three shakes (bandpass 5.5 kHz Q 0.6) at 0, 70, 140 ms, 8/35, 8/35, 10/50; a grain (bandpass 6.5 kHz Q 2, 0.5/4) in each | 0.3163 |
  | `point-spent` | an ink drop | sine 620→1150 Hz over 25 ms, 1/45; a touch (bandpass 1.8 kHz), 0.5/5, level 0.2; pitch ×0.97–1.03 per play | 0.2065 |
  | `level-up` | gold leaf burnished | noise bandpass 1.8→5 kHz over 120 ms Q 0.9, 50/120, level 0.8; sines 2093, 2637, 3136 Hz (C, E, G) at 50, 80, 110 ms, 12/120, levels 0.12, 0.1, 0.09 | 0.3199 |
  | `respec` | the wax tablet smoothed | noise lowpass 1.4→0.7 kHz over 150 ms, 50/150; a body (bandpass 350 Hz), 50/120, level 0.5 | 0.4651 |
  | `hero-confirmed` | the book clapped shut | a swing (bandpass 0.6→1.2 kHz Q 0.8), 40/50, level 0.4; the clap at 50 ms (lowpass 3 kHz, 0.5/20; bandpass 180 Hz, 1/70, level 1.4); the air (lowpass 500 Hz) at 60 ms, 10/60, level 0.6 | 0.7413 |

  Every voice ends within 0.3 s (93–292 ms); `point-spent` is the only patch with a per-play range (a tonal sound heard
  many times in a row). `audio.pak` holds 133 entries (the music's 118 and the fifteen).
- **GM3's five** (GM3 step 17; Q13, Q151 to Q155): `Docs/Game/Arms.md`, "How it works", step 17.
- **GM6's eight for the towns** (GM6 step C7, 2026-12-24; GM6-63, GM6-68 to GM6-73): chosen by the user from three candidates each, made and judged as the others; when each is heard: `Docs/Game/Towns.md`,
  "Step C7". Each over within 0.3 s but the brew, which lasts as long as the pot bubbles, the recipe (0.45 s) and the potion (0.31 s). Ends, peak, RMS and mean loudness at 60 %; how much of its energy lies under 350 Hz (a phone's speaker loses that):

  | Sound | What it is | Patch level | Layers | Ends | Peak, RMS-100, mean | Low |
  | --- | --- | --- | --- | --- | --- | --- |
  | `coins` | two coins laid on the counter, the second rings a little longer | 0.1217 | 10 | 286 ms | −23.4, −38.7, −34.5 dB | 10 % |
  | `piece-laid` | set down on the iron: one dull clank | 0.3321 | 6 | 136 ms | −15.6, −32.4, −31.5 dB | 47 % |
  | `ingredient-added` | a dried herb dropped into a wooden bowl | 0.2933 | 5 | 141 ms | −19.8, −36.3, −34.5 dB | 2 % |
  | `potion-brewed` | lively small bubbles as long as the pot bubbles, then the cork | 0.2292 | 27 | 1172 ms | −24.5, −32.2, −31.5 dB | 1 % |
  | `shop-door` | the little bell over the door, struck twice | 0.1904 | 11 | 298 ms | −22.3, −35.6, −31.5 dB | 1 % |
  | `item-sold` | a handful of coins drops into the purse: a quick, muffled jingle and a soft thump | 0.2443 | 18 | 254 ms | −23.6, −38.1, −34.5 dB | 33 % |
  | `recipe-learnt` | a page turned in the book, and the quill writes it down: three strokes and a dot | 0.4556 | 10 | 450 ms | −18.6, −35.8, −31.5 dB | 2 % |
  | `potion-uncorked` | the cork is pulled, and one gulp | 0.3836 | 6 | 312 ms | −17.5, −30.1, −31.5 dB | 71 % |

- **GM5's 37 for the battle** (GM5 step D5, 2026-12-24; GM5-112, GM5-116, GM5-117): 33 chosen by the user from 87 candidates (two or three each), then four more from three each. When and how loud each is heard: `Docs/Game/Combat.md`, "Step D5"
  (blows, reactions, beginning and end 3 dB over the interface). Some last longer than 0.3 s, 1.2 s at most. `GameUi.SoundNow` plays them at once, past the rule of one sound for each of the player's actions:

  | Sound | What it is | Patch level | Layers | Ends | Peak, mean | Low |
  | --- | --- | --- | --- | --- | --- | --- |
  | `hit-blade` | a cut through cloth and mail: a slash with a short ring | 0.5192 | 10 | 158 ms | -13.0, -28.5 dB | 63 % |
  | `hit-blunt` | a heavy thump with a little wood in it | 0.5463 | 7 | 201 ms | -12.0, -29.1 dB | 95 % |
  | `hit-point` | pierced: a short puncture, and the point goes in | 0.5029 | 6 | 200 ms | -17.6, -28.5 dB | 40 % |
  | `hit-fist` | a dull punch | 0.5773 | 4 | 109 ms | -12.0, -31.0 dB | 90 % |
  | `critical-hit` | a deep beat under the blow and a crack over it | 0.4839 | 6 | 265 ms | -14.5, -28.5 dB | 93 % |
  | `blow-guarded` | a wooden shield: a hollow knock, laid over the blow | 0.2416 | 7 | 169 ms | -16.4, -30.0 dB | 57 % |
  | `miss` | the weapon cuts the air: one dull whoosh | 0.4144 | 2 | 250 ms | -21.1, -33.5 dB | 2 % |
  | `bow-release` | the string snaps, and the arrow hisses away | 0.3665 | 4 | 232 ms | -16.2, -31.5 dB | 59 % |
  | `guard` | the shield comes up and the arm is braced: leather and wood | 0.4779 | 5 | 169 ms | -13.5, -31.5 dB | 89 % |
  | `evade` | a leap: cloth rushes, and a soft landing | 0.3898 | 4 | 346 ms | -18.6, -31.5 dB | 52 % |
  | `fall` | two soft thuds, knees and then body, and the cloth settles | 0.5630 | 11 | 395 ms | -12.9, -30.0 dB | 97 % |
  | `potion-drunk` | two gulps | 0.3203 | 7 | 317 ms | -17.1, -31.5 dB | 87 % |
  | `flask-broken` | glass shatters, and the shards tinkle down | 0.4249 | 14 | 307 ms | -13.5, -29.5 dB | 2 % |
  | `trap-laid` | wound up: four quiet clicks and a catch | 0.7328 | 10 | 260 ms | -12.0, -32.1 dB | 56 % |
  | `trap-sprung` | an iron jaw snaps shut | 0.2408 | 14 | 251 ms | -12.0, -30.8 dB | 44 % |
  | `trap-sprung-cord` | a taut cord snaps and goes slack, and three weights drop | 0.3638 | 13 | 350 ms | -12.3, -30.8 dB | 78 % |
  | `trap-sprung-rune` | the rune glows up and discharges with a deep beat | 0.2230 | 9 | 320 ms | -19.2, -30.8 dB | 72 % |
  | `trap-sprung-smoke` | a dull pop, and the smoke swells out and drifts off | 0.4327 | 5 | 447 ms | -16.4, -30.8 dB | 17 % |
  | `battle-begun` | two drum beats, the second heavier | 0.3871 | 16 | 582 ms | -12.0, -30.2 dB | 98 % |
  | `hero-turn` | one soft stroke on a small drum | 0.2968 | 8 | 182 ms | -17.7, -33.5 dB | 86 % |
  | `step` | a soft boot on earth | 0.5206 | 3 | 94 ms | -18.7, -39.5 dB | 93 % |
  | `meditate` | one slow breath, in and out | 0.3295 | 2 | 1070 ms | -26.4, -33.5 dB | 1 % |
  | `flight` | hurried steps, further and further away | 1.0463 | 15 | 791 ms | -12.0, -30.6 dB | 84 % |
  | `victory` | a short drum roll, a firm beat, and steel rings out | 0.2989 | 26 | 1022 ms | -13.4, -28.5 dB | 88 % |
  | `defeat` | one deep drum beat, and once more, softer | 0.3766 | 16 | 952 ms | -12.0, -30.5 dB | 99 % |
  | `reaction-resonance` | a struck fork hums, two tones beating | 0.1993 | 5 | 453 ms | -21.8, -28.5 dB | 0 % |
  | `reaction-melt` | ice cracks, then hisses away | 0.4183 | 7 | 385 ms | -15.4, -28.5 dB | 1 % |
  | `reaction-steam` | quenched: one long hiss | 0.2947 | 2 | 394 ms | -18.9, -28.5 dB | 0 % |
  | `reaction-topple` | a boulder drops, and pebbles run after it | 0.5731 | 15 | 406 ms | -12.0, -29.2 dB | 95 % |
  | `reaction-wildfire` | flames leap over: a rising roar with crackles | 0.5972 | 13 | 404 ms | -20.1, -28.5 dB | 9 % |
  | `reaction-electrocute` | a dry, crackling buzz | 0.7997 | 12 | 274 ms | -12.0, -30.3 dB | 4 % |
  | `reaction-flash-freeze` | frost shoots across: a glassy crackle, climbing | 0.4474 | 17 | 300 ms | -20.4, -28.5 dB | 5 % |
  | `reaction-purify` | one small, clear bell | 0.2217 | 6 | 471 ms | -22.8, -28.5 dB | 0 % |
  | `reaction-devour` | the air is sucked in and gone | 0.3764 | 6 | 394 ms | -16.6, -28.5 dB | 89 % |
  | `reaction-overgrowth` | roots creak up out of the earth | 1.1329 | 11 | 358 ms | -13.1, -28.5 dB | 31 % |
  | `reaction-exsanguinate` | four dull beats, faster and faster | 0.5893 | 16 | 487 ms | -12.0, -28.8 dB | 96 % |
  | `reaction-blood-harvest` | a scythe sweeps through dry stalks | 0.3770 | 13 | 385 ms | -19.0, -28.5 dB | 2 % |

  `audio.pak` holds 183 entries with them (the music's 118 and 65 sounds).
- **How they were made and judged** (offline, nothing heard by the session): each candidate rendered in Chromium's
  OfflineAudioContext from the effect fixtures' own script at 48 kHz and measured at the first start's effects volume
  (60 %, master 100 %): the peak, the envelope (5 and 10 ms frames), the spectrum (octave bands, the centroid) and the
  loudness over the loudest 100 ms both K-weighted (BS.1770, "LK-100") and A-weighted ("LA-100"). The two disagree by
  about 3 dB on the paper sounds and by 9–15 dB on the thump and the knocks (K-weighting hardly discounts the lows,
  A-weighting, nearer the ear at soft levels, does much), so each candidate's level was set so their mean is −31.5 dB,
  `ui-press` 3 dB under (−34.5), the most heard. The eight at 60 %: peaks −14.2 to −20.5 dBFS (nothing near clipping),
  LK-100 −32.1 (`ui-press`) and −24.1 to −30.5; by the mean of the two about 9 dB under a theme at full volume (−24 to
  −21 dB RMS, Docs/Scene.md, step 7's measure). The scratch tools and the candidates stay in the build cache
  (`claude-work/gm1/step4/`), out of the repo.
- **Listening:** `Tools/Scripts/play-sounds.sh [name …] [--volume 0-100] [--candidates <folder>]` (`Tools/PlayTheme`'s
  `--effect` mode, Release, the public API only): each sound's name printed, played through the default device on the
  effects bus, a pause of 1.2 s after its end, the next; no names play every effect in `audio.pak` by name; `--volume`
  is the effects volume, 60 by default with the master at 100 (the game's first start, Q22); `--candidates` plays a
  folder's `<name>.json` patches instead, a name playing each of its candidates (`ui-press`: `ui-press-a`, `-b` …), as
  a milestone does to have its sounds approved. Each patch is played once silently first, so the code is compiled
  before the first one heard. From a script only `--volume 0` or `ALSOFT_DRIVERS=null`.
- **How it is checked:** a fixture per sound against Chromium (`AudioFixtures.GameSound`, named as the sound; 48 kHz,
  0.35 s; Chromium plays the source's patch, the engine the patch its audio system registered from the committed
  `audio.pak` under that name; exact with up to two layers, step 6's shuffled-sums rule with three or more; the renders
  `Golden/audio/<sound>.f32.gz`, the same as the renders the user heard); `GameSoundsTests`: the sources are the fifteen (the eight before GM2 step 12),
  each checked, in its JSON form and ending within 0.3 s; the pack holds exactly them, each the record its source
  holds; each registers under its name and, played by it, sounds and is over (its last sample, its voice released)
  within 0.3 s. `play-sounds.sh`'s and `make-music-data.sh`'s rules are checked by runners of the step's own (the first
  through OpenAL Soft's wave-file writer as the device: what it prints, the order, the pauses, the effects volume, the
  candidates, the refusals; the second: the pack made again byte for byte, an importer writing `audio/effects/` refused).

### The region crossfade (GM4 step A2, 2026-12-22)

music.js's change at a region border (port task 8, W14): the old region's theme plays on in its own score while it fades
out over 4 s, and the new one fades in over the same time. `Audio/Music/Soundtrack.cs`; which theme plays where, and when a
change is a border's, is the game's (GM4's step D3).

- **The calls:** `Music.Play(themeId, crossfade)` and `Music.PlayAt(time, themeId, crossfade)`; the length in seconds, 0 (the
  default) the plain switch as before, sample for sample. The old game's border is 4. A length that is negative or not
  finite is an `ArgumentOutOfRangeException`. A crossfade's line in the log ends ", crossing over in 4 s"
  ("[Audio] theme verdant-reach started, crossing over in 4 s"): the lines still start with "theme ", which the
  end-to-end flow reads.
- **What happens:** the old performance's bus is held where it is and ramped to 0 over the length, the new one's goes from 0 to 1
  over the same, its first step 60 ms after the switch, as ever. The old performance moves to a list of fading ones, each with its
  own place in its score, its next step's time and its end; before each quantum they are given their steps first (0.2 s
  ahead, none that starts at the fade's end or later), then the theme playing its own. A performance leaves the list at its
  fade's end; its bus stays connected 1.8 s longer, for its room's tail, as music.js leaves it.
- **Several changes in a row:** each theme fades from where it was to its own end, so crossing a border back and forth has
  one more theme sounding than borders were crossed in the last 4 s. A theme always starts from its beginning, also the one
  just left: its earlier playing still fades while the new one begins.
- **A plain switch during a crossfade** (a battle's start) ends only the newer theme in 0.55 s; the older one plays its fade to
  the end under the battle's music. `Stop` ends every theme in 0.55 s.
- **With nothing playing** a crossfade is the plain start (0.8 s), as in the old game: the game may ask for one at every change of
  region without checking first. After a reload of the data the theme playing restarts by the plain switch if its
  music changed; the fading ones go on as they were.
- **A switch inside a fade** always fades from where the theme is (the user's GM4-19, 2026-12-22, "Both": one of the
  port's two departures from the old game's music, the other being the pads' key, "The old themes' chords"; GM4 step
  A8). *In the old game* (found in M10 step 6; measured in Chromium 152 with music.js itself, its buses fed a constant
  and switched at every quantum of a fade-in) the old theme normally fades from where it is, but at some quanta it falls
  silent at once, with a click. A switch happens at a quantum's start, whose time is its frame divided by the rate;
  where that time multiplied by the rate rounds below the frame, Blink takes the hold for past and drops the value it
  held (`IsEventCurrent`). Counted: a battle in the 0.8 s fade-in, 19 of 297 quanta at 48 kHz and 18 of 272 at 44.1 kHz;
  back over a border in the 4 s one, 78 of 1,497 and 82 of 1,375; about 1 in 14 in a longer session. The same held for a
  stop or a border while a theme still faded out. *The repair* is `AudioParam.Hold`, which `Soundtrack.Fade`, the one
  place where a bus is held, uses for the plain switch, the crossfade and the stop: where the time rounds below, the
  hold is made one rounding step later, still at that frame. And two changes before the same quantum (two borders in one
  frame) no longer cut either: a second hold at one time, with which Blink loses the value at twice as many quanta,
  takes back the line begun there. Every other render stays as it is.
- **Cost** (`Tools/Scripts/audio-benchmark.sh --crossfade`, Release, 48 kHz, the 17 regions' themes one after the other;
  a quantum lasts 2.67 ms). Measured on 2026-12-22 with other work running on the PC, so these are the audio thread's own processor
  time a quantum (a scratch copy of the benchmark; the benchmark itself prints the time passed, not yet run on a quiet PC):
  - *One theme:* mean 0.20 ms, 99.9th percentile 2.07 to 2.18 ms (step 7 measured 2.08).
  - *Two at once*, one border crossed: mean 0.33 ms, 99th percentile 2.0 ms, 99.9th 3.0 ms; 222 to 224 of 75,000 quanta (0.3 %) take
    longer than they last. In the run that counted it, the thread was never more than 9.2 ms behind real time by its own work, of about 21 ms queued.
  - *Five at once*, a border every second: mean 1.0 ms, 99.9th percentile 3.4 to 3.6 ms, about 2 % of the quanta over.
- **How it is checked:** six fixtures against Chromium (`MusicFixtures.Crossings`) in which the whole of music.js plays live on the
  offline context (`Tools/AudioReference/old-music.js`: its own `sync`, 45 ms timer, fades and disconnects, with small themes as
  its regions' and a battle's): a border; two in a row; back and across again (four playings at once); a battle inside the
  crossfade and back to the region; a stop inside it and a start after; a border and a stop at two of the quanta that cut in the old
  game (`crossfade-always`: there music.js runs with its holds made as `AudioParam.Hold` makes them, `alwaysFades`). All within step 6's
  shuffled-sums rule; four more runs of Chromium's own differ from the committed ones by up to 6.7e-7. `CrossfadeTests`: when each
  theme leaves the list and each bus is let go, the notes up to the fade's end and none after, the plain switch, the stop, the
  start with nothing playing, the audio system's calls, a reload, a fade ending just at a quantum's start, and every quantum of a
  fade-in: Blink's hold cuts at Chromium's measured list, the soundtrack's at none, also changed twice at once.
  `ScheduledSoundTests`: crossfades at times inside quanta as made by hand. `SoundtrackLogTests`: the lines and the refused
  lengths.

### Held sounds (GM4 step A8, 2026-12-22)

Sounds the game keeps hold of (the user's GM4-19): rain, wind and waves go on for as long as they are wanted, follow a distance
or a strength, and end with a fade. `Audio/Effects/SoundEffects.cs`, `EffectPatch.cs`. Short sounds are played as before, their
renders byte for byte.

- **`Effects.Start(id, volume, pan, pitch)`** plays a registered patch as `Play` does and gives a `PlayingSound`:
  - `FadeTo(volume, seconds)`: a straight line from wherever it is, also inside another fade, to a volume meant as `Play`'s (1 is
    the patch as it is made). Called every frame it follows a distance without a click. Asked again for the volume it is
    going to, it keeps the fade that ends sooner, so the same call may be repeated.
  - `Release()` lets a held sound go: each layer dies away over its own `length`, as the patch is made; one not yet begun
    never sounds.
  - `Stop(seconds)` fades it to nothing, held or not, and ends it; of two stops the sooner end holds.
  - `HasEnded`. Once a sound is over, or taken by a voice limit, its calls do nothing.
  No fade is shorter than 5 ms. The calls are queued and applied before the next quantum, like all others.
- **`held` on the patch** (`audio.effect` version 2; version 1 comes in as `false`, which every short sound is): each layer rises over
  its attack and stays at its level until the sound is let go. `Play`, `PlayAt` and a cutscene's cue refuse a held patch, as
  nothing would end it: the first two with an `InvalidOperationException`, the cue in the cutscene's checks and when it
  starts. The game's own interface skips such a sound with one warning in the log. Held noise layers loop twelve
  seconds of noise of their own (made when the first held patch is registered, 2.3 MB at 48 kHz): in the short sounds' two
  seconds a rain would pulse. A held patch has no swell of its own: swells are the game's (`Docs/Game/World.md`, "The sounds").
- **Silent, it costs nothing:** a held sound faded to 0 gives its nodes up when it is there, and one started at 0 has none. Faded
  up again it starts anew (its attacks, its delays, another place in the noise) with the pitch and loudness it drew when it was
  started. So the game may keep a sound for everything near and let the volumes decide.
- **The limits:** a held sound counts as a voice while it sounds. Past 32 the oldest voice that isn't held goes first, so clicks
  never end the rain; only 32 held ones take the oldest of theirs. A patch's own limit (`maxVoices`) takes its oldest, held or not.
- **Volume, mute, window, device:** a held sound goes on unheard at volume 0 and is where it would have been when the volume comes
  back (the buses ramp over 40 ms). A minimized window pauses all sound, held ones too, and it goes on from there. Without a
  device the graph runs on in silence. Data read again reaches the next start; what sounds keeps its patch. These are the audio
  system's rules (step 7), which held sounds are under like everything else.
- **Where a line starts:** Web Audio's ramps begin at the event before them, however long ago, and a hold adds nothing after a value
  already reached. So a fade first sets that value anew where it begins (`AudioParam.LineTo`); without it a fade a second after the
  start is nearly done at its first sample.
- **Found, not changed:** the fade of a voice taken by a limit (step 8, "the oldest fades over 5 ms") lacks just that: a short
  sound 0.1 s old drops to about 5 % at once. Chromium renders the same graph the same, so the two limit fixtures agree with it.
  Held sounds taken by a limit fade as they should.
- **Cost** (`Tools/Scripts/audio-benchmark.sh --held`, Release, 48 kHz, 60 s each; measured with its clock replaced by the thread's own
  processor time, since other work ran on the PC): eight held sounds of three layers each, all asked for a new volume 62 times a
  second, add 0.02 to 0.025 ms to a quantum's 2.67 (alder-vale's mean 0.19 to 0.21 ms, great-imp-jiruan's 0.30 to 0.32; the 99.9th
  percentiles stay at 2.0 and 2.2). The same eight silent add nothing.
- **How it is checked:** four fixtures against Chromium, exact, with the same graph and calls stated in JavaScript: held past the
  noise's end and let go; fades turned round and asked for at every quantum, then a stop; silent, up, down, up again and let go
  before its last layer began; a sound that isn't held faded and stopped. `HeldSoundTests`: the gain sample by sample against the
  same sound left alone (a straight line, no step over 1,500 quanta, two calls at once), the voices and sources in every state, the
  limits, the volume setting, the refusals, and a mod's pack from before this step (`Data/Audio/sounds-of-version-1.pak`, packed by the
  packer as it was then). The 20 game sounds, the 12 older effect fixtures and the proof cutscene's three render byte for byte as
  before the step, from version 1 data and from version 2.
- **Listening:** `play-sounds.sh` plays a held patch for eight seconds and lets it go.

### The old themes' chords (GM4 step B9a, 2026-12-24)

A deliberate difference from the old game. The user, on 2026-12-24 (GM4-78, asked whether the old themes' background
chords should be corrected, with three themes both ways to compare by ear): **"Correct them everywhere"**.

- **The fault:** music-composer.js's `voiceLead`, which spreads a chord over the voices of a `pad` layer (strings,
  choir, organ), lays the chord's tones on `tonic - tonic % 12`, the C below the key, where everything else counts from
  the tonic. In a theme in C that is the same; in any other key the pads play the right chords in the wrong key. Counted
  over the 55 themes, one pass each: 3,305 of the pads' 4,590 notes aren't in the chord the rest is playing. 46 themes
  have it. The eight in C never had it (`stormwake-hills`, `deep-desert`, `cinder-isle`, their three battle
  arrangements, `ornn-god-of-the-forge`, `ornn-forge-erupts`), and `gaian-severed` has no pads.
- **The correction** is one term in one place: `Performance.VoiceLead` (`Audio/Music/Composer.cs`) lays the tones on the
  tonic. Which inversion is nearest is chosen by the same rule as before, so a pad may also lie a little higher or lower
  than it did. No random draw is added or dropped: every other note keeps its time, loudness and place, bit for bit.
- **The references** still are the old composer's own output. `old-game/` is as it was;
  `Tools/AudioReference/old-composer.cjs`, through which the harness reads music-composer.js for every reference
  (`main.cjs`, `music.cjs`, `themes.cjs`), changes the same term as it loads the script, and stops with a message if
  that place isn't there exactly once, word for word. No limit and no tolerance was touched.
- **Every reference that holds music,** made again with the correction in it:
  - `Reference/music-logs.json`: 51 of its 61 performances changed (46 themes at 44.1 kHz, five of the six that are also
    at 48 kHz), in 1,582 of all 25,329 steps, those on which a pad starts a chord, and with as many calls as before. The
    other ten, the themes in C and the one without pads, are as before.
  - `Reference/music-scores.json`: byte for byte as before (the compiled scores hold the chords, not the pads' voices).
  - The rendered fixtures (`Golden/audio/`): ten have a pad, all of them in C (`synth-ensemble`, `synth-master`,
    `synth-fades`, `output-buses`, the six `crossfade-…`), so the committed files stay. Rendered again, 129 of all 166
    come out byte for byte. The other 37 differ by at most 7.1e-6, as they do rendered again without the correction (40
    files, at most 6.4e-6): it is Chromium's summing order, which changes from run to run where three or more sounds
    meet.
  - The full themes' renders in the build cache (`make-theme-references.sh`): 46 of the 55 had to be made again (two minutes
    a theme beside other work; the script takes their names). Against its old renders `nygheir-the-wounded` fails the check, by
    up to 0.31 at 10.7 million samples.
  - **The check of all 55 against them (2026-12-24, B9A-COUNTS; 39 minutes beside other work): 54 pass.** The one that doesn't,
    `combat@verdant-reach`, misses at 11 of its 5.7 million samples, by up to 0.000157 where 0.000137 is allowed, all at
    27.318 s. It is Chromium's summing order: one stretch of 18 ms there comes out in one of two ways, up to 0.00016 apart, and
    the four renders of the reference all have the one, the engine's four the other. Rendered 24 more times in Chromium and
    in 24 orders in the engine, and compared four against four by the check's own rule: Chromium fails against itself at the
    same samples (2 of 21 pairs, both with this reference), the engine passes 41 of its 42 pairs with Chromium, and outside
    the 18 ms the pairs that fail are less than 0.00002 apart.
  - **`combat@verdant-reach` has a reference of 28 renders (the user, 2026-12-24, GM4-98: "Better reference"),** not of four: the
    first four and the 24 that found the cause, none left out. The distance allowed for this one theme is therefore 0.000172,
    Chromium's own spread over the 28, where it was 0.000137; the rule and its code stay as they are for every theme. (Not
    chosen: 16 orders in the test for a theme that fails; leaving it.) The engine is then 0.0000008 off at most: all 55 pass.
    `make-theme-references.sh` renders every theme four times, so whoever makes the references again makes this one after it, from
    `engine/`, after `source Tools/Scripts/env.sh` (about ten minutes; on the PC from a script inside a headless compositor):
    `Tools/Scripts/chromium.sh "$PWD/Tools/AudioReference" --old-game="$PWD/../old-game/scripts" --themes-out="$STATVENTURE_CACHE/audio-themes" --new-themes="$PWD/Assets/Audio/themes" --runs=28 --only=combat@verdant-reach`
  - The math references hold no music.
- **The levels** (the whole of each theme once, as `RenderOffline` plays it, integrated loudness before and after): it
  moves by 0.22 LU at most in 54 of the 55, by 0.0 in the mean. One moves by more than 0.3: `combat@ancient-battlefield`
  is 0.48 LU louder, −16.9 LUFS where it was −17.4 (battles are trimmed to about −17). No trim was changed. The highest
  true peak, −0.95 dBFS in `stormwake-hills`, is as before.
- **How it is checked:** `MusicTests`: every call of every theme against the corrected old composer's, and, without any
  reference, that each note of each pad is a tone of its chord in the theme's key
  (`ThePadsPlayTheirChordsInTheThemesKey`). Broken on purpose and noticed each time: the correction taken out of the
  port, taken out of the harness (which then gives the old references again, byte for byte), applied to the themes in C
  too, the tonic counted twice, the middle of the voices' range laid on C; and the harness stops at a changed
  music-composer.js in all four of its uses.

### The game's own themes (GM4 step B9, 2026-12-24)

Seven pieces the old game doesn't have, written for this one: the start screen's, one for each of the three new regions and
one for the battles in each. The user chose every one by ear from drafts: the title theme from three (GM4-77), the regions'
from two each (GM4-79 to GM4-81; the Starpit Plain's a semitone above its draft, GM4-82), and each battle piece as drafted
(GM4-85 to GM4-87).

| Theme | Title | Beats a bar and a minute, key, room | Length, where it loops to | Loudness, true peak |
| --- | --- | --- | --- | --- |
| `title` | What the Fire Remembers | 3, 60, C aeolian, cathedral | 180.1 s, the beginning | −17.5 LUFS, −3.3 dBFS |
| `hollow-tors` | Hollow Tors · What the Stone Gives Back | 3, 70, G sharp dorian, cavern | 108.0 s, past the intro | −17.6, −1.6 |
| `starpit-plain` | Starpit Plain · Night Shift | 4, 76, E hungarian, open | 129.5 s, past the intro | −17.2, −3.6 |
| `low-city` | Low City · Evensong | 3, 58, F sharp locrian, cathedral | 102.4 s, past the intro | −17.4, −4.4 |
| `combat@hollow-tors` | Battle · Hollow Tors | 4, 126, G sharp aeolian, cavern | 76.2 s, past the intro | −17.0, −2.4 |
| `combat@starpit-plain` | Battle · Starpit Plain | 4, 132, E hungarian, open | 72.7 s, past the intro | −17.0, −4.8 |
| `combat@low-city` | Battle · Low City | 4, 122, F sharp hungarian, cathedral | 78.7 s, past the intro | −17.1, −3.6 |

- **Where they are:** the sources are the records' JSON forms in `engine/Assets/Audio/themes/<name>.json`, each exactly as
  `RecordSerializer.ToJson` writes it. `make-music-data.sh` copies them in beside the importer's, as it does the sound
  effects, and stops if one has an old theme's name. The theme order doesn't name them, so the library lists them after
  the old game's 55, in path order. `audio.pak` holds 208 entries: the old game's 118 of
  music, these seven, the game's 65 sounds and the map's 18.
- **The seed** (`ThemeSpec.Seed`, `audio.theme` version 2; a version 1 theme reads as one without): a theme's draws, the small
  unevenness of its notes in time and loudness, its textures and drips, come from its id. A piece approved as the draft
  `tors-1` would sound a little different as `hollow-tors`. With the seed Hash(new id) ^ Hash(old id) it draws what the draft
  drew. The old composer has the same number as `perform`'s `options.seed`. Rendered from the committed `audio.pak`, all seven
  are the files the user heard, byte for byte.
- **The references are the old composer's own,** as for the old themes: `make-music-references.sh` and
  `make-theme-references.sh` give it the records back in its own form (`newThemes` in `Tools/AudioReference/music.cjs`, which
  stops unless a theme written as a record again gives its file byte for byte). `music-scores.json` and `music-logs.json`
  hold them beside the 55, whose entries are as they were.
- **How they are written:** no `pad` layer (the chords are written out as `line`s, so every note is the author's); no semitone
  held between the tune and the chords, but for three short ones in the Low City's battle, which are meant; the battle
  pieces take their region's tune, and none has more sources sounding at once than the busiest old battle theme (126 at
  most, `combat@stormwake-hills` 127). The limiter takes 0.2 to 0.5 dB off the battles, against 0.2 off `combat`.
- **With the effects over them:** the limiter sits on the music alone; the effects go past it into the mix, which clips at
  full scale. Measured with each of the 20 sound effects, eight draws of each, set on the worst sample of each piece, at the
  first start's volumes (music 100 %, effects 60 %) and with everything at 100 %:

  | Piece | Music alone, true peak | Worst instant at the first start | Worst instant, all at 100 % |
  | --- | --- | --- | --- |
  | `hollow-tors` | −1.6 dBFS | +0.6 | +1.9 |
  | `combat@hollow-tors` | −2.4 | +0.2 | +1.6 |
  | `combat@starpit-plain` | −4.8 | −1.7 | 0.0 |
  | `combat@low-city` | −3.6 | −0.8 | +0.7 |
  | `stormwake-hills`, for comparison | −0.95 | +1.2 | +2.4 |

  In the four new pieces that is one sample over full scale in the worst instant at the first start, and at most nine (0.2 ms)
  with everything at 100 %. Started at every 20 ms of each of the four (657,480 starts), no effect passes full scale at the first
  start's volumes, and one start does at 100 %. The game's battle sounds don't exist yet (GM5): they have to be measured the same
  way. Left as it is (GM4-102, 2026-12-24), and measured again once the battle's and the map's sounds are in the game.
- **To add another:** its JSON form into the folder, then `make-music-data.sh`, `make-data-pack.sh` (which holds a check over
  every pack), `make-music-references.sh` and `make-theme-references.sh <id>`, and its line in `NewThemes`
  (`Tests/Statventure.Tests/Audio/TestMusic.cs`), and the counts in the tests. A mod adds one with its entry alone.
- **How it is checked:** `MusicTests` over all 62 themes: the compiled score, lint and every call against the old composer's.
  `NewThemesTests`: the folder holds the seven and nothing else, each in its exact form and passing the theme's checks; the pack
  holds each as its source; each makes the same calls as the draft the user heard; a seed draws anew, and 0 is none.
  `MusicLibraryTests`: a version 1 theme has no seed; the pack's counts and order. 23 rules broken on purpose, 13 in the engine
  and the data, ten in the harness and the scripts: 22 noticed; the other, a layer's chords read back wrongly, touches none
  of the seven, and reading the old 55 back notices it.
- **The full renders against Chromium's (`test-themes.sh`, 2026-12-24, in three parts): all 62 themes pass,** the seven new
  ones at the first try. Beside other work the check takes 47 minutes, and making the references about two minutes a theme:
  two hours for all 62, then ten minutes for `combat@verdant-reach`'s 28 renders (GM4-98). They take 3.1 GB in the build
  cache. `make-theme-references.sh` now stops only after four hours: at that pace two weren't enough for 62 themes.

### The map's and the weather's sounds (GM4 step C9, 2026-12-24)

The open map's eleven sounds (GM4-30), each chosen by the user by ear from three (GM4-109 to GM4-119), made of 18 patches in
`Assets/Audio/effects/` beside the interface's. When each plays is GM4's step E2; the numbers it plays them with are in
`Docs/Game/World.md`, "The sounds". Nothing new in `Engine/Statventure/Audio/`.
- **The 18** (as in the interface's table: noise unless a wave is named; attack and length in ms; LP, BP and HP are the filters):

  | Sound | What it is | Layers | Patch level |
  | --- | --- | --- | --- |
  | `travel-step` | a boot on a dirt road | the heel: LP 430 Hz, 2/42, and sine 106→70 Hz, level 0.4; grit: BP 1.9 kHz at 26 ms, 3.8 kHz at 33 ms; the toe: BP 1 kHz at 118 ms, 14/42, level 0.26 | 0.4416 |
  | `travel-hoof` | one hoof on a hard road | triangle 620→480 Hz, 0.8/34, level 0.6; sines 1240→1080 and 165→110 Hz; a click (BP 2.3 kHz, 0.5/7); LP 900 Hz, 1/14 | 0.2818 |
  | `boat-waves` (held) | the bow cuts the water | BP 1.1 kHz Q 0.45, level 0.4; LP 300 Hz, level 0.7; HP 3.8 kHz, level 0.05; 1200–1500/1200 | 0.1862 |
  | `boat-swell` | the bow goes into a wave | LP 480→950 Hz, 420/1300; BP 1.5→2.9 kHz at 260 ms, 300/1100, level 0.26 | 0.2455 |
  | `boat-creak` | the wood creaks | sawtooths 34→53 Hz through BP 780→1080 Hz Q 4, 90/330, and at 390 ms 49→38 Hz through 990→760 Hz, 60/230, level 0.6 | 0.7244 |
  | `caravan-wheels` (held) | the wagon rolls | LP 230 Hz, level 0.9; BP 500 Hz, level 0.3; 350/500 | 0.2089 |
  | `caravan-goods` | a bump: harness and goods clink | LP 420 Hz, 2/50; BP 760 Hz, 0.8/22; sines 2350, 3720, 5210 Hz at 14 ms and 2790, 4380 Hz at 61 ms, 45–95 long | 0.4027 |
  | `rain` (held) | rain on leaves | BP 3.4 kHz Q 0.5, level 0.4; BP 900 Hz, level 0.12; 1500/1500 | 0.0891 |
  | `rain-heavy` (held) | what heavier rain adds | BP 3 kHz Q 0.45 and LP 600 Hz, level 0.6 each; 1500/1500 | 0.1109 |
  | `rain-drop` | one drop on a leaf | BP 2.6 kHz Q 2.2, 0.5/9; sine 900→700 Hz, 0.5/13; LP 800 Hz, 0.8/12 | 0.4571 |
  | `thunder` | a long roll | LP 190, 140, 230 and 120 Hz at 0, 0.55, 1.15 and 1.75 s, 180–350/1300–2200; BP 420→260 Hz and 360→220 Hz over it, levels 0.16 and 0.09 | 1.9275 |
  | `wind` (held) | a broad, low wind | BP 400 Hz Q 1; LP 250 Hz, level 0.5; BP 1.4 kHz, level 0.08; 2000/2000 | 0.2483 |
  | `wind-gale` (held) | what a gale adds | LP 170 Hz; BP 650 Hz Q 1.4, level 0.6; BP 2.2 kHz, level 0.13; 2000/2000 | 0.4732 |
  | `hail` (held) | hail coming down | HP 5 kHz, level 0.3; LP 500 Hz, level 0.18; 1000/1000 | 0.0794 |
  | `hail-grain` | one grain on stone | BP 4 kHz Q 3, 0.5/8; sines 5200 Hz and 610→480 Hz, 0.5/9–14 | 0.4898 |
  | `destination-set` | two pen strokes, a cross | BP 1.9→3.3 kHz Q 1.6, 10/66; BP 3.3→1.9 kHz at 122 ms, 9/78 | 0.5689 |
  | `arrival` | the pack set down | the thud: LP 420 Hz, 2/78, sine 118→70 Hz, BP 1 kHz; the buckle: sines 3300, 4720, 3560 Hz at 58–97 ms; the cloth: BP 1.5 kHz→950 Hz at 70 ms, 850→560 Hz at 290 ms | 0.8610 |
  | `region-entered` | the parchment pulled back and laid flat | BP 750→2700 Hz over 0.8 s, 480/420; LP 420 Hz; 13 crackles (BP 2–4.7 kHz) between 60 and 930 ms; laid down at 960 ms: LP 650 Hz, sine 135→82 Hz, BP 1.3 kHz | 0.2851 |

  Those heard again and again draw their pitch and loudness anew for every play (step, hoof, creak, swell, goods, drop, grain and
  thunder). Each held patch has room for four voices, as the map starts each bed twice.
- **Wide without being louder:** a held sound started once sits in the middle of the head in a headset. The map starts each twice,
  to the left and to the right, each at 0.71 (√½) of its volume: every start draws its own place in the noise, so the two
  don't match, and together they are as loud as one in the middle.
- **How loud** (at the first start's volumes, by the interface's measure: the mean of the K- and A-weighted loudness over the
  loudest 100 ms): a step −38.5 dB, a hoof −37, a destination set −31.5 as the interface's sounds are, an arrival −29.6, a region
  entered −29.0, thunder −28.9. What goes on averages −36 to −43 dB; a region's music is at about −19.
  The highest sample over 200 draws, 20 of a held one: an arrival −9.1 dBFS (its thud depends on the place in the noise), thunder −12.6, every
  other below −13; the interface's `ui-press` reaches −9.7 the same way.
- **Without a seam:** no step and no change of level in any held one over 40 s; its noise repeats after 12 s.
- **Cost:** everything at once (rain, gale and hail twice each, their drops and grains, hooves, thunder) over a region's music is a mean
  of 0.271 ms of a quantum's 2.67, the music alone 0.216; 18 voices of the 32.
- **Rain in the Stormwake Hills** (GM4-120): its music has rain and thunder of its own, and the game's come on top as loud as everywhere:
  +0.2 dB in all.
- **How it is checked:** a fixture per patch against Chromium (`EffectFixtures.MapSound`; exact with up to two layers, else step 6's
  shuffled sums): 48 kHz and played to its end; thunder, the swell and the held ones at 22,050 Hz, which keeps the 18 renders at
  3.3 MB, the held ones let go after 0.6 s. `MapSoundsTests`: the sources in their exact form, held where they should be; each that
  sounds once is over in its time; each held one can't be played once, goes on evenly and is over in its time once let go; the
  peaks; everything at once has room and ends no held one. `SoundNamesTests`: the game's names (`MapSoundNames`) are the pack's.
  The 23 renders the user heard come out of the committed pack again byte for byte.
  20 rules broken on purpose, nine of them in the pack itself: all noticed.

## Status

- **Step 1, harness and render core: done (2026-10-31, 681 tests).** 39 fixtures (buffer sources:
  start between frames, offsets and durations, loop points, whole-buffer loops, rate and detune,
  k-rate automation, buffer rates, reverse, stereo to mono; gains; the timeline: linear,
  exponential, target, curves, cancelling, a curve's end held, cancel-and-hold during each kind of
  automation, theme fades while rendering, first events between frames, a single future event,
  events clamped to now, past events in reverse; inputs to parameters: audio-rate, stereo, k-rate,
  NaN; mixing: many inputs, explicit and clamped-max channel counts, discrete; fan-out; silent
  inputs with automation running) match Chromium bit for bit, the two summing three or more terms
  within their summing-order bound. Unit tests for what renders can't show (ended timing, sources
  nothing pulls, script errors, disconnecting, a render ending mid-quantum) and the fdlibm reference.
  62 mutations of the rules: 51 fail a test; the other 11 change nothing a render shows:
  optimizations (silence propagation, all-past events, the gain's k-rate path), double-precision
  steps whose differences vanish in the float result (the interpolation formula's form, the ramp
  increment's rounding, the association in the held ramp values, the C library's exp and pow at two
  call sites; fdlibm itself is checked bit for bit), and two values always overwritten before use
  (the exponential ramp's snap to its end, a set value current within its frame).
- **Chromium quirk kept:** `cancelAndHoldAtTime` during a `setTargetAtTime` followed by a ramp
  starts the ramp from 0, not from the held value (param-cancel-hold-target; the game's fades hold
  linear ramps, which work as expected).
- **Step 2, oscillators and periodic waves: done (2026-10-31, 707 tests).** User decision on the
  way: the FFT is RustFFT's AVX path (Chromium 152's Web Audio FFT). 18 fixtures (the tables read out at three
  rates for every shape and a custom wave; each shape playing; custom waves with and without
  normalization; frequency swept; detune automated alone and with frequency; constant detune and a
  note starting mid-quantum during a sweep; LFOs at 2.5 and 0.4 Hz (3- and 5-point), one on a gain;
  frequency modulated by another oscillator, across zero; a negative frequency; near Nyquist, detuned
  past it; a shape change while playing; detuned above Nyquist and back; a steady note starting
  between frames after the first quantum; 22.05 and 96 kHz) match Chromium bit for bit. Unit tests:
  an oscillator nothing pulls finishing, errors, the forward real FFT against a direct DFT (the
  convolver's, compared with Chromium in step 4), exp2f and log2f against glibc. 36 mutations of
  the rules: 31 fail a test; the other 5 are exact identities (1/1024 and 2/2048, halving before or
  after rounding, a float or a double quotient of floats) or glibc's fused steps, which change no
  float result. Blink quirk worth knowing: an automated oscillator ignores its start's fraction of
  a frame (the k-rate frequency it would scale by is 0 there).
- **Step 3, biquad filters: done (2026-11-01, 733 tests).** 23 fixtures (each type on a noise burst ringing
  out until its tail passes; frequency, Q and detune automated; gain automated on a peak and a
  shelf; scheduled events constant within quanta, a constant detune and values changed while
  rendering, cutoff 0 and Nyquist, Q below 0; the edges of peaking, allpass and notch at Q 0 and
  the shelves at the ends; stereo, a channel count change and a type change; the input removed
  while ringing; the composer's master EQ on notes and an LFO on a cutoff; k-rate parameters;
  automation while silent; a decay into the denormals and a denormal input through a 120 dB peak,
  compared exactly) match Chromium bit for bit. 31 mutations: 24 fail a test; the rest change only
  doubles' last bits that vanish in the float result (the recursion's association, dividing by a0,
  the C library's sin), lengthen tails by a frame (below a quantum), or are optimizations (in-place
  pulling, coefficients once when constant).
- **Step 4, the convolver and the stereo panner: done (2026-11-01, 742 tests).** User decision on
  the way: the offline partitioning. Connection counting and disabled outputs ported (found when
  two fixtures failed: a stereo room rings on in mono once its stereo source has finished). 12
  fixtures (mono, stereo and long rooms up to and past 32768-point stages, stereo inputs through
  stereo and mono rooms, unnormalized, silence past the tail between two sounds; mono and stereo
  panning, constant and swept, at 0 and the ends; notes panned into a room; a node disabled and
  enabled again) match Chromium bit for bit. 23 mutations: 19 fail a test; the rest change no
  sample (the stages' render-phase stagger only moves when their FFTs run; a convolver starting
  disabled and disabling past the first node only change silent flags; disabling a node after its
  tail happens on Chromium's main thread at no fixed time).
- **Step 5, the dynamics compressor: done (2026-11-01, 750 tests).** 5 fixtures (the defaults on
  loud noise then a soft tone; music.js's master chain on chords; k-rate parameters ramped with a
  hard knee, the hardest ratio, no attack and the longest release on a mono input; the tail at a
  low rate; silence past the tail and look-ahead freezing a slow release, then a second burst)
  match Chromium bit for bit, but the master chain, whose three chords sum in Chromium's changing
  order (an ulp apart). 18 mutations: 15 fail a test; the other 3 swap fdlibm's and glibc's
  versions of a function where both are near correctly rounded and agree on every input the
  renders reach (each function is checked bit for bit on its own), or fold a release constant in
  double (an ulp that vanishes in the float rates).
- **Step 6, the game synthesizer: done (2026-11-01, 974 tests).** User decisions on the way
  (Decisions, "Step 6"): theme data as the authored specs, instruments as records, fixtures plus
  opt-in full themes, the JavaScript math ported (exp from LLVM libc; pow re-asked once V8 turned
  out to call glibc's), string theme ids, cleanups at the quantum's end, the shuffled-sums rule for
  fixtures (16 orders, re-asked when 4 undersampled). The math: glibc's pow, V8's `**` and exp equal
  their references on 5 × 4 Mi arguments each and every room response's arguments. The composer:
  all 55 themes compile to the old composer's scores (digest, lint), three small specs cover the
  chord forms and clashes the themes don't have, and all 61 performances (55 at 44.1 kHz, 6 at 48
  kHz, 64 steps past the loop) make the old composer's 2.7 million Web Audio calls with the same
  bits, step by step. 30 synthesizer fixtures match Chromium: 12 exactly, 18 by the shuffled-sums
  rule (also against each of 4 separate Chromium runs). All 55 full themes pass the opt-in check (`test-themes.sh`, 21.5 minutes; Chromium's own 4-run
  spread per theme 2.3e-5 to 5.6e-4); the first rule (one engine render inside Chromium's range)
  had failed 6 of them by summing order alone. 47 mutations: 39 fail a
  test; the other 8 change nothing a test or a listener can see: five equivalents (a tiny exponent
  gives 1.0 either way, a split constant of 2²⁷ splits exactly too, lint's clash distance can't be
  0, pads re-centre after the first placement, a bus already faded to 0 can be disconnected
  early), one only slows exp (the subnormal rounding test always passes on to the 128-bit pass),
  and two below observable precision (pow's fused reduction differs only within 2⁻³⁵ of a
  half-integer; the low bits of the double-double pass's 1/720).
- **Found on the way:** V8 15.2's `math::pow` calls `std::pow` (the flag `use_std_math_pow` is on
  outside AIX), so `**` is the system C library's pow, not LLVM libc's (which isn't correctly
  rounded at this revision either); music.js's delay and hall get no input from the composer's
  themes and change no sample; the engine's Debug build renders a theme about 10 times slower than
  Release (Release: about 8 times faster than real time offline, with every note scheduled up front).
- **Step 7, the output: done (2026-11-02, 990 tests).** User decisions on the way (Decisions,
  "Step 7"): queued buffers, an untouched output path, music.js's volume with effects and master
  buses, no limiter on the mix, following the default device, silence without one, pausing when
  minimized, calls applied at a quantum, rooms prepared at start. Measuring also led to the FFT's
  scratch arrays coming from a pool (no value changes). All 55 full themes still pass the opt-in check (20 minutes), run again since the FFT and
  convolver changed underneath them. 19 mutations: 17 fail a test;
  the other 2 are the order of queued calls and scheduling within a quantum (music.js has no
  defined order either, and it only shows if a step's turn falls in that very quantum) and not
  sharing the kernels (speed only).
- **Found on the way:** OpenAL Soft passes direct-channel float samples through bit for bit, peaks past
  ±1 included; it declicks a source's pause and resume over 64 frames; direct channels bypass HRTF;
  this PC's default sink is a USB headset at 48 kHz; .NET's raised thread priorities may have no
  effect on Linux without privileges, so the workers are kept few and low rather than relying on
  the audio thread's priority; test scratch files are lost when a session restarts (the mutation
  runner now lives in `~/.cache/stat-fick-build/claude-work/audio/`).
- **Step 8, sound effects: done (2026-11-02, 1013 tests).** User decisions (Decisions, "Step 8"): layers
  of tones and noise, dry, a table per actor, optional seeded ranges, pan and volume from the
  caller, limits per patch and overall. 12 fixtures match Chromium, 10 exactly and the 2 limit ones
  by the shuffled-sums rule, also against 4 separate Chromium runs. 32 mutations all fail a test (three
  survived at first and showed real gaps: the test parser supplied its own defaults, nothing played
  the default limit, nothing saw a stolen voice's sources keep running). The opt-in theme check wasn't
  run again: the synthesizer's renders didn't change since step 7's run.
- **Found on the way:** a timing test failed once in three whole-suite runs on lavapipe. It assumed the
  graph stays close to the wall clock, but the device's consumption paces it, so under load it
  legitimately falls behind; the pace tests now assert what always holds (7 suite runs in a row
  pass). Rewinding the source on a reopen only dropped queued audio: the source carries on, so
  that's gone. Fixture parsers must leave a missing key to the record's default, or defaults go untested.
- **Audibility (2026-11-03):** added for hidden documents (above, "Audibility").
- **The music in `audio.pak` (2026-11-03, M9 step 6; Docs/Assets.md, step 6):** `MusicData.g.cs` is gone; the
  themes, instruments, percussion voices, rooms and effect patches are records in `engine/Assets/Packs/audio.pak`,
  read through a `MusicLibrary` that `AudioSystem`, `Soundtrack`, the composer, `PlayTheme` and `AudioBenchmark`
  are given (`Soundtrack.Themes` is now the instance's `Audio.Music.Themes`). Before the file went, every
  pack-loaded record was compared with it, field for field and bit for bit. Every music test passes unchanged on
  the pack-loaded data: the 61 performances' exact call logs, the scores and lint, the 30 synthesizer fixtures, the
  effect fixtures (whose patches are now read as the records' JSON form); the opt-in full themes too
  (`test-themes.sh`, 55 of 55, 21 minutes); a theme start costs the same as before (`audio-benchmark.sh --start`).
- **M8 is done.** All 8 steps, and the user has listened and is happy with it (2026-11-02). Next: M9 only on the user's go, asking its open questions first
  (`Docs/Engine-Plan.md`, "Open questions for later milestones").
- **The clock and scheduled calls (2026-11-04, M10 step 6):** added for the sequencer's audio cues (above,
  "The clock and scheduled calls"; Docs/Scene.md, S6-B, S6-C). The synthesizer's renders didn't change (the
  immediate calls are applied as before; only calls at a time are new), so the opt-in theme check wasn't
  run again.
- **A switch inside a fade-in (found 2026-11-04, M10 step 6; measured 2026-12-22, GM4 step A2):** checked against Chromium:
  the old game cuts the old theme too, at the same quanta, about 1 in 14. Repaired by GM4's step A8 the same day (the user's
  GM4-19: "The region crossfade", "A switch inside a fade").
- **Two outputs in one process (2026-11-05, the flaky `TheDefaultDevicePacesTheGraph`):** the output made its
  OpenAL context the process-wide current one, so a second output (in the full suite's parallel phase only
  `ApplicationMusicTests`' application) took over the first's AL calls and, once closed, left it none: the first
  graph stopped for good, without an underrun or an error, and the pacing test failed at its 30 s wait. Load
  wasn't the cause (a device-paced graph only falls behind; 100 of 100 runs pass under 16 busy loops on 8 cores);
  it only made the two tests' overlap likelier. Fixed with thread-local contexts ("The output", `OpenAlOutput`);
  `OutputTests.EachOutputPlaysItsOwnStream` fails without it (Docs/Notes.md, 2026-11-05).
- **Underruns and device events (2026-11-05, the user's decisions; found with the above):** after an underrun
  the source replayed what it had already played: `Maintain` runs first in the audio thread's turn and restarted
  a stopped source from the head of its queue, the 4 played buffers (20 ms) still in it, before `Writable` took
  them back (OpenAL Soft's `StartSources`; shown on a loopback device: after running dry the turn found nothing
  writable and the same 4 buffers played again). Now the played buffers are taken back when the source is first
  seen stopped ("The output"). And each output registered its own OpenAL device-event callback, though OpenAL has
  one for the process: with two outputs on devices only the last made followed the default device, and the first
  disposed turned the events off for the other (the game has one). Now one shared registration
  (`DefaultDeviceEvents`). Tests `OutputTests.AfterAnUnderrunTheOutputGoesOnWithNewAudio`,
  `EveryOutputHearsTheDefaultDeviceChange`, `AnOutputFollowsTheDefaultDeviceUntilItIsDisposed`; the first two fail
  with the old behaviour put back. The synthesizer's samples don't change (only which buffers reach OpenAL after
  an underrun), so the opt-in theme check wasn't run again.
- **The game's sound effects (2026-11-13, GM1 step 4):** GM1's eight interface sounds, chosen by the user by ear, in
  `audio.pak` (above, "The game's sound effects"; `Docs/Game/Foundation.md`, "How it works", step 4). Nothing in the
  engine's audio changed (the patches use its nodes and rules as they are), so the opt-in theme check wasn't run again.
- **The flaky `TheClockStandsStillWhileTheSoundIsPaused` (2026-11-14, the branch `gm1-audio-test`):** the cause was in
  the test, not the engine. Its sink stopped taking buffers after 201 and refused them while paused.
  - *How it failed:* under load the audio thread could write all 201 before the test's pause was taken, and then nothing
    rendered after the resume. A probe showed it on purpose: with the pause made 500 ms late, the sink was full at 201 and
    the clock didn't move in 3 s after the resume; a cap of 12 did the same with no delay.
  - *What the old sink also hid:* the audio thread rendering on while paused went unnoticed, since the sink refused the
    buffers.
  - *The fix:* the sink now takes a buffer at most every millisecond, paused or not, and never fills up. The test also
    checks that nothing is written while paused.
  - *The other test outputs:* `AudibilityTests.Sink` is paced with no cap. `OutputTests.RecordingOutput` keeps a cap in
    `PausingFreezesTheGraphAndResumingGoesOn`, but it is 100,000 buffers, about nine minutes of a theme. The thread can't
    render that before the test pauses after its first 20, so that test has no such race. The engine's audio is
    unchanged.
- **The region crossfade (2026-12-22, GM4 step A2):** `Play` and `PlayAt` take a crossfade's length ("The region crossfade").
  Without one nothing changed: the plain switch's code makes the same calls (`synth-fades` against Chromium and the by-hand
  switches in `ScheduledSoundTests` pass as they were), and a theme on its own plays as before, so the opt-in theme check
  wasn't run again. 18 new tests, each shown able to fail on its own; of 34 mutations of the crossfade 32 make a test fail.
  The other two change nothing that can be tested: whether the fading themes' notes or the playing one's are made first in a
  quantum (only the order of sums), and music.js's catching up of a theme half a second behind, kept from before, which can't
  happen on the graph's own clock.
- **The music always fades; held sounds (2026-12-22, GM4 step A8, the user's GM4-19):** "The region crossfade", "A switch inside a
  fade", and "Held sounds". The renders of all short sounds are byte for byte the old ones, and Chromium's references of the
  old game's music hold as they were, but for the two switches at quanta that cut: `crossfade-cut` is now `crossfade-always`,
  against a music.js that holds as the port does, and the old cuts stay pinned on Blink's own hold (`CrossfadeTests`). The opt-in
  theme check wasn't run again: a theme that isn't switched makes the same calls. 40 new tests; 67 mutations, each killed. Ten of
  the first 69 weren't: seven showed a test that didn't reach its rule, three showed code that did nothing (a second check in
  `Release`, and the editor's Stop stopping a theme that can't be playing there), which went.
