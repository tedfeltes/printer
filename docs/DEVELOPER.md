# Developer Documentation

## Build

```bash
dotnet build PNC1050Driver.sln -c Release
dotnet test  PNC1050Driver.sln -c Release
```

## Solution layout

See `docs/ARCHITECTURE.md`. Entry points:

- `PNC1050.Spooler` — watch/plot CLI
- `PNC1050.ConfigUtility`
- `PNC1050.CalibrationUtility`
- `PNC1050.DiagnosticsUtility`

## Rules (from product spec)

1. Do not invent CAMM-GL commands — cite the PNC-1050 manual.
2. Do not assume USB-TTL equals RS-232C.
3. Do not rasterize engineering drawings.
4. Do not hard-code calibration or COM ports.
5. Keep geometry independent of machine protocol (`IPlotterMachine`).
6. Every transform must be independently unit-tested.

## CI without hardware

Use `NullSerialTransport` and `--dry-run`. HP-GL fixtures live in `assets/test-drawings/*.plt`.
