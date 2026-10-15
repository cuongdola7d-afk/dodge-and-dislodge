# M6a connection solution — 15 October 2026

## Delivery decisions

Fresh Create/Join now defaults to ConnectTimeoutMS1000 / MaxConnectAttempts4; DisconnectTimeoutMS4000 unchanged. Optional `-dd-fresh-connect-attempts 2` remains for comparison, invalid values fall back4. Recovery ignores that switch and stays1000/2, original15s deadline,3s countdown. Policy is applied before driver construction and restored by attempt scope. No simulation/60FPS changes, package upgrade or Cloud setting changes.

Evidence: laptop A2 Create3/5, B4 Create5/5 which reached transport, plus separate cancelled missing-code attempt; A2 Join5/8 vs B4 Join untested on laptop. Same-PC Cloud A2/B4 earlier6/6 each; injected MaxConnectionAttempts2.029s versus4.061s. B4 is a bounded tolerance decision based on failures at2s and successful longer handshakes, not proof of network root cause or a promise that all joins succeed.

## AllocationInvalid is separate

The A2 laptop log at line16805 says `Relay allocation maximum connected players limit reached.` Installed UTP6.6 RelayLayer handles RelayMessageType.Rejected by disconnecting with ClosedByRemote and marking AllocationInvalid. This is a Relay capacity rejection, not retry exhaustion. Adjacent attempt configuration tags differ: game obtains new JoinAllocation results; it does not reuse one cached client allocation. SDK membership reconciliation has service ACK, but this is not evidence that remote Relay connection slots were already released. Remote occupancy/failed-handshake retention cannot be determined from the client log alone.

Retain clean Stop/disposal + removal of this identity from the exact requested lobby before an explicit fresh JoinAllocation retry. Do not restart NGO on the invalid data, increase room capacity or reset a live creator/other player's allocation. New UI identifies invalid/rejected allocation separately; any connection cleanup failure now locks Create/Join with Retry cleanup (previously only cancelled attempts locked). If a room stays rejected after cleanup/fresh retry, its creator must leave/recreate the room; client public APIs cannot forcibly evict another Relay connection. No automatic destructive room reset or infinite retry.

## Real cancellation of the missing-code loop

Installed MPS2.3.3 public CreateSessionAsync / DA JoinSessionForLobbyIdAsync do not take a CancellationToken. Existing code waited for the entire315s SDK poll. The installed PollLobbyForJoinCodeAsync retries missing data and Lobby RateLimited only; OperationCanceledException escapes the retry and propagates through Create rollback.

The project-owned adapter now guards only the DA membership/poll interface of the current fresh Create. Check cancellation before invoking the next request AND after awaiting the current request, before returning metadata to the SDK. Thus a late code is never consumed and no next poll starts. It does not race Task.WhenAny and abandon an HTTP task: the current call is still observed to completion/failure, then original SDK unwinds. Attempt generation prevents late network startup; exact-lobby SDK/game cleanup and local shutdown must complete before unlocking. Failed cleanup remains locked with explicit retry. Observer bindings are restored only if still owned by this scope. Installation mismatch fails before Create allocates any room rather than silently falling back to non-cancellable behavior.

This is a version-specific internal adapter, already using the project's Mono DispatchProxy bridge; not a public supported SDK cancellation API and not an IL2CPP solution. No PackageCache change. Schema/behavior regressions validate the installed interfaces. A future package upgrade needs revalidation. If Unity provides public cancellation, replace this bridge. Alternative long-term: maintain a pinned embedded SDK patch exposing tokens through DA scheduler/HTTP and rollback, with package maintenance cost; or own provisioning/network orchestration, a larger rewrite. Neither alternative is silently introduced here.

Limits: an in-flight HTTP request is not aborted at the socket. Existing HTTP timeout/backoff, plus cleanup service requests, still determine drain duration. It can take seconds or longer during service failure; never promise instantaneous deletion or unlock while cleanup is uncertain. Delete ACK confirms the owned Lobby resource cleanup, not direct observation of backend worker/allocation destruction. The backend missing-code publication problem itself is not fixed client-side. Existing correlation evidence remains available for Unity; no UDP re-capture needed.

## Tests and laptop acceptance

Pre-final Cloud scripted probe `Logs/M6a-cancel-poll-solution`: real Create/API/Lobby requests with a development-only copied response hiding Relay metadata. After at least3 missing-code reads, Cancel acknowledged1ms; SDK loop ended and membership0/local stopped in3119ms. Original response/service metadata was not modified. Cleanup failure injection remained locked, Retry succeeded, then Create/Leave succeeded. First test log labels this as DA HTTP; corrected in final fixture label. This is deliberately missing-code simulation over Cloud HTTP, not natural laptop GUI evidence.

