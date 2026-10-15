using System;
using DodgeDislodge.M0a;
namespace DodgeDislodge.M6a {
 // Opt-in lobby-only experiment. The native driver keeps this policy until disposal.
 public static class M6aJoinDiagnostic {
  public const string MemberKey="dd_join_diagnostic";
  static readonly string Argument=M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-join-timeout-ms","");
  public static bool Enabled=>Argument.Length!=0;
  public static int Parse(string value) {
   if(string.IsNullOrEmpty(value)||value=="4000")return 4000;
   if(value=="12000")return 12000;
   throw new ArgumentException("-dd-join-timeout-ms accepts only 4000 or 12000 (lobby-only diagnostic).");
  }
  public static int DisconnectMs=>Parse(Argument);
  public static bool BlocksMatch {
   get {
    if(Enabled)return true;
    var session=M0aSessionController.Instance?.Session;
    if(session!=null)foreach(var p in session.Players)
     if(p.Properties.TryGetValue(MemberKey,out var value)&&value.Value=="1")return true;
    return false;
   }
  }
  public static string Label=>Enabled ? $"JOIN DIAGNOSTIC {DisconnectMs/1000}s / 4 attempts — Ready/Playing locked; restart without flag to play."
   : "JOIN DIAGNOSTIC peer in room — Ready/Playing locked.";
 }
}
