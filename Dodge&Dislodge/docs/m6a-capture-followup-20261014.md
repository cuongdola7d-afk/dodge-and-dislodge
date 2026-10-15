# M6a laptop capture follow-up -14 October2026

Latest status update,14 October2026: user subsequently reports normal Editor+laptop GUI Create/Join/Leave after switching both sides between Wi-Fi and phone hotspot. User suspects previous room-not-found errors were wrong-code entry. This is manual user-reported success; exact old transport root causes are not proven or rewritten. FAIL logs and captures below remain historical evidence. See docs/m6a-testing.md, Latest user manual GUI confirmation. No new capture/retest is required solely to confirm the already reported successful operations; diagnostic steps below remain available if the failure recurs.

User made two recordings, supplied G:/m6a-wifi-rejoin-20261014-104046.zip, G:/Player4.log and F:/Editor2.log. Originals were not changed. ZIP copied exactly, logs retained as redacted FAIL evidence and source byte sizes/SHA256 recorded in Logs/M6a-laptop-captures-20261014/evidence.json. Paired-timeline.json retains attempt/UTC/source line mappings. Current Editor episode starts at line33910, process1909bc41; older episodes are excluded. Laptop process8b843a28/buildGUID9a2b1885d54d42fc802f294271905d1a confirms the diagnostic build.

## Recording coverage (VN local UTC+7)

| Recording | UTC / local | Actual usable evidence |
| --- | --- | --- |
| 104046 | 10:40:46.711-10:42:18.409 /17:40:46-17:42:18 | All counters zero, no packet blocks. Ends BEFORE Editor Create at10:42:24.901 and laptop initial Join at10:43:17.030. It does not cover any driver startup. |
| 104658 | 10:46:58.905-10:48:30.816 /17:46:58-17:48:30 | Starts while laptop is already connected from attempt4; covers intentional Leave at10:47:05.977 and fourteen Join-by-code failures (attempts5-18 within this window). No new DA configuration/driver startup in this window. Realtek NIC counters RX88/TX76, but ETL has only metadata and pcapng has0 packets. |

Both relay.pcapng are156 bytes: Section Header100, Interface Description20, Interface Statistics36. No Enhanced/Simple/obsolete Packet Blocks. relay.txt only contains three system trace metadata entries. No events-lost reported. These are not usable packet timelines; zero exported packets does not demonstrate UDP silence/loss or a BIND rejection. The second recording does establish matching traffic was counted. Missing packet event logging/export needs start/status/flags/version evidence; these were not saved by the previous helper. No cause for that omission is claimed.

## Player4 / Editor2 timeline -distinct outcomes

| UTC (VN local) | Attempt / event | Proven result |
| --- | --- | --- |
| 10:43:17.030 (17:43:17) | Join1 begins | Before any successful Join/Leave in this Player log. Thus the failure does not require a previous local Leave. |
| 10:43:26.853-28.906 | Driver1, UDP51117/tagF767B52C | Generic Failed to connect; disconnect2.053s after driver starts, RX4/TX8, **Relay Established** at disconnect. NO transport Connect/NGO. Both captures miss this. |
| 10:43:38.147-40.529 | Retry2, UDP64137/tagC72885C8 | Relay Established -> transport Connect -> NGO client2. Editor observes client2 at10:43:40.108. Code9B8DGT, roommx2S3Fkr7Ce7Rvbqqzxj8c. Initial Join GUI succeeded on retry. |
| 10:44:59.691-10:45:00.372 | Guest Leave | Three-pass flush runs, handleDisconnected/memberfalse/networkStopped/originalUTP restored/no native driver. |
| 10:45:15.197-17.216 | Rejoin3, UDP54018/tag3B606CCD | Generic Failed to connect,2.019s after startup, RX3/TX8, Relay **NotEstablished** at disconnect. No transport Connect/NGO. Both captures miss this too. |
| 10:45:23.167-24.680 | Retry4, UDP54019/tag04C8C539 | Relay Established -> transport Connect -> NGO client3; same room/code. Editor observes client3 at10:45:24.241. Rejoin did succeed on retry. |
| 10:47:05.977-06.536 | Guest Leave during second capture | Flush/cleanup completes again; lobbyHostfalse. |
| 10:47:16.624-10:48:50.068 | Attempts5-20 | **Sixteen SessionNotFound: lobby not found**, from Lobby Join-by-code HTTP, before any SDK DA configuration/driver start. No Relay/NGO handshake to inspect here. Last two attempts occur after capture2 stopped. |

There are2 NetworkManagerStartFailed errors,0 explicit BIND no-response,0 capacity rejection,0 SessionConflict,0 send-queue-full and0 recovery attempts in Player4. Do not import previous BIND/hotspot failures. Editor remains NGO-connected as creator throughout the current episode and sees clients2/3; its later focus trace alone does not prove the backend lobby still exists. There is one receive-queue-full warning at the end of Editor2, without an adjacent UTC event: it is retained but not treated as proof of either earlier Join failure or grounds to increase a queue.

