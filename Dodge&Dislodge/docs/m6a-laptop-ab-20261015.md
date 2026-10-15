# Laptop GUI A2/B4 evidence, 15 October 2026

Original logs copied without modification to Logs/M6a-laptop-AB-20261015; SHA256 manifest and bounded timelines alongside. No runtime changes or new build in this analysis.

These are user laptop GUI observations, not our scripted test. Log ordering differs from recalled numbering: A2 contains 5 completed Create trials (3 success/2 failures), 8 Join attempts (5 success/3 failures), then an additional cancelled Create. B4 contains 5 successful Creates followed by a sixth cancelled/incomplete Create. Do not map paste/manual input onto these attempts without event timestamps; keyboard input method was not recorded.

A2 Create failures #2/#4 emit native MaxConnectionAttempts after ~2.02s from handler start; Relay is Established, four received packets, neither transport Connect nor NGO connected seen. Later SDK NetworkManagerStartFailed and game cleanup follow native failure. A2 Join failures by chronological Join order: #2 and #3 MaxConnectionAttempts; #4 ClosedByRemote with AllocationInvalid after ~1.15s. No SessionNotFound/code-validation error explains these three failures. They reached a valid Lobby/Relay provisioning path; this is not evidence of Ctrl+V malfunction. Why allocation became invalid requires corresponding Editor/service evidence; do not assume same cause as retry exhaustion.

B4 successful Create total times: 48.118s,7.555s,6.822s,9.408s,13.123s. This sample is consistent with better fresh robustness, but cannot establish network root cause or a reliable success-rate improvement: small sequential samples, no B4 Join tests, and publication wait is a separate outcome. Keep B4 opt-in pending further comparison; recovery unchanged.

B4 final attempt11 timeline (UTC; add7h for Vietnam): Create12:09:56.377; DA HTTP20012:09:58.668/request23ea49e7-fb78-42e0-b365-589cd42b0614. Cancel12:10:41.916 at45.540s. SDK keeps polling the same Lobby; sample64 at12:12:46.675/170.298s still metadata absent/version1. Last recorded focus event12:12:47.926. No transport start, drain completion, cleanup completion or normal shutdown recorded. User reports killing the process; record as forced termination/incomplete cleanup, not PASS nor proven infinite deadlock nor a completed315s timeout.

Cancel implementation intentionally retires the attempt and returns immediately but waits for the non-cancellable original SDK task before resource cleanup/unlock. This evidence exposes its UX limitation during missing-code polling: acknowledgement is fast, lifecycle release is not. Earlier scripted Cancel PASS happened with SDK completion; it did not prove bounded cancellation during permanently missing metadata. Do not unlock overlapping Create/Join or claim cleanup complete. A future early-abort solution must terminate/retire the owned polling operation and exact owned lobby safely, observe late completion, and test natural missing-code cancellation; simply raising transport attempts cannot solve it.

## Parsed attempts
Times below are UTC; durations/cancel offset in milliseconds. Metrics attempt IDs include Leave, so are not consecutive user trial numbers.

|Policy|Metrics ID|Operation|Start UTC|Outcome|Duration ms|Cancel offset ms|
|---|---|---|---|---|---|---|
|A2|1|create|2026-10-15T12:02:01.2152898Z|snapshot ready|21273.4||
|A2|3|create|2026-10-15T12:02:27.8106507Z|operation-failed/SessionException|8861.1||
|A2|4|create|2026-10-15T12:02:41.2779016Z|snapshot ready|8401.7||
|A2|6|create|2026-10-15T12:02:57.4537882Z|operation-failed/SessionException|9903.1||
|A2|7|create|2026-10-15T12:03:09.4242338Z|snapshot ready|6465.8||
|A2|9|join|2026-10-15T12:03:39.1155578Z|snapshot ready|6111.4||
|A2|11|join|2026-10-15T12:03:54.8130997Z|operation-failed/SessionException|6893.4||
|A2|12|join|2026-10-15T12:04:03.2851785Z|operation-failed/SessionException|6194.0||
|A2|13|join|2026-10-15T12:04:10.3493964Z|operation-failed/SessionException|4983.6||
|A2|14|join|2026-10-15T12:04:23.6093747Z|snapshot ready|5301.8||
|A2|16|join|2026-10-15T12:04:39.5122097Z|snapshot ready|5234.9||
|A2|18|join|2026-10-15T12:04:51.6095848Z|snapshot ready|5501.6||
|A2|20|join|2026-10-15T12:05:02.7261909Z|snapshot ready|4706.0||
|A2|22|create|2026-10-15T12:05:13.7635910Z|operation-failed/OperationCanceledException|9092.7|1344.0|
|B4|1|create|2026-10-15T12:08:08.4866545Z|snapshot ready|48118.4||
|B4|3|create|2026-10-15T12:09:03.0246513Z|snapshot ready|7554.6||
|B4|5|create|2026-10-15T12:09:15.0950733Z|snapshot ready|6821.7||
|B4|7|create|2026-10-15T12:09:25.8118644Z|snapshot ready|9407.5||
|B4|9|create|2026-10-15T12:09:38.8527249Z|snapshot ready|13123.3||
|B4|11|create|2026-10-15T12:09:56.3774027Z|pending||45539.5|
