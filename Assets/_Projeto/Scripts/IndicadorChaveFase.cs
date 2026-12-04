using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class IndicadorChaveFase : MonoBehaviour
{
    private Image imagem;

    private void Awake() => imagem = GetComponent<Image>();

    private void OnEnable()
    {
        imagem.enabled = false;
        ChaveFase.Coletada += Mostrar;
    }

    private void OnDisable() => ChaveFase.Coletada -= Mostrar;

    private void Mostrar(Scene cena)
    {
        if (cena == gameObject.scene) imagem.enabled = true;
    }
}

