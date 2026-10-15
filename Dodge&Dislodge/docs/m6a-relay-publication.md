# DA initial Relay metadata publication investigation — 2026-10-15

## Installed source and responsibility boundary

Unity 6000.6.5f1 / MPS 2.3.3 / NGO 2.13.3 / UTP 6.6.0. Source below is read from installed PackageCache, unchanged.

1. SessionManager.CreateAsync creates a private Lobby, then initializes modules.
2. NetworkModule.StartNetworkAsync DA branch (line257) awaits DaHandler.CreateAndJoinSessionAsync(lobbyId, region).
3. DaHandler calls WrappedDistributedAuthorityService.CreateSessionForLobbyIdAsync: POST DA CreateSession with LobbyId and region. Its Session response DTO contains LobbyId/Region, **no Relay join code**. A200 only acknowledges the request.
4. DaHandler then calls JoinSessionForLobbyIdAsync. InternalDaLobbyService reconnects membership (or joins if forbidden), then WrappedDistributedAuthorityService.PollLobbyForJoinCodeAsync reads Lobby `_session_network`, deserializes NetworkMetadata and looks for RelayJoinCode.
5. Missing code triggers SDK GetLobby requests with backoff capped2s, jitter0.5s (scheduler receives integer delay), budget315s and maxRetries=floor(315/2). Only Lobby RateLimited exceptions are retried by this policy. HTTP time and scheduler delays both consume elapsed time. InternalDaLobbyService.GetLobbyAsync directly delegates to LobbyService.GetLobbyAsync; it is not reading the game's cached Session.Properties or UI.
6. Only AFTER reading the code does DaHandler call Relay.JoinAllocationAsync, obtain client connection data, configure DA transport and await NGO start.
7. NetworkModule lines271–277 construct metadata with that already-read code; lines355–359 SetProperty/SavePropertiesAsync write it back to Lobby AFTER networking startup. This is not the initial publication the poll is waiting for. The normal Relay branch's CreateAllocation/FetchJoinCode is not executed for DA.

The installed client contains no initial allocation/GetJoinCode/publication call in the DA branch. The initial publication is therefore the responsibility of the **DA service integration with Relay/Lobby**, inferred from this complete client call order. The backend component/job that creates the allocation and performs the first Lobby write is not shipped in the client SDK. We cannot inspect its queue, allocation completion or write ACK. Do not misidentify NetworkModule.SavePropertiesAsync after connection as the missing initial publisher, or implement a second client allocation to bypass DA.

## Existing evidence, kept separate from transport failure

| Case | Proven observations | What is not proven |
|---|---|---|
| Fast native laptop attempt11,14 Oct20:14 UTC | one GetLobby,350ms, code present; DA POST800.9ms; later MaxConnectionAttempts | fast publication does not guarantee handshake success |
| PlayerX Create4,14 Oct18:27:05.444 UTC | DA200 in299ms; membership200; GetLobby wait34.008s:15 calls,6.879s HTTP plus27.128s gaps;14 missing/1 present; no429/network HTTP errors | exact time initial code was allocated/written; stale read versus uncompleted publication |
| Historical319.280s failure,14 Oct16:05:44.328 UTC | SDK PollLobbyForJoinCodeAsync timeout, before transport setup | individual responses/correlation IDs were not recorded |
| ZIP bdf505d1 attempt7,14 Oct20:38:36.261 UTC | Lobby/DA success, repeated missing code through poll112 at20:43:16.121; Cancel at+268.527s, task-killed before SDK timeout | NOT a natural315s timeout or a normal shutdown |

Polling gaps explain most wall-clock wait in the slow successful sample, but **do not prove polling caused the service to be late**. Under a continuously absent code, faster polls would still return absent. A present code can be noticed only on a subsequent read; the visibility detection delay is bounded by actual poll interval plus request latency, not a claim of34s of unnecessary delay. New HTTP requests each time exclude a stale game property as the direct read source, but cannot exclude service read visibility/cache behavior.

