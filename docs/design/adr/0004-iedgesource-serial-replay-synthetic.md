# ADR-0004: IEdgeSource with serial, replay, and synthetic implementations

**Date**: 2026-10-31
**Status**: accepted
**Deciders**: Mel Dommer

## Context

Live reception is uncertain, above all by day and indoors, so the app cannot depend on live RF. It should also run for somebody who has no receiver at all. The pipeline needs deterministic unit tests. All of that asks for inputs that can be swapped without touching the decoder.

## Decision

The pipeline input is one interface, `IEdgeSource`, that produces timestamped edges. Three implementations:

- `SerialEdgeSource`: the live Pico over USB serial.
- `ReplayEdgeSource`: recorded capture files, played at 1x or fast-forward.
- `SyntheticEdgeSource`: generates perfect frames with a noise knob.

Decoder stages never know which source is active, and the UI can switch sources at runtime.

## Alternatives Considered

### Alternative 1: Replay at a later stage (record symbols or frames instead of edges)
- **Pros**: Much smaller capture files; simpler format.
- **Cons**: Replay would skip pulse measurement and symbol classification, so the strip chart and histogram would show nothing during a replay, and recorded noise would never reach them.
- **Why not**: A replay has to exercise the same stages as a live signal.

### Alternative 2: Virtual COM port fed by a replay tool
- **Pros**: No abstraction in the host; the serial source is the only source.
- **Cons**: Needs a virtual serial driver on Windows, cannot fast-forward without rewriting timestamps, and adds a second process to launch.
- **Why not**: Fragile, and contrary to the one-executable rule in ADR-0003.

### Alternative 3: One source class with a mode switch
- **Pros**: Fewer classes.
- **Cons**: Branching on mode inside the source, and no clean seam for tests.
- **Why not**: Composition does the same job with smaller classes: each source knows nothing of the others.

## Consequences

### Positive
- Pipeline and UI development can start against the synthetic source, with no hardware.
- The replay source works without a signal and reproduces real recorded noise.
- Unit tests run against deterministic synthetic edges.
- Sources can be switched while the app runs.

### Negative
- The capture file format becomes a second contract alongside the serial line format (ADR-0001) and needs versioning.
- Fast-forward replay breaks the relationship between edge timestamps and wall-clock time, so the clock stage must derive elapsed time from edge timestamps rather than the PC clock.

### Risks
- The synthetic noise model may not resemble real interference. Mitigation: calibrate it against the overnight captures once they exist.
