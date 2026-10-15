# M6a capture bdf505d1 analysis — 2026-10-15

Original evidence is retained unchanged at `Logs/M6a-create-investigation-20261015/capture-fail-bdf505d1/original.zip`; extraction is beside it. This run is **not** a valid packet trace and is **not** a normal game shutdown.

## Packet capture

- Capture window: 2026-10-14 20:36:58.773Z through 20:40:01.587Z.
- PktMon status confirms packet capture plus counters, the owned UDP filter, Realtek Wi-Fi adapter monitoring, the expected ETL path and zero lost events.
- Counters contain 239 Rx packets / 64,946 bytes and 432 Tx packets / 168,629 bytes. Traffic crossed the selected adapter/filter.
- `relay.etl` is only 10,130 bytes. `relay.txt` contains three ETW/session metadata records and no packet records. `relay.pcapng` is 156 bytes and contains only section/interface/statistics blocks: zero packet blocks.
- Therefore zero pcap packets means raw packet events were not written to ETL. It does not mean the laptop or game sent no UDP. The evidence does not identify a single PktMon/driver cause. The old invocation explicitly used `--comp nics --flags 0x12`; both are accepted by installed help and 0x12 is documented as raw+summary, so merely blaming the flag would be unsupported.

The helper now performs a short raw-packet self-test before launching the game. It uses a generic UDP filter, all PktMon components, installed default capture flags, and one known marker to documentation address `192.0.2.1:9`. It converts and counts the self-test pcap immediately. Zero raw blocks aborts before game launch and retains the complete diagnostic folder. The marker is only a PktMon capability check, never Relay evidence. After a successful self-test the script removes only its verified sole self-test filter, installs the requested capture filter and starts the game capture with the proven settings.

The no-filter guard accepts only the complete responses `No filters[.]` or `Packet Filters: None`. Any mixed/unknown output remains blocked. Capture/filter ownership checks remain in place; the script never stops a capture whose status no longer names its unique ETL and never clears filters unless the complete listing exactly matches its owned snapshot.

## Game timeline and Cancel

The run contains three successful Creates before the final stuck Create:

| Create metrics attempt | Start UTC | Snapshot ready | Result |
|---|---:|---:|---|
| 1 | 20:37:43.612 | +18.691s | success |
| 3 | 20:38:07.066 | +10.244s | success |
| 5 | 20:38:20.913 | +8.060s | success |
| 7 | 20:38:36.261 | absent | stuck before DA/transport configuration |

Attempt 7 created the Lobby and DA request successfully, rejoined membership, then continuously polled Lobby metadata with `relayCodePresent=False`. The last recorded poll is number 112, ending at 20:43:16.121Z. No Relay join, SDK configuration, transport start, NGO connection, SDK timeout, operation-failed marker or cleanup completion is present for this attempt.

Cancel is logged at 20:43:04.788Z, +268.527s. `CancelUiConnectAsync` sets the cancellation/generation guards and retires its handler, then awaits the original `_uiConnectTask`. The installed public MPS Create API exposes no cancellation token for this operation, so the original SDK polling continues until it returns or reaches its own 315-second polling budget; only then can the game dispose a late handle and finish navigation. The final game log event is about +289.34s, roughly 26 seconds before that nominal budget. Thus Cancel was accepted but cleanup had not begun/completed before forced termination. There is no evidence of an NGO/transport cleanup deadlock: transport was never started for attempt 7.

The PktMon capture had already stopped at 20:40:01.587Z, roughly 183 seconds before Cancel. Even if packets had been recorded, this capture would not cover the Cancel or Task Manager termination.

## Locked game.log handling

At capture timeout the game was still running and owned `game.log`. The old script converted ETL/pcap first, then enumerated the live file with `File.ReadLines`; a sharing violation could abort endpoint extraction and suppress its final JSON/status output. The revised helper opens the log read-only with `FileShare.ReadWrite | FileShare.Delete`, retries for a bounded configurable period, and writes `game-log-read-status.json`. If sharing is still denied, it retains ETL/pcap/log, reports endpoint extraction pending and exits post-processing without treating the capture as valid. It never kills the game. It explicitly records when the game remained running at capture end.

## Verification limits

Mocked PowerShell tests cover: both no-filter formats, active/unknown PktMon refusal, pre-existing filters, zero raw self-test abort before game launch, capture identity replacement without stopping/removing it, explicit endpoint mismatch, and a locked game log retained as pending. These are script tests, not a live PktMon or laptop GUI capture. The current agent session cannot run elevated PktMon, so the new self-test still needs one Administrator run on the laptop. Gameplay, 60 FPS, recovery 15 seconds and countdown 3 seconds are unchanged; no game rebuild was needed.
