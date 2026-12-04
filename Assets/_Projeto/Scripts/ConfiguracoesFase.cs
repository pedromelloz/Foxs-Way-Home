using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public sealed class ConfiguracoesFase : MonoBehaviour
{
    [SerializeField] private GameObject painel;
    [SerializeField] private Button abrir, continuar, voltarAoMenu;
    [SerializeField] private EfeitoCliqueFolhas efeito;
    private bool pausado;
    private bool emTransicao;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Registrar()
    {
        SceneManager.sceneLoaded -= Instalar;
        SceneManager.sceneLoaded += Instalar;
    }

    private static void Instalar(Scene cena, LoadSceneMode modo)
    {
        if (cena.name != "Level01_Main" && cena.name != "Level02") return;
        var prefab = Resources.Load<ConfiguracoesFase>("ConfiguracoesFase");
        if (prefab == null)
        {
            Debug.LogError("Prefab ConfiguracoesFase ausente.");
            return;
        }

        var instancia = Instantiate(prefab);
        SceneManager.MoveGameObjectToScene(instancia.gameObject, cena);
    }

    private void Start()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var eventos = new GameObject("EventSystem das configurações");
            eventos.transform.SetParent(transform, false);
            eventos.AddComponent<EventSystem>();
            eventos.AddComponent<InputSystemUIInputModule>();
        }

        AudioMenuFox.VincularPainel(painel);
        abrir.onClick.AddListener(() => Abrir(true));
        continuar.onClick.AddListener(() => Fechar(false));
        voltarAoMenu.onClick.AddListener(() => Fechar(true));
    }

    private void Update()
    {
        abrir.interactable = Time.timeScale > 0f && !emTransicao;
        if (emTransicao || Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
        if (pausado) Fechar(false);
        else Abrir(false);
    }

    private void Abrir(bool somDeClique)
    {
        if (pausado || emTransicao || Time.timeScale <= 0f) return;
        pausado = true;
        Time.timeScale = 0f;
        abrir.gameObject.SetActive(false);
        Mostrar(true);
        if (somDeClique) efeito.TocarSom();
    }

    private void Fechar(bool voltar)
    {
        if (!pausado || emTransicao) return;
        emTransicao = true;
        var origem = voltar ? voltarAoMenu : continuar;
        efeito.Reproduzir((RectTransform)origem.transform, () =>
        {
            Mostrar(false);
            if (voltar) SceneManager.LoadScene("MenuPrincipal");
        }, manterEscuro: voltar, aoConcluir: () =>
        {
            if (voltar) return;
            RestaurarTempo();
            abrir.interactable = true;
            abrir.gameObject.SetActive(true);
            emTransicao = false;
        });
    }

    private void Mostrar(bool mostrar)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        painel.SetActive(mostrar);
    }

    private void RestaurarTempo()
    {
        if (!pausado) return;
        pausado = false;
        Time.timeScale = 1f;
    }

    private void OnDestroy() => RestaurarTempo();
}