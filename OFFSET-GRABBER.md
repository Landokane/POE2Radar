# Landokane offset pullers

The v0.19.2 puller runs from `feature/offset-grabber-v0.19.2`. The script is also included in `main` for reference. The earlier `feature/offset-grabber-cli` branch retains the legacy puller and its documentation.

From an existing clone, select the v0.19.2 branch:

```powershell
git fetch origin
git switch feature/offset-grabber-v0.19.2
powershell.exe -NoProfile -File .\Invoke-Poe2OffsetGrabber.ps1 -SelfTest
```

The self-test runs offline. The puller's text and JSON reports label results as candidates for manual review. See [PATCH-CHECK.md](PATCH-CHECK.md) for the executable fingerprint check.
