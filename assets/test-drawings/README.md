# Golden Test Drawings

Civil 3D 2026 DWG golden files (create on a Civil 3D workstation):

| File | Purpose |
|------|---------|
| PNC_TEST_01.dwg | Simple geometry (lines, polyline, circle, arc) |
| PNC_TEST_02.dwg | 11×17 sheet layout |
| PNC_TEST_03.dwg | Alignment / profile |
| PNC_TEST_04.dwg | Surface |
| PNC_TEST_05.dwg | Pipe network |
| PNC_TEST_06.dwg | Large construction plan |
| PNC_TEST_07.dwg | Text / font stress test |

Each DWG should be paired with an expected CAMM-GL III result under `expected/`.

Sample HP-GL fixtures for automated CI (no Civil 3D required) live alongside this folder as `.plt` files.
