# MonoGame UI Performance Comparison

**Measurement date:** 2026-12-27

## Scope

This archive contains comparative UI performance measurements for Sasogine, Gum and Myra.

- Runtime modes: JIT and Native AOT
- Scenarios: Static, Layout and Dynamic
- Button counts: 100, 1000 and 5000
- Sasogine rendering paths: FrameBatch and SpriteBatch
- Metrics: frame time, UI time, mutation time, allocations and draw calls
- Aggregation: median of recorded measurement rounds

## Results

The tables report measured values, not theoretical performance limits.
Lower values are preferable for the reported metrics.

### JIT - Static

| Library | Buttons | Rounds | Frame (ms) | UI (ms) | Mutation (ms) | Allocated (B/frame) | Mutation (B/frame) | Draw calls |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Sasogine FrameBatch | 100 | 8 | 1.094 | 0.537 | 0.000 | 0.0 | 0.0 | 1.0 |
| Sasogine SpriteBatch | 100 | 8 | 2.560 | 2.005 | 0.000 | 0.0 | 0.0 | 200.0 |
| Gum | 100 | 8 | 2.982 | 2.432 | 0.000 | 0.0 | 0.0 | 200.0 |
| Myra | 100 | 8 | 1.972 | 1.442 | 0.000 | 0.0 | 0.0 | 200.0 |
| Sasogine FrameBatch | 1000 | 8 | 3.210 | 2.827 | 0.000 | 0.0 | 0.0 | 1.0 |
| Sasogine SpriteBatch | 1000 | 8 | 11.758 | 11.387 | 0.000 | 0.0 | 0.0 | 2000.0 |
| Gum | 1000 | 8 | 14.741 | 14.400 | 0.000 | 0.0 | 0.0 | 2002.0 |
| Myra | 1000 | 8 | 10.479 | 10.107 | 0.000 | 0.0 | 0.0 | 2000.0 |
| Sasogine FrameBatch | 5000 | 8 | 13.478 | 12.752 | 0.000 | 0.0 | 0.0 | 4.0 |
| Sasogine SpriteBatch | 5000 | 8 | 53.586 | 53.198 | 0.000 | 0.0 | 0.0 | 10000.0 |
| Gum | 5000 | 8 | 63.853 | 63.471 | 0.000 | 0.0 | 0.0 | 10004.0 |
| Myra | 5000 | 8 | 46.224 | 45.832 | 0.000 | 0.0 | 0.0 | 10000.0 |

![Benchmark chart](JIT/Static/Ergebnis.png)

[Extended measurements](JIT/Static/extended.csv) | [Raw measurements](JIT/Static/raw.csv) | [Original report](JIT/Static/Vergleich.md)

### JIT - Layout

| Library | Buttons | Rounds | Frame (ms) | UI (ms) | Mutation (ms) | Allocated (B/frame) | Mutation (B/frame) | Draw calls |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Sasogine FrameBatch | 100 | 8 | 1.080 | 0.643 | 0.024 | 0.0 | 0.0 | 1.0 |
| Sasogine SpriteBatch | 100 | 8 | 2.413 | 1.946 | 0.023 | 0.0 | 0.0 | 200.0 |
| Gum | 100 | 8 | 5.943 | 5.527 | 3.766 | 0.0 | 0.0 | 200.0 |
| Myra | 100 | 8 | 2.352 | 1.874 | 0.023 | 29680.0 | 0.0 | 200.0 |
| Sasogine FrameBatch | 1000 | 8 | 4.529 | 4.131 | 0.163 | 0.0 | 0.0 | 1.0 |
| Sasogine SpriteBatch | 1000 | 8 | 14.397 | 14.011 | 0.165 | 0.0 | 0.0 | 2000.0 |
| Gum | 1000 | 8 | 119.722 | 119.355 | 106.050 | 0.0 | 0.0 | 2002.0 |
| Myra | 1000 | 8 | 14.366 | 13.979 | 0.307 | 271960.0 | 0.0 | 2000.0 |
| Sasogine FrameBatch | 5000 | 8 | 19.196 | 18.797 | 0.905 | 0.0 | 0.0 | 4.0 |
| Sasogine SpriteBatch | 5000 | 8 | 61.312 | 60.890 | 0.789 | 0.0 | 0.0 | 10000.0 |
| Gum | 5000 | 8 | 1429.246 | 1428.573 | 1363.208 | 0.0 | 0.0 | 10004.0 |
| Myra | 5000 | 8 | 67.949 | 67.514 | 1.573 | 1335760.0 | 0.0 | 10000.0 |

![Benchmark chart](JIT/Layout/Ergebnis.png)

