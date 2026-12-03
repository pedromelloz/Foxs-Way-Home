using UnityEngine;
using System.Collections;
public class PortaoFase : MonoBehaviour {
 public string codigo="fase1";
 [SerializeField] bool aberto;
 [SerializeField] private float tempodeabrir;

 public void Abrir(){ if(aberto)return; aberto=true; StartCoroutine(Subir()); }
 IEnumerator Subir(){
 var c=GetComponent<BoxCollider2D>(); var inicio=transform.localPosition;
 float altura=c.size.y+.2f;
 for(float t=0;t<1;t+=Time.deltaTime/tempodeabrir){transform.localPosition=inicio+Vector3.up*altura*Mathf.SmoothStep(0,1,t);yield return null;}
 c.enabled=false; gameObject.SetActive(false);
 }
}