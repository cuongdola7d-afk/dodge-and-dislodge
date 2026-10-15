# Fresh connection attempts A/B — 2026-10-15

## Confirmed configuration leak

M0cProjectTools.Prepare sets ConnectTimeoutMS1000 / MaxConnectAttempts2 / DisconnectTimeoutMS4000 on **both** UnityTransport and the installed DA transport, saves scene, and later prototype scenes inherit it. M6aFrontend.unity serializes1000/2 on both components. Fresh ConnectAsync passed configureRecoveryTransport=false, so it inherited this recovery-preparation configuration. Recovery has its own scope applying1000/2/4000. Installed MPS uses the pre-existing DA component; it does not replace its connection limits. UTP SimpleConnectionLayer caches these settings at driver initialization and emits MaxConnectionAttempts once the retry counter is exhausted. Changing a component after driver creation is insufficient.

The new scope applies an explicit fresh policy before Inner.StartAsync creates the driver, and restores original component settings on retirement after stop. Fresh A/B uses `-dd-fresh-connect-attempts 2` (A/default) or `4` (B); all other timeout values remain1000/4000. Unknown values use2. Recovery ignores this argument and remains2,15s original deadline/3s countdown. No scene/package/Cloud edit. Default remains2 pending laptop comparison; no blanket reliability claim.

## Design

Same executable, Wi-Fi FPT, no VPN/WARP, same resolution60FPS, same profiles, same region. Alternate A,B,B,A runs to reduce time-of-day/provisioning bias. In each run do two Creates (first and after Leave), and two fresh Joins to an Editor room (leave/rejoin). Wait for complete cleanup before next operation. Record all attempts including failures, no cherry-picked retries. A slow315s provisioning failure is reported separately and not counted as a transport-started failure. Stop after bounded attempts; do not automate infinite retries.

Record process/attempt, create or join, first/repeat/after-Cancel, policy marker, actual driver connectMS/attempts, metadata wait, time from handler-start-invoked to first native Disconnect or NGO-connected, Disconnect reason, snapshot ready, cleanup complete. Compare successful NGO+snapshot / all attempts that actually started transport, separately by Create/Join. Report provisioning failures/cancellations separately. A higher success rate with4 shows robustness to longer setup, **not** the underlying network/service cause.

Same-PC scripted checks use two Windows peers, two rooms with creator role reversal, one immediate rejoin per room, and one deliberate loopback startup failure followed by Retry. The injected failure must remain separately labelled and excluded from natural success rates. Additional Cancel/cleanup probe uses B and confirms late completion/cleanup failure guards. This is not laptop GUI/two-machine evidence.

## Laptop commands (PowerShell from copied full M6aWindows folder)

Run each line separately; close the previous game normally before the next run. Each log uses a unique timestamp. Use the same Authentication profile for sequential comparisons, different from Editor's.

```powershell
& .\DodgeDislodge.exe -dd-profile m0a_windows -dd-name PlayerB -dd-fresh-connect-attempts 2 -logFile "$env:USERPROFILE\Desktop\M6a-A2-$(Get-Date -Format yyyyMMdd-HHmmss).log"
```

```powershell
& .\DodgeDislodge.exe -dd-profile m0a_windows -dd-name PlayerB -dd-fresh-connect-attempts 4 -logFile "$env:USERPROFILE\Desktop\M6a-B4-$(Get-Date -Format yyyyMMdd-HHmmss).log"
```

For B, also Cancel once while Connecting (after metadata), wait for real cleanup, then Create/Join again. If Create is still polling code, label that Cancel separately. Verify both Ready, gameplay, TEST recovery both directions with deadline15s/countdown3s; actual network loss remains a separate GUI test. Keep all FAIL logs and action times. No UDP capture is requested for the Lobby publication wait.


## Executed results, 15 October 2026

Unity 6000.6.5f1 Windows Development build; two headless Windows processes on the development PC, real Cloud, scripted frontend. Not physical GUI, laptop/FPT or two-machine evidence. Same profiles/region across sequential A/B runs; small sample, not a statistical reliability conclusion.

| Setting | Natural Create with transport started | Natural Join with transport started | Start-to-connected durations (seconds) |
|---|---|---|---|
| A: 1000ms / 2 | 2/2 | 4/4 | Create 1.541, 1.429; Join 4.263, 1.514, 1.558, 1.481 |
| B: 1000ms / 4 | 2/2 | 4/4 | Create 1.558, 1.479; Join 1.546, 1.481, 1.569, 1.479 |

Times use handler-start-invoked to NGO-connected (not just native retry duration). No natural MaxConnectionAttempts reproduced in this sample. Separate injected endpoint failure emitted MaxConnectionAttempts at 2.029s (A) and 4.061s (B); explicit Retry then succeeded. Actual driver settings were logged. A prior A run failed after139 code-absent Lobby polls/315.3s before transport; excluded from transport denominator, retained as FAIL publication evidence. Total Create-to-ready times varied independently: A24.743/7.039s, B8.698/6.754s. Raw records: Logs/M6a-fresh-ab-results/transport-attempts.csv; logs M6a-AB-2-20261015-135839 (FAIL), M6a-AB-4-20261015-140424, M6a-AB-2-20261015-140547.

Final build extended-startup Cancel probe: Logs/M6a-B4-cancel-final. Real Cloud first Create, after Leave, and after Cancel succeeded with snapshot ready. Controlled loopback endpoint kept B startup pending past2.5s; Cancel acknowledged1ms, no new operation allowed while draining, stopped NGO + service membership0. A separate injected cleanup failure stayed locked, explicit Retry cleanup succeeded. No late callback revived the room. This is scripted/fixture coverage, not natural packet-loss GUI evidence.

Compile, asset validation and M0a-through-M4c offline regression PASS; scoped transport regression verifies fresh selection, recovery2 despite argument4, restoration and stale scope guard. Logs/M6a-ab-offline-final.log and M6a-relay-ab-build-final.log. Earlier compile FAIL (local variable naming collision) retained as M6a-ab-offline.log; corrected before final checks. Build source parity and full delivered build hashes verified; receipt Logs/M6a-fresh-ab-results/build-receipt.json. No PackageCache modifications delivered. Final build includes the opt-in scripted probe; absent flags never run it.

Decision: retain fresh default2, offer explicit B4 for laptop comparison. Both policies passed this small local sample; there is no evidence yet to promote4 as a reliability fix. Recovery15s/countdown3s and recovery2 attempts are unchanged. Cloud recovery/laptop GUI not rerun this turn. User previously confirmed Cancel/Cleaning and Leave/rejoin GUI; new B policy still needs the checklist above.


Latest delivery decision: [M6a connection solution](m6a-connection-solution.md) supersedes the earlier default2 / wait-for-entire-SDK-poll policy. Fresh default4; attempt-scoped DA polling cancellation at awaited request boundary; recovery unchanged. Historical A/B and FAIL evidence above remains valid.
