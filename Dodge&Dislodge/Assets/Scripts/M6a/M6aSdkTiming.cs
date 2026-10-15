using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using Unity.Services.Lobbies;
using Unity.Services.Multiplayer;
using Unity.Services.Relay;

namespace DodgeDislodge.M6a
{
    // Optional observation of the INSTALLED MPS 2.3.3 calls. Delegates the original call,
    // arguments, timeout, result and exception. Create alone also guards DA membership polling
    // at awaited request boundaries; no detached HTTP tasks, extra requests or package edits.
    // A lease lasts through SDK drain/cleanup; its captured attempt cannot label a later room.
    public sealed class M6aSdkTiming : IDisposable
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        readonly Action<string> record;
        readonly List<Binding> bindings = new List<Binding>();
        readonly Dictionary<string, Totals> totals = new Dictionary<string, Totals>();
        bool disposed;
        Func<bool> cancellationRequested;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Opt-in test: strip metadata from a COPY of the DA poll response, never service state.
        public static bool TestHideRelayMetadata;
#endif
        void CheckPollingCancellation()
        {
            if (disposed || cancellationRequested?.Invoke() == true)
                throw new OperationCanceledException("Create cancelled at DA polling boundary.");
        }
        object PollResult(object result)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TestHideRelayMetadata && result is Unity.Services.Lobbies.Models.Lobby lobby) {
                var copy = (Unity.Services.Lobbies.Models.Lobby)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(lobby, null);
                var data = lobby.Data == null ? new Dictionary<string, Unity.Services.Lobbies.Models.DataObject>() : new Dictionary<string, Unity.Services.Lobbies.Models.DataObject>(lobby.Data);
                data.Remove("_session_network");
                copy.GetType().GetProperty("Data").SetValue(copy, data);
                return copy;
            }
