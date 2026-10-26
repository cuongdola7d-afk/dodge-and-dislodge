using System;using Unity.Collections;using Unity.Netcode;using UnityEngine;using DodgeDislodge.M1;
namespace DodgeDislodge.M4b {
public enum M4bKind:byte {None,Glove,Glue,Heal}
public enum M4bAction:byte {Use,PlaceGlue,CancelHeal,ChargeStart,ChargeStop,Drop,AimGlue,CancelGlue}
public struct M4bItem:INetworkSerializable,IEquatable<M4bItem> {
 public ulong Id;
 public M4bKind Kind;
 public bool DropBudgetStarted;
 public double DropRemaining;
 public bool Exists=>Id!=0&&Kind!=M4bKind.None;
 public void NetworkSerialize<T>(BufferSerializer<T> s)where T:IReaderWriter{
s.SerializeValue(ref Id);
s.SerializeValue(ref Kind);s.SerializeValue(ref DropBudgetStarted);s.SerializeValue(ref DropRemaining);
}
 public bool Equals(M4bItem b)=>Id.Equals(b.Id)&&Kind.Equals(b.Kind)&&DropBudgetStarted==b.DropBudgetStarted&&DropRemaining==b.DropRemaining;
}
public struct M4bPeer:INetworkSerializable,IEquatable<M4bPeer> {
 public M4bItem Q;
 public M4bItem E;
 public bool Glove;
 public bool Charging;
 public bool GlueAiming;
 public ulong GlueItem,GlueBody;
 public int GlueCell;
 public bool Healing;
 public int HealCell;
 public ulong HealItem;
 public ulong HealBody;
 public double HealDeadline;
 public ulong HealStopId;
 public M1MovementSnapshot HealStopMotion;
 public ulong Client;
 public ulong Sequence;
 public FixedString64Bytes LastReason;
 public M4bItem Item(int cell)=>cell==0?Q:E;public void Set(int cell,M4bItem item){if(cell==0)Q=item;else E=item;}
 public void NetworkSerialize<T>(BufferSerializer<T> s)where T:IReaderWriter{
s.SerializeValue(ref Q);
s.SerializeValue(ref E);
s.SerializeValue(ref Glove);
s.SerializeValue(ref Charging);
s.SerializeValue(ref GlueAiming);s.SerializeValue(ref GlueItem);s.SerializeValue(ref GlueBody);s.SerializeValue(ref GlueCell);
s.SerializeValue(ref Healing);
s.SerializeValue(ref HealCell);
s.SerializeValue(ref HealItem);
s.SerializeValue(ref HealBody);
s.SerializeValue(ref HealDeadline);s.SerializeValue(ref HealStopId);s.SerializeValue(ref HealStopMotion);
s.SerializeValue(ref Client);
s.SerializeValue(ref Sequence);
s.SerializeValue(ref LastReason);
}
 public bool Equals(M4bPeer b)=>GlueAiming==b.GlueAiming&&GlueItem==b.GlueItem&&GlueBody==b.GlueBody&&GlueCell==b.GlueCell&&Q.Equals(b.Q)&&E.Equals(b.E)&&Glove.Equals(b.Glove)&&Charging.Equals(b.Charging)&&Healing.Equals(b.Healing)&&HealCell.Equals(b.HealCell)&&HealItem.Equals(b.HealItem)&&HealBody.Equals(b.HealBody)&&HealDeadline.Equals(b.HealDeadline)&&HealStopId==b.HealStopId&&HealStopMotion.Equals(b.HealStopMotion)&&Client.Equals(b.Client)&&Sequence.Equals(b.Sequence)&&LastReason.Equals(b.LastReason);
}
public struct M4bDrop:INetworkSerializable,IEquatable<M4bDrop> {
 public M4bItem Item;
 public int Side;
 public Vector3 Position;
 public double ExpiresAt;
 public void NetworkSerialize<T>(BufferSerializer<T> s)where T:IReaderWriter{
s.SerializeValue(ref Item);
s.SerializeValue(ref Side);
s.SerializeValue(ref Position);
s.SerializeValue(ref ExpiresAt);
}
 public bool Equals(M4bDrop b)=>Item.Equals(b.Item)&&Side.Equals(b.Side)&&Position.Equals(b.Position)&&ExpiresAt.Equals(b.ExpiresAt);
}
public struct M4bZone:INetworkSerializable,IEquatable<M4bZone> {
 public ulong Id;
 public int Placer;
 public Vector3 Center;
 public Vector3 Start,Aim;
 public ulong Body;
 public double ReleaseAt,ImpactAt;
 public float ArcHeight,FlightSeconds;
 public bool Released;
 public bool Active(double game)=>Id!=0&&game>=ImpactAt&&game<ExpiresAt&&(Released||FlightSeconds<=0);
 public double ExpiresAt;
 public void NetworkSerialize<T>(BufferSerializer<T> s)where T:IReaderWriter{
s.SerializeValue(ref Id);
s.SerializeValue(ref Placer);
s.SerializeValue(ref Center);s.SerializeValue(ref Start);s.SerializeValue(ref Aim);s.SerializeValue(ref Body);s.SerializeValue(ref ReleaseAt);s.SerializeValue(ref ImpactAt);s.SerializeValue(ref ArcHeight);s.SerializeValue(ref FlightSeconds);s.SerializeValue(ref Released);
s.SerializeValue(ref ExpiresAt);
}
 public bool Equals(M4bZone b)=>Start==b.Start&&Aim==b.Aim&&Body==b.Body&&ReleaseAt==b.ReleaseAt&&ImpactAt==b.ImpactAt&&ArcHeight==b.ArcHeight&&FlightSeconds==b.FlightSeconds&&Released==b.Released&&Id.Equals(b.Id)&&Placer.Equals(b.Placer)&&Center.Equals(b.Center)&&ExpiresAt.Equals(b.ExpiresAt);
}
public struct M4bParameters:INetworkSerializable,IEquatable<M4bParameters> {
 public float SpawnSeconds;
 public float Lifetime;
 public float DroppedLifetime;
 public float PickupRange;
 public float ItemRadius;
 public float Inset;
 public int Attempts;
 public float GloveMultiplier;
 public float GloveCharge;
 public float GlueReleaseDelay,GlueArcBase,GlueArcPerMeter,GlueArcMax,GlueFlightMin,GlueFlightMax,GlueFlightSpeed;
 public float GlueRadius;
 public float GlueSeconds;
 public float GlueSlow;
 public float HealSeconds;
 public float HalfWidth;
 public float HalfDepth;
 public void NetworkSerialize<T>(BufferSerializer<T> s)where T:IReaderWriter{
s.SerializeValue(ref SpawnSeconds);
s.SerializeValue(ref Lifetime);s.SerializeValue(ref DroppedLifetime);
s.SerializeValue(ref PickupRange);
s.SerializeValue(ref ItemRadius);
s.SerializeValue(ref Inset);
s.SerializeValue(ref Attempts);
s.SerializeValue(ref GloveMultiplier);
s.SerializeValue(ref GloveCharge);
s.SerializeValue(ref GlueReleaseDelay);s.SerializeValue(ref GlueArcBase);s.SerializeValue(ref GlueArcPerMeter);s.SerializeValue(ref GlueArcMax);s.SerializeValue(ref GlueFlightMin);s.SerializeValue(ref GlueFlightMax);s.SerializeValue(ref GlueFlightSpeed);
s.SerializeValue(ref GlueRadius);
s.SerializeValue(ref GlueSeconds);
s.SerializeValue(ref GlueSlow);
s.SerializeValue(ref HealSeconds);
s.SerializeValue(ref HalfWidth);
s.SerializeValue(ref HalfDepth);
}
 public bool Equals(M4bParameters b)=>GlueReleaseDelay==b.GlueReleaseDelay&&GlueArcBase==b.GlueArcBase&&GlueArcPerMeter==b.GlueArcPerMeter&&GlueArcMax==b.GlueArcMax&&GlueFlightMin==b.GlueFlightMin&&GlueFlightMax==b.GlueFlightMax&&GlueFlightSpeed==b.GlueFlightSpeed&&SpawnSeconds.Equals(b.SpawnSeconds)&&Lifetime.Equals(b.Lifetime)&&DroppedLifetime.Equals(b.DroppedLifetime)&&PickupRange.Equals(b.PickupRange)&&ItemRadius.Equals(b.ItemRadius)&&Inset.Equals(b.Inset)&&Attempts.Equals(b.Attempts)&&GloveMultiplier.Equals(b.GloveMultiplier)&&GloveCharge.Equals(b.GloveCharge)&&GlueRadius.Equals(b.GlueRadius)&&GlueSeconds.Equals(b.GlueSeconds)&&GlueSlow.Equals(b.GlueSlow)&&HealSeconds.Equals(b.HealSeconds)&&HalfWidth.Equals(b.HalfWidth)&&HalfDepth.Equals(b.HalfDepth);
}
public struct M4bSnapshot:INetworkSerializable,IEquatable<M4bSnapshot> {
 public bool Enabled;
 public int Round;
 public ulong MatchGeneration;
 public ulong NextId;
 public ulong Wave;
 public ulong Skipped;
 public double NextSpawnAt;
 public M4bParameters Parameters;
 public M4bPeer Left;
 public M4bPeer Right;
 public M4bDrop Drop0;
 public M4bDrop Drop1;
 public M4bDrop Drop2;
 public M4bDrop Drop3;
 public M4bDrop Drop4;
 public M4bDrop Drop5;
 public const int DropCapacity=6, SideCapacity=3;
 public M4bZone Zone0;
 public M4bZone Zone1;
 public M4bZone Zone2;
 public M4bZone Zone3;
 public M4bZone Zone4;
 public M4bZone Zone5;
 public M4bZone Zone6;
 public M4bZone Zone7;
 public M4bZone Zone8;
 public M4bZone Zone9;
 public M4bZone Zone10;
 public M4bZone Zone11;
 public M4bZone Zone12;
 public M4bZone Zone13;
 public M4bZone Zone14;
 public M4bZone Zone15;
 public M4bPeer Peer(int slot)=>slot==0?Left:Right;public void SetPeer(int slot,M4bPeer p){if(slot==0)Left=p;else Right=p;}
 public M4bDrop Drop(int i){switch(i){case 0:return Drop0;case 1:return Drop1;case 2:return Drop2;case 3:return Drop3;case 4:return Drop4;case 5:return Drop5;default:throw new ArgumentOutOfRangeException();}}
 public void SetDrop(int i,M4bDrop v){switch(i){case 0:Drop0=v;break;case 1:Drop1=v;break;case 2:Drop2=v;break;case 3:Drop3=v;break;case 4:Drop4=v;break;case 5:Drop5=v;break;default:throw new ArgumentOutOfRangeException();}}
 public M4bZone Zone(int i){switch(i){case 0:return Zone0;case 1:return Zone1;case 2:return Zone2;case 3:return Zone3;case 4:return Zone4;case 5:return Zone5;case 6:return Zone6;case 7:return Zone7;case 8:return Zone8;case 9:return Zone9;case 10:return Zone10;case 11:return Zone11;case 12:return Zone12;case 13:return Zone13;case 14:return Zone14;case 15:return Zone15;default:throw new ArgumentOutOfRangeException();}}
 public void SetZone(int i,M4bZone v){switch(i){case 0:Zone0=v;break;case 1:Zone1=v;break;case 2:Zone2=v;break;case 3:Zone3=v;break;case 4:Zone4=v;break;case 5:Zone5=v;break;case 6:Zone6=v;break;case 7:Zone7=v;break;case 8:Zone8=v;break;case 9:Zone9=v;break;case 10:Zone10=v;break;case 11:Zone11=v;break;case 12:Zone12=v;break;case 13:Zone13=v;break;case 14:Zone14=v;break;case 15:Zone15=v;break;default:throw new ArgumentOutOfRangeException();}}
 public int Count(int side){int n=0;for(int i=0;i<DropCapacity;i++)if(Drop(i).Item.Exists&&Drop(i).Side==side)n++;return n;}
 public void NetworkSerialize<T>(BufferSerializer<T> s)where T:IReaderWriter{
s.SerializeValue(ref Enabled);
s.SerializeValue(ref Round);
s.SerializeValue(ref MatchGeneration);
s.SerializeValue(ref NextId);
s.SerializeValue(ref Wave);
s.SerializeValue(ref Skipped);
s.SerializeValue(ref NextSpawnAt);
s.SerializeValue(ref Parameters);
s.SerializeValue(ref Left);
s.SerializeValue(ref Right);
s.SerializeValue(ref Drop0);
s.SerializeValue(ref Drop1);
s.SerializeValue(ref Drop2);
s.SerializeValue(ref Drop3);s.SerializeValue(ref Drop4);s.SerializeValue(ref Drop5);
s.SerializeValue(ref Zone0);
s.SerializeValue(ref Zone1);
s.SerializeValue(ref Zone2);
s.SerializeValue(ref Zone3);
s.SerializeValue(ref Zone4);
s.SerializeValue(ref Zone5);
s.SerializeValue(ref Zone6);
s.SerializeValue(ref Zone7);
s.SerializeValue(ref Zone8);
s.SerializeValue(ref Zone9);
s.SerializeValue(ref Zone10);
s.SerializeValue(ref Zone11);
s.SerializeValue(ref Zone12);
s.SerializeValue(ref Zone13);
s.SerializeValue(ref Zone14);
s.SerializeValue(ref Zone15);
}
 public bool Equals(M4bSnapshot b)=>Enabled.Equals(b.Enabled)&&Round.Equals(b.Round)&&MatchGeneration.Equals(b.MatchGeneration)&&NextId.Equals(b.NextId)&&Wave.Equals(b.Wave)&&Skipped.Equals(b.Skipped)&&NextSpawnAt.Equals(b.NextSpawnAt)&&Parameters.Equals(b.Parameters)&&Left.Equals(b.Left)&&Right.Equals(b.Right)&&Drop0.Equals(b.Drop0)&&Drop1.Equals(b.Drop1)&&Drop2.Equals(b.Drop2)&&Drop3.Equals(b.Drop3)&&Drop4.Equals(b.Drop4)&&Drop5.Equals(b.Drop5)&&Zone0.Equals(b.Zone0)&&Zone1.Equals(b.Zone1)&&Zone2.Equals(b.Zone2)&&Zone3.Equals(b.Zone3)&&Zone4.Equals(b.Zone4)&&Zone5.Equals(b.Zone5)&&Zone6.Equals(b.Zone6)&&Zone7.Equals(b.Zone7)&&Zone8.Equals(b.Zone8)&&Zone9.Equals(b.Zone9)&&Zone10.Equals(b.Zone10)&&Zone11.Equals(b.Zone11)&&Zone12.Equals(b.Zone12)&&Zone13.Equals(b.Zone13)&&Zone14.Equals(b.Zone14)&&Zone15.Equals(b.Zone15);
}
}
