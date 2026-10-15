using System;
using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using UnityEngine;
namespace DodgeDislodge.Editor {
 // Real UTP 6.6 layers/UDP, local protocol fixture only. No Cloud, DTLS, Auth or GUI claim.
 public static class M6aRelayDrainChecks {
 sealed class RelayFixture : IDisposable {
 public readonly UdpClient Socket=new UdpClient(new IPEndPoint(IPAddress.Loopback,0));
 public readonly byte[] ClientId=Guid.NewGuid().ToByteArray(),HostId=Guid.NewGuid().ToByteArray();
 public IPEndPoint Client,Server; public int Disconnects;
 public ushort Port=>(ushort)((IPEndPoint)Socket.Client.LocalEndPoint).Port;
 byte[] Header(byte type,int length){var data=new byte[length];data[0]=0xDA;data[1]=0x72;data[3]=type;return data;}
 void Send(byte[] data,IPEndPoint endpoint){Socket.Send(data,data.Length,endpoint);}
 public void Poll(){while(Socket.Available>0){IPEndPoint from=null;var data=Socket.Receive(ref from);
 if(from.Equals(Server)){
 var relay=Header(10,data.Length+38);Array.Copy(HostId,0,relay,4,16);Array.Copy(ClientId,0,relay,20,16);relay[36]=(byte)(data.Length>>8);relay[37]=(byte)data.Length;Array.Copy(data,0,relay,38,data.Length);Send(relay,Client);continue;}
 Client=from;if(data.Length<4)throw new Exception("Fixture invalid packet");
 switch(data[3]){
 case 0:Send(Header(1,4),from);break;
 case 3:var accepted=Header(6,36);Array.Copy(HostId,0,accepted,4,16);Array.Copy(ClientId,0,accepted,20,16);Send(accepted,from);break;
 case 9:Disconnects++;break;
 case 10:var body=new byte[data.Length-38];Array.Copy(data,38,body,0,body.Length);Send(body,Server);break;
 }
 }}
 public void Observe(){var timer=Stopwatch.StartNew();while(timer.ElapsedMilliseconds<8){Poll();System.Threading.Thread.Sleep(1);}}
 public void Dispose()=>Socket.Dispose();
 }
 static void Check(bool value,string why){if(!value)throw new Exception("Relay wire fixture: "+why);}
 static int RunOne(int passes){
 using(var relay=new RelayFixture()) {
 var settings=new NetworkSettings();
 var data=new RelayServerData("127.0.0.1",relay.Port,relay.ClientId,new byte[255],new byte[255],new byte[64],false);
 settings.WithRelayParameters(ref data);
 var client=NetworkDriver.Create(settings);var server=NetworkDriver.Create();settings.Dispose();
 try{
 Check(server.Bind(NetworkEndpoint.LoopbackIpv4.WithPort(0))==0&&server.Listen()==0,"native server listen");
 relay.Server=new IPEndPoint(IPAddress.Loopback,server.GetLocalEndpoint().Port);
 var connection=client.Connect();var timer=Stopwatch.StartNew();
 while(client.GetConnectionState(connection)!=NetworkConnection.State.Connected){
 Check(timer.Elapsed.TotalSeconds<8,"native handshake");client.ScheduleUpdate().Complete();relay.Observe();server.ScheduleUpdate().Complete();server.Accept();relay.Observe();
 }
 Check(relay.Disconnects==0,"unexpected prior Relay Disconnect");
 Check(client.Disconnect(connection)==0,"request disconnect");
 for(int pass=0;pass<passes;pass++){client.ScheduleUpdate().Complete();relay.Observe();}
 client.ScheduleFlushSend(default).Complete();relay.Observe();
 int result=relay.Disconnects;client.Dispose();relay.Observe();Check(relay.Disconnects==result,"dispose itself emitted Relay Disconnect");return result;
 }finally{if(client.IsCreated)client.Dispose();if(server.IsCreated)server.Dispose();}
 }}
 public static void Run(){
 Check(RunOne(1)==0,"one update unexpectedly drained lower-layer disconnect");
 Check(RunOne(2)==0,"two updates unexpectedly drained Relay layer");
 Check(RunOne(3)==1,"three updates did not emit exactly one Relay DISCONNECT");
 UnityEngine.Debug.Log("[M6a Relay wire] PASS real UTP/local UDP: after disconnect, one/two driver updates emit0 Relay DISCONNECT; three emit exactly1 before dispose. Local Relay protocol fixture, NOT Cloud/DTLS/GUI.");
 }
 }}
