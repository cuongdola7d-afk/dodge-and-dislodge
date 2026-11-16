using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
namespace DodgeDislodge.Editor {
 // One folder per visual change under M6bDebugCapture.PreviewFolder:
 //   <NNN>_<YYYY-MM-DD>_<mo-ta-khong-dau>/  truoc_<goc>.png  sau_<goc>.png  nhap_<ten>_<goc>.png  A_<goc>.png ...
 //   SO-SANH_<goc>.png (built by tools/testing/make_comparison.py)  GHI-CHU.txt (written by hand)
 // Capture tools never overwrite an image: an existing file name is skipped and reported.
 public static class PreviewFolders {
  public const string Usage="<NNN_YYYY-MM-DD_mo-ta> <truoc|sau|A|B|C|D|nhap_ten>";
  public static string Root=>DodgeDislodge.M6b.M6bDebugCapture.PreviewFolder;
  public static bool ValidFolder(string name)=>Regex.IsMatch(name??"",@"^\d{3}_\d{4}-\d{2}-\d{2}_[A-Za-z0-9][A-Za-z0-9-]{0,59}$");
  public static bool ValidPhase(string phase)=>Regex.IsMatch(phase??"",@"^(truoc|sau|[A-D]|nhap_[a-z0-9][a-z0-9-]{0,29})$");
  public static string Ensure(string folder){string path=Path.Combine(Root,folder);Directory.CreateDirectory(path);return path;}
  public static string ImagePath(string folderPath,string phase,string angle)=>Path.Combine(folderPath,phase+"_"+angle+".png");
  // Labelled side-by-side sheets. Uses the Python + Pillow already on the main PC; if it is missing the sheets are
  // simply not built and the reason is returned for the .result file.
  public static string BuildSheets(string folderPath){
   try{
    string script=Path.GetFullPath(Path.Combine(Application.dataPath,"../../tools/testing/make_comparison.py"));
    if(!File.Exists(script))return "SHEETS skipped: "+script+" not found";
    var info=new System.Diagnostics.ProcessStartInfo("python","\""+script+"\" \""+folderPath+"\""){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};
    using(var process=System.Diagnostics.Process.Start(info)){
     string output=process.StandardOutput.ReadToEnd(),error=process.StandardError.ReadToEnd();
     if(!process.WaitForExit(120000)){try{process.Kill();}catch(Exception){}return "SHEETS skipped: make_comparison.py timed out";}
     return process.ExitCode==0?"SHEETS "+output.Trim().Replace("\r","").Replace("\n"," | "):"SHEETS failed (exit "+process.ExitCode+"): "+error.Trim();
    }
   }catch(Exception e){return "SHEETS skipped: "+e.Message+" (run python tools/testing/make_comparison.py \"<folder>\" by hand)";}
  }
 }
}
