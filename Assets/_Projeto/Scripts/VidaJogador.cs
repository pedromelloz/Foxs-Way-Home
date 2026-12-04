using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class VidaJogador : MonoBehaviour
{
    [SerializeField] private int vidaMaxima = 3;
    [SerializeField] private Image[] iconesCoracao;
    [SerializeField] private AudioClip somDano;

    private static readonly int GatilhoDano = Animator.StringToHash("sofreuDano");
    private static readonly int ParametroMorto = Animator.StringToHash("morto");
    private static readonly int EstadoMorte = Animator.StringToHash("Base Layer.Raposa_Death");
    private static int? vidaEntreFases;
    private int vidaAtual;
    private bool morrendo;
    private Animator animator;
    private PlayerController movimento;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarSessao()
    {
        vidaEntreFases = null;
    }

    private void Start()
    {
        animator = GetComponent<Animator>();
        movimento = GetComponent<PlayerController>();
        if (SceneManager.GetActiveScene().name == "Level01_Main")
            vidaEntreFases = null;

        vidaAtual = Mathf.Clamp(vidaEntreFases ?? vidaMaxima, 0, vidaMaxima);
        vidaEntreFases = vidaAtual;
        AtualizarInterfaceVida();
    }

    public void MontarHud(RectTransform painel)
    {
        for (int i = 0; i < iconesCoracao.Length; i++)
        {
            var imagem = iconesCoracao[i];
            var rect = imagem.rectTransform;
            rect.SetParent(painel, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(14 + 15 * i, -13);
            rect.sizeDelta = new Vector2(14, 12);
            rect.localScale = Vector3.one;
            imagem.raycastTarget = false;
        }
    }

    public void TomarDano(int quantidade)
    {
        if (morrendo || quantidade <= 0 || Time.timeScale <= 0f) return;

        vidaAtual = Mathf.Max(0, vidaAtual - quantidade);
        vidaEntreFases = vidaAtual;
        AtualizarInterfaceVida();

        if (vidaAtual > 0)
        {
            if (animator != null) animator.SetTrigger(GatilhoDano);
            return;
        }

        morrendo = true;
        if (movimento != null) movimento.BloquearComandosNaMorte();
        StartCoroutine(AguardarMorte());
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

    private void AtualizarInterfaceVida()
    {
        for (int i = 0; i < iconesCoracao.Length; i++)
            iconesCoracao[i].enabled = i < vidaAtual;
    }

    private IEnumerator AguardarMorte()
    {
        if (animator != null && animator.isActiveAndEnabled && animator.HasState(0, EstadoMorte))
        {
            animator.ResetTrigger(GatilhoDano);
            animator.SetBool(ParametroMorto, true);
            // Permite ao Animator avaliar a transição antes de ler o progresso.
            float prazoEntrada = Time.time + 0.5f;
            while (animator.isActiveAndEnabled && Time.time < prazoEntrada &&
                animator.GetCurrentAnimatorStateInfo(0).fullPathHash != EstadoMorte)
                yield return null;

            while (animator.isActiveAndEnabled)
            {
                AnimatorStateInfo estado = animator.GetCurrentAnimatorStateInfo(0);
                if (estado.fullPathHash != EstadoMorte || estado.normalizedTime >= 1f) break;
                yield return null;
            }
        }

        vidaEntreFases = null;
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }
}
