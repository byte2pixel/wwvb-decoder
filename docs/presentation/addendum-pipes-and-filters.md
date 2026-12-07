# Pipes and Filters: The Pattern Behind the WWVB Decoder

## Summary

Turning a 60 kHz time signal into the time of day is a series of small transformations. A voltage edge
becomes a measured pulse, a pulse becomes a symbol, sixty symbols become a frame, and a frame becomes a
date and time that can be checked and trusted. The decoder in this repository gives each of those
transformations its own class, and every one of them meets the same small contract: take one input and
return zero or more outputs.

That design has a name: **Pipes and Filters**. This paper describes how the decoder uses it, why it suits
this problem, where it stops being the right tool, and how it relates to the pipeline designs that
developers meet every day, from LINQ and ASP.NET Core middleware to Kafka and GNU Radio.

## 1. The problem: a signal with structure at every scale

WWVB lowers its carrier power once a second. How long the power stays low carries the information:

- about 0.2 s means a **zero**,
- about 0.5 s means a **one**,
- about 0.8 s means a **marker**.

Sixty of these make a one-minute frame. Markers sit at fixed seconds, and two markers in a row mark the
start of a new minute. Within the frame, groups of bits encode the minute, hour, day of year, year,
daylight saving status, and leap-second warnings.

The signal therefore has structure at several scales at once: edges in microseconds, pulses in tenths of
a second, symbols each second, frames each minute, and trust that builds over several minutes. Each scale
has its own rules and its own ways of going wrong. A design that keeps those scales apart is easier to
build, to test, and to explain.

## 2. The decoder as a chain of stages

The decoder splits the work into six stages that run on the PC, fed by the microcontroller that
timestamps each edge:

```mermaid
flowchart LR
    src[Edge source<br/>serial or replay] -->|Edge| pm[Pulse<br/>measurement]
    pm -->|Pulse| sc[Symbol<br/>classifier]
    sc -->|Symbol| fs[Frame<br/>sync]
    fs -->|Frame| fd[Field<br/>decoder]
    fd -->|DecodedFrame| fv[Frame<br/>validator]
    fv -->|ValidationResult| clk[WWVB<br/>clock]
    clk -->|ClockState| ui[UI]
```

| Stage | Takes | Gives | What it does | Keeps state? |
| --- | --- | --- | --- | --- |
| Pulse measurement | `Edge` | `Pulse` | Pairs the edge where the carrier drops with the edge where it returns and measures the time between them; drops glitches | Yes |
| Symbol classifier | `Pulse` | `Symbol` | Sorts each pulse into zero, one, marker, or error by its length | No |
| Frame sync | `Symbol` | `FrameSyncEvent` | Finds the two-marker start of a minute, then fills sixty slots; reports when sync is lost | Yes |
| Field decoder | `Frame` | `DecodedFrame` | Reads the time fields out of the sixty symbols | No |
| Frame validator | `DecodedFrame` | `ValidationResult` | Checks markers, unused bits, digit and field ranges, and that each minute follows the last | Yes |
| WWVB clock | `ValidationResult` | `ClockState` | Locks after good frames, holds the last good time through bad ones | Yes |

Every stage implements one interface:

```csharp
public interface IStage<in TIn, out TOut>
{
    IEnumerable<TOut> Push(TIn input);
    void Reset();
}
```

`Push` hands the stage one input and gets back whatever that input completed: often nothing, sometimes
one result, occasionally more. A single edge usually completes no pulse; the edge that ends a pulse
completes one. Fifty-nine symbols complete no frame; the sixtieth completes one. `Reset` tells the stage
to forget everything, which the decoder does whenever the source restarts and old timestamps stop being
comparable with new ones.

A small coordinator, `DecoderPipeline`, wires the stages together. For each input it calls `Push` on the
first stage and feeds every output straight into the next stage, all the way down the chain. Between
stages it raises an event (`PulseMeasured`, `SymbolClassified`, `FrameDecoded`, and so on), and the UI
listens to those events to draw each layer of the signal as it happens.

## 3. Naming the pattern

The general pattern is **Pipes and Filters**, first catalogued in *Pattern-Oriented Software
Architecture* (Buschmann et al., 1996) and described again in *Enterprise Integration Patterns* (Hohpe
and Woolf, 2003). A **filter** is a self-contained step that reads data in and writes transformed data
out. A **pipe** connects one filter's output to the next filter's input. The filters know nothing about
each other; only the pipes decide the order.

The best-known example is the Unix shell:

```sh
cat server.log | grep ERROR | sort | uniq -c
```

