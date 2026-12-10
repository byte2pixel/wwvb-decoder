# wwvb-decoder

[![CI](https://github.com/byte2pixel/wwvb-decoder/actions/workflows/ci.yml/badge.svg)](https://github.com/byte2pixel/wwvb-decoder/actions/workflows/ci.yml)
[![Quality gate](https://sonarcloud.io/api/project_badges/measure?project=byte2pixel_wwvb-decoder&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=byte2pixel_wwvb-decoder)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=byte2pixel_wwvb-decoder&metric=coverage)](https://sonarcloud.io/component_measures?id=byte2pixel_wwvb-decoder&metric=coverage)

A demo app that receives [WWVB](https://www.nist.gov/pml/time-and-frequency-division/time-distribution/radio-station-wwvb), the 60 kHz radio signal that sets radio-controlled clocks in the United States, decodes it in software, and shows every step of the decode live.

No radio is needed to try it: the app can also play a recording of the real signal, or generate a signal of its own.

![The app decoding a signal: symbols fill the frame until the clock locks, the decode stage adds up the bits of the date and time, and a frame damaged by noise is rejected](docs/images/demo.gif)

*A real overnight recording, played at 10× speed, then a generated signal with noise added.*

## How it works

A small receiver module turns the radio signal into pulses on one wire. A Raspberry Pi Pico 2 timestamps each edge of those pulses and sends it to the PC over USB. Everything else happens on the PC, in seven stages:

| # | Stage | What it does |
| --- | --- | --- |
| 1 | Edges | Timestamps each change of the receiver's output (on the Pico) |
| 2 | Pulses | Measures how long the carrier was reduced |
| 3 | Symbols | Sorts each pulse into a 0, a 1, or a marker |
| 4 | Frame sync | Finds the start of a minute and collects 60 symbols |
| 5 | Decode | Reads the minute, hour, day, and year out of the 60 symbols |
| 6 | Validate | Accepts or rejects the frame, since the signal carries no checksum |
| 7 | Clock | Shows the time, once it trusts it |

[`docs/design/architecture.md`](docs/design/architecture.md) has the diagrams.

## Try it without hardware

You need Windows 11 (64-bit) and:

| Tool | Version |
| --- | --- |
| [.NET SDK](https://dotnet.microsoft.com/download) | The one in [`global.json`](global.json), or a later patch of it |
| [Node.js](https://nodejs.org) | The one in [`ui/.nvmrc`](ui/.nvmrc) |

From the repository root:

```powershell
dotnet run --project host/src/WwvbDecoder.Host -c Release
```

The first start also builds the page, so it takes a minute. Then pick a source and press **Start**:

| Source | What it plays |
| --- | --- |
| **Synthetic** | A generated signal. Turn up the noise to see frames fail |
| **Replay** | A recording from [`captures/`](captures/README.md), at up to 60 times real speed. The overnight one is almost nine hours of clean signal |
| **Live** | A receiver on a serial port (see [Build the receiver](#build-the-receiver)) |

The clock locks after two good frames, two to three minutes at real speed.

| Key | Does |
| --- | --- |
| `1` to `7` | Opens that stage full size |
| `Esc` | Back to the overview |
| `T` | Switches between the dark and the light theme |
| `D` | Noise demo, on and off |
| `F11` | Full screen |
| `?` | All the keys |

Not on Windows? The page alone runs in any browser, on a recorded signal: `cd ui; npm install; npm run dev`, then open http://localhost:5173 and press **Start**.

## Build the receiver

### Parts

| Part | Qty | Notes |
| --- | --- | --- |
| Raspberry Pi Pico 2, with headers | 1 | The firmware is for the plain Pico 2 (RP2350), not the first Pico or the Pico 2 W |
| WWVB 60 kHz receiver module with a ferrite antenna | 1 | This project uses the WVB-0860N-03A, which is built on the CME6005 chip and runs on 1.1 to 3.3 V |
| Breadboard and jumper wires | 1 set | |
| Micro-USB data cable | 1 | A long one, or an extension, helps to get the antenna away from the PC |

The receiver module may need pins soldered to it.

### Wiring

| Receiver pin | Pico 2 pin |
| --- | --- |
| VDD | 3V3 OUT (pin 36). **Never 5 V** |
| GND | GND (pin 38) |
| P | GND, which switches the receiver on |
| T | GP2 (pin 4) |

### Flash the Pico

1. Install [Rust](https://rustup.rs) and [picotool](https://github.com/raspberrypi/pico-sdk-tools/releases) 2.0 or later (`picotool-…-x64-win.zip`), and put picotool on your PATH.
2. Hold **BOOTSEL** on the Pico while you plug it in.
3. Build and flash:

   ```powershell
   cd firmware
   cargo run --release -p wwvb-edge-logger
   ```

### Receive

1. Put the antenna near a window, a meter or two from the PC, chargers, and LED lights.
2. Turn it so that the side of the rod, not its end, faces Fort Collins, Colorado, where the station is.
3. Start the app, pick **Live** and the Pico's port, and press **Start**.

Reception is best at night. A good signal gives one pulse a second, 0.2, 0.5, or 0.8 s wide.

| Problem | Try |
| --- | --- |
| No port is listed | Use a USB cable that carries data, and plug the Pico in again |
| Pulses of every width, and no frame sync | Move the antenna away from electronics, turn it, or wait for night |
| No pulses at all | Check the wiring, P to GND above all, and the station's [outage page](https://www.nist.gov/pml/time-and-frequency-division/time-distribution/radio-station-wwvb/wwvb-station-outages) |
| The app says the level looks inverted | Change the reduced-carrier level in the signal settings |

[`firmware/README.md`](firmware/README.md) has the details, and [`captures/README.md`](captures/README.md) shows how to make a recording.

### Optional: a transmitter for the bench

Where the station cannot be received, a second Pico 2 can send the time code to the receiver from 20 to 30 cm away. It takes a 1 kΩ resistor and about 2.5 m of thin insulated wire, wound into a coil. See [Transmitter](firmware/README.md#transmitter).

## Learn more

About the signal:

- [Radio Station WWVB](https://www.nist.gov/pml/time-and-frequency-division/time-distribution/radio-station-wwvb), NIST's home page for the station, and its [history](https://www.nist.gov/pml/time-and-frequency-division/time-distribution/radio-station-wwvb/history-wwvb)
- [WWVB Time Code Format](https://www.nist.gov/pml/time-and-frequency-division/time-distribution/radio-station-wwvb/wwvb-time-code-format), what each of the 60 seconds carries
- [NIST Special Publication 250-67](https://tf.nist.gov/general/pdf/1969.pdf) (PDF), how NIST's time stations work
- [Enhanced WWVB Broadcast Format](https://www.nist.gov/system/files/documents/2017/05/09/NIST-Enhanced-WWVB-Broadcast-Format-1_01-2013-11-06.pdf) (PDF), the newer phase-modulated code, which this project does not decode
- [WWVB on Wikipedia](https://en.wikipedia.org/wiki/WWVB), the time code in one table

About the decoding:

- [The WWVB time code](docs/design/pipeline-contracts.md#the-wwvb-time-code), as this project reads it
- [Validation without a checksum](docs/design/adr/0006-validation-without-checksum.md), how the decoder tells a good frame from a bad one
- [Pipes and Filters](docs/pipes-and-filters.md), the design pattern behind the stages

About the parts:

- [CME6005 datasheet](https://static.datasheets.com/doc/3740066-c-max-cme6005-tcqh-ds.pdf) (PDF), the receiver chip
- [Pico 2 documentation](https://www.raspberrypi.com/documentation/microcontrollers/pico-series.html) and [Embassy](https://embassy.dev), the Rust framework the firmware is written with

## Repository layout

```text
wwvb-decoder/
├── firmware/   Rust + Embassy for the Pico 2: the edge logger and the bench transmitter
├── host/       C# / .NET: the decoder pipeline, the Windows app, and command-line tools
├── ui/         React + TypeScript: the page the app shows
├── captures/   Recordings of the signal, for replay and tests
└── docs/       Design documents
```

To work on the code, start with [`docs/development.md`](docs/development.md).

Questions and fixes are welcome; see [`CONTRIBUTING.md`](CONTRIBUTING.md).

## License

[MIT](LICENSE)
