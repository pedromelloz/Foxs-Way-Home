using UnityEngine;
using UnityEditor;
using System.IO;
[InitializeOnLoad]
public static class GerarChavePortao {
 const string pasta="Assets/_Projeto/Prefabs/";
 static GerarChavePortao(){EditorApplication.delayCall+=Gerar;}
 [MenuItem("Foxs Way Home/Gerar chave e portao")]
 public static void Gerar(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)return;
 Criar(true); Criar(false);
 }
 static void Criar(bool chave){
 string nome=chave?"ChaveFase":"PortaoFase", prefab=pasta+nome+".prefab", png=pasta+nome+".png";
 if(File.Exists(prefab))return;
 int w=chave?32:48,h=chave?32:96;
 var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
 for(int y=0;y<h;y++)for(int x=0;x<w;x++){
 Color cor=Color.clear;
 if(chave){
 int dx=x-9,dy=y-20,d=dx*dx+dy*dy;
 bool anel=d<=49&&d>=12, haste=x>=9&&x<=13&&y>=5&&y<=17, dentes=x>=13&&x<=20&&(y>=5&&y<=8||y>=11&&y<=13);
 if(anel||haste||dentes)cor=new Color32(218,153,38,255);
 if(anel&&dy>1||haste&&x==10||dentes&&y==8)cor=new Color32(255,222,105,255);
 }else{
 if(x>=2&&x<w-2&&y>=1&&y<h-1){
 int v=(x*13+y*7)%19;
 cor=new Color32((byte)(91+v),(byte)(57+v),(byte)(35+v),255);
 if(x%9==2)cor=new Color32(49,32,23,255);
 if(y<8||y>h-12||y>=42&&y<=49)cor=new Color32(70,43,27,255);
 if(y>h-15+(x*7%9)||y<4+x%5)cor=new Color32((byte)(44+v),(byte)(80+v),(byte)(35+v),255);
 if((y==45||y==88)&&x%9==5)cor=new Color32(165,151,112,255);
 }}
 tex.SetPixel(x,y,cor);}
 tex.Apply(); File.WriteAllBytes(png,tex.EncodeToPNG()); Object.DestroyImmediate(tex);
 AssetDatabase.ImportAsset(png,ImportAssetOptions.ForceSynchronousImport);
 var imp=(TextureImporter)AssetImporter.GetAtPath(png);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.spritePixelsPerUnit=32;imp.filterMode=FilterMode.Point;imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.alphaIsTransparency=true;imp.SaveAndReimport();
 var go=new GameObject(nome);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(png);sr.sortingLayerName="Background";sr.sortingOrder=12;
 var c=go.AddComponent<BoxCollider2D>();c.size=chave?new Vector2(.75f,.75f):new Vector2(1.375f,2.94f);c.isTrigger=chave;
 if(chave)go.AddComponent<ChaveFase>();else go.AddComponent<PortaoFase>();
 PrefabUtility.SaveAsPrefabAsset(go,prefab);Object.DestroyImmediate(go);AssetDatabase.SaveAssets();
 }
}