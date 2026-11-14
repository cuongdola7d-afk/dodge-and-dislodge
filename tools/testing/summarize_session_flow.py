"""Read timestamped real-session probe evidence; never drive gameplay."""
import json
import re
from pathlib import Path
import sys


def summarize(folder):
    result = {"run": folder.name, "peers": {}}
    for role in ("host", "guest"):
        rows = [json.loads(line) for line in (folder / f"{role}.jsonl").read_text().splitlines()]
        log = (folder / f"{role}.log").read_text().splitlines()
        first = lambda predicate: next((r for r in rows if predicate(r)), None)
        prepare = first(lambda r: r["phase"] == "Preparing" and r["stage"] == "Running")
        play = first(lambda r: r["phase"] == "Playing" and r["stage"] == "Running")
        ready = next((s for s in log if "READY ENABLED" in s), "")
        peer = {
            "revision": rows[-1]["revision"],
            "authenticationId": next((r["auth"] for r in rows if r["auth"]), ""),
            "readyFirstAttempt": "firstAttempt=True" in ready,
            "milestones": [s for s in log if any(k in s for k in (
                "CONNECT REQUEST", "LOBBY ATTACHED", "FIRST JOIN STUCK", "REJOIN READY",
                "READY ENABLED", "READY REQUEST SENT", "PLAYING RECEIVED",
                "GAMEPLAY AUTHORITY GATE", "SYNTHETIC INPUT", "WASD OBSERVED",
                "TEST NGO reconnect", "RECOVERY INPUT ENABLED", "PASS first", "FAIL "))],
        }
        if prepare and play:
            peer.update({
                "countdownObservedSeconds": round(play["rt"] - prepare["rt"], 3),
                "phaseStartLeadVsSharedClock": round(prepare["phaseAt"] - prepare["clock"], 3),
                "digits": list(dict.fromkeys(r["overlay"] for r in rows if r["phase"] == "Preparing")),
                "gameplayInputGateUtc": first(lambda r: r["phase"] == "Playing" and r["gameplayAllowed"] and not r["inputBlocked"])["utc"] if first(lambda r: r["phase"] == "Playing" and r["gameplayAllowed"] and not r["inputBlocked"]) else None,
            })
        resume = first(lambda r: r["stage"] == "ResumeCountdown")
        if resume:
            running = next((r for r in rows if r["rt"] > resume["rt"] and r["stage"] == "Running"), None)
            reconnect = first(lambda r: r["stage"] == "Reconnecting" and r["reconnectDeadline"] > 0)
            peer["recovery"] = {"resumeAt": resume["resumeAt"], "observedCountdownSeconds": round(running["rt"] - resume["rt"], 3) if running else None,
                                "remainingWindowAtFirstObservation": round(reconnect["reconnectDeadline"] - reconnect["clock"], 3) if reconnect else None}
        result["peers"][role] = peer
    result["sameRevision"] = len({p["revision"] for p in result["peers"].values()}) == 1
    result["differentAccounts"] = len({p["authenticationId"] for p in result["peers"].values()}) == 2
    return result


if __name__ == "__main__":
    print(json.dumps(summarize(Path(sys.argv[1])), indent=2))
