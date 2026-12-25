using UnityEngine;
using UnityEditor;

public class SetupLoop : AssetPostprocessor {
 void OnPreprocessTexture(){
  if(!assetPath.Contains("/Loopbound/Art/"))return;
  var imp=(TextureImporter)assetImporter;
  imp.npotScale=TextureImporterNPOTScale.None;imp.mipmapEnabled=assetPath.EndsWith("/Pip.png")||assetPath.EndsWith("/Hero.png");
  if(imp.mipmapEnabled)imp.filterMode=FilterMode.Trilinear;
  imp.alphaIsTransparency=true;imp.wrapMode=TextureWrapMode.Clamp;imp.maxTextureSize=2048;imp.textureCompression=TextureImporterCompression.Uncompressed;
  imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings{name="WebGL",overridden=true,maxTextureSize=2048,format=TextureImporterFormat.BC7,compressionQuality=100});
 }
 void OnPreprocessAudio(){
  if(!assetPath.Contains("/Loopbound/Music/"))return;
  var imp=(AudioImporter)assetImporter;
  var settings=imp.defaultSampleSettings;settings.loadType=AudioClipLoadType.Streaming;settings.quality=.85f;imp.defaultSampleSettings=settings;
  settings.loadType=AudioClipLoadType.CompressedInMemory;settings.compressionFormat=AudioCompressionFormat.AAC;imp.SetOverrideSampleSettings("WebGL",settings);
 }
}