[Extended measurements](JIT/Layout/extended.csv) | [Raw measurements](JIT/Layout/raw.csv) | [Original report](JIT/Layout/Vergleich.md)

### JIT - Dynamic

| Library | Buttons | Rounds | Frame (ms) | UI (ms) | Mutation (ms) | Allocated (B/frame) | Mutation (B/frame) | Draw calls |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Sasogine FrameBatch | 100 | 8 | 1.123 | 0.675 | 0.028 | 0.0 | 0.0 | 1.0 |
| Sasogine SpriteBatch | 100 | 8 | 2.454 | 1.942 | 0.028 | 0.0 | 0.0 | 200.0 |
| Gum | 100 | 8 | 2.627 | 2.142 | 0.228 | 0.0 | 0.0 | 200.0 |
| Myra | 100 | 8 | 2.346 | 1.899 | 0.053 | 64880.0 | 0.0 | 200.0 |
| Sasogine FrameBatch | 1000 | 8 | 4.745 | 4.366 | 0.198 | 0.0 | 0.0 | 1.0 |
| Sasogine SpriteBatch | 1000 | 8 | 12.266 | 11.928 | 0.246 | 0.0 | 0.0 | 2000.0 |
| Gum | 1000 | 8 | 15.190 | 14.857 | 1.567 | 0.0 | 0.0 | 2002.0 |
| Myra | 1000 | 8 | 13.428 | 13.114 | 0.419 | 623960.0 | 0.0 | 2000.0 |
| Sasogine FrameBatch | 5000 | 8 | 21.582 | 21.266 | 1.514 | 0.0 | 0.0 | 4.5 |
| Sasogine SpriteBatch | 5000 | 8 | 59.219 | 58.831 | 1.278 | 0.0 | 0.0 | 10000.0 |
| Gum | 5000 | 8 | 68.736 | 68.375 | 9.505 | 240000.0 | 240000.0 | 10004.0 |
| Myra | 5000 | 8 | 70.994 | 70.642 | 2.085 | 3095760.0 | 0.0 | 10000.0 |

![Benchmark chart](JIT/Dynamic/Ergebnis.png)

[Extended measurements](JIT/Dynamic/extended.csv) | [Raw measurements](JIT/Dynamic/raw.csv) | [Original report](JIT/Dynamic/Vergleich.md)

### AOT - Static

| Library | Buttons | Rounds | Frame (ms) | UI (ms) | Mutation (ms) | Allocated (B/frame) | Mutation (B/frame) | Draw calls |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Sasogine FrameBatch | 100 | 8 | 1.276 | 0.700 | 0.000 | 64.0 | 0.0 | 1.0 |
| Sasogine SpriteBatch | 100 | 8 | 2.478 | 1.980 | 0.000 | 0.0 | 0.0 | 200.0 |
| Gum | 100 | 8 | 2.977 | 2.488 | 0.000 | 0.0 | 0.0 | 200.0 |
| Myra | 100 | 8 | 2.275 | 1.733 | 0.000 | 4440.0 | 0.0 | 200.0 |
| Sasogine FrameBatch | 1000 | 8 | 4.548 | 4.194 | 0.000 | 64.0 | 0.0 | 1.0 |
| Sasogine SpriteBatch | 1000 | 8 | 14.690 | 14.310 | 0.000 | 0.0 | 0.0 | 2000.0 |
| Gum | 1000 | 8 | 19.172 | 18.804 | 0.000 | 0.0 | 0.0 | 2002.0 |
| Myra | 1000 | 8 | 11.146 | 10.804 | 0.000 | 41040.0 | 0.0 | 2000.0 |
| Sasogine FrameBatch | 5000 | 8 | 17.929 | 17.555 | 0.000 | 256.0 | 0.0 | 4.0 |
| Sasogine SpriteBatch | 5000 | 8 | 62.566 | 61.651 | 0.000 | 0.0 | 0.0 | 10000.0 |
| Gum | 5000 | 8 | 69.880 | 69.526 | 0.000 | 0.0 | 0.0 | 10004.0 |
| Myra | 5000 | 8 | 51.493 | 50.924 | 0.000 | 202040.0 | 0.0 | 10000.0 |

![Benchmark chart](AOT/Static/Ergebnis.png)

[Extended measurements](AOT/Static/extended.csv) | [Raw measurements](AOT/Static/raw.csv) | [Original report](AOT/Static/Vergleich.md)

### AOT - Layout

