using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Configurações de Movimento")]
    [SerializeField] private float velocidade = 8f;
    [SerializeField] private float forcaPulo = 12f;
    [SerializeField] private AudioClip somDash;
    [SerializeField] private AudioClip somDano;

    [Header("Configurações de Áudio dos Passos")]
    [SerializeField] public AudioSource fonteAudio;
    [SerializeField] private AudioClip somPasso;
    [SerializeField] private float intervaloPassos = 0.35f; // Tempo em segundos entre cada passo
    [SerializeField] private float pitchMinimo = 0.85f;      // Variação mais grave
    [SerializeField] private float pitchMaximo = 1.15f;      // Variação mais aguda
    private float tempoProximoPasso;

    [Header("Efeitos Visuais")]
    [SerializeField] private ParticleSystem particulasDash; 

    [Header("Configurações de Dash")]
    [SerializeField] private float velocidadeDash = 24f;
    [SerializeField] private float duracaoDash = 0.2f;
    [SerializeField] private float cooldownDash = 1f;
    private bool podeDash = true;
    private bool estaNoDash;
    private bool comandosBloqueados;

    [Header("Inputs (Configure no Inspector)")]
    [SerializeField] private InputAction moverAcao;
    [SerializeField] private InputAction pularAcao;
    [SerializeField] private InputAction dashAcao;

    [Header("Verificação de Chão")]
    [SerializeField] private Transform checadorDeChao;
    [SerializeField] private LayerMask camadaChao;

    [Header("Wall Jump e Wall Slide")]
    [SerializeField] private bool habilitarWallJump = true;
    [SerializeField] private float velocidadeDeslizamento = 2f;
    [SerializeField] private float impulsoHorizontalParede = 9f;
    private const float VelocidadeInicialDeslizamento = 0.5f;
    private const float TempoAceleracaoDeslizamento = 0.35f;
    private const float AtrasoGravidadeExtra = 0.45f;
    private const float TempoAceleracaoQueda = 0.35f;
    private const float MultiplicadorGravidadeMaxima = 1.5f;
    private float tempoDeslizamento;
    private float tempoQuedaLivre;
    private float ladoDeslizamento;
    [SerializeField] private float duracaoBloqueioParede = 0.3f;
    private float fimBloqueioParede;
    private float direcaoSaltoParede;
    private readonly RaycastHit2D[] contatosParede = new RaycastHit2D[16];
    private const float ToleranciaMesmaParede = 0.25f;
    private bool saltouDaParede;
    private float posicaoUltimaParede;
    private PhysicsMaterial2D materialSemAtrito;
    private PhysicsMaterial2D materialOriginal;

    [Header("Configurações de Pisão no Inimigo")]
    [SerializeField] private float forcaPuloCabeca = 8f;

    private VidaJogador scriptVida;
    private float velocidadeVerticalAntesDaFisica;
    private readonly System.Collections.Generic.HashSet<GameObject> inimigosDerrotados = new System.Collections.Generic.HashSet<GameObject>();

    private bool estaNoChao;
    private Collider2D plataformaIgnorada;
    private CapsuleCollider2D colisorRaposa;
    private readonly ContactPoint2D[] contatosPlataforma = new ContactPoint2D[16];

    private Rigidbody2D rb;
    private float direcaoHorizontal;

    // --- COMPONENTES ADICIONADOS PARA ANIMAÇÃO ---
    private Animator anim;
    private SpriteRenderer sprite;
    [SerializeField] private Sprite poseAgarradaParede;
    private const float DuracaoPoseParede = 0.12f;
    private static readonly int EstadoDano = Animator.StringToHash("Raposa_Hit");
    private static readonly int EstadoMorte = Animator.StringToHash("Raposa_Death");
    private SpriteRenderer spriteParede;
    private float progressoPoseParede;
    private float ladoPoseParede;

    public void BloquearComandosNaMorte()
    {
        comandosBloqueados = true;
        rb.linearVelocity = Vector2.zero;
        RestaurarPoseParede();
    }

    private void RestaurarPoseParede()
    {
        progressoPoseParede = 0f;
        if (spriteParede == null) return;
        spriteParede.enabled = false;
        if (sprite != null) sprite.forceRenderingOff = false;
    }

    public void TomarDano()
    {
        if (fonteAudio != null && somDano != null)
            fonteAudio.PlayOneShot(somDano);
    }

    private void Start()
    {
        scriptVida = GetComponent<VidaJogador>();
        rb = GetComponent<Rigidbody2D>();
        colisorRaposa = GetComponent<CapsuleCollider2D>();
        if (habilitarWallJump && colisorRaposa != null)
        {
            materialOriginal = colisorRaposa.sharedMaterial;
            materialSemAtrito = new PhysicsMaterial2D("Wall Jump sem atrito") { friction = 0f, bounciness = 0f };
            colisorRaposa.sharedMaterial = materialSemAtrito;
        }
        // Pega as referências do Animator e do SpriteRenderer no GameObject da Raposa
        anim = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        if (fonteAudio == null)
        {
            fonteAudio = GetComponent<AudioSource>();
        }   
    }

    private void OnDestroy()
    {
        if (materialSemAtrito != null)
        {
            if (colisorRaposa != null) colisorRaposa.sharedMaterial = materialOriginal;
            Destroy(materialSemAtrito);
        }
    }

    private void OnEnable()
    {
        moverAcao.Enable();
        pularAcao.Enable();
        dashAcao.Enable();
    }

    private void OnDisable()
    {
        RestaurarPoseParede();
        RestaurarPlataforma();
        moverAcao.Disable();
        pularAcao.Disable();
        dashAcao.Disable();
    }

    void Update()
    {
        if (comandosBloqueados || Time.timeScale <= 0f) return;
        // 1. Atualiza a checagem de chão constante
        AtualizarDescida();
        estaNoChao = Physics2D.OverlapCircle(checadorDeChao.position, 0.2f, camadaChao);
        if (plataformaIgnorada != null)
        {
            estaNoChao = false;
            foreach (var chao in Physics2D.OverlapCircleAll(checadorDeChao.position, 0.2f, camadaChao))
                if (chao != plataformaIgnorada && !chao.isTrigger) { estaNoChao = true; break; }
        }

        // A sonda dos pés pode sobrepor uma parede; apoio vertical é o que
        // diferencia esse contato lateral de um salto iniciado no chão.
        if (estaNoChao && habilitarWallJump && DetectarParedeVisual(out _))
            estaNoChao = false;

        // 2. ATUALIZA AS ANIMAÇÕES NO ANIMATOR (Acontece sempre, mesmo durante o dash)
        AtualizarAnimacoes();

        // Se estiver no meio do dash, ignora os comandos normais de andar e pular
        if (estaNoDash) return;

        direcaoHorizontal = moverAcao.ReadValue<float>();
        var teclado = Keyboard.current;
        if (teclado != null)
        {
            bool esquerda = teclado.aKey.isPressed || teclado.leftArrowKey.isPressed;
            bool direita = teclado.dKey.isPressed || teclado.rightArrowKey.isPressed;
            if (esquerda || direita)
                direcaoHorizontal = (direita ? 1f : 0f) - (esquerda ? 1f : 0f);
        }

        // 3. VIRA A RAPOSA (FLIP DO SPRITE)
        if (Time.time < fimBloqueioParede)
        {
            sprite.flipX = direcaoSaltoParede < 0;
        }
        else if (direcaoHorizontal > 0)
        {
            sprite.flipX = false; // Olhando para a direita
        }
        else if (direcaoHorizontal < 0)
        {
            sprite.flipX = true;  // Olhando para a esquerda
        }

        bool pediuPulo = pularAcao.WasPressedThisFrame() ||
            (teclado != null && (teclado.spaceKey.wasPressedThisFrame || teclado.wKey.wasPressedThisFrame || teclado.upArrowKey.wasPressedThisFrame));
        if (pediuPulo)
        {
            if (estaNoChao)
            {
                fimBloqueioParede = 0f;
                saltouDaParede = false;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, forcaPulo);
            }
            else if (habilitarWallJump && DetectarParede(out float normalX, out float posicaoParede) &&
                !EhParedeDoUltimoSalto(normalX, posicaoParede))
            {
                direcaoSaltoParede = Mathf.Sign(normalX);
                saltouDaParede = true;
                posicaoUltimaParede = posicaoParede;
                fimBloqueioParede = Time.time + duracaoBloqueioParede;
                rb.linearVelocity = new Vector2(direcaoSaltoParede * impulsoHorizontalParede, forcaPulo);
                sprite.flipX = direcaoSaltoParede < 0;
            }
        }

        if (dashAcao.WasPressedThisFrame() && podeDash && Time.time >= fimBloqueioParede)
            StartCoroutine(ExecutarDash());
        
        GerenciarSomPassos();
    }

    private void AtualizarDescida()
    {
        if (colisorRaposa == null) return;
        if (plataformaIgnorada != null)
        {
            if (!plataformaIgnorada.enabled ||
                !colisorRaposa.bounds.Intersects(plataformaIgnorada.bounds))
                RestaurarPlataforma();
            else return;
        }

        if (estaNoDash || Keyboard.current == null ||
            !(Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame)) return;

        int quantidade = colisorRaposa.GetContacts(contatosPlataforma);
        for (int i = 0; i < quantidade; i++)
        {
            var contato = contatosPlataforma[i];
            if (contato.normal.y < 0.5f) continue;
            var plataforma = contato.collider == colisorRaposa ? contato.otherCollider : contato.collider;
            if (plataforma == null || !plataforma.usedByEffector) continue;
            var effector = plataforma.GetComponent<PlatformEffector2D>();
            if (effector == null || !effector.enabled || !effector.useOneWay) continue;

            plataformaIgnorada = plataforma;
            Physics2D.IgnoreCollision(colisorRaposa, plataforma, true);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Min(rb.linearVelocity.y, -2f));
            break;
        }
    }

    private void RestaurarPlataforma()
    {
        if (plataformaIgnorada != null && colisorRaposa != null)
            Physics2D.IgnoreCollision(colisorRaposa, plataformaIgnorada, false);
        plataformaIgnorada = null;
    }

    private void GerenciarSomPassos()
    {
        // Só toca o som se a raposa estiver no chão, andando (direção != 0) e fora do dash
        bool estaAndando = Mathf.Abs(direcaoHorizontal) > 0.1f;

        if (estaNoChao && estaAndando && !estaNoDash)
        {
            if (Time.time >= tempoProximoPasso)
            {
                TocarSomPassoComPitchAleatorio();
                tempoProximoPasso = Time.time + intervaloPassos;
            }
        }
    }
    private void TocarSomPassoComPitchAleatorio()
    {
        if (fonteAudio != null && somPasso != null)
        {
            // Sortia um pitch aleatório entre o mínimo e o máximo definidos
            fonteAudio.pitch = Random.Range(pitchMinimo, pitchMaximo);
            fonteAudio.PlayOneShot(somPasso);
        }
    }


    void FixedUpdate()
    {
        if (comandosBloqueados || Time.timeScale <= 0f) return;
        velocidadeVerticalAntesDaFisica = rb.linearVelocity.y;
        if (estaNoDash)
        {
            ResetarAceleracaoQueda();
            return;
        }

        if (estaNoChao && rb.linearVelocity.y <= 0f)
        {
            fimBloqueioParede = 0f;
            saltouDaParede = false;
        }

        float vertical = rb.linearVelocity.y;
        float normalX = 0f;
        float posicaoParede = 0f;
        bool naParede = habilitarWallJump && !estaNoChao && DetectarParede(out normalX, out posicaoParede);
        if (naParede && saltouDaParede && !EhParedeDoUltimoSalto(normalX, posicaoParede))
            saltouDaParede = false;
        if (Time.time < fimBloqueioParede)
        {
            ResetarAceleracaoQueda();
            return;
        }

        float horizontal = direcaoHorizontal * velocidade;
        bool deslizando = naParede && vertical <= 0f && horizontal * normalX <= 0.1f;
        if (deslizando)
        {
            if (ladoDeslizamento != normalX) tempoDeslizamento = 0f;
            ladoDeslizamento = normalX;
            float limite = Mathf.Abs(velocidadeDeslizamento);
            float inicial = Mathf.Min(VelocidadeInicialDeslizamento, limite);
            float progresso = Mathf.Clamp01(tempoDeslizamento / TempoAceleracaoDeslizamento);
            float alvo = Mathf.Lerp(inicial, limite, progresso);
            // O passo físico soma a gravidade depois do FixedUpdate.
            vertical = -alvo - Physics2D.gravity.y * rb.gravityScale * Time.fixedDeltaTime;
            tempoDeslizamento += Time.fixedDeltaTime;
            tempoQuedaLivre = 0f;
            if (horizontal * normalX < 0f) horizontal = 0f;
        }
        else
        {
            tempoDeslizamento = 0f;
            ladoDeslizamento = 0f;
            tempoQuedaLivre = !estaNoChao && vertical < 0f ? tempoQuedaLivre + Time.fixedDeltaTime : 0f;
        }
        rb.linearVelocity = new Vector2(horizontal, vertical);

        float progressoQueda = Mathf.Clamp01((tempoQuedaLivre - AtrasoGravidadeExtra) / TempoAceleracaoQueda);
        if (progressoQueda > 0f)
        {
            float adicional = (MultiplicadorGravidadeMaxima - 1f) * Mathf.SmoothStep(0f, 1f, progressoQueda);
            rb.AddForce(Physics2D.gravity * (rb.gravityScale * rb.mass * adicional));
        }
    }

    private void ResetarAceleracaoQueda()
    {
        tempoDeslizamento = 0f;
        tempoQuedaLivre = 0f;
        ladoDeslizamento = 0f;
    }

    private bool EhParedeDoUltimoSalto(float normalX, float posicaoParede)
    {
        return saltouDaParede && normalX == direcaoSaltoParede &&
            Mathf.Abs(posicaoParede - posicaoUltimaParede) <= ToleranciaMesmaParede;
    }

    private bool DetectarParede(out float normalX) => DetectarParede(out normalX, out _);

    private bool DetectarParede(out float normalX, out float posicaoParede)
    {
        normalX = 0f;
        posicaoParede = 0f;
        if (colisorRaposa == null) return false;
        var filtro = new ContactFilter2D();
        filtro.SetLayerMask(camadaChao);
        filtro.useTriggers = false;
        float menorDistancia = float.PositiveInfinity;
        for (int lado = -1; lado <= 1; lado += 2)
        {
            int quantidade = colisorRaposa.Cast(Vector2.right * lado, filtro, contatosParede, 0.06f);
            for (int i = 0; i < quantidade; i++)
            {
                var contato = contatosParede[i];
                var parede = contato.collider;
                if (parede == null || parede.isTrigger || parede.usedByEffector ||
                    parede.CompareTag("hitkill") || parede.CompareTag("Dano") ||
                    parede.CompareTag("Inimigo")) continue;
                if (contato.normal.x * lado > -0.8f || Mathf.Abs(contato.normal.y) > 0.5f) continue;
                if (contato.distance >= menorDistancia) continue;
                menorDistancia = contato.distance;
                normalX = -lado;
                Bounds limites = colisorRaposa.bounds;
                posicaoParede = lado < 0 ? limites.min.x - contato.distance : limites.max.x + contato.distance;
            }
        }
        return normalX != 0f;
    }

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f) return;

        if (sprite == null || !habilitarWallJump || colisorRaposa == null) return;

        int estado = anim != null ? anim.GetCurrentAnimatorStateInfo(0).shortNameHash : 0;
        if (comandosBloqueados || estado == EstadoDano || estado == EstadoMorte)
        {
            RestaurarPoseParede();
            return;
        }

        float lado = 0f;
        if (!estaNoDash &&
            Time.time >= fimBloqueioParede && rb.linearVelocity.y <= 0f &&
            DetectarParedeVisual(out float normal) && direcaoHorizontal * normal <= 0.1f)
        {
            lado = -normal;
        }

        if (progressoPoseParede == 0f) ladoPoseParede = lado;
        bool agarrada = lado != 0f && lado == ladoPoseParede;
        progressoPoseParede = Mathf.MoveTowards(progressoPoseParede, agarrada ? 1f : 0f,
            Time.deltaTime / DuracaoPoseParede);

        if (progressoPoseParede == 0f)
        {
            if (spriteParede != null) spriteParede.enabled = false;
            if (spriteParede != null) sprite.forceRenderingOff = false;
            return;
        }

        if (spriteParede == null)
        {
            var visual = new GameObject("Pose de parede");
            visual.layer = gameObject.layer;
            visual.transform.SetParent(transform, false);
            spriteParede = visual.AddComponent<SpriteRenderer>();
            spriteParede.sharedMaterial = sprite.sharedMaterial;
            spriteParede.sortingLayerID = sprite.sortingLayerID;
            spriteParede.sortingOrder = sprite.sortingOrder;
            spriteParede.maskInteraction = sprite.maskInteraction;
            spriteParede.renderingLayerMask = sprite.renderingLayerMask;
        }

        // O Animator e a lógica de direção continuam usando o SpriteRenderer original.
        spriteParede.sprite = poseAgarradaParede != null ? poseAgarradaParede : sprite.sprite;
        spriteParede.color = sprite.color;
        spriteParede.flipX = ladoPoseParede < 0f;
        spriteParede.flipY = sprite.flipY;
        float mistura = Mathf.SmoothStep(0f, 1f, progressoPoseParede);
        var pose = spriteParede.transform;
        pose.localRotation = Quaternion.Euler(0f, 0f, ladoPoseParede * 90f * mistura);
        if (spriteParede.sprite != null)
        {
            // Alinha o pé do sprite girado à borda da cápsula, evitando que
            // a pose avance para dentro do tile quando a parede está próxima.
            Bounds capsula = colisorRaposa.bounds;
            float borda = ladoPoseParede < 0f ? capsula.min.x : capsula.max.x;
            float bordaLocal = transform.InverseTransformPoint(new Vector3(borda, capsula.center.y, transform.position.z)).x;
            float pe = spriteParede.sprite.bounds.min.y;
            // Compensa a margem transparente abaixo das patas no quadro de apoio.
            if (poseAgarradaParede != null) pe += 2f / poseAgarradaParede.pixelsPerUnit;
            pose.localPosition = Vector3.right * ((bordaLocal + ladoPoseParede * pe) * mistura);
        }
        spriteParede.enabled = sprite.enabled;
        sprite.forceRenderingOff = true;
    }

    private bool DetectarParedeVisual(out float normalX)
    {
        // O sensor dos pés pode alcançar uma parede lateral. Para a pose visual,
        // só uma superfície que sustenta a cápsula conta como chão.
        normalX = 0f;
        int quantidade = colisorRaposa.GetContacts(contatosPlataforma);
        for (int i = 0; i < quantidade; i++)
        {
            var contato = contatosPlataforma[i];
            var apoio = contato.collider == colisorRaposa ? contato.otherCollider : contato.collider;
            if (apoio == null || (camadaChao.value & (1 << apoio.gameObject.layer)) == 0) continue;
            if (contato.normal.y > 0.5f && apoio != plataformaIgnorada) return false;
            if (Mathf.Abs(contato.normal.x) >= 0.8f && Mathf.Abs(contato.normal.y) <= 0.5f &&
                !apoio.usedByEffector && !apoio.CompareTag("hitkill") &&
                !apoio.CompareTag("Dano") && !apoio.CompareTag("Inimigo"))
                normalX = Mathf.Sign(contato.normal.x);
        }
        return normalX != 0f || DetectarParede(out normalX);
    }

    // Método responsável por mandar as variáveis para o Animator Controller
    private void AtualizarAnimacoes()
    {
        if (anim == null) return;

        // Passa a velocidade absoluta no eixo X (Mathf.Abs transforma números negativos em positivos)
        anim.SetFloat("speed", Mathf.Abs(rb.linearVelocity.x));

        // Passa se está tocando o chão
        anim.SetBool("isGrounded", estaNoChao);

        // Passa se está executando o dash
        anim.SetBool("isDashing", estaNoDash);
    }

    private IEnumerator ExecutarDash()
    {
        podeDash = false;
        estaNoDash = true;

        if (particulasDash != null)
        {
            particulasDash.Play();
        }
        if (fonteAudio != null && somDash != null)
        {
            fonteAudio.pitch = 1f; // Garante que o pitch volte ao normal (caso tenha mudado nos passos)
            fonteAudio.PlayOneShot(somDash);
        }

        float gravidadeOriginal = rb.gravityScale;
        rb.gravityScale = 0f;

        // Se o flipX estiver ativo, a direção do dash vai para a esquerda (-1), senão vai para a direita (1)
        float direcaoDash = direcaoHorizontal != 0 ? Mathf.Sign(direcaoHorizontal) : (sprite.flipX ? -1f : 1f);

        rb.linearVelocity = new Vector2(direcaoDash * velocidadeDash, 0f);

        yield return new WaitForSeconds(duracaoDash);

        if (particulasDash != null)
        {
            particulasDash.Stop();
        }

        rb.gravityScale = gravidadeOriginal;
        estaNoDash = false;

        yield return new WaitForSeconds(cooldownDash);
        podeDash = true;
    }
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (comandosBloqueados || Time.timeScale <= 0f) return;
        if (collision.collider.CompareTag("hitkill"))
        {
            MorteInstantanea();
            return;
        }

        // Apenas o Goblin com colisor sólido nesta primeira implementação.
        Goblin_bomba goblin = collision.collider.GetComponentInParent<Goblin_bomba>();
        if (goblin == null || !goblin.CompareTag("Inimigo")) return;
        if (inimigosDerrotados.Contains(goblin.gameObject)) return;

        bool pisao = false;
        if (!estaNoDash && velocidadeVerticalAntesDaFisica < -0.05f)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > 0.6f)
                {
                    pisao = true;
                    break;
                }
            }
        }

        if (pisao)
        {
            inimigosDerrotados.Add(goblin.gameObject);
            goblin.gameObject.SetActive(false);
            Destroy(goblin.gameObject);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, forcaPuloCabeca);
        }

    }

    private bool morteInstantaneaIniciada;

    private void MorteInstantanea()
    {
        if (morteInstantaneaIniciada || scriptVida == null) return;
        morteInstantaneaIniciada = true;
        TomarDano();
        scriptVida.TomarDano(int.MaxValue);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (comandosBloqueados || Time.timeScale <= 0f) return;
        if (collision.CompareTag("hitkill"))
        {
            MorteInstantanea();
            return;
        }

        if (collision.CompareTag("Dano"))
        {
            TomarDano();
            if (scriptVida != null) scriptVida.TomarDano(1);
        }
        // Mantém a compatibilidade com os inimigos antigos que usam Trigger,
        // mas exige que os pés estejam acima do centro do inimigo.
        if (collision.CompareTag("Inimigo") && !estaNoDash &&
            rb.linearVelocity.y < -0.05f &&
            checadorDeChao.position.y >= collision.bounds.center.y &&
            inimigosDerrotados.Add(collision.gameObject))
        {
            collision.gameObject.SetActive(false);
            Destroy(collision.gameObject);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, forcaPuloCabeca);
        }
    }
}
