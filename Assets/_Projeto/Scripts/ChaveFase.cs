using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ChaveFase : MonoBehaviour
{
    public string codigo = "fase1";
    public float amplitude = .12f;
    [SerializeField] private Sprite[] quadrosBrilho;

    public static event Action<Scene> Coletada;

    private const float QuadrosPorSegundo = 8f;
    private SpriteRenderer visual;
    private Vector3 origem;
    private float tempo;
    private bool coletada;

    private void Start()
    {
        origem = transform.localPosition;
        visual = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        transform.localPosition = origem + Vector3.up * Mathf.Sin(Time.time * 3f) * amplitude;
        if (visual == null || quadrosBrilho == null || quadrosBrilho.Length == 0) return;
        tempo += Time.deltaTime;
        visual.sprite = quadrosBrilho[Mathf.FloorToInt(tempo * QuadrosPorSegundo) % quadrosBrilho.Length];
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (coletada || !(outro.CompareTag("Jogador") ||
            (outro.attachedRigidbody != null && outro.attachedRigidbody.CompareTag("Jogador")))) return;

        coletada = true;
        foreach (var portao in FindObjectsByType<PortaoFase>())
            if (portao.gameObject.scene == gameObject.scene && portao.codigo == codigo) portao.Abrir();
        Coletada?.Invoke(gameObject.scene);
        gameObject.SetActive(false);
    }
}

