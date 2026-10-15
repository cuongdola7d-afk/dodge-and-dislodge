# DA create HTTP200 but initial Relay code never appears in Lobby

Reproduced natural failure, not user Cancel/kill:2026-10-15T06:58:40.633Z to07:03:59.814Z. Lobby create201 request ID c457e02a-bc27-424d-8126-f6d0b7c6cdba. DA Create200 at06:58:43.3487852Z in454.7ms, request ID35adef4f-18f0-4d24-aa8f-d3b498167ef9.139 GetLobby polls, sampled metadata absent/version1, LastUpdated changes.39.2266s inside GET calls +276.0730s gaps =315.2996s SDK wait. No observed429/network error. No transport start. SDK rollback delete and game cleanup complete at319.181s total. Complete sampled request IDs in issue-1-timeline.json.

Installed call chain: SessionManager creates Lobby → NetworkModule → DaHandler.CreateAndJoinSessionAsync → DA CreateSessionForLobbyIdAsync → JoinSessionForLobbyIdAsync → poll `_session_network`/RelayJoinCode → only then Relay.JoinAllocationAsync and NGO. DA response DTO has LobbyId/Region, no code. Client SaveProperties of network metadata happens after networking starts; initial publication must originate in service integration.

Questions for service team: correlate provisioning job/allocation/code creation with DA request above; did initial Lobby metadata write occur, with which revision/write ACK? What did each sampled GET read? Distinguish no write vs write not visible vs delay observing a completed write. Do not treat HTTP200 as proof provisioning finished.

Current game mitigation can Cancel the SDK poll at request boundaries and clean exact owned Lobby; it does not fix missing publication or change service retries. Historical FAIL was before this mitigation. Fresh attempt-count configuration cannot affect a wait before transport.
