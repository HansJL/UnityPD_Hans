---
name: build-pd-patch
description: >-
  NeuroSynth libpd .pd file generation and UnirackInstance MIDI/CC subscription
  for rack audio patches (PatchingUtils.BuildPatch, MakeMidiSetupDict, pdBlocks /
  pdBus / pdAux). Use when changing how a rack's Pure Data patch is built,
  voice columns, shared insert bus, aux send/return, channel-16 CC allocation,
  isBuildPatch, or SubscribeBlockPolyphonic / SubscribeBlockByChannel for Pd
  blocks. Do not use for runtime module cables (runtime-patching), hand-editing
  preset JSON alone (edit-preset), or Wwise mixer banks (wwise-wwmodule).
---

# Build Pd patch (`UnirackInstance` + `PatchingUtils`)

This skill covers **generating and driving the libpd `.pd` file** for a rack —
not the in-game modular cable graph (`runtime-patching`).

Related: `rack-multi-fx` (MultFx on `pdBus`), `flexible-rack-polyphony` (voice count +
ch16 immune), `batch-rack-template` / `RackPatchBatch` (flatten `NAME.pd`),
`add-new-module` (`BlockMetadataDict` + configurator).

## File map

| Piece | Path |
|-------|------|
| Builder | [`Assets/StaticScripts/PatchingUtils.cs`](../../../Assets/StaticScripts/PatchingUtils.cs) |
| Host | [`Assets/Monobehavior/UnirackInstance.cs`](../../../Assets/Monobehavior/UnirackInstance.cs) |
| Metadata | `PatchingUtils.BlockMetadataDict` (block name, CC count, stereo, send indices) |
| Batch flatten | [`Assets/Editor/RackPatchBatch.cs`](../../../Assets/Editor/RackPatchBatch.cs) |
| Preset arrays | `pdBlockNames` / `pdBusNames` / `pdAuxNames` in `UnirackPreset` / `UnirackConfig` |

## Three Pd process arrays

| Array | Role | Instances | MIDI |
|-------|------|-----------|------|
| `pdBlocks` | Per-voice process chain (after instrument) | Once per voice | Channels **1…N** |
| `pdBus` | Shared **insert** after voice sum (serial) | Once per patch | Channel **16** (`AUX_MIDI_CHAN` = 15 zero-based) |
| `pdAux` | **Send/return** leaves off mixer sends | Once per patch | Channel **16** (same CC pool as bus) |

Rule of thumb: `pdBlocks` = Volume → `PdWavShp` → StereoMix; `pdBus` = two `PdMultFx`; `pdAux` = dedicated plate reverb on send A.
Builder accepts any `PdProces` with a `BlockMetadataDict` entry in either list.

```text
Voice 1..N: notein → instrument → Volume → WaveShaper → StereoMix ─┐
                                                                   │ Pd sums at inlet
                                                                   ├→ pdBus[0] → pdBus[1] → dac
StereoMix sends A/B/C ──→ pdAux[i] ────────────────────────────────┘→ dac
```

## BuildPatch flow (hard order)

`BuildPatch(path, instruments, modules, bus, auxs, polyphony)`:

1. `BuildBlockMatrix` — one column per voice; instrument[0] or per-voice instruments + `pdBlocks`.
2. `CreateDac` — always object index **0**.
3. Shared ch16 CC offset starts at `INIT_CC_OFFSET` (1).
4. **`CreateBus`** then **`MakeBusChain`** (serial bus[i]→bus[i+1]) — **bus before aux**.
5. **`CreateAux`** — continues the same `ch16CcOffset`.
6. For each voice: `notein` + `CreateAndConnect` down the column.
7. On the **last** voice block:
   - If it has `SendIdx`, `MakeAuxConnection` (send i → aux i).
   - Main outs → first bus (`MakeVoiceToBusConnection`) **or** dac if no bus (`MakeDacConnection`).