| Library | Buttons | Rounds | Frame (ms) | UI (ms) | Mutation (ms) | Allocated (B/frame) | Mutation (B/frame) | Draw calls |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Sasogine FrameBatch | 100 | 8 | 1.021 | 0.657 | 0.021 | 64.0 | 0.0 | 1.0 |
| Sasogine SpriteBatch | 100 | 8 | 2.046 | 1.692 | 0.019 | 0.0 | 0.0 | 200.0 |
| Gum | 100 | 8 | 5.707 | 5.347 | 3.600 | 0.0 | 0.0 | 200.0 |
| Myra | 100 | 8 | 2.076 | 1.698 | 0.019 | 38520.0 | 0.0 | 200.0 |
| Sasogine FrameBatch | 1000 | 8 | 5.452 | 5.085 | 0.164 | 64.0 | 0.0 | 1.0 |
| Sasogine SpriteBatch | 1000 | 8 | 14.335 | 13.940 | 0.175 | 0.0 | 0.0 | 2000.0 |
| Gum | 1000 | 8 | 137.260 | 136.895 | 120.671 | 0.0 | 0.0 | 2002.0 |
| Myra | 1000 | 8 | 14.622 | 14.289 | 0.304 | 354000.0 | 0.0 | 2000.0 |
| Sasogine FrameBatch | 5000 | 8 | 25.132 | 24.758 | 0.977 | 256.0 | 0.0 | 4.0 |
| Sasogine SpriteBatch | 5000 | 8 | 61.351 | 60.981 | 0.781 | 0.0 | 0.0 | 10000.0 |
| Gum | 5000 | 8 | 1375.814 | 1375.160 | 1309.813 | 0.0 | 0.0 | 10004.0 |
| Myra | 5000 | 8 | 69.525 | 69.122 | 1.454 | 1739800.0 | 0.0 | 10000.0 |

![Benchmark chart](AOT/Layout/Ergebnis.png)

[Extended measurements](AOT/Layout/extended.csv) | [Raw measurements](AOT/Layout/raw.csv) | [Original report](AOT/Layout/Vergleich.md)

### AOT - Dynamic

| Library | Buttons | Rounds | Frame (ms) | UI (ms) | Mutation (ms) | Allocated (B/frame) | Mutation (B/frame) | Draw calls |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Sasogine FrameBatch | 100 | 8 | 1.346 | 0.875 | 0.029 | 64.0 | 0.0 | 1.0 |
| Sasogine SpriteBatch | 100 | 8 | 2.549 | 2.029 | 0.026 | 0.0 | 0.0 | 200.0 |
| Gum | 100 | 8 | 3.052 | 2.585 | 0.322 | 0.0 | 0.0 | 200.0 |
| Myra | 100 | 8 | 2.823 | 2.323 | 0.061 | 73720.0 | 0.0 | 200.0 |
| Sasogine FrameBatch | 1000 | 8 | 5.622 | 5.281 | 0.208 | 64.0 | 0.0 | 1.0 |
| Sasogine SpriteBatch | 1000 | 8 | 15.444 | 15.058 | 0.278 | 0.0 | 0.0 | 2000.0 |
| Gum | 1000 | 8 | 19.945 | 19.566 | 2.502 | 0.0 | 0.0 | 2002.0 |
| Myra | 1000 | 8 | 17.620 | 16.710 | 0.519 | 706000.0 | 0.0 | 2000.0 |
| Sasogine FrameBatch | 5000 | 8 | 26.877 | 26.557 | 1.516 | 288.0 | 0.0 | 4.5 |
| Sasogine SpriteBatch | 5000 | 8 | 71.662 | 71.203 | 1.316 | 0.0 | 0.0 | 10000.0 |
| Gum | 5000 | 8 | 79.993 | 79.632 | 13.467 | 240000.0 | 240000.0 | 10004.0 |
| Myra | 5000 | 8 | 83.102 | 82.741 | 2.459 | 3499800.0 | 0.0 | 10000.0 |

![Benchmark chart](AOT/Dynamic/Ergebnis.png)

[Extended measurements](AOT/Dynamic/extended.csv) | [Raw measurements](AOT/Dynamic/raw.csv) | [Original report](AOT/Dynamic/Vergleich.md)

## Interpretation and limitations

- Results are specific to the measured benchmark configuration.
- Frame rendering and property mutation performance must be evaluated separately.
- Zero measured allocation does not imply zero allocation in every application scenario.
- The benchmark implementation was under active development at the time of measurement.
- Exact source revision, hardware and dependency versions require separate verification.
- These measurements do not establish a universal ranking of UI libraries.

## Data integrity

Original CSV files, reports and charts are preserved without modification.
The consolidated median.csv and the tables above are derived from extended.csv.
