# Troubleshooting

## PNC-1050 communication failed

```
The USB-to-RS-232 adapter on COMx is not responding.

Check:
1. USB connection
2. Serial cable (must be true RS-232C, not TTL)
3. PNC-1050 power
4. COM port selection
```

Also verify panel serial settings match the driver (default 9600 8-N-1 HARDWIRE).

## Plotter not listed in Civil 3D

- Confirm `PNC-1050.pc3` is in the Autodesk Plotters folder.
- Restart Civil 3D after install.
- Run installer repair to re-copy PC3/CTB.

## Nothing moves on the machine

- Spooler must be running (`PNC1050.Spooler --watch`).
- Confirm `.plt` files appear under `%ProgramData%\PNC1050\spool`.
- On the PNC-1050, select pen mode (1–8), not cutter, for paper plots.
- Ensure sheet guides are lowered (cutting mode) and origin is set.

## Wrong scale

- Run Calibration Utility with a 100 mm pattern.
- Confirm Civil 3D plot scale and paper size (especially 11×17).
- Confirm machine panel rotation RO-0 vs RO-90 matches expectations.

## Buffer / timeout errors

- Use **Hardware** flow control only (Roland RWD-029: Xon/Xoff is not supported for RS-232C CAMM-1).
- Reduce transmission chunk size in Advanced settings.
- Check for framing/parity mismatches (manual error 15).

## Wrong orientation / mirrored plot

- On the PNC-1050 panel, disable rotate and select **RO-0** (Roland RWD-029 README).