8. `MakeBusToDacConnection` (last bus → dac) + `MakeAuxToDacConnection` (each aux → dac).

Arguments to each Pd block object: `BlockName NumParams midiChan ccOffset`.

### Connection helpers

- `MakeConnection` — mono/stereo matrix (`Mono2Mono`, `Mono2Stereo`, …).
- Envelopes use `MakeEnvelopeConnection` (*~ / stereo multiply), not a direct cable.
- `MakeDacConnection` / `MakeVoiceToBusConnection` receive **post-increment** `blockIdx` and subtract 1 (same convention as handwritten voice code).

## MIDI / CC subscription (`UnirackInstance`)

When `isBuildPatch` is true, `BuildPatch` writes the `.pd` path from `LibPdWwiseInstance`.
Always builds `MakeMidiSetupDict(instruments, pdBlocks, pdBus, pdAux, polyphony)` for CC maps.

| Blocks | Subscribe | Channel |
|--------|-----------|---------|
| instruments / `pdBlocks` | `SubscribeBlockPolyphonic` (or by-channel if multi-instrument) | 0…N−1 |
| `pdBus` / `pdAux` | `SubscribeBlockByChannel(..., AUX_MIDI_CHAN)` | 15 (MIDI 16) |
| patchbays → `pdBus` / `pdAux` | `SubscribeBlockToPatchbayPdByChannel(..., AUX_MIDI_CHAN)` | 15 (MIDI 16) |
| patchbays → voice blocks | `SubscribeBlockToPatchbayPd` (or by-channel for multi-instr) | 0…N−1 |

Cable-driven MultFx macros use the **patchbay** path (`UpdateRuntime`), not `OnParamChanged`.
If that subscription uses the voice-channel helper, cutoff/wet automation writes C# state
but Pd never hears ch16 CCs until a panel knob flushes the module — match bus/aux
patchbays to `AUX_MIDI_CHAN` (`UnirackInstance.SubscribePatchbayPdTarget`).

14-bit CCs: MSB at offset `n`, LSB at `n + 50` (`_14_BIT_CC_OFFSET`). Cap **50** params per MIDI channel. Bus+aux share one pool; allocate bus first then aux (must match `BuildPatch`).

Voice-off: each poly block’s `set_polyphony_switch` mutes unused voices; channel **16 is always on** (aux/bus intentionally excluded).

## Adding a Pd block type to the builder

1. `BlockMetadataDict` entry (name, `NumParams`, stereo flags, `sendIdx` if mixer).
2. Module class + SO (`add-new-module`).
3. Place in `pdBlocks`, `pdBus`, and/or `pdAux` via `ModuleCategoriesConfig` + configurator suffix map.

## Change log: shared insert bus (`pdBus`)

### Before

- Only `pdBlocks` (per voice) and `pdAux` (ch16 send/return).
- Voice main outs always → `dac~`.
- Family MultFx lived in `pdBlocks` → **N copies** of each slot (CPU + poly CC cost).
- Aux = plate reverb on send A (unchanged intent).

### After

- New `pdBus` / `pdBusNames`: serial insert after the voice sum, monophonic ch16.
- Voice main outs → first bus when `pdBus.Length > 0`; bus tail → dac; aux still → dac.
- `CreateAux` takes `ref int ch16CcOffset` (no private restart at 1).
- MultFx product home = `pdBus` (see `rack-multi-fx`); `MultiFxPanel.SlotIndex` prefers `pdBus`, falls back to `pdBlocks`.
- Preset JSON migration (move MultFx into `pdBusNames`, regenerate `.pd`) is a **separate stage**.

### Do not break

- Aux send indexing (`SendIdx` pairs A/B/C → aux 0/1/2).
- dac at index 0.
- `AUX_MIDI_CHAN` / always-on ch16.
- CC order: bus offsets then aux offsets in both `BuildPatch` and `MakeMidiSetupDict`.
