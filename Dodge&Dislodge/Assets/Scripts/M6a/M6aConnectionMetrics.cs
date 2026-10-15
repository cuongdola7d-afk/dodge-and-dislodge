using System;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;
namespace DodgeDislodge.M6a
{
    // No identifiers/tokens. Bounded step timing; SDK internals observed by a scoped diagnostic lease.
    public static class M6aConnectionMetrics
    {
        static readonly string processTag = Guid.NewGuid().ToString("N").Substring(0, 8);
        static int attempt; static string operation; static double began, previous; static bool active; static int lines;
        public static void Begin(string kind)
        {
            active = M6aPerformance.Instance != null && (M6aPerformance.Instance.Measuring || M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(), "-dd-connect-trace", "1") != "0"); if (!active) return; lines = 0;
            attempt++; operation = kind; began = previous = M6aPerformance.Now; Mark("request-begin");
        }
        public static void Mark(string phase)
        {
            if (!active || ++lines > 100) return;
            double now = M6aPerformance.Now;
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "[M6a CONNECT] utc={0:O} attempt={1} operation={2} phase={3} process={6} elapsedMs={4:F1} intervalMs={5:F1}", DateTime.UtcNow, attempt, operation, phase, (now - began) * 1000, (now - previous) * 1000, processTag);
            previous = now;
        }
        public static Action<string> Capture()
        {
            if (!active) return null;
            int id = attempt, count = 0; string op = operation; double start = began;
            return step => {
                if (++count > 160 && !step.StartsWith("SDK-summary/", StringComparison.Ordinal) && step != "SDK-observer-restored") return;
                Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null,
                    "[M6a SDK] utc={0:O} process={1} attempt={2} operation={3} elapsedMs={4:F1} step={5}",
                    DateTime.UtcNow, processTag, id, op, (M6aPerformance.Now - start) * 1000, step);
            };
        }
        public static string DescribeFailure(Exception error)
        {
            var result = new System.Text.StringBuilder();
            for (int depth = 0; error != null && depth < 8; depth++, error = error.InnerException)
            {
                if (depth > 0) result.Append('>'); result.Append(error.GetType().Name);
                if (error is Unity.Services.Core.RequestFailedException request) result.Append("/code=").Append(request.ErrorCode);
                if (error is Unity.Services.Multiplayer.SessionException session) result.Append("/session=").Append(session.Error);
            }
            return result.ToString(); // No exception message/headers/body/key or identity serialized.
        }
        public static void Failure(Exception error) => Mark("failure/" + DescribeFailure(error));
        public static void End(string result) { Mark(result); active = false; }
        public static bool IsCurrentNetworkStep(string phase, int traceAttempt)
        {
            if (phase.Contains("current=False")) return false;
            const string marker = "sourceAttempt="; int begin = phase.IndexOf(marker, StringComparison.Ordinal);
            if (begin < 0) return true;
            begin += marker.Length; int end = phase.IndexOf('/', begin); if (end < 0) end = phase.Length;
            return int.TryParse(phase.Substring(begin, end - begin), out int source) && source == traceAttempt;
        }
        public static void NetworkStep(string phase, int traceAttempt, ulong localClient)
        {
            if (!IsCurrentNetworkStep(phase, traceAttempt)) return;
            if (phase.StartsWith("SDK-configuration")) Mark("session-and-DA-provisioned");
            else if (phase.StartsWith("handler-start-invoked")) Mark("transport-start-invoked");
            else if (phase.StartsWith("transport-Connect")) Mark("transport-connected");
            else if (phase.StartsWith("NGO-connected/client=") && ulong.TryParse(phase.Substring("NGO-connected/client=".Length), out ulong client) && client == localClient) Mark("NGO-connected");
            else if (phase.StartsWith("handler-start-completed")) Mark("network-handler-ready");
            else if (phase.StartsWith("session-API-completed")) Mark("session-API-completed");
        }
    }
}
