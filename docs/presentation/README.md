# Presentation

Talk for the Dec 7–11, 2026 on-site, planned for Thursday, Dec 10.

## Outline

1. What WWVB is
2. History: how NIST's time stations came about
3. How it's used today
4. The signal: 60 kHz carrier, AM pulse widths, phase modulation
5. The time code frame
6. The project: hardware, firmware, host, UI
7. Live demo: from radio to decoded time
8. Parallels to HART
9. Lessons learned

`images/` holds figures and photos for the slides.

## The live demo

[`demo-runbook.md`](demo-runbook.md) is the checklist for item 7: what to bring, what to do in the room before the talk, the order of the demo with what the screen should show, the fallbacks, and what to do when something goes wrong.

## Addendum

[`addendum-pipes-and-filters.md`](addendum-pipes-and-filters.md) is a short paper on the pattern behind the decoder's stage chain, Pipes and Filters: how the decoder uses it, why it fits, where it stops fitting, and the common variants, from LINQ and ASP.NET Core middleware to Kafka and GNU Radio. It reads on its own and can be shown on screen at the end of the talk.