Each program is a filter, each `|` is a pipe, and none of the programs was written with the others in
mind.

The decoder's version is more specific than the general pattern, and each refinement has a name of its
own.

**A typed pipeline.** Each pipe carries its own type: `Edge`, then `Pulse`, then `Symbol`, and so on.
Shell pipes carry plain text, so a wrong order fails at run time. Here the compiler rejects a stage that
is plugged in where it does not fit.

**One-to-many filters.** A stage can answer one input with zero, one, or several outputs. This is the
shape of `flatMap` in functional programming and of `SelectMany` in LINQ.

**Stateful filters, or transducers.** Four of the six stages remember something between inputs: the
edge that opened a pulse, the symbols of the current minute, the previous good frame, the count of good
frames so far. A step whose output depends on its input *and* its own memory is, formally, a **Mealy
machine**, and a chain of them is a cascade of **transducers**. The two stateless stages, the symbol
classifier and the field decoder, are the simplest kind of filter: pure functions.

**Push-based and synchronous.** The source pushes each edge in, and the edge travels as far down the
chain as it can before the next edge is read. Nothing runs in parallel and no queue sits between
stages.

**Wire taps.** The events between stages let any listener watch a pipe without changing what flows
through it. *Enterprise Integration Patterns* calls this a **Wire Tap**. It is how the UI shows pulses,
symbols, and frames side by side.

**A filter in the pipe.** Frame sync reports several kinds of event: searching, a slot filled, a frame
complete, sync lost. Only a complete frame goes on to the field decoder; the coordinator passes the rest
to the UI alone. The pipe itself filters by message type.

In radio and signal-processing work, the same idea is usually called a **signal chain** or a
**flowgraph**.

## 4. Why it suits this problem

### Each stage can be tested alone

This is the largest payoff. A frame sync test does not need a radio, a serial port, or even real
pulses: it builds a list of symbols by hand, pushes them in, and checks the events that come out. A
validator test builds two decoded frames a minute apart and checks the verdict. Because every stage has
the same small contract, every stage's tests take the same form: inputs in, outputs checked.

### The type at each boundary documents the design

Reading the list of stage signatures, `IStage<Edge, Pulse>` through `IStage<ValidationResult,
ClockState>`, tells a newcomer how the decoder works before they open a single method body. The types are
the architecture diagram.

### Every layer of the signal can be seen

Because each pipe is a real boundary with a real event on it, the UI can show raw edges, measured pulses,
classified symbols, frame progress, and the clock state at the same time. When the signal is noisy, a
viewer can see the layer where things go wrong: clean edges with bad pulse lengths look different from
good symbols that never find the minute marker.

### Either end can be replaced

The chain does not care where edges come from. A live serial connection to the receiver and the replay
of a recorded capture both supply the same `Edge` values, so a capture from the night before decodes
through exactly the same code as the live signal. At the other end, a command-line tool and the desktop
app consume the same chain.

### The data flows one way

Signal goes in at one end and time comes out at the other. No stage needs to ask a later stage for
anything. This is the condition under which Pipes and Filters works best, and the decoder meets it.

## 5. Where it stops fitting

The pattern is not free, and it is not always the right choice.

**Feedback breaks the model.** Suppose frame sync, after seeing many pulses land near the boundary
between zero and one, wanted to tell the symbol classifier to move its threshold. Information would then
flow backward up the chain. A pure pipeline has no place for that; the design would need shared state
between stages or a dataflow graph that allows cycles. The decoder avoids the need: its thresholds are
fixed, and the one setting that changes at run time, the receiver's output polarity, is set from outside
the chain rather than by a later stage.

**Heavy shared context dilutes it.** If every filter needs the same large context object, the boundaries
stop separating anything, and the interfaces become ceremony.

**Trivial steps do not need it.** Three one-line transformations are clearer as three lines of code than
as three classes behind an interface.

## 6. The family of pipeline designs

Pipes and Filters appears under many names. The variants below are the ones most developers meet, in
roughly the order of how often they meet them. They differ mainly in three ways: whether data is
**pushed** by the producer or **pulled** by the consumer, whether every stage shares **one type** or
each has its own, and whether stages run **concurrently**.

### Pull-based pipelines: LINQ, Java Streams, Unix pipes

In a pull-based pipeline the consumer asks for the next item, and the request travels back up the chain
to the source. The decoder written as LINQ would read:

```csharp
edges.SelectMany(pulseMeasurement.Push)
     .SelectMany(symbolClassifier.Push)
     .SelectMany(frameSync.Push)
     // ...
```

