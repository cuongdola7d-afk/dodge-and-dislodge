# Laptop delivered-solution GUI log — 15 October 2026

Evidence: M6a-solution-20261015-200939.log, preserved with SHA256 in Logs/M6a-laptop-solution-20261015. No runtime/configuration change or rebuild from this analysis. Cancel fix and fresh4 retained.

User reports6/8 Join success, two failures labelled6/7. The log has8 actual Join API calls with chronological results PASS,PASS,PASS,PASS,FAIL,FAIL,PASS,PASS. Identify failures by timestamps/attempt IDs rather than silently assigning user numbering. All times below Vietnam UTC+7.

|Join order|Metrics attempt|Start|Result|
|---|---|---|---|
|1|11|20:13:44.218|snapshot ready20:13:52.513|
|2|13|20:13:59.006|snapshot ready20:14:05.677|
|3|15|20:14:11.760|snapshot ready20:14:18.275|
|4|17|20:14:23.200|snapshot ready20:14:29.205|
|5|19|20:14:34.369|ProtocolTimeout|
|6|20|20:14:46.828|ClosedByRemote / AllocationInvalid|
|7|21|20:15:01.504|snapshot ready20:15:06.576|
|8|23|20:15:13.930|snapshot ready20:15:21.357|

## Failure one: connected transport, incomplete NGO handshake

Network trace attempt10 corresponds to metrics19. Driver started20:14:37.318 at1000ms/4/disconnect4000ms. Allocation tag855BC930, local UDP52858, Relay136.85.2.245:37001. Transport Connect20:14:39.639; NGO never connected. ProtocolTimeout20:14:43.657 (~4.018s after transport Connect;6.339s after driver start), Relay Established. Counters7rx/9tx at Connect to9rx/73tx at disconnect; counts include protocol packets, not proof of payload/approval received. Startup samples max frame39.1ms, focused/runInBackground true; no evidence of multi-second client frame freeze in sampled startup period.

Installed NGO UnityTransport maps ProtocolTimeout to UTP DisconnectReason.Timeout; SimpleConnectionLayer.ProcessConnected checks TimeLastReceive against DisconnectTimeout. This is post-transport inactivity, not MaxConnectionAttempts, BIND failure or demonstrated NGO approval rejection. Native disconnect20:14:43.657 precedes SDK stop request20:14:43.700 and game cleanup stop20:14:44.700. No earlier game stop intent in that attempt.

Cleanup: membership reconciliation completed20:14:44.696, driver absent/stopped; local cleanup20:14:44.708; operation completed20:14:44.715. Next Join begins20:14:46.828 (~2.114s later). Reconciliation log does not claim a new removal ACK when membership was already absent, nor remote Relay slot release.

## Failure two: Relay capacity rejection

Network trace attempt11 corresponds to metrics20. New driver20:14:49.850,1000ms/4/disconnect4000ms. NEW allocation tag358A9022 and UDP61524, same Relay endpoint. Native ClosedByRemote20:14:51.485 (~1.635s after start), Relay AllocationInvalid, no transport Connect/NGO connect. Log line20123: `Relay allocation maximum connected players limit reached.` Installed RelayLayer.Rejected emits that message and maps to ClosedByRemote/AllocationInvalid. It did not exhaust four attempts.

Reconciliation20:14:52.891, no driver; local cleanup20:14:52.903; operation ends20:14:52.908. Next Join20:15:01.504 (~8.597s later) uses new tagF0A373EE/UDP50155 and succeeds. Final Join uses tag51E8E0CF/UDP49611 and also succeeds. New config tags/ports disprove direct reuse of the same logged client allocation; service-side occupancy is not observable. Hypothesis: failed previous connection temporarily occupied Relay capacity. Not proven which peer/allocation occupied it or why release lagged. Do not prescribe arbitrary delay or more attempts based on this correlation.

The attempts=2 line BEFORE SDK setup or AFTER stop is restored inactive scene/component configuration. Active DA driver startup and disconnect both show4. Logs establish configured maximum4, not an exact count of wire-level connection retries. Neither failure is MaxConnectionAttempts.

## Cancel and remaining evidence

