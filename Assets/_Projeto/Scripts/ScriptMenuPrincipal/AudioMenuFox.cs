using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Instalacao sem alterar cenas, artes ou animacoes existentes.
// Recursos em Assets/_Projeto/Resources/AudioMenu.
public class AudioMenuFox : MonoBehaviour
{
    private const string Prefix = "FoxAudio_";
    private static AudioMenuFox instancia;
    private AudioSource brisa, folhas, passaros;
    private GameObject passaroMovimento;
    private GameObject folhasClique;
    private bool avesVisiveis;
    private readonly Dictionary<AudioSource, float> volumesOriginais = new Dictionary<AudioSource, float>();
    private readonly HashSet<AudioSource> fontesSilenciadas = new HashSet<AudioSource>();
    private float proximaFolha;
    private float musica, efeitos;
    private bool musicaLigada, efeitosLigados;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Criar()
    {
        if (instancia != null) return;
        var go = new GameObject("FoxAudioManager");
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<AudioMenuFox>();
    }

    private void Awake()
    {
        musica = PlayerPrefs.GetFloat(Prefix + "Musica", 1f);
        efeitos = PlayerPrefs.GetFloat(Prefix + "Efeitos", 1f);
        musicaLigada = PlayerPrefs.GetInt(Prefix + "MusicaLigada", 1) == 1;
        efeitosLigados = PlayerPrefs.GetInt(Prefix + "EfeitosLigados", 1) == 1;
        brisa = CriarFonte("BrisaFraca", true, .20f);
        folhas = CriarFonte("FolhasNaturais", false, .085f);
        passaros = CriarFonte("PassarosSuaves", false, .36f);
        // CliqueFolhasPingPong e controlado diretamente por EfeitoCliqueFolhas.
        SceneManager.sceneLoaded += CenaCarregada;
    }

    private AudioSource CriarFonte(string nome, bool loop, float volume)
    {
        var fonte = gameObject.AddComponent<AudioSource>();
        fonte.clip = Resources.Load<AudioClip>("AudioMenu/" + nome);
        fonte.playOnAwake = false;
        fonte.loop = loop;
        fonte.spatialBlend = 0;
        fonte.volume = volume;
        return fonte;
    }

    private void CenaCarregada(Scene cena, LoadSceneMode modo)
    {
        brisa.Stop(); folhas.Stop(); passaros.Stop();
        passaroMovimento = null;
        folhasClique = null;
        avesVisiveis = false;
        volumesOriginais.Clear();
        fontesSilenciadas.Clear();
        if (cena.name == "MenuPrincipal")
        {
            StartCoroutine(PrepararMenu());
        }
        else
        {
            StartCoroutine(AplicarVolumesAposCena());
        }
    }

    private IEnumerator PrepararMenu()
    {
        yield return null;
        passaroMovimento = Buscar("PassaroMovimento");
        folhasClique = Buscar("FolhasClique");
        ConectarControles();
        AtualizarVolumesMenu();
        AplicarVolumesJogo();
        if (brisa.clip != null) brisa.Play();
        proximaFolha = Time.unscaledTime + 0.5f;
    }

    private IEnumerator AplicarVolumesAposCena()
    {
        yield return null;
        AplicarVolumesJogo();
    }

