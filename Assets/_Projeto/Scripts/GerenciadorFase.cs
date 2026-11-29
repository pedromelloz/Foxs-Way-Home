using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement; // Necessário para mudar de fase
using TMPro; // Se você estiver usando TextMeshPro para o texto

public class GerenciadorFase : MonoBehaviour
{
    [Header("Configurações Visuais")]
    [SerializeField] private GameObject painelVitoria; // O painel ou texto que vai aparecer
    [SerializeField] private float tempoDeEspera = 3f;   // Quanto tempo o jogo fica congelado antes de mudar de fase
    private bool jaGanhou = false;

    private void Awake()
    {
        // Garante que o painel de vitória comece escondido quando a fase iniciar
        if (painelVitoria != null)
        {
            painelVitoria.SetActive(false);
        }
    }

    // Método que detecta quando o jogador encosta no objeto de vitória (ex: uma bandeira, portal)
    private void OnTriggerEnter2D(Collider2D colisor)
    {
        // Verifica se quem encostou tem a Tag "Jogador" e se o jogador já não ganhou antes
        if (colisor.CompareTag("Jogador") && !jaGanhou)
        {
            if (SceneManager.GetActiveScene().name == "Level01_Main")
            {
                jaGanhou = true;
                var tela = new GameObject("FadeTransicaoFase");
                tela.AddComponent<FadeTransicaoFase>().Iniciar("Level02");
            }
            else
            {
                StartCoroutine(IniciarVitoria());
            }
        }
    }

    private IEnumerator IniciarVitoria()
    {
        jaGanhou = true;

        // 1. Mostra o letreiro/painel na tela
        if (painelVitoria != null)
        {
            painelVitoria.SetActive(true);
        }

        // 2. Congela o tempo do jogo (física, movimentos e updates param)
        Time.timeScale = 0f;

        // 3. Espera o tempo determinado (usamos WaitForSecondsRealtime porque o tempo normal está congelado)
        yield return new WaitForSecondsRealtime(tempoDeEspera);

        // 4. Descongela o tempo para a próxima fase não começar travada
        Time.timeScale = 1f;

        // 5. Carrega a próxima fase na fila do Build Settings
        SceneManager.LoadScene(1);
    }
}

// Canvas temporário que permanece durante a troca de cena.
public class FadeTransicaoFase : MonoBehaviour
{
    private const float Duracao = 0.8f;
    private UnityEngine.UI.Image imagem;

    public void Iniciar(string destino)
    {
        DontDestroyOnLoad(gameObject);
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767;
        var painel = new GameObject("Preto", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        painel.transform.SetParent(transform, false);
        var rect = painel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        imagem = painel.GetComponent<UnityEngine.UI.Image>();
        imagem.color = new Color(0, 0, 0, 0);
        imagem.raycastTarget = false;
        StartCoroutine(Transicao(destino));
    }

    private IEnumerator Transicao(string destino)
    {
        Time.timeScale = 0f;
        yield return Fade(0f, 1f);
        yield return SceneManager.LoadSceneAsync(destino);
        yield return Fade(1f, 0f);
        Time.timeScale = 1f;
        Destroy(gameObject);
    }

    private IEnumerator Fade(float inicio, float fim)
    {
        for (float t = 0f; t < Duracao; t += Time.unscaledDeltaTime)
        {
            imagem.color = new Color(0, 0, 0, Mathf.SmoothStep(inicio, fim, t / Duracao));
            yield return null;
        }
        imagem.color = new Color(0, 0, 0, fim);
    }
}
