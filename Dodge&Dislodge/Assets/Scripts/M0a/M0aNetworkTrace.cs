using System;using System.Reflection;using UnityEngine;using Unity.Netcode;using Unity.Netcode.Transports.UTP;using Unity.Services.Multiplayer;using Unity.Networking.Transport;using Unity.Networking.Transport.Relay;
namespace DodgeDislodge.M0a {
 // Event-only trace. Never serialize network metadata, connect payloads, Relay keys or tokens.
 public sealed class M0aNetworkTrace:MonoBehaviour {
 public string ProcessTag{get;}=Guid.NewGuid().ToString("N").Substring(0,8);
 public int Attempt{get;private set;}public string Kind{get;private set;}="idle";
 NetworkTransport observed; NetworkTransport.TransportEventDelegate transportEvent;
 bool transportConnectedSeen, ngoConnectedSeen; int transportEvents;
 public bool AllocationRejected { get; private set; }
 double sampleAt; int startupSamples; float maximumFrameSeconds;
 public void Begin(string kind){DetachTransport();Attempt++;Kind=kind;AllocationRejected=false;transportConnectedSeen=false;ngoConnectedSeen=false;transportEvents=0;startupSamples=0;sampleAt=0;maximumFrameSeconds=0;Step("attempt-begin");}
 public void ObserveTransport(){var current=GetComponent<NetworkManager>()?.NetworkConfig?.NetworkTransport;if(current==observed)return;DetachTransport();observed=current;if(observed==null)return;int attempt=Attempt;var source=observed;
 transportEvent=(kind,id,payload,time)=>{if(kind==Unity.Netcode.NetworkEvent.Data)return;if(attempt==Attempt&&kind==Unity.Netcode.NetworkEvent.Connect)transportConnectedSeen=true;if(++transportEvents>32)return;Step($"transport-{kind}/sourceAttempt={attempt}/sourceComponent={source.GetEntityId()}/client={id}/receivedAt={time:F3}/current={attempt==Attempt}/nativeReason={(kind==Unity.Netcode.NetworkEvent.Disconnect?source.DisconnectEvent.ToString():"not-disconnect")}");};observed.OnTransportEvent+=transportEvent;}
 void DetachTransport(){if(observed!=null&&transportEvent!=null)observed.OnTransportEvent-=transportEvent;observed=null;transportEvent=null;}
 void Update(){
 var n=GetComponent<NetworkManager>();
 if(observed==null||n==null||!n.IsListening||n.IsConnectedClient||n.ShutdownInProgress)return;
 maximumFrameSeconds=Mathf.Max(maximumFrameSeconds,Time.unscaledDeltaTime);
 if(startupSamples>=6||Time.realtimeSinceStartupAsDouble<sampleAt)return;
 sampleAt=Time.realtimeSinceStartupAsDouble+.5;startupSamples++;
 Step($"startup-sample/{startupSamples}/frame={Time.frameCount}/maxFrameMS={maximumFrameSeconds*1000:F1}/focused={Application.isFocused}/runInBackground={Application.runInBackground}");
 }
 void OnApplicationFocus(bool focus){if(Attempt>0)Step("application-focus="+focus+"/runInBackground="+Application.runInBackground);}
 void OnDestroy()=>DetachTransport();
 // Capture the native reason before NGO/SDK shutdown can reset or replace the transport.
 public void ClientConnected(ulong client,ISession session){ngoConnectedSeen=true;Step("NGO-connected/client="+client,session);}
 public void ClientDisconnected(ulong client,ISession session){var n=GetComponent<NetworkManager>();var t=n?.NetworkConfig?.NetworkTransport;
 if(t is UnityTransport utp && utp.GetNetworkDriver().IsCreated && utp.GetNetworkDriver().GetRelayConnectionStatus()==RelayConnectionStatus.AllocationInvalid) AllocationRejected=true;
 Step($"NGO-disconnected/client={client}/nativeReason={t?.DisconnectEvent}/ngoReasonPresent={!string.IsNullOrEmpty(n?.DisconnectReason)}",session);}
 public void Step(string step,ISession session=null){var n=GetComponent<NetworkManager>();DodgeDislodge.M6a.M6aConnectionMetrics.NetworkStep(step,Attempt,n?.LocalClientId??0);var t=n?.NetworkConfig?.NetworkTransport;
 if(t is UnityTransport live && live.GetNetworkDriver().IsCreated && live.GetNetworkDriver().GetRelayConnectionStatus()==RelayConnectionStatus.AllocationInvalid) AllocationRejected=true;
 Debug.Log($"[DD NET] utc={DateTime.UtcNow:O} rt={Time.realtimeSinceStartupAsDouble:F3} process={ProcessTag} attempt={Attempt} kind={Kind} step={step} {M0c.M0cSdkNetworkBridge.DescribeSession(session)} handshake transportConnectSeen={transportConnectedSeen} ngoConnectedSeen={ngoConnectedSeen} NGO listening={n?.IsListening} connected={n?.IsConnectedClient} shutdown={n?.ShutdownInProgress} clientRole={n?.IsClient} serverRole={n?.IsServer} transport={t?.GetType().Name} component={t?.GetEntityId()} {Transport(t as UnityTransport)}");}
 public void Configuration(NetworkConfiguration c){var d=c.RelayServerData;Step($"SDK-configuration type={c.Type} role={c.Role} relayEndpoint={d.Endpoint} allocationTag={d.AllocationId.GetHashCode():X8} secure={d.IsSecure} websocket={d.IsWebSocket}");}
 static string Transport(UnityTransport t){if(t==null)return "";try{var f=typeof(UnityTransport).GetField("m_RelayServerData",BindingFlags.Instance|BindingFlags.NonPublic);var d=f?.GetValue(t);var type=d?.GetType();var driver=t.GetNetworkDriver();var state=driver.IsCreated ? driver.GetRelayConnectionStatus().ToString() : "no-driver";var stats=driver.GetStatistics();string native="nativeSettings=no-driver";if(driver.IsCreated){var settings=driver.CurrentSettings;var config=settings.GetNetworkConfigParameters();native=$"nativeDisconnectMS={config.disconnectTimeoutMS} nativeConnectMS={config.connectTimeoutMS} nativeAttempts={config.maxConnectAttempts}";}return $"localEndpoint={t.GetLocalEndpoint()} rxPackets={stats.RxTotalPackets} txPackets={stats.TxTotalPackets} rxBytes={stats.RxTotalBytes} txBytes={stats.TxTotalBytes} {native} driverCreated={driver.IsCreated} relayStatus={state} serverTransportId={t.ServerClientId} connectMS={t.ConnectTimeoutMS} attempts={t.MaxConnectAttempts} disconnectMS={t.DisconnectTimeoutMS} relayEndpoint={type?.GetField("Endpoint")?.GetValue(d)} allocationTag={type?.GetField("AllocationId")?.GetValue(d)?.GetHashCode():X8}";}catch{return "transportDiagnostics=unavailable";}}
 }
}