Cancel request20:15:29.654; cleanup completed20:15:31.591 (~1.937s). User's immediate menu return is manual GUI evidence; service/local cleanup is a separate logged completion. Retain the fix.

Missing evidence: Editor log for20:14:30–20:15:25 on the SAME run. Questions: did the creator/authority see the first transport/NGO admission and its disconnect, when did it remove the connection, and did it report capacity or stalled processing? Existing local default Editor.log last modified16:54:48 precedes this run; no matching F:/G: Editor log was present. Do not request a repeated laptop test yet. Even an Editor log may not expose DA service-internal capacity; Unity service correlation may still be required. Keep fresh4 and disconnect/recovery timers unchanged. No basis here to increase attempts beyond4.


## Matched Editor log recovered (no rerun)

F:/Editor.log (832486 bytes) contains the exact room3ACfqS5sAvHhmMhuKDid7d and same UTC window. Original copied + hashed as Logs/M6a-laptop-solution-20261015/Editor.log and editor-manifest.json. This supersedes the previous missing-Editor-evidence note. No Editor launch, test or build was performed.

Editor remains session owner/client1 with allocation tagF026503B, UDP52393, Relay136.85.2.245:37001 through all joins. Successful peers2–5 reach SynchronizeComplete and NGO-connected. At Editor UTC13:14:44.1641008 (Vietnam20:14:44.164), line7137 starts Synchronize for peer6. Its stack shows ConnectionApprovedMessage.Handle→NetworkSceneManager.SynchronizeNetworkObjects→M3NetworkScenes.Trace. Installed NGO ConnectionApprovedMessage.cs:249–259 forwards approved remote client notifications to the DA session owner and initiates scene sync. Thus the DA admission notification reached the creator for this connection; it was not merely Lobby membership. No SynchronizeComplete or NGO-connected for peer6 appears anywhere in this log.

Laptop had transport Connect13:14:39.639 and local ProtocolTimeout13:14:43.657, NGO not connected. Numerically the Editor Synchronize timestamp is0.507s after the laptop timeout, but the two OS clocks have not been calibrated. Do not present the subsecond cross-machine ordering as proof of a delayed send or definitive race. Same-process evidence establishes the4.018s laptop timeout and unfinished peer6 sync on Editor. Neither log provides the packet send/receive/ACK timeline needed to distinguish service delay, delivery/ACK loss or owner processing delay.

Next failed Join (ClosedByRemote/AllocationInvalid, laptop13:14:51.485) has no additional peer scene synchronization in Editor. The successful next attempt becomes peer7: Synchronize13:15:05.948668; SynchronizeComplete and connected follow. Final success becomes peer8 with Synchronize13:15:20.665119, complete13:15:21.148600. Editor readiness falls back to NGO1/ready1 between attempts. These readiness lines lack UTC timestamps, so they cannot identify the exact remote slot release instant. No detailed peer6 removal callback is logged; absence of its log does not establish absence of cleanup. Relay capacity rejection after incomplete peer6 admission is consistent with a temporarily retained connection, still not proof of which Relay resource occupied capacity.

The creator allocation and room do not change, and no owner transport failure/stop is logged in the failure window. Creator local shutdown is at13:16:06.889; leave/quit MissingReferenceException is13:16:07.352, after both failures and two subsequent successes. Preserve separately as quit lifecycle issue, not the cause of earlier Join errors. Empty name on Synchronize events appears also on successful peers; no scene-loading exception accompanies peer6, so this is not evidence of the old blank-scene bug.

Decision: retain Cancel/fresh4/recovery15s/countdown3s and existing disconnect settings pending a separate technical decision. These failures do not justify more connection attempts. A possible next controlled change would concern fresh post-connect/NGO admission timing, not MaxConnectionAttempts; logs do not yet prove that simply increasing inactivity timeout is the correct fix. Existing paired evidence is sufficient to narrow the fault and prepare service escalation; no repeat GUI/packet test is requested now.


16 October source audit: [peer6 timeout, Synchronize and cleanup ownership](m6a-peer6-source-audit.md). ProtocolTimeout is UTP valid-receive inactivity, not scene timeout. Existing logs do not prove a game cleanup bug; no runtime/timer change or rerun.
