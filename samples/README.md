# Samples

Small demo files used by the smoke tests and the CLI examples in the
top-level `README.md`.

| File | Purpose |
|------|---------|
| `points.csv`     | 10-point stakeout list with N/E/Z, station, offset, cut/fill and description. Feeds the `report` and `tag` subcommands. |
| `points.xml`     | Same class of data as LandXML 1.2 `<CgPoints>`. Feeds the LandXML branch of `pyfieldprint.stakeout`. |
| `alignment.dxf`  | Toy alignment (centreline + edge-of-pavement + a building footprint + a curve + two station labels). Feeds the `plot` subcommand. |