The shape is identical; only the direction differs. The decoder deliberately pushes instead: its `Push`
returns a finished collection rather than a lazy sequence, so a stage advances even when nothing reads
its output. With a lazy sequence, a stage whose output nobody enumerated would silently never run.

### Middleware pipelines and Chain of Responsibility: ASP.NET Core, MediatR, Express

This is probably the pipeline most developers write most often. Every stage receives the **same** object,
an HTTP context for example, and decides when to hand control to the next stage:

```csharp
app.Use(async (context, next) =>
{
    // runs before the rest of the pipeline
    await next();
    // runs after the rest of the pipeline
});
```

Three things set it apart from a signal chain. There is one type throughout rather than a new type at
each step. Any stage can **short-circuit**, as an authentication check does when it refuses a request.
And each stage runs code both before and after everything downstream of it. Structurally it is closer to
a stack of Decorators than to an assembly line.

### Reactive streams: Rx.NET, RxJS, Kotlin Flow

Reactive streams push data like the decoder does, but asynchronously, with a large library of ready-made
operators (`Select`, `Where`, `Buffer`, `Throttle`, `Window`) and built-in signals for completion and
errors. The events on `DecoderPipeline` are a small, hand-built form of the same idea.

### Concurrent pipelines: TPL Dataflow, System.Threading.Channels, Go channels

Here each stage runs on its own thread or task, with a bounded queue between stages. When a slow stage
falls behind, its full queue makes the stage before it wait, which is called **backpressure**. TPL
Dataflow's `TransformManyBlock<TIn, TOut>` has almost exactly the shape of `IStage`. This variant earns
its complexity when stages are slow or CPU-heavy and should overlap. The decoder handles about one edge
a second and has no such need.

### Distributed stream processing: Kafka Streams, Apache Flink, Apache Beam, Akka Streams

The same idea spread across many machines, with durable, replayable pipes between stages. Akka Streams
names its parts `Source`, `Flow<In, Out>`, and `Sink`, which map almost one to one onto the decoder's
edge source, stages, and UI.

### Dataflow graphs: GNU Radio, GStreamer, audio plugin chains

A graph instead of a line: one stage can feed several others, and several can feed one. GNU Radio, the
toolkit for software-defined radio, is Pipes and Filters applied to the same field as this project; a
WWVB decoder drawn in its editor would look much like the diagram in section 2.

### Compiler passes: Roslyn, LLVM

A compiler is a pipeline over a whole program rather than a stream: lexer, parser, semantic analysis,
intermediate representation, a series of optimization passes, and code generation. Each pass takes one
representation and produces the next.

### At a glance

| Variant | Direction | Type per stage | Concurrent |
| --- | --- | --- | --- |
| This decoder | Push | Different | No |
| LINQ, Java Streams | Pull | Different | No |
| ASP.NET Core middleware | Each stage calls the next | Same | No |
| Rx.NET, RxJS | Push | Different | Optional |
| TPL Dataflow, Channels | Push | Different | Yes |
| Kafka Streams, Flink | Push | Different | Yes, distributed |
| GNU Radio | Push | Different | Yes |

## 7. Conclusion

The WWVB decoder is a typed, push-based Pipes and Filters chain: six filters, most of them stateful, each
turning one kind of data into the next, joined by pipes that anyone can watch. The pattern fits because
the problem is a one-way series of transformations at different time scales, and it pays off most in
testing, where every stage can be exercised alone with hand-built inputs.

The same shape is everywhere once it has a name. A LINQ query is the same pipeline pulled instead of
pushed. ASP.NET Core middleware is the same pipeline with one type and the power to stop. A Kafka
topology is the same pipeline across many machines. Recognizing the shape makes each of those easier to
understand, and makes it easier to choose the right one for the next problem.

## References

- Buschmann, F., Meunier, R., Rohnert, H., Sommerlad, P., and Stal, M. *Pattern-Oriented Software
  Architecture, Volume 1: A System of Patterns.* Wiley, 1996. Chapter 2, "Pipes and Filters."
- Hohpe, G., and Woolf, B. *Enterprise Integration Patterns.* Addison-Wesley, 2003. "Pipes and Filters"
  and "Wire Tap."
- In this repository: [`IStage.cs`](../../host/src/WwvbDecoder.Core/Ports/IStage.cs),
  [`DecoderPipeline.cs`](../../host/src/WwvbDecoder.Core/Pipeline/DecoderPipeline.cs), and the stages in
  [`Stages/`](../../host/src/WwvbDecoder.Core/Stages/).
