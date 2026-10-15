using System;
using UnityEditor;
using UnityEngine;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport;
namespace DodgeDislodge.Editor {
 public static class M6aTimeoutApiProbe {
  static int Timeout(NetworkDriver d) { var settings=d.CurrentSettings; return settings.GetNetworkConfigParameters().disconnectTimeoutMS; }
  public static void Run() {
   GameObject go=null; NetworkDriver driver=default, next=default;
   try {
    go=new GameObject("Offline timeout API probe");
    var transport=go.AddComponent<UnityTransport>();
    transport.DisconnectTimeoutMS=4000;
    using(var settings=transport.GetDefaultNetworkSettings()) driver=NetworkDriver.Create(settings);
    if(driver.Bind(NetworkEndpoint.LoopbackIpv4.WithPort(0))!=0 || driver.Listen()!=0) throw new Exception("Loopback bind/listen failed");
    driver.ScheduleUpdate().Complete();
    if(Timeout(driver)!=4000) throw new Exception("Initial driver mismatch");
    transport.DisconnectTimeoutMS=12000;
    driver.ScheduleUpdate().Complete();
    if(transport.DisconnectTimeoutMS!=12000 || Timeout(driver)!=4000) throw new Exception("Unexpected live update behavior");
    using(var settings=transport.GetDefaultNetworkSettings()) next=NetworkDriver.Create(settings);
    if(Timeout(next)!=12000) throw new Exception("New driver must capture changed setting");
    transport.DisconnectTimeoutMS=4000;
    next.ScheduleUpdate().Complete();
    if(Timeout(next)!=12000) throw new Exception("Unexpected live rollback behavior");
    Debug.Log("[M6a timeout API] PASS: bound driver4s remains4s after setter12s; new driver12s remains12s after setter4s. Initialization-only. OFFLINE settings verification, not Cloud or inactivity-duration test.");
   } catch(Exception e) {Debug.LogException(e);EditorApplication.Exit(1);return;}
   finally {if(next.IsCreated)next.Dispose();if(driver.IsCreated)driver.Dispose();if(go!=null)UnityEngine.Object.DestroyImmediate(go);}
   EditorApplication.Exit(0);
  }
 }
}
