using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class HudFase : MonoBehaviour
{
    [SerializeField] private RectTransform painelCoracoes;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Registrar()
    {
        SceneManager.sceneLoaded -= Instalar;
        SceneManager.sceneLoaded += Instalar;
    }

    private static void Instalar(Scene cena, LoadSceneMode modo)
    {
        if (cena.name != "Level01_Main" && cena.name != "Level02") return;

        var prefab = Resources.Load<HudFase>("HudFase");
        if (prefab == null)
        {
            Debug.LogError("Prefab Resources/HudFase ausente.");
            return;
        }

        var hud = Instantiate(prefab);
        SceneManager.MoveGameObjectToScene(hud.gameObject, cena);
    }

    private void Start()
    {
        foreach (var vida in FindObjectsByType<VidaJogador>())
            if (vida.gameObject.scene == gameObject.scene)
                vida.MontarHud(painelCoracoes);
    }
}