Proxy regression verifies in-flight request remains tracked, late result is rejected and next request never reaches target. Existing asset/offline scope checks cover restoration and recovery2 with fresh4. Final validation/run results appended below after completion. All old FAIL logs retained.

Laptop: copy whole Builds/M6aWindows; run from that folder:

```powershell
.\DodgeDislodge.exe -dd-profile m0a_windows -dd-name PlayerB -logFile "$env:USERPROFILE\Desktop\M6a-solution-$(Get-Date -Format yyyyMMdd-HHmmss).log"
```

No A/B switch required: this build defaults4. Specific changed-behavior checks: (1) Create and Join/rejoin using4; reaching Lobby requires NGO+snapshot, record any actual native rejection. (2) Cancel while waiting for Relay code; expect polling to end after current call/backoff and cleanup to finish without315s loop, then Create again; late callback must not revive old room. (3) If cleanup service fails, Retry cleanup remains available and new Create stays locked. One log covers the bounded run; do not repeat packet capture. Recovery15s/countdown3s unchanged; a single recovery regression checks isolation, not a demand to repeat the whole gameplay matrix.


## Final delivered verification

Compile/assets and offline lifecycle/gameplay regression PASS. Logs/M6a-solution-delivery contains build/offline logs and SHA256 of every delivered build file; seven changed source files match validation clone. Full Windows folder copied to Builds/M6aWindows.

Final Cloud two-peer scripted fresh4 matrix: Logs/M6a-AB-4-20261015-193534; creator reversal, same-room Leave/rejoin, new room, injected startup failure followed by explicit Retry, correct identity/slot/snapshot. Both peers completed PASS. This is same-PC scripted Cloud, not GUI two-machine testing. Final missing-code Cancel probe results follow (real HTTP plus intentionally hidden copied metadata):

```text
2026-10-15T12:35:31.6656870Z first after launch press Create
2026-10-15T12:35:39.5345939Z first after launch PASS NGO connected, snapshot ready
2026-10-15T12:35:40.4816724Z Leave PASS local stopped + GetJoinedSessionIds count=0
2026-10-15T12:35:40.4842105Z after Leave press Create
2026-10-15T12:35:47.9643015Z after Leave PASS NGO connected, snapshot ready
2026-10-15T12:35:48.8307618Z Leave PASS local stopped + GetJoinedSessionIds count=0
2026-10-15T12:35:48.8322795Z cancel missing-code polling fixture press Create
2026-10-15T12:35:52.0335067Z Cancel during missing-code polling fixture acknowledged in 1ms; SDK drain remains tracked
2026-10-15T12:35:55.1667533Z Cancel SDK drain PASS local stopped + GetJoinedSessionIds count=0
2026-10-15T12:35:55.1682634Z Cancel-to-clean SDK drain ms=3136
2026-10-15T12:35:56.1836640Z cancel cleanup failure fixture press Create
2026-10-15T12:35:58.1670210Z Injected cleanup failure stayed locked and exposed Retry cleanup
2026-10-15T12:35:58.4506282Z explicit cleanup retry PASS local stopped + GetJoinedSessionIds count=0
2026-10-15T12:35:58.4516422Z after Cancel press Create
2026-10-15T12:36:07.1359623Z after Cancel PASS NGO connected, snapshot ready
2026-10-15T12:36:08.0145492Z Leave PASS local stopped + GetJoinedSessionIds count=0
2026-10-15T12:36:08.0160871Z PASS 5 Create attempts: 3 success, 2 cancelled/drained (one injected cleanup failure + retry); real Cloud, one PC, scripted UI (not GUI/laptop PASS)
```

The final probe runs default fresh4 without the A/B switch. Allocation-capacity rejection itself was not reproduced in these final tests; the explanation is from the laptop FAIL and installed RelayLayer source. No new laptop GUI results are claimed. Natural delayed publication remains a Unity service investigation; cancellation now interrupts the SDK loop rather than waiting315s.

Integration FAIL retained at Logs/M6a-cancel-poll-solution-final: an intermediate refactor omitted the adapter installation call. Fixture did not run, harness timed out and cleaned its room; this build was not delivered. Hook restored, fixture now fails immediately if Create finishes before its missing-code condition. Corrected offline/build logs and corrected Cloud probe above are the delivery evidence.
