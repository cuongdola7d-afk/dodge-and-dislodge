using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class PenetrationTools {
  public static void Build(){
   HighFlightChecks.Run();M0dRegressionChecks.Run();M2RegressionChecks.Run();M4bRegressionChecks.Run();
   CameraControlsChecks.Run();ChargeMoveJumpChecks.Run();CherryBallTools.Validate();
   Debug.Log("PENETRATION_PHYSICS_INPUT_REGRESSIONS_PASS");M6bCurrentBuildTools.Build();
  }
 }
}
