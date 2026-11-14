using System;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    // Build the saved, approved scene as-is; never regenerate player or scene assets.
    [InitializeOnLoad]
    public static class M6bCurrentBuildTools
    {
        const string Request = "Temp/M6bCurrentBuild.request";
        const string Result = "Temp/M6bCurrentBuild.result";
        static M6bCurrentBuildTools() { EditorApplication.update += PollRequest; }
        static void PollRequest()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer || !File.Exists(Request)) return;
            string output = File.ReadAllText(Request).Trim();
            File.Delete(Request);
            try
            {
                string builds = Path.GetFullPath("Builds") + Path.DirectorySeparatorChar;
                if (!Path.GetFullPath(output).StartsWith(builds, StringComparison.OrdinalIgnoreCase))
                    throw new BuildFailedException("Requested output must be a new folder inside Builds.");
                File.WriteAllText(Result, "BUILDING " + output);
                BuildTo(output);
                File.WriteAllText(Result, "PASS " + Path.GetFullPath(output));
            }
            catch (Exception e) { File.WriteAllText(Result, "FAIL " + e); Debug.LogException(e); }
        }
        [MenuItem("Dodge & Dislodge/M6b/Build current saved scene (new folder)")]
        public static void Build()
        {
            string directory = "Builds/M6bWindows_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-dd-build-output") directory = args[i + 1];
            BuildTo(directory);
        }
        public static void BuildTo(string directory)
        {
            M1CrouchRegressionChecks.Run();
            M6bProjectTools.Validate();
            directory = Path.GetFullPath(directory);
            if (Directory.Exists(directory)) throw new BuildFailedException("Output already exists: " + directory);
            Directory.CreateDirectory(directory);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { M6bProjectTools.ScenePath },
                locationPathName = Path.Combine(directory, "DodgeDislodge.exe"),
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("M6b current-source build: " + report.summary.result);
            string assembly = Path.Combine(directory, "DodgeDislodge_Data/Managed/Assembly-CSharp.dll");
            string manifest = "M6b current saved scene\nUTC=" + DateTime.UtcNow.ToString("O") +
                "\nUnity=" + Application.unityVersion + "\nBuildGUID=" + report.summary.guid +
                "\nScene=" + M6bProjectTools.ScenePath +
                "\nMovementWireSchema=CrouchState (NOT compatible with legacy Crouched bool builds)" +
                "\nHighTrajectory=Level attack until first wall, then gravity; Free impact response unchanged" +
                "\nBallRulesSourceSHA256=" + Hash("Assets/Scripts/M0d/M0dBallRules.cs") +
                "\nAssemblyCSharpSHA256=" + Hash(assembly) +
                "\nMovementSnapshotSourceSHA256=" + Hash("Assets/Scripts/M1/M1MovementSnapshot.cs") +
                "\nCrouchStateSourceSHA256=" + Hash("Assets/Scripts/M1/M1CrouchState.cs") +
                "\nAppearanceSourceSHA256=" + Hash("Assets/Scripts/M1/M1AppearanceStore.cs") +
                "\nHairCatalogSHA256=" + Hash("Assets/Resources/HairCosmeticCatalog.asset") +
                "\nAccessoryCatalogSHA256=" + Hash("Assets/Resources/AccessoryCatalog.asset") +
                "\nFrontendTreeSHA256=" + Hash("Assets/M6a/UI/Frontend.uxml") +
                "\nRagdollSchema=10 physical parts; CharacterChoice byte + owner OutfitId/HairId/AccessoryId FixedString64 on player identity; M6b ProtocolVersion=" + M6bProjectTools.ProtocolVersion + "; incompatible with older character identity builds" +
                "\nSessionFlowRevision=" + (Resources.Load<TextAsset>("SessionFlowRevision")?.text.Trim()??"not stamped") +
                "\nCopy the ENTIRE output folder to both PCs. Create a new room; do not mix old and new players (including older HIGH behavior)." +
                "\nBuild and offline serialization checks passed; two-PC Relay acceptance remains separate.\n";
            File.WriteAllText(Path.Combine(directory, "M6b-build.txt"), manifest);
            Debug.Log("[M6b current] BUILD PASS " + directory + "\n" + manifest);
        }
        static string Hash(string path)
        {
            using (var hash = SHA256.Create())
            using (var stream = File.OpenRead(path))
                return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }
    }
}