    private GameObject Buscar(string nome)
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.gameObject.scene.IsValid() && t.gameObject.scene.isLoaded && t.name == nome)
                return t.gameObject;
        return null;
    }

    public static void VincularPainel(GameObject painel)
    {
        if (instancia != null) instancia.ConectarControles(painel.transform);
    }

    private void ConectarControles(Transform painel = null)
    {
        var sm = BuscarControle(painel, "SliderMusica");
        var se = BuscarControle(painel, "SliderEfeitos");
        var tm = BuscarControle(painel, "ToggleMusica");
        var te = BuscarControle(painel, "ToggleEfeitos");
        if (sm != null)
        {
            var slider = sm.GetComponent<Slider>();
            if (slider != null) { slider.SetValueWithoutNotify(Mathf.Lerp(slider.minValue, slider.maxValue, musica)); slider.onValueChanged.AddListener(v => DefinirMusica(Mathf.InverseLerp(slider.minValue, slider.maxValue, v))); }
        }
        if (se != null)
        {
            var slider = se.GetComponent<Slider>();
            if (slider != null) { slider.SetValueWithoutNotify(Mathf.Lerp(slider.minValue, slider.maxValue, efeitos)); slider.onValueChanged.AddListener(v => DefinirEfeitos(Mathf.InverseLerp(slider.minValue, slider.maxValue, v))); }
        }
        if (tm != null)
        {
            var toggle = tm.GetComponent<Toggle>();
            if (toggle != null) { toggle.SetIsOnWithoutNotify(musicaLigada); toggle.onValueChanged.AddListener(LigarMusica); }
        }
        if (te != null)
        {
            var toggle = te.GetComponent<Toggle>();
            if (toggle != null) { toggle.SetIsOnWithoutNotify(efeitosLigados); toggle.onValueChanged.AddListener(LigarEfeitos); }
        }
    }

    private GameObject BuscarControle(Transform painel, string nome)
    {
        if (painel == null) return Buscar(nome);
        foreach (var filho in painel.GetComponentsInChildren<Transform>(true))
            if (filho.name == nome) return filho.gameObject;
        return null;
    }

    public void DefinirMusica(float v) { musica = Mathf.Clamp01(v); PlayerPrefs.SetFloat(Prefix + "Musica", musica); AtualizarVolumes(); }
    public void DefinirEfeitos(float v) { efeitos = Mathf.Clamp01(v); PlayerPrefs.SetFloat(Prefix + "Efeitos", efeitos); AtualizarVolumes(); }
    public void LigarMusica(bool v) { musicaLigada = v; PlayerPrefs.SetInt(Prefix + "MusicaLigada", v ? 1 : 0); AtualizarVolumes(); }
    public void LigarEfeitos(bool v) { efeitosLigados = v; PlayerPrefs.SetInt(Prefix + "EfeitosLigados", v ? 1 : 0); AtualizarVolumes(); }

    private void AtualizarVolumes()
    {
        float v = efeitosLigados ? efeitos : 0f;
        brisa.volume = .20f * v;
        folhas.volume = .085f * v;
        passaros.volume = .36f * v;
        AplicarVolumesJogo();
        PlayerPrefs.Save();
    }

    private void AplicarVolumesJogo()
    {
        foreach (var fonte in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (fonte == brisa || fonte == folhas || fonte == passaros) continue;
            if (!volumesOriginais.ContainsKey(fonte)) volumesOriginais[fonte] = fonte.volume;
            // Trilha de fase/menu: fontes em loop com nome musical ou clip fase_01.
            string nome = fonte.clip != null ? fonte.clip.name.ToLowerInvariant() : "";
            bool ehMusica = nome.Contains("fase_01") || nome.Contains("musica") || nome.Contains("music") || nome.Contains("trilha");
            float escala = ehMusica ? (musicaLigada ? musica : 0f) : (efeitosLigados ? efeitos : 0f);
            fonte.volume = volumesOriginais[fonte] * escala;
        }
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != "MenuPrincipal") return;
        AtualizarVolumesMenu();
        // Folhas aparecem com pausas, preservando a brisa continua.
        if (Time.unscaledTime >= proximaFolha && !folhas.isPlaying)
        {
            if (folhas.clip != null) folhas.Play();
            proximaFolha = Time.unscaledTime + 13f;
        }

        // Verifica cada passaro individualmente: o pai pode estar fora da tela.
        bool visivel = false;
        if (passaroMovimento != null && passaroMovimento.activeInHierarchy)
        {
            foreach (var rt in passaroMovimento.GetComponentsInChildren<RectTransform>())
            {
                if (rt == passaroMovimento.GetComponent<RectTransform>()) continue;
                if (!rt.gameObject.activeInHierarchy) continue;
                var cantos = new Vector3[4];
                rt.GetWorldCorners(cantos);
                var canvas = rt.GetComponentInParent<Canvas>();
                Camera cam = canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : Camera.main;
                Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, cantos[0]);
                Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, cantos[2]);
                if (max.x >= 0 && min.x <= Screen.width && max.y >= 0 && min.y <= Screen.height)
                {
                    visivel = true;
                    break;
                }
            }
        }
        if (visivel && !avesVisiveis && passaros.clip != null) passaros.Play();
        if (!visivel && avesVisiveis) passaros.Stop();
        if (visivel && !passaros.isPlaying && passaros.clip != null) passaros.Play();
        avesVisiveis = visivel;

        // O clique e reproduzido por EfeitoCliqueFolhas, no momento exato da ativacao.
    }

    private void AtualizarVolumesMenu()
    {
        float v = efeitosLigados ? efeitos : 0f;
        brisa.volume = .20f * v;
        folhas.volume = .085f * v;
        passaros.volume = .36f * v;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= CenaCarregada;
        if (instancia == this) instancia = null;
    }
}