#endif
            return result;
        }
        public static string LastStep { get; private set; }
        public static int PollResponses { get; private set; }
        // Kept in memory only so a cancelled Create can clean its exact late lobby.
        // Never emit this value to metrics/logs.
        public string ObservedLobbyId { get; private set; }
        struct Binding { public object Owner, Original, Proxy; public FieldInfo Field; }
        sealed class Totals { public int Calls, Pending, RateLimited, NetworkErrors, Success, MissingCode, PresentCode; public double Busy, Gaps, LastEnd; }
        M6aSdkTiming(Action<string> sink) { record = sink; }
        static object Field(object owner, string name) => FindField(owner.GetType(), name).GetValue(owner);
        static FieldInfo FindField(Type type, string name)
        {
            for (; type != null; type = type.BaseType) {
                var f = type.GetField(name, Flags | BindingFlags.DeclaredOnly); if (f != null) return f;
            }
            throw new MissingFieldException(name);
        }
        static object Property(object owner, string name) => owner.GetType().GetProperty(name, Flags).GetValue(owner);
        void Bind(object owner, string field, string group)
        {
            var info = FindField(owner.GetType(), field);
            var original = info.GetValue(owner);
            object proxy = M6aTimingProxy.Wrap(info.FieldType, original, (method, args) => Start(group, method, args),
                group == "DA-membership-poll" ? (Action)CheckPollingCancellation : null,
                group == "DA-membership-poll" ? (Func<object, object>)PollResult : null);
            bindings.Add(new Binding { Owner = owner, Field = info, Original = original, Proxy = proxy });
        }
        public static M6aSdkTiming ObserveCreate(Func<bool> cancellationRequested = null)
        {
            // The proxy also retains the exact lobby ID for cancelled-attempt cleanup. Keep that
            // lifecycle function active when metric output is disabled; the no-op sink emits nothing.
            var sink = M6aConnectionMetrics.Capture() ?? (_ => { });
            var lease = new M6aSdkTiming(sink) { cancellationRequested = cancellationRequested };
            LastStep = "install"; PollResponses = 0;
            try {
                var assembly = typeof(ISession).Assembly;
                var da = assembly.GetType("Unity.Services.DistributedAuthority.DistributedAuthorityService", true)
                    .GetProperty("Instance", BindingFlags.Static | BindingFlags.Public).GetValue(null);
                var api = Field(da, "m_ApiClient");
                var lobbySdk = Field(LobbyService.Instance, "m_LobbyService");
                var relaySdk = Property(RelayService.Instance, "m_RelayService");
                lease.Bind(Property(lobbySdk, "LobbyApi"), "HttpClient", "Lobby-HTTP");
                lease.Bind(api, "HttpClient", "DA-HTTP");
                lease.Bind(Property(relaySdk, "AllocationsApi"), "HttpClient", "Relay-HTTP");
                lease.Bind(da, "m_ApiClient", "DA-api");
                lease.Bind(da, "m_LobbyService", "DA-membership-poll");
                // Construct every proxy before replacing anything. Restore only our own reference.
                foreach (var b in lease.bindings) b.Field.SetValue(b.Owner, b.Proxy);
                lease.Emit("SDK-observer-installed/MPS=2.3.3/pollTimeoutSeconds=315/maxDelaySeconds=2/jitterSeconds=0.5");
                return lease;
            } catch (Exception e) {
                lease.Emit("SDK-observer-unavailable/" + M6aConnectionMetrics.DescribeFailure(e));
                lease.Dispose(); throw new InvalidOperationException("Installed MPS Create cancellation adapter unavailable; no room was created.", e);
            }
        }
        // Explicit allowlist: never emit URL, body, headers, Lobby ID, code or response data.
        public static string HttpStage(string service, string verb, string url)
        {
            if (service == "DA-HTTP") return "DA-HTTP/create";
            if (service == "Relay-HTTP") return "Relay-HTTP/" + (verb == "POST" ? "join" : "other");
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return "Lobby-HTTP/other";
            string path = uri.AbsolutePath;
            if (verb == "POST" && (path.EndsWith("/create", StringComparison.Ordinal) || path.EndsWith("/lobbies", StringComparison.Ordinal))) return "Lobby-HTTP/create";
            if (verb == "DELETE") return "Lobby-HTTP/cleanup";
            if (verb == "GET") return "Lobby-HTTP/read";
            if (verb == "PATCH") return "Lobby-HTTP/update";
            if (verb == "POST" && path.EndsWith("/reconnect", StringComparison.Ordinal)) return "Lobby-HTTP/reconnect";
            return "Lobby-HTTP/other";
        }
        Action<object, Exception> Start(string group, MethodInfo method, object[] args)
        {
            string stage = group + "/" + method.Name;
            if (method.Name == "MakeRequestAsync") stage = HttpStage(group, args[0] as string, args[1] as string);
            if (!totals.TryGetValue(stage, out var t)) totals[stage] = t = new Totals();
            int count = ++t.Calls; t.Pending++;
            double start = M6aPerformance.Now, gap = t.LastEnd == 0 ? 0 : start - t.LastEnd;
            t.Gaps += gap; LastStep = stage;
            bool sample = count <= 3 || count % 16 == 0;
            string config = method.Name == "MakeRequestAsync" ? "/timeoutSeconds=" + args[4] : "";
            if (sample) Emit($"{stage}/begin/n={count}/gapMs={gap * 1000:F1}{config}");
            return (result, error) => {
                double end = M6aPerformance.Now, ms = (end - start) * 1000;
                t.Pending--; t.LastEnd = end; t.Busy += end - start;
                if (disposed) return;
                string status = "ok";
                bool failure = error != null;
                if (error != null) status = "failure=" + M6aConnectionMetrics.DescribeFailure(error);
                else if (result != null && method.Name == "MakeRequestAsync") {
                    long code = (long)Property(result, "StatusCode");
                    bool net = (bool)Property(result, "IsNetworkError");
                    status = "status=" + code + "/networkError=" + net + SafeCorrelation(result); failure = net || code >= 400;
                    if (code == 429) t.RateLimited++; if (net) t.NetworkErrors++; if (!failure) t.Success++;
                } else if (result is Unity.Services.Lobbies.Models.Lobby lobby && group == "DA-membership-poll") {
                    PollResponses++;
                    ObservedLobbyId ??= args[0] as string;
                    bool hasCode = HasRelayCode(lobby);
                    if (hasCode) t.PresentCode++; else t.MissingCode++;
                    status = "relayCodePresent=" + hasCode + "/sameLobby=" + (lobby.Id == args[0] as string)
                        + "/metadata=" + MetadataState(lobby) + "/version=" + lobby.Version + "/updatedUtc=" + lobby.LastUpdated.ToUniversalTime().ToString("O");
                    if (hasCode) sample = true;
                }
                if (sample || failure || ms >= 5000) Emit($"{stage}/end/n={count}/durationMs={ms:F1}/{status}");
            };
        }
        // Only response correlation identifiers are allowed; never enumerate/log all headers.
        public static string SafeCorrelation(object response)
        {
            var headers = response?.GetType().GetProperty("Headers", Flags)?.GetValue(response) as IDictionary<string, string>;
            if (headers == null) return "/correlation=unavailable";
            var result = "";
            foreach (var header in headers)
            {
                string name = header.Key.ToLowerInvariant();
                if (name != "x-request-id" && name != "x-correlation-id" && name != "request-id" && name != "traceparent" && name != "x-unity-request-id") continue;
                string value = header.Value;
                if (string.IsNullOrEmpty(value) || value.Length > 160) continue;
                bool safe = true;
                foreach (char c in value) if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '-' || c == '_' || c == '.')) { safe = false; break; }
                if (safe) result += "/" + name + "=" + value;
            }
            return result.Length == 0 ? "/correlation=unavailable" : result;
        }
        public static string MetadataState(Unity.Services.Lobbies.Models.Lobby lobby)
        {
            if (lobby?.Data == null || !lobby.Data.TryGetValue("_session_network", out var data)) return "absent";
            if (string.IsNullOrEmpty(data?.Value)) return "empty";
            try {
                var type = typeof(ISession).Assembly.GetType("Unity.Services.Multiplayer.NetworkMetadata", true);
                var dto = Newtonsoft.Json.JsonConvert.DeserializeObject(data.Value, type);
                return dto == null ? "null" : string.IsNullOrEmpty((string)Property(dto, "RelayJoinCode")) ? "code-empty" : "code-present";
            } catch { return "malformed"; }
        }
        static bool HasRelayCode(Unity.Services.Lobbies.Models.Lobby lobby)
        {
            if (lobby?.Data == null || !lobby.Data.TryGetValue("_session_network", out var data) || string.IsNullOrEmpty(data?.Value)) return false;
            try {
                // Same DTO as SDK TryGetJoinCode, never serialize it or expose the value.
                var type = typeof(ISession).Assembly.GetType("Unity.Services.Multiplayer.NetworkMetadata", true);
                var dto = Newtonsoft.Json.JsonConvert.DeserializeObject(data.Value, type);
                return dto != null && !string.IsNullOrEmpty((string)Property(dto, "RelayJoinCode"));
            } catch { return false; } // Diagnostic metadata parsing only; original SDK still validates it.
        }
        void Emit(string step) { record(step); }
        public void Dispose()
        {
            if (disposed) return; disposed = true;
            foreach (var b in bindings) if (ReferenceEquals(b.Field.GetValue(b.Owner), b.Proxy)) b.Field.SetValue(b.Owner, b.Original);
            foreach (var pair in totals) Emit($"SDK-summary/{pair.Key}/calls={pair.Value.Calls}/pending={pair.Value.Pending}/busyMs={pair.Value.Busy * 1000:F1}/betweenCallsMs={pair.Value.Gaps * 1000:F1}/success={pair.Value.Success}/rateLimited={pair.Value.RateLimited}/networkErrors={pair.Value.NetworkErrors}/missingCode={pair.Value.MissingCode}/presentCode={pair.Value.PresentCode}");
            Emit("SDK-observer-restored");
        }
        public static void CheckProxy(Action<bool, string> check)
        {
            var original = new ProbeService(); int finished = 0;
            var proxy = (IProbeService)M6aTimingProxy.Wrap(typeof(IProbeService), original, (m, a) => (r, e) => finished++);
            check(ReferenceEquals(proxy.ValueAsync().GetAwaiter().GetResult(), original.Value), "observer preserves result identity");
            try { proxy.FailAsync().GetAwaiter().GetResult(); check(false, "observer propagates exception"); }
            catch (InvalidOperationException e) { check(ReferenceEquals(e, original.Error), "observer preserves original exception"); }
            check(finished == 2, "one end per call");
            var delayed = new DelayedProbe(); bool cancelled = false; int ends = 0;
            var guarded = (IProbeService)M6aTimingProxy.Wrap(typeof(IProbeService), delayed, (m,a) => (r,e) => ends++,
                () => { if (cancelled) throw new OperationCanceledException(); });
            var pending = guarded.ValueAsync(); cancelled = true;
            check(!pending.IsCompleted, "Cancel retains ownership of in-flight HTTP task");
            delayed.Completion.SetResult(new object());
            try { pending.GetAwaiter().GetResult(); check(false, "late result must not pass"); } catch (OperationCanceledException) { }
            try { guarded.ValueAsync().GetAwaiter().GetResult(); check(false, "new poll must not start"); } catch (OperationCanceledException) { }
            check(delayed.Calls == 1 && ends == 1, "late response rejected and next poll never invokes service");
            check(HttpStage("Lobby-HTTP", "POST", "https://example/v1/lobbies?secret=token") == "Lobby-HTTP/create", "route logs no query/identity");
            var lobby = new Unity.Services.Lobbies.Models.Lobby(data: new Dictionary<string, Unity.Services.Lobbies.Models.DataObject> {
                { "_session_network", new Unity.Services.Lobbies.Models.DataObject(Unity.Services.Lobbies.Models.DataObject.VisibilityOptions.Member, "{\"RelayJoinCode\":\"fixture\"}") }
            });
            check(HasRelayCode(lobby) && !HasRelayCode(null), "same SDK metadata code presence, no code serialized");
            check(MetadataState(lobby) == "code-present" && MetadataState(null) == "absent", "metadata diagnostics distinguish absence");
            var headers = new { Headers = new Dictionary<string, string> { { "X-Request-ID", "abc-123" }, { "Authorization", "secret" }, { "Set-Cookie", "secret" } } };
            check(SafeCorrelation(headers) == "/x-request-id=abc-123", "correlation allowlist excludes credentials");
            // Generate all installed INTERNAL interface proxies too; fail validation on schema mismatch.
            var asm = typeof(ISession).Assembly;
            foreach (string name in new[] { "Unity.Services.Lobbies.Http.IHttpClient", "Unity.Services.Relay.Http.IHttpClient", "Unity.Services.DistributedAuthority.Http.IHttpClient", "Unity.Services.DistributedAuthority.Apis.DistributedAuthority.IDistributedAuthorityApiClient", "Unity.Services.DistributedAuthority.IInternalDaLobbyService" })
                check(M6aTimingProxy.Wrap(asm.GetType(name, true), null, (m, a) => (r, e) => { }) != null, "internal observer proxy " + name);
        }
        public interface IProbeService { Task<object> ValueAsync(); Task<object> FailAsync(); }
        public sealed class DelayedProbe : IProbeService {
            public int Calls; public readonly TaskCompletionSource<object> Completion = new TaskCompletionSource<object>();
            public Task<object> ValueAsync() { Calls++; return Completion.Task; }
            public Task<object> FailAsync() => ValueAsync();
        }
        public sealed class ProbeService : IProbeService {
            public readonly object Value = new object(); public readonly InvalidOperationException Error = new InvalidOperationException("not logged");
            public Task<object> ValueAsync() => Task.FromResult(Value);
            public Task<object> FailAsync() => Task.FromException<object>(Error);
        }
    }
    // Unity Windows build is Mono, not IL2CPP. DispatchProxy requires runtime code generation.
    public class M6aTimingProxy : DispatchProxy
    {
        static bool diagnosticReported;
        static void DiagnosticFailure(Exception e)
        {
            if (diagnosticReported) return; diagnosticReported = true;
            UnityEngine.Debug.LogWarning("[M6a SDK] Diagnostic unavailable: " + M6aConnectionMetrics.DescribeFailure(e));
        }
        object target;
        Func<MethodInfo, object[], Action<object, Exception>> begin;
        Action guard; Func<object, object> transform;
        public static object Wrap(Type contract, object target, Func<MethodInfo, object[], Action<object, Exception>> begin, Action guard = null, Func<object, object> transform = null)
        {
            var create = typeof(DispatchProxy).GetMethod("Create", BindingFlags.Static | BindingFlags.Public).MakeGenericMethod(contract, typeof(M6aTimingProxy));
            var proxy = (M6aTimingProxy)create.Invoke(null, null);
            proxy.target = target; proxy.begin = begin; proxy.guard = guard; proxy.transform = transform; return proxy;
        }
        protected override object Invoke(MethodInfo method, object[] args)
        {
            guard?.Invoke(); // Control failure must not be swallowed as diagnostic failure.
            Action<object, Exception> end;
            try { end = begin(method, args); }
            catch (Exception e) { DiagnosticFailure(e); end = (r, error) => { }; }
            var observedEnd = end;
            end = (r, e) => { try { observedEnd(r, e); } catch (Exception failure) { DiagnosticFailure(failure); } };
            try {
                object task = method.Invoke(target, args);
                return typeof(M6aTimingProxy).GetMethod(nameof(Observe), BindingFlags.Instance | BindingFlags.NonPublic)
                    .MakeGenericMethod(method.ReturnType.GetGenericArguments()[0]).Invoke(this, new[] { task, end });
            } catch (TargetInvocationException e) {
                end(null, e.InnerException); ExceptionDispatchInfo.Capture(e.InnerException).Throw(); throw;
            }
        }
        async Task<T> Observe<T>(Task<T> task, Action<object, Exception> end)
        {
            T result;
            try { result = await task; guard?.Invoke(); if (transform != null) result = (T)transform(result); }
            catch (Exception e) { end(null, e); throw; }
            end(result, null); return result;
        }
    }
}
