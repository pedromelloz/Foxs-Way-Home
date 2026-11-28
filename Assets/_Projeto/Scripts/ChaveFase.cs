using UnityEngine;
public class ChaveFase : MonoBehaviour {
 public string codigo = "fase1";
 public float amplitude = .12f;
 Vector3 origem;
 bool coletada;
 void Start(){ origem=transform.localPosition; }
 void Update(){ transform.localPosition=origem+Vector3.up*Mathf.Sin(Time.time*3f)*amplitude; }
 void OnTriggerEnter2D(Collider2D outro){
 if(coletada || !(outro.CompareTag("Jogador") || (outro.attachedRigidbody && outro.attachedRigidbody.CompareTag("Jogador")))) return;
 coletada=true;
 foreach(var p in FindObjectsOfType<PortaoFase>()) if(p.gameObject.scene==gameObject.scene && p.codigo==codigo) p.Abrir();
 gameObject.SetActive(false);
 }
}