using System;
using UnityEngine;
namespace DodgeDislodge.M1 {
 [CreateAssetMenu(menuName="Dodge & Dislodge/Art/Male expression trial")]
 public sealed class M1ExpressionSettings:ScriptableObject {
  public bool Enabled;
  public Mesh OriginalBody,ExpressionBody;
  public float BlinkSeconds=.15f,MinimumRest=3,MaximumRest=6;
  public float BreathMeters=.0025f,SwayMeters=.001f,BreathPeriod=4.2f;
  public float GazeDegrees=20,GazeSmoothSeconds=.12f,IdleBlendSeconds=.2f;
  public static M1ExpressionSettings Current {get;private set;}
  static M1ExpressionSettings female;
  public static M1ExpressionSettings ForCharacter(byte choice)=>choice==1?(female?female:female=Resources.Load<M1ExpressionSettings>("FemaleExpressionSettings")):Current;
  public static bool TrialEnabled {get;private set;}
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
  static void Boot(){Current=Resources.Load<M1ExpressionSettings>("MaleExpressionSettings");string mode=DodgeDislodge.M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-expression","");TrialEnabled=mode=="on"||(mode==""&&Current&&Current.Enabled);}
  public static void SetTrial(bool enabled){TrialEnabled=enabled;}
 }
}
