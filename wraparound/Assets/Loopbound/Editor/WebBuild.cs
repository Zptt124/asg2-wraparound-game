using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Unity.exe -batchmode -quit -projectPath wraparound -buildTarget WebGL -executeMethod WebBuild.Run -webOutput <folder>
public static class WebBuild {
 public static void Run(){
  var args=System.Environment.GetCommandLineArgs();
  int at=System.Array.IndexOf(args,"-webOutput");
  string output=at>=0?args[at+1]:"Builds/Web/play";
  PlayerSettings.WebGL.template="PROJECT:Loopbound";
  PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
  PlayerSettings.WebGL.decompressionFallback=true;
  PlayerSettings.WebGL.nameFilesAsHashes=true;
  PlayerSettings.WebGL.dataCaching=true;
  PlayerSettings.WebGL.exceptionSupport=WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
  PlayerSettings.runInBackground=true;
  EditorUserBuildSettings.webGLBuildSubtarget=WebGLTextureSubtarget.DXT;
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
   scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
   locationPathName=output,target=BuildTarget.WebGL,targetGroup=BuildTargetGroup.WebGL});
  Debug.Log("WEB BUILD "+report.summary.result+" size="+report.summary.totalSize+" errors="+report.summary.totalErrors);
  EditorApplication.Exit(report.summary.result==BuildResult.Succeeded?0:1);
 }
}
