using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI; // Importante para controlar as imagens da UI

public class VidaJogador : MonoBehaviour
{
    [Header("Configurações de Vida")]
    [SerializeField] private int vidaMaxima = 3;
    private int vidaAtual;
    private static int? vidaEntreFases;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarSessao()
    {
        vidaEntreFases = null;
    }

    [Header("Interface de Vidas (UI)")]
    // Arraste os 3 objetos de imagem de coração para esta lista no Inspector
    [SerializeField] private Image[] iconesCoracao;

    [Header("Áudio de Dano")]
    [SerializeField] private AudioClip somDano;

    void Start()
    {
        // A primeira fase inicia uma nova partida.
        if (SceneManager.GetActiveScene().name == "Level01_Main")
            vidaEntreFases = null;

        vidaAtual = Mathf.Clamp(vidaEntreFases ?? vidaMaxima, 0, vidaMaxima);
        vidaEntreFases = vidaAtual;
        AtualizarInterfaceVida();
    }

    public void TomarDano(int quantidade)
    {
        vidaAtual = Mathf.Clamp(vidaAtual - quantidade, 0, vidaMaxima);
        vidaEntreFases = vidaAtual;
        AtualizarInterfaceVida();
        //PlayerController.PlayOneShot(somDano);
        

        if (vidaAtual <= 0)
        {
            Morrer();
        }
    }

    public bool RecuperarVida(int quantidade)
    {
        if (quantidade <= 0 || vidaAtual <= 0 || vidaAtual >= vidaMaxima)
            return false;

        vidaAtual = Mathf.Min(vidaAtual + quantidade, vidaMaxima);
        vidaEntreFases = vidaAtual;
        AtualizarInterfaceVida();
        return true;
    }

    // Método que liga/desliga os corações na tela baseado na vida atual
    private void AtualizarInterfaceVida()
    {
        for (int i = 0; i < iconesCoracao.Length; i++)
        {
            if (i < vidaAtual)
            {
                iconesCoracao[i].enabled = true; // Mostra o coração
            }
            else
            {
                iconesCoracao[i].enabled = false; // Esconde o coração
            }
        }
    }

    private void Morrer()
    {
        vidaEntreFases = null;
        int cenaAtual = SceneManager.GetActiveScene().buildIndex;
        SceneManager.LoadScene(cenaAtual);
    }
}