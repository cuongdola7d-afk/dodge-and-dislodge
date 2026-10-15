# Concrete timeout separation options — 16 October 2026

## Decision and delivered artifacts

No safe public live-driver DisconnectTimeout update exists in installed NGO2.13.3/UTP6.6/MPS2.3.3. Retain production4s, fresh4 attempts, Cancel fix, recovery15s/countdown3s/60FPS. Do not deliver a misleading4→12→4 component-setter A/B or globally switch30s. Deliver Editor-only reproducible API probe, technical implementation/acceptance plan below, and ready-to-submit sanitized Unity support ZIP. No runtime change, therefore no new Windows build needed. No Cloud request or GUI test performed this turn.

## Verified behavior, not setter assumption

UnityTransport.cs205 setter writes m_DisconnectTimeoutMS only. GetDefaultNetworkSettings510 captures it for driver creation. NetworkDriver.CurrentSettings409 returns a read-only view; simulator-specific modification APIs do not change core connection timeouts. SimpleConnectionLayer.Initialize71–84 copies disconnectTimeoutMS into private m_DisconnectTimeout; ScheduleReceive130 copies that to the job each tick. No public live timeout mutation or layer replacement API was found. MPS wraps NGO startup and cannot override that native storage contract.

Probe Assets/Editor/M6aTimeoutApiProbe.cs builds a real bound/listening loopback driver from UnityTransport settings4s, performs update, sets component12s and updates again: driver settings remain4s. A newly constructed driver captures12s; setting component back4s still leaves that driver12s. PASS in Logs/M6a-timeout-api-20261016/M6a-timeout-api-probe-final.log. This is offline settings/initialization verification plus installed-source analysis, not a timed loss test/Cloud test. Initial probe compile failed because ref-extension cannot operate on CurrentSettings property expression; corrected to local read-only settings view, FAIL log retained. Runtime gameplay files/scenes unchanged.

## Options and their effects

|Option|Scope|Playing / recovery effect|Decision|
|---|---|---|---|
|Only change component setter at snapshot-ready|Small C# change|Native driver remains initial value; apparent rollback is false|Reject|
|Fresh driver12s for entire room, recovery driver4s|Small configuration change|Established play using fresh driver can take about8s longer to detect silence.15s recovery window still starts after detection, thus wall-clock behavior changes; asymmetric peers possible|Not production under current constraints|
|Rebuild driver when switching to Playing|NGO/session reconnect and new allocation|Destroys current connection; risks scene sync/recovery/new slot issues. Cannot preserve seamless transition|Reject|
|Long native timeout + application heartbeat/watchdog4s in Playing|New heartbeat, authority/lease/timer protocol|App heartbeat does not equal valid transport receive. Can pause or forfeit on app stalls despite working transport; requires two-peer false-positive/takeover design|Viable redesign only; not drop-in equivalent|
|Owned native transport extension or supported Unity live-timeout API|Pinned transport integration with per-driver mutable timeout, safe job synchronization|Can keep12s only during initial admission, restore4s after local NGO+snapshot ready, recovery-created drivers always4s, with no driver rebuild|Preferred production direction if approved/supported; requires changes beyond public APIs, package/integration maintenance|

Do not use reflection to mutate private Burst/native NetworkStack memory. No internal native mutation, embedded package or upgrade was introduced. Native extension would need all outstanding driver jobs completed, atomic per-driver setting, no global/shared owner state, and SDK-version regression. Obtain Unity supported API/patch or explicitly authorize a maintained embedded implementation before claiming this safe. The existing managed Cancel adapter does not imply native-layer mutation is safe.

## Bounded A/B specification (prepared, NOT executed)

Use4s versus12s, not30s.12s allows the configured10s NGO approval budget plus2s scheduling margin, while4s currently preempts it; it does not promise a full scene-sync deadline or fix missing responses. Keep connect1000ms/4, region, scene, build,60FPS and cancellation identical. Compare transport-start→Connect→approval→snapshot and actual native reason, separately from Lobby code publication. Repeat in A-B-B-A order with bounded total attempts; include FAILs.

Without live API, an isolated admission-only experimental build could allow Create/Join/Cancel/Leave but disable Ready/Playing and mark native timeout as fixed for that room lifetime. It may test whether peer6-like failures shift/succeed, but CANNOT validate transition to4s gameplay or qualify as production. This is the smallest useful fallback experiment; not built here because it cannot satisfy safe phase separation and current paired evidence already proves the setter limit. No user rerun requested until such behavior change is explicitly chosen.

With supported mutable driver implementation, required gates before delivery:
1. Actual native settings/job behavior4→12 at fresh start,12→4 after NGO connected AND authoritative snapshot ready; scene sync alone is not enough. Owner already-ready stays4; new guest initially12. No rebuild/allocation replacement at transition.
2. Silence/delay during admission at5–6s: distinguish eventual NGO approval timeout from transport inactivity; never label mere transport Connect as success. Test errors with actual native reasons.
3. Cancel during code poll and during driver startup; drain tracked task and exact owned membership, reject late completion, no old driver revived. Cleanup failure locks new operations.
4. Admission failure→cleanup→fresh rejoin both roles, plus after successful transition a controlled4s transport-silence check, recovery deadline remains15s and countdown3s. A recovery-created driver is always4s, even when fresh experiment is12.
5. Transition on a receive-silence boundary and late snapshot callback: retirement/generation checks prevent applying a setting to the next room. No blind resetting last-receive timestamp to mask silence.

Raising success rate in this experiment measures tolerance only, not root cause of missing protocol responses or remote Relay capacity retention.

## Unity support bundle

Reports/UnitySupport-20261016.zip contains two English submission drafts, allowlisted UTC event timelines, package/config versions and SHA256 originals. Publication case includes DA request35adef4f-18f0-4d24-aa8f-d3b498167ef9 and Lobby requestc457e02a-bc27-424d-8126-f6d0b7c6cdba plus sampled GET correlations. Peer6 case includes exact room ID and both clocks, approval/sync/timeout/capacity timeline. Request Unity-supported scoped driver timeout API and service binding/publication evidence.

Raw logs, Authentication player IDs, room codes, access tokens/cookies, Relay keys/payloads and local user paths are excluded by construction. Legitimate service correlation IDs and opaque session ID are retained for support lookup. ZIP integrity and known-identity/token-pattern checks passed. Nothing sent externally. All original FAIL evidence preserved locally.
