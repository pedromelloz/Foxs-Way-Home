using UnityEngine;

public class Goblin_bomba : MonoBehaviour
{
    [Header("Configurações de Visão")]
    [SerializeField] private float raioVisao = 6f;

    [Header("Ataque com Bomba")]
    [SerializeField] private GameObject Bomba;
    [SerializeField] private Transform pontoDeLancamento;
    [SerializeField] private float tempoEntreAtaques = 2f;
    [SerializeField] private float alturaDoArco = 3f;
    [SerializeField] private Animator anim;

    [Header("Referências")]
    [SerializeField] private Transform player;
    
    private SpriteRenderer sprite;
    private bool playerNaVisao;
    private float cronometroAtaque;


    void Start()
    {
        if (anim == null) anim = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;

        // O prefab pode vir com uma referência ao asset Player, em vez da instância.
        if (player == null || !player.gameObject.scene.IsValid())
        {
            var raposa = FindAnyObjectByType<PlayerController>();
            if (raposa == null) return;
            player = raposa.transform;
        }

        float distancia = Vector2.Distance(transform.position, player.position);

        if (distancia <= raioVisao)
        {
            if (!playerNaVisao)
            {
                playerNaVisao = true;
                Debug.Log("Player ENTROU na visão!");
            }

            // Vira o sprite na direção do Player
            if (sprite != null)
            {
                sprite.flipX = player.position.x < transform.position.x;
            }

            // Lógica do temporizador de ataque
            if (anim != null) anim.SetBool("Atacou", true);
            cronometroAtaque += Time.deltaTime;
            if (cronometroAtaque >= tempoEntreAtaques)
            {
                AtacarComBomba();
                cronometroAtaque = 0f;
            }
        }
        else
        {
            if (playerNaVisao)
            {
                playerNaVisao = false;
                Debug.Log("Player SAIU da visão!");
                cronometroAtaque = 0;
                if (anim != null) anim.SetBool("Atacou", false);
            }

            // Reseta o cronômetro para atacar imediatamente quando o player voltar a entrar na visão
            //cronometroAtaque = tempoEntreAtaques;
        }
    }

    private void AtacarComBomba()
    {
        if (Bomba == null)
        {
            Debug.LogWarning("Prefab da Bomba não foi atribuído no Inspector do Inimigo!");
            return;
        }

        Vector2 destino = player.position;
        Vector2 posicaoOrigem = transform.position;
        if (pontoDeLancamento != null)
        {
            float distanciaHorizontal = destino.x - posicaoOrigem.x;
            float alcanceOrigem = Mathf.Abs(pontoDeLancamento.position.x - posicaoOrigem.x);
            // Espelha a origem sem colocá-la além de uma raposa muito próxima.
            posicaoOrigem.x += Mathf.Sign(distanciaHorizontal) *
                Mathf.Min(alcanceOrigem, Mathf.Abs(distanciaHorizontal) * 0.5f);
            posicaoOrigem.y = pontoDeLancamento.position.y;
        }
        // Instancia a bomba
        GameObject novaBombaObj = Instantiate(Bomba, posicaoOrigem, Quaternion.identity);
        Bomba bombaScript = novaBombaObj.GetComponent<Bomba>();

        if (bombaScript != null)
        {
            // Lança a bomba em arco até a posição atual do Player
            bombaScript.Lancar(destino, alturaDoArco);
        }
        
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, raioVisao);
    }
}