Game uses one awaited Create, explicit asia-southeast1 (no QoS branch), clean driver/session at entry, no allocation before Create, and no game delay between polls. Existing evidence does not show the game's lifecycle/configuration causing publication latency. Fresh connection attempt count is applied only AFTER this wait and cannot resolve it.

## Targeted new evidence and Unity escalation

Existing FAILs remain unchanged. Their sampled logs did not record request/correlation IDs: they cannot be reconstructed after the fact. New scoped observer records response allowlist `x-request-id`, `x-correlation-id`, `request-id`, `traceparent`, `x-unity-request-id` if present, with safe bounded characters; otherwise explicitly `correlation=unavailable`. It never logs arbitrary headers, tokens, payloads or join codes. Sampling stays first3/every16/slow-error/final summaries.

Each sampled Lobby DTO adds metadata category (absent/empty/null/code-empty/malformed/code-present), Version and LastUpdated UTC. This distinguishes invalid metadata from a genuinely absent property, and shows which revisions the HTTP reads actually returned. It still cannot prove an unseen server write occurred. No extra HTTP request, shorter backoff, SDK timeout or PackageCache modification is introduced.

For Unity support attach a failing attempt's complete bounded log, build GUID, Unity/package versions, project ID from Dashboard, environment production, region asia-southeast1, UTC window/process/attempt, DA create response correlation ID, sampled Lobby read IDs/version/updated time, and whether it naturally timed out or was cancelled/killed. Ask Unity to correlate DA provisioning start/end, Relay allocation/code creation, initial `_session_network` Lobby write ACK/version, and versions served to the listed GET requests. This separates (a) no allocation/write, (b) write succeeded but not visible to these reads, (c) client detection scheduling. Client alone cannot resolve (a) versus (b). Do not send credentials or upload full logs publicly without review.

No UDP capture is needed for this HTTP metadata question. Packet capture for post-code MaxConnectionAttempts remains a separate investigation. User confirms latest laptop GUI Create/Cancel/Cleaning works; prior FAILs remain historical evidence.

## Fresh natural timeout reproduced in this work

`Logs/M6a-AB-2-20261015-135839/a.log`: Create began2026-10-15T06:58:40.633Z, process0e703225/attempt1. DA Create200 at06:58:43.3487852Z,454.7ms, **x-request-id35adef4f-18f0-4d24-aa8f-d3b498167ef9**. Lobby Create201 correlationc457e02a-bc27-424d-8126-f6d0b7c6cdba.139 GetLobby polls returned no code; sampled metadata is absent/version1. LastUpdated changed during heartbeat activity, so these are not simply the same frozen game object; this still does not prove the backend write never occurred.

The DA poll summary is39.2266s inside GetLobby calls +276.0730s between calls =315.2996s. Membership had one additional missing-code response. DA create itself took0.4547s. No429/network error was observed. SDK rollback DELETE succeeded, followed by exact-lobby already-gone confirmation and local cleanup at07:03:59.814Z; total319.181s. No transport configuration/start/NGO connection occurred. Peer B never got a room code and exited when A signalled FAIL. Exclude both from handshake A/B denominator.

Safe correlation/timing extract and original SHA256: `Logs/M6a-relay-publication-20261015/new-319s-safe-timeline.txt` and `source-manifest.json`. Full FAIL remains unchanged at its original path. This is now a concrete Unity support reproduction with a DA request ID, HTTP GET IDs and returned metadata revisions. Backend allocation/publication/read-visibility cause is still unobservable from this client. No speculative polling/timeout change was applied.


Latest delivery decision: [M6a connection solution](m6a-connection-solution.md) supersedes the earlier default2 / wait-for-entire-SDK-poll policy. Fresh default4; attempt-scoped DA polling cancellation at awaited request boundary; recovery unchanged. Historical A/B and FAIL evidence above remains valid.