## Installed API audit / what is still unknown

UTP RelayLayer.cs:217-220 only sets Relay Established when it processes BindReceived. Attempt1 therefore passed binding by disconnect time; it is more specific than saying all failures are BIND failures. SimpleConnectionLayer.cs:348-382 checks connection attempt budget while awaiting the underlying connection and the connection accept, including the stage before it can send an upper-layer ConnectionRequest. Current limit1000ms*2 can expire before the entire secure Relay/DA connection path completes. This is a plausible timing mechanism; exact disconnect reason and DTLS/Accepted/OUDP packets are not in these logs. No limits were changed and no root-cause fix is claimed. Attempt3 remains earlier in the path.

The laptop is focused and runInBackgroundTrue during startup. Max sampled frame gap is333.7ms on fail1,29.7ms on fail3,38ms/37.3ms on successes2/4. Failure also occurs with normal small gaps; focus/frame starvation as sole cause is not established. All four use distinct allocation tags and local UDP ports. No stale driver/configuration/callback evidence is demonstrated.

User remembers entering the same9B8DGT after the second Leave. Frontend currently clears the input after Leave, so the code must be entered again; it logs only successful codes, not the submitted code of failed requests. SDK Join-by-code is rejected before networking, while Editor's local NGO is still connected. Unknown whether exact request code differed, service room/code state changed or another backend/session lifecycle issue occurred. Do not conclude a typo or lobby deletion solely from this. Guest Leave code invokes Leave, not Delete; both guest cleanup snapshots show Disconnected, not Deleted. MPS owns heartbeat (installed LobbySettings10s), and current Editor log has no heartbeat failure or explicit room-delete evidence. [Unity heartbeat documentation](https://docs.unity.com/lobby/heartbeat-a-lobby) describes automatic MPS keepalive; a live NGO transport alone is not a lobby existence check.

## Helper correction and checks

Capture-M6aRelayTrace.ps1 in scripts AND shipped Builds/M6aWindows now saves preflight/start/help/version/status/filter output, explicitly enables packet+summary flags0x12 and inspects exported pcapng block headers. It writes capture-validation.json and a clear NO PACKETS RECORDED warning for metadata-only exports. This improves diagnostic verification; it does not claim the reason Windows produced metadata-only ETLs has been fixed. [Microsoft packet capture flags](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/pktmon-start) and installed help identify raw-packet bit0x10.128-byte truncation,16MiB circular bound, existing capture/filter guards remain. The helper never stops a pre-existing capture. Unity runtime and build executable were not changed; only the standalone helper was re-delivered.

Logs/M6a-laptop-captures-20261014/capture-helper-regression.txt: syntax/hash parity, seven idle/active/unknown/conflicting cases, both supplied0-packet files, synthetic1-block fixture, malformed-block rejection and preflight mutation guards PASS. Synthetic block test is not network evidence. The agent process cannot access the native PktMon driver as Administrator; no actual capture/stop or new two-PC GUI test was performed.

## Next bounded laptop capture

1. Replace ONLY the helper with the newly shipped file; same diagnostic game build/profile. Keep original FAIL ZIP/logs.
2. Editor creates first and stays in Lobby. Wait until it shows its code and ready1/2; open Windows at PLAY. Start the helper only NOW (not90s before opening the games), in laptop Administrator PowerShell from the copied build folder:

   ```powershell
   .\Capture-M6aRelayTrace.ps1 -Label m6a-wifi-join-rejoin -Seconds 180 -RelayIp 35.247.136.235
   ```

3. Immediately Join with code copied from the CURRENT Editor lobby. If initial Join fails, press Retry while the same capture runs. If it succeeds, Leave and re-enter the current Editor code promptly; Retry once if needed. Keep Editor in the same room. Record UTC/local action times and the error text. Do not extend any game timeout or add a waiting workaround.
4. If SessionNotFound appears, take a simultaneous screenshot of Editor lobby CODE and Windows input/error before more attempts; a packet capture cannot investigate a Join that never starts UDP. This distinguishes the exact code/backend branch from transport failure without assuming user error.
5. At completion check packetBlocks in capture-validation.json. If0, keep start/status/help/version/filter/counters too; do not label it a usable DTLS/BIND trace. Send that folder and paired Player/Editor logs even if empty. UDP Established can still fail before DA/NGO; neither Lobby2/2 nor a successful Retry proves all immediate rejoins pass.

Still unresolved: exact cause of transport failures1/3 and the subsequent same-code SessionNotFound branch. Recovery15s/countdown3s, gameplay, package, Cloud/billing and Git unchanged.
