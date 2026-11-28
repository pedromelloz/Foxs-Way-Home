using UnityEngine;
using UnityEditor;
using System.IO;
[InitializeOnLoad]
public static class GerarPlataformasMusgo {
 const string pasta="Assets/_Projeto/Prefabs/";
 static GerarPlataformasMusgo(){EditorApplication.delayCall+=Gerar;}
 [MenuItem("Foxs Way Home/Gerar plataformas de musgo")]
 public static void Gerar(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)return;
 var tex=new Texture2D(2,2);
 if(!tex.LoadImage(File.ReadAllBytes("Assets/_Projeto/Editor/PlataformasMusgo.png"))){Object.DestroyImmediate(tex);return;}
 Criar(tex,"PlataformaPequena",46,51,48,23,19,40);
 Criar(tex,"PlataformaMedia",34,26,74,26,19,65);
 Criar(tex,"PlataformaGrande",8,0,129,30,20,118);
 Object.DestroyImmediate(tex);
 }
 static void Criar(Texture2D fonte,string nome,int x,int y,int w,int h,int topo,int largura){
 string prefab=pasta+nome+".prefab",png=pasta+nome+".png";
 if(File.Exists(prefab))return;
 var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
 tex.SetPixels(fonte.GetPixels(x,y,w,h));tex.Apply();
 File.WriteAllBytes(png,tex.EncodeToPNG());Object.DestroyImmediate(tex);
 AssetDatabase.ImportAsset(png,ImportAssetOptions.ForceSynchronousImport);
 var imp=(TextureImporter)AssetImporter.GetAtPath(png);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.spritePixelsPerUnit=32;imp.filterMode=FilterMode.Point;imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.alphaIsTransparency=true;imp.SaveAndReimport();
 var go=new GameObject(nome);go.layer=LayerMask.NameToLayer("chao");go.tag="Chao";
 var sr=go.AddComponent<SpriteRenderer>();sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(png);sr.sortingLayerName="Background";sr.sortingOrder=9;
 var c=go.AddComponent<BoxCollider2D>();c.size=new Vector2(largura/32f,3f/32f);c.offset=new Vector2(0,(topo-h/2f-1.5f)/32f);c.usedByEffector=true;
 var e=go.AddComponent<PlatformEffector2D>();e.useOneWay=true;e.surfaceArc=160;
 PrefabUtility.SaveAsPrefabAsset(go,prefab);Object.DestroyImmediate(go);AssetDatabase.SaveAssets();
 }
}