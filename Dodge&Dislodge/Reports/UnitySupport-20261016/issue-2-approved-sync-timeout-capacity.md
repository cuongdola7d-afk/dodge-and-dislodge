# DA approved peer does not finish sync; next Join rejected for Relay capacity

User laptop GUI with Editor owner on same Wi-Fi. Room ID3ACfqS5sAvHhmMhuKDid7d. UTC window2026-10-15T13:14:30Z–13:15:25Z. Active driver1000ms/4 attempts, disconnect4000ms. Owner allocation hash F026503B remains unchanged. Machine clocks uncalibrated: do not infer exact subsecond ordering across machines.

Failure1: laptop metrics19/network10/tag855BC930. Driver start13:14:37.318; transport Connect13:14:39.639; ProtocolTimeout13:14:43.657, NGO not connected. Rx7→9, Tx9→73; raw counts are not protocol ACK evidence. Editor receives service ConnectionApprovedMessage and invokes SynchronizeNetworkObjects for peer6 at13:14:44.164; no SynchronizeComplete/NGO-connected for6. Same SDK source SimpleConnectionLayer produces Timeout after4s without valid protocol receive; UnityTransport maps to ProtocolTimeout. Not MaxConnectionAttempts or NGO scene-load timeout.

Laptop cleanup completed13:14:44.711; next Join starts13:14:46.828. Failure2: new tag358A9022; driver starts13:14:49.850; ClosedByRemote/AllocationInvalid13:14:51.485. Literal SDK error: Relay allocation maximum connected players limit reached. Cleanup completed13:14:52.907. Subsequent new allocations F0A373EE and51E8E0CF succeed; owner synchronizes peers7 and8. No owner shutdown during failures. Owner quit exception13:16:07 occurs later and is separate.

NGO owner logs Synchronize after SendMessage via DA service; not proof of receipt. ClientDisconnectedMessage removes peer from owner queue/tables, but exact peer6 removal time is not logged. Local/membership cleanup is not a Relay slot-release ACK.

Service questions: peer6 admission, relay forward/response/ACK and binding timeline; did it occupy capacity when next allocation was rejected, which binding occupied the slot, and when released? Why no valid protocol receive after transport Connect? Client evidence cannot attribute packet loss/delay to a specific hop.

Game preserves fresh4, Cancel fix and recovery15s/3s. No reset of creator or other peer, no increasing capacity. Request supported API for changing ONLY initial admission inactivity budget on a running DA driver then restoring4s for established play; installed UnityTransport setter does not update UTP layer. A30s global change would alter loss detection.
