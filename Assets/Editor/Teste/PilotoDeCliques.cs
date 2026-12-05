using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Teste "como uma pessoa jogando": percorre o jogo só com cliques na tela (posição do botão -> raycast do
// EventSystem -> clique), toques e arrastos simulados (Toque) e teclas simuladas (Teclado), sem chamar
// métodos dos managers. Pra decidir onde tocar ele "olha a tela" (lê posições e estados, como a criança veria).
// Anota botão que não responde, coberto ou fora da área 16:9, texto cortado ou pequeno, material rosa,
// erros e avisos do Console, e tira fotos (1920x1080) em Temp/fotos_finais.
// Uso: entrar em Play no Menu_Inicial e chamar PilotoDeCliques.Comecar() (ou o menu Cidade Viva > Teste).
public static class PilotoDeCliques
{
    const string Pasta = "Temp/piloto_final";
    const string PastaDasFotos = "Temp/fotos_finais";
    static Stack<IEnumerator> pilha;
    static float espera;
    static int fotos;
    static readonly HashSet<string> console = new HashSet<string>();
    static readonly HashSet<string> cartoesFotografados = new HashSet<string>();
    static readonly HashSet<string> notasDadas = new HashSet<string>();
    static string[] partes;

    [MenuItem("Cidade Viva/Teste/Piloto de cliques (fluxo inteiro, em Play no menu)")]
    public static void PeloMenu() => Comecar();

    public static void Comecar(params string[] somente)
    {
        if (!EditorApplication.isPlaying) { Debug.LogError("[Piloto] Entre em Play no Menu_Inicial antes."); return; }
        partes = somente;
        Directory.CreateDirectory(Pasta);
        Directory.CreateDirectory(PastaDasFotos);
        foreach (string f in new[] { "log.txt", "notas.txt", "console.txt", "desempenho.txt", "textos.txt" })
            File.WriteAllText(Path.Combine(Pasta, f), "");
        console.Clear(); cartoesFotografados.Clear(); notasDadas.Clear(); fotos = 0;
        Application.logMessageReceived -= AoLogar;
        Application.logMessageReceived += AoLogar;
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Piloto 1920x1080");
        pilha = new Stack<IEnumerator>();
        pilha.Push(Roteiro());
        EditorApplication.update -= Passo;
        EditorApplication.update += Passo;
    }

    static bool Faz(string parte) => partes == null || partes.Length == 0 || partes.Contains(parte);

    // ------------------------------------------------------------------ motor

    static void Passo()
    {
        if (!EditorApplication.isPlaying) { L("TIMEOUT saiu do play"); Parar(); return; }
        if (Time.unscaledTime < espera) return;
        try
        {
            while (pilha.Count > 0)
            {
                var e = pilha.Peek();
                if (!e.MoveNext()) { pilha.Pop(); continue; }
                if (e.Current is IEnumerator sub) { pilha.Push(sub); continue; }
                espera = Time.unscaledTime + (e.Current is float f ? f : 0f);
                return;
            }
            Parar();
        }
        catch (Exception ex) { L("TIMEOUT erro do piloto: " + ex); Parar(); }
    }

    static void Parar()
    {
        EditorApplication.update -= Passo;
        Application.logMessageReceived -= AoLogar;
        Toque.PararDeSimular();
    }

    static void AoLogar(string msg, string pilhaDeChamadas, LogType tipo)
    {
        if (tipo == LogType.Log) return;
        string linha = msg.Split('\n')[0];
        string origem = pilhaDeChamadas.Split('\n').FirstOrDefault(l => l.Contains("Assets/")) ?? "";
        string chave = tipo + "|" + linha;
        if (console.Add(chave))
            File.AppendAllText(Path.Combine(Pasta, "console.txt"), $"[{tipo}] ({SceneManager.GetActiveScene().name}) {linha}  {origem.Trim()}\n");
    }

    static void L(string s) => File.AppendAllText(Path.Combine(Pasta, "log.txt"), $"{Time.unscaledTime:0.0} [{SceneManager.GetActiveScene().name}] {s}\n");

    static void Nota(string s)
    {
        if (!notasDadas.Add(s)) return;
        L("NOTA: " + s);
        File.AppendAllText(Path.Combine(Pasta, "notas.txt"), $"[{SceneManager.GetActiveScene().name}] {s}\n");
    }

    static string Cena => SceneManager.GetActiveScene().name;

    // Espera, cuidando do cartão do verbete (foto da primeira vez e "Continuar").
    static IEnumerator Esperar(float seg) { yield return EsperarAte(() => false, seg); }

    static IEnumerator EsperarAte(Func<bool> pronto, float max, string oque = null)
    {
        float t0 = Time.unscaledTime;
        while (!pronto())
        {
            if (CartaoVerbete.EstaAberto) yield return FecharCartao();
            if (Time.unscaledTime - t0 > max)
            {
                if (oque != null) Nota("demorou demais: " + oque);
                yield break;
            }
            yield return 0.05f;
        }
    }

    static IEnumerator FecharCartao()
    {
        var c = UnityEngine.Object.FindAnyObjectByType<CartaoVerbete>();
        if (c == null) yield break;
        float t0 = Time.unscaledTime;
        while (!c.botaoContinuar.interactable && Time.unscaledTime - t0 < 4f) yield return 0.1f;
        string palavra = c.textoDaPalavra.text;
        if (cartoesFotografados.Add(palavra)) yield return Foto("cartao_" + palavra.Replace(' ', '_'));
        Clicar(c.botaoContinuar, "Continuar (cartão " + palavra + ")");
        yield return 0.6f;
    }

    // ------------------------------------------------------------------ ver a tela

    static Rect AreaEmPixels
    {
        get
        {
            Rect a = TelaFixa.Area;
            return new Rect(a.x * Screen.width, a.y * Screen.height, a.width * Screen.width, a.height * Screen.height);
        }
    }

    static Vector2 NaTela(RectTransform rt)
    {
        Canvas canvas = rt.GetComponentInParent<Canvas>().rootCanvas;
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
    }

    static Vector2 NaTela(Vector3 mundo)
    {
        Vector3 p = Camera.main.WorldToScreenPoint(mundo);
        return new Vector2(p.x, p.y);
    }

    static bool Visivel(Vector3 mundo)
    {
        Vector3 p = Camera.main.WorldToScreenPoint(mundo);
        return p.z > 0f && AreaEmPixels.Contains(new Vector2(p.x, p.y));
    }

    static Selectable Botao(string nome)
    {
        var candidatos = UnityEngine.Object.FindObjectsByType<Selectable>(FindObjectsInactive.Exclude)
            .Where(s => s.gameObject.activeInHierarchy)
            .Where(s => s.name == nome || (s.GetComponentInChildren<Text>() != null && s.GetComponentInChildren<Text>().text == nome)).ToList();
        // Se há mais de um com o mesmo nome, vale o que está por cima (o que a criança vê e toca).
        foreach (var s in candidatos)
        {
            var es = EventSystem.current;
            if (es == null) break;
            var dados = new PointerEventData(es) { position = NaTela((RectTransform)s.transform) };
            var hits = new List<RaycastResult>();
            es.RaycastAll(dados, hits);
            if (hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(s.transform)) return s;
        }
        return candidatos.FirstOrDefault();
    }

    static string Caminho(Transform t)
    {
        var partes = new List<string>();
        for (int i = 0; t != null && i < 4; i++, t = t.parent) partes.Insert(0, t.name);
        return string.Join("/", partes);
    }

    // Clica como um dedo: acha o botão na tela, faz o raycast do EventSystem e clica no que estiver por cima.
    static bool Clicar(Selectable alvo, string rotulo)
    {
        if (alvo == null) { Nota($"botão \"{rotulo}\" não existe ou não está à mostra"); return false; }
        if (!alvo.interactable) Nota($"botão \"{rotulo}\" está desligado (interactable = false) na hora de tocar");
        Vector2 p = NaTela((RectTransform)alvo.transform);
        if (!AreaEmPixels.Contains(p)) Nota($"botão \"{rotulo}\" está FORA da área 16:9 ({p.x:0},{p.y:0})");
        var es = EventSystem.current;
        if (es == null) { Nota("cena sem EventSystem: " + rotulo); return false; }
        var dados = new PointerEventData(es) { position = p, button = PointerEventData.InputButton.Left, clickCount = 1 };
        var hits = new List<RaycastResult>();
        es.RaycastAll(dados, hits);
        if (hits.Count == 0) { Nota($"botão \"{rotulo}\": o toque não acerta nada (sem raycast)"); return false; }
        GameObject topo = hits[0].gameObject;
        bool certo = topo.transform.IsChildOf(alvo.transform);
        if (!certo) Nota($"botão \"{rotulo}\" está COBERTO por {Caminho(topo.transform)}");
        dados.pointerCurrentRaycast = dados.pointerPressRaycast = hits[0];
        GameObject press = ExecuteEvents.ExecuteHierarchy(topo, dados, ExecuteEvents.pointerDownHandler);
        GameObject click = ExecuteEvents.GetEventHandler<IPointerClickHandler>(topo);
        dados.pointerPress = press ?? click;
        dados.rawPointerPress = topo;
        if (dados.pointerPress != null) ExecuteEvents.Execute(dados.pointerPress, dados, ExecuteEvents.pointerUpHandler);
        if (click != null) ExecuteEvents.Execute(click, dados, ExecuteEvents.pointerClickHandler);
        L($"clique: {rotulo} {(certo ? "ok" : "(acertou outra coisa)")}");
        return certo;
    }

    static bool Clicar(string nome) => Clicar(Botao(nome), nome);

    // Segurar e soltar (botões de acelerar/virar, que respondem a apertar e soltar).
    static readonly Dictionary<Selectable, PointerEventData> segurados = new Dictionary<Selectable, PointerEventData>();

    static void Segurar(Selectable alvo, bool segurar, string rotulo)
    {
        if (alvo == null) { Nota($"botão de segurar \"{rotulo}\" não existe"); return; }
        if (segurar == segurados.ContainsKey(alvo)) return;
        if (segurar)
        {
            Vector2 p = NaTela((RectTransform)alvo.transform);
            if (!AreaEmPixels.Contains(p)) Nota($"botão \"{rotulo}\" está FORA da área 16:9");
            var dados = new PointerEventData(EventSystem.current) { position = p, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(dados, hits);
            if (hits.Count == 0) { Nota($"botão de segurar \"{rotulo}\": o toque não acerta nada"); return; }
            if (!hits[0].gameObject.transform.IsChildOf(alvo.transform)) Nota($"botão \"{rotulo}\" está COBERTO por {Caminho(hits[0].gameObject.transform)}");
            dados.pointerCurrentRaycast = dados.pointerPressRaycast = hits[0];
            dados.pointerPress = ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, dados, ExecuteEvents.pointerDownHandler);
            segurados[alvo] = dados;
        }
        else
        {
            var dados = segurados[alvo];
            segurados.Remove(alvo);
            if (dados.pointerPress != null) ExecuteEvents.Execute(dados.pointerPress, dados, ExecuteEvents.pointerUpHandler);
        }
    }

    static void SoltarTudo()
    {
        foreach (var s in segurados.Keys.ToList()) Segurar(s, false, s.name);
    }

    // Toque com o dedo num objeto 3D (ou num ponto da tela).
    static IEnumerator Tocar(Vector2 p, string rotulo)
    {
        if (!AreaEmPixels.Contains(p)) Nota($"toque em \"{rotulo}\" fora da área 16:9");
        Toque.Simular(p, true);
        yield return 0.08f;
        Toque.Simular(p, false);
        yield return 0.08f;
        L("toque: " + rotulo);
    }

    static IEnumerator Arrastar(Vector2 de, Vector2 ate, float duracao, string rotulo)
    {
        Toque.Simular(de, true);
        yield return 0.1f;
        int passos = Mathf.Max(6, Mathf.RoundToInt(duracao / 0.04f));
        for (int i = 1; i <= passos; i++)
        {
            Toque.Simular(Vector2.Lerp(de, ate, i / (float)passos), true);
            yield return 0.04f;
        }
        yield return 0.1f;
        Toque.Simular(ate, false);
        yield return 0.15f;
        L($"arrasto: {rotulo}");
    }

    static IEnumerator Tecla(KeyCode k, float duracao = 0.1f)
    {
        Teclado.Simular(k, true);
        yield return duracao;
        Teclado.Simular(k, false);
        yield return 0.05f;
    }

    // ------------------------------------------------------------------ fotos e inspeção

    static IEnumerator Foto(string nome)
    {
        yield return 0.15f;
        fotos++;
        string arquivo = $"{PastaDasFotos}/{fotos:00}_{Cena}_{nome}.png";
        ScreenCapture.CaptureScreenshot(arquivo);
        yield return 0.25f;
        Inspecionar(nome);
    }

    // Texto cortado ou pequeno, material rosa.
    static void Inspecionar(string momento)
    {
        float escalaPra1080 = 1080f / Mathf.Max(1f, AreaEmPixels.height);
        foreach (Text t in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude))
        {
            if (!t.isActiveAndEnabled || string.IsNullOrWhiteSpace(t.text) || t.color.a < 0.1f) continue;
            Canvas c = t.canvas;
            if (c == null || c.renderMode == RenderMode.WorldSpace) continue;
            var gen = t.cachedTextGenerator;
            int tamanho = t.resizeTextForBestFit && gen.fontSizeUsedForBestFit > 0 ? gen.fontSizeUsedForBestFit : t.fontSize;
            float px = tamanho * c.scaleFactor * escalaPra1080;
            string texto = t.text.Replace("\n", " ");
            if (texto.Length > 40) texto = texto.Substring(0, 40) + "...";
            if (px < 26f) Nota($"texto pequeno ({px:0} px em 1080): \"{texto}\" ({Caminho(t.transform)})");
            if (gen.characterCountVisible > 0 && gen.characterCountVisible < t.text.Replace("\n", "").Replace(" ", "").Length * 0.95f
                && t.verticalOverflow == VerticalWrapMode.Truncate)
                Nota($"texto CORTADO: \"{texto}\" ({Caminho(t.transform)})");
        }
        foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            foreach (Material m in r.sharedMaterials)
                if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader")
                    Nota($"MATERIAL faltando/rosa em {Caminho(r.transform)}");
        }
    }

    static IEnumerator Medir(string nome)
    {
        int quadros = 0;
        float t0 = Time.unscaledTime;
        int tris = 0, batches = 0, setPass = 0;
        while (Time.unscaledTime - t0 < 2f)
        {
            quadros++;
            tris = Mathf.Max(tris, UnityStats.triangles);
            batches = Mathf.Max(batches, UnityStats.drawCalls);
            setPass = Mathf.Max(setPass, UnityStats.setPassCalls);
            yield return 0f;
        }
        float fps = quadros / (Time.unscaledTime - t0);
        int luzes = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Count(l => l.enabled);
        int sombras = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Count(r => r.enabled && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off);
        File.AppendAllText(Path.Combine(Pasta, "desempenho.txt"), $"{Cena}\t{nome}\tfps={fps:0}\ttriangulos={tris}\tdrawcalls={batches}\tsetpass={setPass}\tluzes={luzes}\tcom_sombra={sombras}\n");
    }

    // ------------------------------------------------------------------ roteiro

    static IEnumerator Roteiro()
    {
        L("== começo");
        yield return 2f;
        if (Faz("obras_todos") || Faz("ruas_todos"))
        {
            if (Faz("obras_todos")) yield return TodosOsNiveis("Minigame_Obras", "Pontes e Passagens", 5, ObrasNivel);
            if (Faz("ruas_todos")) yield return TodosOsNiveis("Minigame_Obras", "Planejar a rua", 5, ObrasNivel);
            L("FIM");
            yield break;
        }
        if (Faz("oficina_todos") || Faz("motorista_todos") || Faz("sinaleiro_todos") || Faz("carro_todos") || Faz("pedalada_todos"))
        {
            if (Faz("oficina_todos")) yield return TodosOsNiveis("Minigame_Oficina", null, 5, OficinaNivel);
            if (Faz("motorista_todos")) yield return TodosOsNiveis("Minigame_Sinais", "Motorista Mirim", 3, MotoristaNivel);
            if (Faz("sinaleiro_todos")) yield return TodosOsNiveis("Minigame_Sinais", "Sinaleiro", 5, SinaleiroNivel);
            if (Faz("carro_todos")) yield return TodosOsNiveis("Minigame_RuaViva_Carro", null, 5, CarroNivel);
            if (Faz("pedalada_todos")) yield return TodosOsNiveis("Minigame_RuaViva_Pedalada", null, 3, PedaladaNivel);
            L("FIM");
            yield break;
        }
        if (Faz("corre_pulos"))
        {
            yield return TodosOsNiveis("Minigame_CorreCorrendo", null, 5, CorrePulos);
            L("FIM");
            yield break;
        }
        if (Faz("estacoes"))
        {
            // Um nível de cada estação (2026-12-04, conferência antes da apresentação).
            limiteDeNiveis = 1;
            yield return TodosOsNiveis("Minigame_Oficina", null, 5, OficinaNivel);
            yield return TodosOsNiveis("Minigame_Obras", "Pontes e Passagens", 5, ObrasNivel);
            yield return TodosOsNiveis("Minigame_Obras", "Planejar a rua", 5, ObrasNivel);
            yield return TodosOsNiveis("Minigame_Sinais", "Motorista Mirim", 3, MotoristaNivel);
            yield return TodosOsNiveis("Minigame_Sinais", "Sinaleiro", 5, SinaleiroNivel);
            yield return TodosOsNiveis("Minigame_RuaViva_Carro", null, 5, CarroNivel);
            yield return TodosOsNiveis("Minigame_RuaViva_Pedalada", null, 3, PedaladaNivel);
            limiteDeNiveis = 0;
            if (!Faz("loja_varios")) { L("FIM"); yield break; }
        }
        if (Faz("loja_varios")) { yield return LojaVarios(); L("FIM"); yield break; }
        if (Faz("menu")) yield return Menu();
        if (Faz("entrar")) yield return Entrar();
        if (Faz("abertura")) yield return Abertura();
        if (Faz("transito")) yield return Transito();
        if (Faz("final")) yield return Final();
        if (Faz("campanha_inteira")) yield return CampanhaInteira();
        if (Faz("depois_do_final")) { yield return EsperarAte(() => Cena == "Hub" && Camp != null, 10, "Hub"); yield return 2f; yield return FestaEPrecos(); }
        if (Faz("professor")) yield return Professor();
        yield return EsperarAte(() => Cena == "Hub", 10, "chegar no Hub");
        if (Faz("hub")) { yield return Foto("hub"); yield return Medir("andando"); }
        if (Faz("campanha")) yield return CampanhaDia1();
        if (Faz("campanha_antiga")) yield return CampanhaPerfilAntigo();
        if (Faz("fim_do_dia")) yield return FimDoDia1();
        if (Faz("mapa")) yield return HubNovo();
        if (Faz("mais_jogos")) yield return MaisJogos();
        if (Faz("oficina")) yield return Area("Area_Oficina", "Minigame_Oficina", null, Oficina());
        if (Faz("obras")) yield return Area("Area_ObrasDaCidade", "Minigame_Obras", "Pontes e Passagens", Obras());
        if (Faz("ruas")) yield return Area("Area_ObrasDaCidade", "Minigame_Obras", "Planejar a rua", Obras());
        if (Faz("motorista")) yield return Area("Area_CruzamentoCentral", "Minigame_Sinais", "Motorista Mirim", Motorista());
        if (Faz("sinaleiro")) yield return Area("Area_CruzamentoCentral", "Minigame_Sinais", "Sinaleiro", Sinaleiro());
        if (Faz("carro")) yield return Area("Area_RuaViva", "Minigame_RuaViva_Carro", "Passeio de Carro", Carro());
        if (Faz("pedalada")) yield return Area("Area_RuaViva", "Minigame_RuaViva_Carro", "Pedalada", Pedalada());
        if (Faz("travessia")) yield return Area("Area_TravessiaSegura", "Minigame_TravessiaSegura", null, Travessia());
        if (Faz("corre")) yield return Area("Area_CorreCorrendo", "Minigame_CorreCorrendo", null, Corre());
        if (Faz("album")) yield return Album();
        if (Faz("loja")) yield return LojaDoHub();
        if (Faz("sair")) yield return Sair();
        L("FIM");
    }

    static IEnumerator Menu()
    {
        yield return Foto("menu");
        yield return Medir("menu");
        Clicar("Créditos");
        yield return 0.5f;
        yield return Foto("creditos");
        Clicar(GameObject.Find("Tela_Creditos").transform.Find("Cartao/Botao_Voltar").GetComponent<Button>(), "Voltar (créditos)");
        yield return 0.4f;
        Clicar("Criar meu perfil");
        yield return 0.5f;
        foreach (char c in "PILOTO") { Clicar("Tecla_" + c); yield return 0.12f; }
        yield return Foto("criar_nome");
        Clicar("Botao_Pronto");
        yield return 0.5f;
        var avatar = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).Where(b => b.name.StartsWith("Avatar_")).OrderBy(b => b.name).FirstOrDefault();
        Clicar(avatar, "avatar");
        yield return 0.3f;
        yield return Foto("criar_avatar");
        Clicar("Botao_Pronto");
        yield return 0.5f;
        var figuras = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).Where(b => b.name.StartsWith("Figura_")).OrderBy(b => b.name).ToList();
        var menu = UnityEngine.Object.FindAnyObjectByType<MenuInicial>();
        // 1ª vez: escolhe, guarda e erra a repetição 3 vezes -> volta a escolher.
        for (int i = 0; i < 3 && i < figuras.Count; i++) { Clicar(figuras[i], "figura " + figuras[i].name); yield return 0.25f; }
        yield return Foto("criar_codigo");
        Clicar("Botao_Pronto");
        yield return 0.5f;
        bool guardar = menu.telaGuardar != null && menu.telaGuardar.activeInHierarchy;
        L($"tela Guarde o seu código: {guardar}; figuras grandes = escolhidas: {menu.figurasGuardadas.Select(f => f.sprite).SequenceEqual(menu.espacosDoCodigo.Select(f => f.sprite))}");
        if (!guardar) Nota("depois do Pronto não apareceu a tela Guarde o seu código");
        yield return Foto("guardar_codigo");
        Clicar("Botao_Ja_Guardei");
        yield return 0.5f;
        L($"repetir: título \"{menu.tituloDoCodigo.text}\", Pronto visível: {Botao("Botao_Pronto") != null}");
        for (int erro = 1; erro <= 3; erro++)
        {
            foreach (int i in new[] { 5, 4, 3 }) { Clicar(figuras[i], "figura errada " + figuras[i].name); yield return 0.2f; }
            yield return 0.7f;
            L($"erro {erro}: recado \"{menu.mensagemDoCodigo.text}\"");
            if (erro == 1) yield return Foto("repetir_errado");
            if (erro == 1 && menu.mensagemDoCodigo.text != menu.mensagemRepeticaoErrada) Nota("recado do erro na repetição diferente do pedido");
            yield return erro < 3 ? 1f : 2f;
        }
        L($"depois de 3 erros: título \"{menu.tituloDoCodigo.text}\", tela do código: {menu.telaCodigo.activeInHierarchy}, Pronto visível: {Botao("Botao_Pronto") != null}");
        if (menu.tituloDoCodigo.text != menu.tituloAoCriar) Nota("depois de 3 erros não voltou a escolher o código");
        // 2ª vez: escolhe, guarda, erra uma vez e acerta.
        for (int i = 0; i < 3 && i < figuras.Count; i++) { Clicar(figuras[i], "figura " + figuras[i].name); yield return 0.25f; }
        Clicar("Botao_Pronto");
        yield return 0.5f;
        Clicar("Botao_Ja_Guardei");
        yield return 0.5f;
        foreach (int i in new[] { 1, 0, 2 }) { Clicar(figuras[i], "figura fora de ordem " + figuras[i].name); yield return 0.2f; }
        yield return 1.8f;
        L($"fora de ordem: recado \"{menu.mensagemDoCodigo.text}\", ainda no menu: {Cena == "Menu_Inicial"}");
        for (int i = 0; i < 3 && i < figuras.Count; i++) { Clicar(figuras[i], "figura " + figuras[i].name); yield return 0.25f; }
        yield return EsperarAte(() => Cena != "Menu_Inicial", 8, "sair do menu depois de repetir o código");
        L("perfil ativo: " + Perfis.Ativo.nome);
    }

    static IEnumerator Entrar()
    {
        yield return EsperarAte(() => Cena == "Menu_Inicial", 5);
        Clicar("Entrar");
        yield return 0.8f;
        var item = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).FirstOrDefault(b => b.name.StartsWith("Perfil_Piloto"));
        Clicar(item, "perfil Piloto");
        yield return 0.6f;
        var figuras = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).Where(b => b.name.StartsWith("Figura_")).OrderBy(b => b.name).ToList();
        for (int i = 0; i < 3 && i < figuras.Count; i++) { Clicar(figuras[i], "figura " + figuras[i].name); yield return 0.25f; }
        yield return Foto("entrar_codigo");
        Clicar("Botao_Pronto");
        yield return EsperarAte(() => Cena == "Hub", 8, "entrar no Hub com o perfil");
    }

    // Abertura e final dentro do Hub (2026-12-03): 2 fotos por plano (começo, depois da mistura, e meio).
    static IEnumerator Abertura()
    {
        yield return EsperarAte(() => Cena == "Hub" && Filme() != null && Filme().Rodando, 10, "abrir a abertura no Hub");
        var c = Filme();
        if (c == null || !c.Rodando) yield break;
        yield return Filmar(c, "abertura");
        yield return EsperarAte(() => !c.Rodando, 15, "a abertura acabar");
        var cf = UnityEngine.Object.FindAnyObjectByType<CameraFollow>();
        var jog = GameObject.Find("Player");
        if (cf != null && jog != null)
        {
            float d = Vector3.Distance(cf.transform.position, cf.PosicaoPara(jog.transform.position));
            L($"fim da abertura: câmera do jogo a {d:0.00} m da pose do jogo; CameraFollow {(cf.enabled ? "ligado" : "DESLIGADO")}; movimento {(jog.GetComponent<PlayerMovement>().enabled ? "ligado" : "DESLIGADO")}; brain {(cf.GetComponent<Unity.Cinemachine.CinemachineBrain>() == null ? "removido" : "AINDA LÁ")}");
            if (d > 0.5f) Nota($"a câmera do jogo começou {d:0.00} m longe da pose do jogo");
        }
        var ui = GameObject.Find("UI_Hub");
        L("UI_Hub " + (ui != null && ui.activeInHierarchy ? "ligada" : "DESLIGADA"));
        yield return Foto("abertura_fim_jogo");
    }

    static CinematicaDoHub Filme() => UnityEngine.Object.FindObjectsByType<CinematicaDoHub>(FindObjectsInactive.Include).FirstOrDefault();

    static IEnumerator Filmar(CinematicaDoHub c, string nome)
    {
        var f = c.EhFinal ? c.final : c.abertura;
        float t0 = Time.unscaledTime;
        bool ouviu = false, mediu = false;
        for (int i = 0; i < f.planos.Length; i++)
        {
            var p = f.planos[i];
            foreach (var (quando, sufixo) in new[] { (p.inicio + c.mistura + 0.15f, "a_inicio"), ((p.inicio + p.fim) * 0.5f + 0.3f, "b_meio") })
            {
                while (c.Rodando && !c.NaTelaFinal && c.Tempo < quando && Time.unscaledTime - t0 < 90f) yield return null;
                if (!c.Rodando || c.NaTelaFinal) yield break;
                yield return Foto($"{nome}_{i + 1}_{p.nome}_{sufixo}");
                var tr = UnityEngine.Object.FindAnyObjectByType<TrafegoDaCidade>();
                L($"{nome} plano {i + 1} {p.nome} {sufixo}: t={c.Tempo:0.0} legenda=\"{c.LegendaAtual}\" carros={(tr != null ? tr.Quantidade : -1)} câmera={Camera.main.transform.position}" + (c.agua != null ? $" água={c.agua.nivel:0.00}" : ""));
            }
            if (!ouviu && !string.IsNullOrEmpty(c.LegendaAtual) && c.botaoOuvir != null && c.botaoOuvir.activeInHierarchy) { ouviu = true; Clicar(c.botaoOuvir.GetComponent<Button>(), "Ouvir (legenda)"); }
            if (!c.EhFinal && i == 3 && !mediu) { mediu = true; yield return Medir("enchente"); }
            if (c.EhFinal && i == 0 && !mediu) { mediu = true; yield return Medir("final_transito"); }
        }
        L($"{nome}: {Time.unscaledTime - t0:0.0} s de filme");
    }

    static IEnumerator Final()
    {
        if (Cena != "Hub") yield return EsperarAte(() => Cena == "Hub", 10, "estar no Hub");
        L("== final (Ver o final)");
        Historia.VerFinal();
        yield return EsperarAte(() => Cena == "Hub" && Filme() != null && Filme().Rodando, 10, "abrir o final");
        var c = Filme();
        if (c == null || !c.Rodando) yield break;
        yield return Filmar(c, "final");
        yield return EsperarAte(() => c.NaTelaFinal, 25, "tela final");
        yield return 1.2f;
        yield return Foto("final_tela");
        Clicar(c.telaFinal.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == "Botao_Voltar_Ao_Hub"), "Voltar ao Hub");
        yield return 2f;
        yield return EsperarAte(() => Cena == "Hub" && (Filme() == null || !Filme().Rodando), 10, "voltar ao Hub");
        L("voltou ao Hub depois do final");
    }

    // Trânsito no Hub: liga à força, mede por 20 s se alguém furou o sinal ou encostou em outro carro.
    // Dois carros se tocam se as caixas (comprimento 2*meio, largura 2 m, giradas) se sobrepõem, com 0,3 m de folga.
    // Antes media só a distância entre os centros, e um ônibus na faixa do lado (a 4 m) contava como "encostou".
    static bool Encostam(Vector3 pa, Vector3 fa, float ma, Vector3 pb, Vector3 fb, float mb)
    {
        Vector2 a = new Vector2(pa.x, pa.z), b = new Vector2(pb.x, pb.z);
        Vector2 ua = new Vector2(fa.x, fa.z).normalized, ub = new Vector2(fb.x, fb.z).normalized;
        var eixos = new[] { ua, new Vector2(-ua.y, ua.x), ub, new Vector2(-ub.y, ub.x) };
        foreach (var e in eixos)
        {
            float ra = Mathf.Abs(Vector2.Dot(ua, e)) * ma + Mathf.Abs(Vector2.Dot(new Vector2(-ua.y, ua.x), e)) * 1f;
            float rb = Mathf.Abs(Vector2.Dot(ub, e)) * mb + Mathf.Abs(Vector2.Dot(new Vector2(-ub.y, ub.x), e)) * 1f;
            if (Mathf.Abs(Vector2.Dot(b - a, e)) > ra + rb + 0.3f) return false;
        }
        return true;
    }

    static IEnumerator Transito()
    {
        var tr = UnityEngine.Object.FindAnyObjectByType<TrafegoDaCidade>();
        if (tr == null) { Nota("sem TrafegoDaCidade no Hub"); yield break; }
        L("== trânsito");
        TrafegoDaCidade.ligadoPelaCinematica = true;
        tr.Ligar();
        int furos = 0, batidas = 0; float menor = 99f; int amostras = 0; float vmax = 0f;
        var dentro = new Dictionary<int, bool>();
        float t0 = Time.unscaledTime;
        while (Time.unscaledTime - t0 < 20f)
        {
            var lista = tr.Carros().ToList();
            for (int i = 0; i < lista.Count; i++)
            {
                vmax = Mathf.Max(vmax, lista[i].velocidade);
                for (int j = i + 1; j < lista.Count; j++)
                {
                    float d = Vector3.Distance(lista[i].posicao, lista[j].posicao) - lista[i].meio - lista[j].meio;
                    if (Encostam(lista[i].posicao, lista[i].frente, lista[i].meio, lista[j].posicao, lista[j].frente, lista[j].meio)) { batidas++; if (batidas <= 12) L($"  encostou: {lista[i].rota} ({lista[i].posicao.x:0.0}; {lista[i].posicao.z:0.0}) v {lista[i].velocidade:0.0} x {lista[j].rota} ({lista[j].posicao.x:0.0}; {lista[j].posicao.z:0.0}) v {lista[j].velocidade:0.0}"); }
                    if (Vector3.Dot(lista[i].frente, lista[j].frente) > 0.9f && Mathf.Abs(Vector3.Dot(lista[j].posicao - lista[i].posicao, new Vector3(lista[i].frente.z, 0, -lista[i].frente.x))) < 1.5f)
                        menor = Mathf.Min(menor, d);
                }
                // furou o vermelho: entrou num cruzamento com o sinal vermelho já fazia mais de 1 s
                foreach (var cz in tr.cruzamentos)
                {
                    var r = cz.area; var p = lista[i].posicao;
                    var atras = p - lista[i].frente * (lista[i].velocidade * 0.22f + 0.3f);
                    bool agora = p.x > r.xMin && p.x < r.xMax && p.z > r.yMin && p.z < r.yMax;
                    bool antes = atras.x > r.xMin && atras.x < r.xMax && atras.z > r.yMin && atras.z < r.yMax;
                    bool ns = Mathf.Abs(lista[i].frente.z) > Mathf.Abs(lista[i].frente.x);
                    bool fazendoCurva = Mathf.Abs(lista[i].frente.x) > 0.3f && Mathf.Abs(lista[i].frente.z) > 0.3f;
                    if (agora && !antes && !fazendoCurva && cz.Cor(ns, tr.Relogio - 1f) == CorDoSinal.Vermelho && cz.Cor(ns, tr.Relogio) == CorDoSinal.Vermelho)
                    {
                        furos++;
                        L($"  furo? {lista[i].rota} em {cz.nome} pos {p} v {lista[i].velocidade:0.0} ns {ns}");
                    }
                }
            }
            amostras++;
            yield return 0.2f;
        }
        L($"trânsito: {tr.Quantidade} carros, {amostras} amostras, menor distância entre carros na mesma faixa {menor:0.0} m, vel máx {vmax:0.0} m/s, possíveis furos de sinal {furos}, encostadas {batidas}");
        if (batidas > 0) Nota($"carros encostando: {batidas}");
        yield return Medir("transito_hub");
        TrafegoDaCidade.ligadoPelaCinematica = false;
        tr.Desligar();
        tr.AvaliarNoJogo();
    }

    // Anda até a área pela mesma trilha de setas da campanha (A* na grade do Hub), escolhe a aba e o nível 1,
    // joga, e volta ao Hub. (Até 2026-11-25 eram rotas fixas pelo mapa antigo.)
    static Vector3 V(float x, float z) => new Vector3(x, 0, z);

    static IEnumerator Area(string area, string cena, string aba, IEnumerator jogo)
    {
        L($"== {area} ({aba ?? cena})");
        if (Cena != "Hub")
        {
            Nota("estava em " + Cena + " em vez do Hub: voltando pela seta");
            Clicar("Botao_VoltarAoHub");
        }
        yield return EsperarAte(() => Cena == "Hub", 15, "voltar ao Hub");
        if (Cena != "Hub") yield break;
        yield return 1f;
        var player = GameObject.Find("Player");
        Vector3 destino = GameObject.Find(area).transform.position;
        var caminho = Camp != null ? Camp.Caminho(player.transform.position, destino) : new List<Vector3> { player.transform.position, destino };
        caminho.RemoveAt(0);
        foreach (Vector3 alvo in caminho)
        {
            yield return AndarAte(player, alvo, cena);
            if (Cena != "Hub") break;
        }
        yield return EsperarAte(() => Cena == cena, 6, "entrar em " + cena);
        if (Cena != cena) { Nota($"não entrou em {cena} andando até a área {area}"); yield break; }
        yield return 1.5f;
        yield return Foto("selecao" + (aba != null ? "_" + aba.Replace(' ', '_') : ""));
        if (aba != null)
        {
            var botaoDaAba = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).FirstOrDefault(b => b.GetComponentInChildren<Text>() != null && b.GetComponentInChildren<Text>().text == aba);
            if (botaoDaAba != null && !TituloDaSelecaoE(aba))
            {
                Clicar(botaoDaAba, "aba " + aba);
                yield return EsperarAte(() => TituloDaSelecaoE(aba), 8, "abrir a aba " + aba);
                yield return 1f;
                yield return Foto("selecao_" + aba.Replace(' ', '_'));
            }
        }
        Clicar("Nivel_1");
        yield return 2f;
        yield return jogo;
        SoltarTudo();
        Toque.PararDeSimular();
        yield return EsperarAte(() => UnityEngine.Object.FindAnyObjectByType<TelaFimDeJogo>() != null, 5, "tela de fim");
        yield return 1.5f;
        var fim = UnityEngine.Object.FindAnyObjectByType<TelaFimDeJogo>();
        if (fim != null)
        {
            yield return Foto("fim_de_jogo");
            L("fim: " + string.Join(" | ", fim.GetComponentsInChildren<Text>().Select(t => t.text.Replace("\n", " ")).Where(t => t.Length > 0)));
            Clicar("Button_VoltarAoHub");
        }
        else
        {
            Nota("sem tela de fim depois do nível 1 de " + (aba ?? cena) + ": voltando pelo botão da seta");
            Clicar("Botao_VoltarAoHub");
        }
        yield return EsperarAte(() => Cena == "Hub", 10, "voltar ao Hub");
    }

    static bool TituloDaSelecaoE(string aba)
    {
        var tela = UnityEngine.Object.FindAnyObjectByType<TelaSelecaoDeNivel>();
        return tela != null && tela.titulo != null && tela.titulo.text == aba;
    }

    static Vector3 Achatar(Vector3 v) => new Vector3(v.x, 0, v.z);

    static IEnumerator AndarAte(GameObject player, Vector3 alvo, string cenaDoFim)
    {
        float t0 = Time.unscaledTime, tUltimo = Time.unscaledTime;
        Vector3 ultimo = player.transform.position;
        KeyCode[] teclas = { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D };
        while (Cena == "Hub" && player != null)
        {
            Vector3 d = Achatar(alvo - player.transform.position);
            if (d.magnitude < 1f) break;
            var campanha = UnityEngine.Object.FindAnyObjectByType<CampanhaNoHub>();
            if (campanha != null && campanha.Conversando) break;
            // As setas andam em relação ao olhar da câmera.
            Vector3 frente = Achatar(Camera.main.transform.forward).normalized;
            Vector3 direita = Vector3.Cross(Vector3.up, frente);
            float f = Vector3.Dot(d.normalized, frente), r = Vector3.Dot(d.normalized, direita);
            Teclado.Simular(KeyCode.W, f > 0.3f);
            Teclado.Simular(KeyCode.S, f < -0.3f);
            Teclado.Simular(KeyCode.D, r > 0.3f);
            Teclado.Simular(KeyCode.A, r < -0.3f);
            if (Time.unscaledTime - tUltimo > 2.5f)
            {
                if (Vector3.Distance(player.transform.position, ultimo) < 0.6f)
                {
                    Nota($"o personagem ficou PRESO perto de {player.transform.position:F0} indo pra {alvo:F0}");
                    var cc = player.GetComponent<CharacterController>();
                    if (cc) cc.enabled = false;
                    // Avança só um pouco na direção do alvo (pular em cima dele pode cair dentro de uma área).
                    player.transform.position += Vector3.ClampMagnitude(Achatar(alvo - player.transform.position), 1.5f) + Vector3.up * 0.1f;
                    if (cc) cc.enabled = true;
                }
                ultimo = player.transform.position;
                tUltimo = Time.unscaledTime;
            }
            if (Time.unscaledTime - t0 > 40f) { Nota("andar demorou demais até " + alvo); break; }
            yield return 0.05f;
        }
        foreach (var k in teclas) Teclado.Simular(k, false);
    }

    // ------------------------------------------------------------------ campanha (Dia 1)

    static CampanhaNoHub Camp => UnityEngine.Object.FindAnyObjectByType<CampanhaNoHub>();
    static string Objetivo => Camp != null && Camp.barraDoObjetivo.activeSelf ? Camp.textoDoObjetivo.text : "(sem objetivo)";

    // Anda pela mesma trilha de setas que a criança vê.
    static IEnumerator SeguirTrilha(Vector3 alvo, string cenaDoFim = null)
    {
        var player = GameObject.Find("Player");
        var caminho = Camp.Caminho(player.transform.position, alvo);
        int setas = Camp.GetComponentsInChildren<Transform>().Count(t => t.name == "Seta_Da_Trilha");
        L($"trilha até {alvo:F0}: {caminho.Count} pontos; setas visíveis: {setas}");
        for (int i = 1; i < caminho.Count; i++)
        {
            yield return AndarAte(player, caminho[i], cenaDoFim);
            if (Cena != "Hub") yield break;
            if (Camp.Conversando)
            {
                L($"no caminho abriu conversa de {Camp.nomeDeQuemFala.text}: \"{Camp.textoDaFala.text}\"");
                yield break;
            }
        }
    }

    static IEnumerator Conversar(string quem)
    {
        yield return 0.3f;
        if (!Camp.Conversando)
        {
            var b = Botao("Botao_Conversar");
            if (b == null || !b.gameObject.activeInHierarchy) { Nota("botão Conversar não apareceu perto de " + quem); yield return Tecla(KeyCode.E); }
            else Clicar(b, "Conversar com " + quem);
        }
        yield return 0.5f;
        if (!Camp.Conversando) { Nota("a conversa com " + quem + " não abriu"); yield break; }
        int n = 0;
        while (Camp != null && Camp.Conversando && n < 10)
        {
            L($"balão de {Camp.nomeDeQuemFala.text}: \"{Camp.textoDaFala.text}\" [{Camp.textoDoSeguir.text}]");
            if (n == 0)
            {
                yield return Foto("conversa_" + quem);
                if (Camp.botaoOuvir.gameObject.activeInHierarchy) Clicar(Camp.botaoOuvir, "Ouvir");
            }
            yield return 0.4f;
            // O final pode começar no meio (a última fala da mãe): aí a conversa some sozinha.
            if (Camp == null || !Camp.Conversando || Camp.botaoSeguir == null || !Camp.botaoSeguir.gameObject.activeInHierarchy) break;
            Clicar(Camp.botaoSeguir, "Seguir");
            n++;
            yield return 0.5f;
            if (Camp == null) break;
        }
        if (Camp == null) yield break;
        L("objetivo agora: " + Objetivo);
    }

    static Vector3 Frente(NpcDaCampanha n) => n.transform.position + n.olharPadrao.normalized * 2.2f;

    static IEnumerator CampanhaDia1()
    {
        L("== campanha: perfil novo, tutorial e Dia 1");
        yield return EsperarAte(() => Cena == "Hub" && Camp != null, 10, "Hub com a campanha");
        yield return 1.5f;
        if (TutorialDosControles.Atual != null)
        {
            L("tutorial dos controles apareceu (passo " + TutorialDosControles.Atual.Passo + "); terminado aqui, ele tem piloto próprio (PilotoDaCamera.ComecarTutorial)");
            TutorialDosControles.Atual.Terminar();
            yield return 0.5f;
        }
        L($"objetivo: {Objetivo} | pular visível: {Botao("Botao_Pular_Tutorial") != null}");
        yield return Foto("campanha_inicio");
        var mae = Camp.Npc(QuemFala.Mae);

        // Área antes de falar com a mãe: o ajudante explica e não deixa entrar.
        yield return SeguirTrilha(GameObject.Find("Area_CruzamentoCentral").transform.position, "Minigame_Sinais");
        yield return 0.8f;
        if (Cena != "Hub") { Nota("ENTROU numa área antes de falar com a mãe"); Clicar("Botao_VoltarAoHub"); yield return EsperarAte(() => Cena == "Hub", 8); }
        else if (!Camp.Conversando) Nota("pisou na área bloqueada e ninguém explicou");
        else
        {
            L("bloqueio: " + Camp.nomeDeQuemFala.text + ": " + Camp.textoDaFala.text);
            yield return Foto("area_bloqueada");
            Clicar(Camp.botaoSeguir, "Seguir (bloqueio)");
            yield return 0.5f;
        }

        // Tutorial: andar até a mãe e falar.
        yield return SeguirTrilha(Frente(mae));
        yield return 0.5f;
        L("objetivo perto da mãe: " + Objetivo);
        yield return Conversar("mae");
        yield return Foto("depois_da_mae");

        var missoes = new (QuemFala quem, string area, string cena, Func<IEnumerator> jogo)[]
        {
            (QuemFala.Mecanico, "Area_Oficina", "Minigame_Oficina", Oficina),
            (QuemFala.Engenheira, "Area_ObrasDaCidade", "Minigame_Obras", Obras),
            (QuemFala.Guarda, "Area_CruzamentoCentral", "Minigame_Sinais", Motorista),
            (QuemFala.Vizinha, "Area_RuaViva", "Minigame_RuaViva_Carro", Carro),
        };
        foreach (var mi in missoes)
        {
            L($"== missão de {mi.quem}; objetivo: {Objetivo}");
            var npc = Camp.Npc(mi.quem);
            L($"{mi.quem} com exclamação: {npc.exclamacao.gameObject.activeSelf}");
            var ir = Camp.botaoIr;
            L($"botão Ir visível: {ir != null && ir.gameObject.activeInHierarchy}");
            if (mi.quem == QuemFala.Mecanico && ir != null && ir.gameObject.activeInHierarchy)
            {
                var player = GameObject.Find("Player");
                float antes = Vector3.Distance(Achatar(player.transform.position), Achatar(npc.transform.position));
                Clicar(ir, "Ir");
                yield return 0.15f;
                yield return Foto("ir_escurecendo");
                yield return 1f;
                float depois = Vector3.Distance(Achatar(player.transform.position), Achatar(npc.transform.position));
                L($"Ir: distância até {mi.quem} {antes:0.0} m -> {depois:0.0} m; perto pra conversar: {npc.Perto}");
                if (!npc.Perto) Nota("o Ir não deixou o jogador perto do " + mi.quem);
                yield return Foto("depois_do_ir");
            }
            if (!npc.Perto) yield return SeguirTrilha(Frente(npc));
            yield return Conversar(mi.quem.ToString());
            int moedasAntes = Loja.Moedas;
            yield return SeguirTrilha(GameObject.Find(mi.area).transform.position, mi.cena);
            yield return EsperarAte(() => Cena == mi.cena, 8, "a missão abrir " + mi.cena);
            if (Cena != mi.cena) { Nota("a missão não abriu " + mi.cena); continue; }
            yield return 1.5f;
            var sel = UnityEngine.Object.FindAnyObjectByType<TelaSelecaoDeNivel>();
            if (sel != null && sel.gameObject.activeInHierarchy) Nota("a missão abriu a tela de seleção em vez do nível");
            var mb = UnityEngine.Object.FindAnyObjectByType<MinigameBase>();
            L($"missão abriu {mi.cena}, nível {mb.NivelAtual}, área {mb.nomeDaArea}");
            yield return Foto("missao_" + mi.quem);
            yield return mi.jogo();
            SoltarTudo();
            Toque.PararDeSimular();
            yield return EsperarAte(() => UnityEngine.Object.FindAnyObjectByType<TelaFimDeJogo>() != null, 6, "tela de fim");
            yield return 1.5f;
            Clicar("Button_VoltarAoHub");
            yield return EsperarAte(() => Cena == "Hub" && Camp != null, 10, "voltar ao Hub");
            yield return 2.4f;
            // a conversa da volta pode demorar um pouco mais pra começar (Hub pesado, cidade bagunçada)
            for (float t0 = Time.unscaledTime; !Camp.Conversando && Time.unscaledTime - t0 < 5f;) yield return 0.2f;
            yield return Foto("conserto_" + mi.quem);
            L($"volta: conversando={Camp.Conversando} fala=\"{(Camp.Conversando ? Camp.textoDaFala.text : "")}\" moedas {moedasAntes} -> {Loja.Moedas}, aviso de moedas: {Camp.avisoDasMoedas.activeSelf}");
            int n = 0;
            while (Camp.Conversando && n++ < 8)
            {
                L($"  balão: {Camp.textoDaFala.text}");
                Clicar(Camp.botaoSeguir, "Seguir");
                yield return 0.6f;
            }
            L("objetivo: " + Objetivo);
            if (Objetivo == Campanha.Dados.objetivoAbrirOAlbum)
            {
                yield return Foto("tutorial_album");
                Clicar("Botao_Album");
                yield return EsperarAte(() => Cena == "Album_Glotransito", 6, "abrir o Álbum");
                yield return 1f;
                yield return Foto("album_do_tutorial");
                L($"tutorial feito depois do Álbum: {Campanha.P.tutorialFeito}");
                Clicar("Botao_Voltar");
                yield return EsperarAte(() => Cena == "Hub" && Camp != null, 8, "voltar do Álbum");
                yield return 1.2f;
                L("objetivo: " + Objetivo + " | pular visível: " + (Botao("Botao_Pular_Tutorial") != null));
            }
        }

        yield return FimDoDia1();
    }

    // ------------------------------------------------------------------ campanha inteira (2026-12-03)
    // Perfil novo "Piloto" (sem a abertura, que tem parte própria): tutorial, as 31 missões das 5 etapas, a tela
    // de cada etapa, a mãe chamando, o final e o modo livre. Cada nível é terminado pelo próprio FinalizarNivel
    // (as mecânicas têm partes próprias). Confere: objetivo sempre na tela, barra até 100%, rejogar missão feita
    // (pelo NPC e pela estação), nível de etapa futura bloqueado e tudo aberto depois do final.
    static int semObjetivo;
    static string ultimaMissao;
    static readonly HashSet<string> consertosFotografados = new HashSet<string>();

    static bool HubLivre => Cena == "Hub" && Camp != null && !Camp.Conversando && !Camp.MostrandoEtapa && !Camp.Ocupado
        && TutorialDosControles.Atual == null && (Filme() == null || !Filme().Rodando);

    static void ConferirObjetivo(string onde)
    {
        if (!HubLivre) return;
        string o = Objetivo;
        if (string.IsNullOrWhiteSpace(o) || o == "(sem objetivo)") { semObjetivo++; Nota("SEM OBJETIVO na tela: " + onde); }
    }

    static string Barra => Camp != null && Camp.textoDoProgresso != null && Camp.textoDoProgresso.gameObject.activeInHierarchy ? Camp.textoDoProgresso.text : "(sem barra)";

    // Resolve o que estiver acontecendo no Hub: conversas (Seguir), câmera mostrando conserto, tela da etapa
    // (Continuar) e o final (até a tela "Você reconstruiu a cidade!" e Voltar ao Hub).
    static IEnumerator Resolver()
    {
        for (int volta = 0; volta < 400; volta++)
        {
            if (Cena != "Hub" || Camp == null) { yield return 0.2f; continue; }
            var filme = Filme();
            if (filme != null && filme.Rodando)
            {
                L("== o final começou sozinho depois da última etapa");
                yield return EsperarAte(() => filme.NaTelaFinal, 45, "tela final");
                yield return 1.2f;
                yield return Foto("campanha_final_tela");
                Clicar(filme.telaFinal.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == "Botao_Voltar_Ao_Hub"), "Voltar ao Hub (final)");
                yield return 2f;
                yield return EsperarAte(() => Cena == "Hub" && Camp != null && (Filme() == null || !Filme().Rodando), 12, "voltar ao Hub depois do final");
                yield return 1.5f;
                continue;
            }
            if (Camp.MostrandoEtapa)
            {
                yield return 0.8f;
                var tela = Camp.telaDaEtapa;
                if (tela != null)
                {
                    var textos = tela.GetComponentsInChildren<Text>().Select(t => t.text.Replace("\n", " / ")).Where(t => t.Length > 0);
                    L("TELA DA ETAPA: " + string.Join(" | ", textos));
                    ConferirTelaDaEtapa(string.Join(" | ", textos));
                    yield return Foto("etapa_concluida_" + Campanha.P.etapaComemorada);
                    int moedas = Loja.Moedas;
                    Clicar(Camp.botaoContinuarDaEtapa, "Continuar (etapa)");
                    yield return 0.6f;
                    L($"moedas na tela da etapa: {Loja.Moedas} (bônus já somado ao abrir a tela)");
                    yield return 1.5f;
                    var maeLonge = Camp.Npc(QuemFala.Mae);
                    L($"depois da tela da etapa: conversando={Camp.Conversando}, mãe a {Vector3.Distance(maeLonge.transform.position, GameObject.Find("Player").transform.position):0.0} m, objetivo \"{Objetivo}\", seta na borda={Camp.SetaNaBordaVisivel}");
                    if (Camp.Conversando && !maeLonge.Perto) Nota("a mãe falou de longe no fim da etapa");
                    if (!Campanha.Acabou && Objetivo != Campanha.Dados.objetivoVoltarAMae) Nota("o objetivo do fim da etapa não é voltar até a mãe: " + Objetivo);
                }
                continue;
            }
            if (Camp.Ocupado && !Camp.Conversando)
            {
                if (ultimaMissao != null && consertosFotografados.Add(ultimaMissao))
                {
                    yield return 1.1f;
                    yield return Foto("conserto_" + ultimaMissao);
                }
                yield return 0.2f;
                continue;
            }
            if (Camp.Conversando)
            {
                L($"  {Camp.nomeDeQuemFala.text}: \"{Camp.textoDaFala.text}\" [{Camp.textoDoSeguir.text}]");
                yield return 0.35f;
                Clicar(Camp.botaoSeguir, "Seguir");
                yield return 0.5f;
                continue;
            }
            // nada acontecendo: espera um instante pra ver se algo começa (a volta abre a conversa depois de ~2 s)
            bool algo = false;
            for (float t0 = Time.unscaledTime; Time.unscaledTime - t0 < 0.9f; )
            {
                yield return 0.1f;
                if (Camp == null || Camp.Conversando || Camp.MostrandoEtapa || Camp.Ocupado || (Filme() != null && Filme().Rodando)) { algo = true; break; }
            }
            if (!algo) yield break;
        }
        Nota("Resolver não terminou (laço)");
    }

    static IEnumerator Perto(NpcDaCampanha npc)
    {
        var ir = Camp.botaoIr;
        if (ir != null && ir.gameObject.activeInHierarchy)
        {
            Clicar(ir, "Ir");
            yield return 1.3f;
        }
        if (!npc.Perto) yield return SeguirTrilha(Frente(npc));
        yield return 0.3f;
    }

    static IEnumerator TerminarNivel(string oque)
    {
        yield return 1.2f;
        var mb = UnityEngine.Object.FindAnyObjectByType<MinigameBase>();
        if (mb == null) { Nota("sem MinigameBase em " + Cena); yield break; }
        mb.FinalizarNivel(new ResultadoDoNivel { concluiu = true, pontuacao = 100 });
        yield return EsperarAte(() => UnityEngine.Object.FindAnyObjectByType<TelaFimDeJogo>() != null, 6, "tela de fim");
        yield return 0.8f;
        var fim = UnityEngine.Object.FindAnyObjectByType<TelaFimDeJogo>();
        bool proximo = fim != null && fim.botaoProximoNivel != null && fim.botaoProximoNivel.gameObject.activeInHierarchy;
        L($"{oque}: {mb.nomeDaArea} nível {mb.NivelAtual} terminado; botão Próximo nível: {proximo}" + (mb.NivelAtual < 5 ? $" (bloqueio do próximo: {mb.Bloqueio(mb.NivelAtual + 1) ?? "nenhum"})" : ""));
        Clicar("Button_VoltarAoHub");
        yield return EsperarAte(() => Cena == "Hub" && Camp != null, 12, "voltar ao Hub");
        yield return 0.5f;
    }

    static IEnumerator CampanhaInteira()
    {
        L("== campanha inteira: perfil novo");
        semObjetivo = 0; consertosFotografados.Clear(); ultimaMissao = null;
        if (Cena != "Menu_Inicial") { SceneManager.LoadScene("Menu_Inicial"); yield return EsperarAte(() => Cena == "Menu_Inicial", 10); }
        var p = Perfis.Criar("Piloto", 0, new[] { 0, 1, 2 });
        p.viuAbertura = true; // a abertura tem parte própria
        Perfis.Salvar(p);
        Perfis.Entrar(p);
        SceneManager.LoadScene("Hub");
        yield return EsperarAte(() => Cena == "Hub" && Camp != null, 15, "Hub");
        yield return 2f;
        if (TutorialDosControles.Atual != null)
        {
            L("tutorial dos controles apareceu; terminado aqui (tem piloto próprio)");
            TutorialDosControles.Atual.Terminar();
            yield return 0.6f;
        }
        L($"começo: objetivo \"{Objetivo}\" | barra \"{Barra}\"");
        ConferirConsertos("começo");
        yield return Foto("campanha_comeco");
        bool testouMeio = false;
        int jogadas = 0, etapaAntes = 0;
        for (int passo = 0; passo < 200; passo++)
        {
            yield return Resolver();
            if (Cena != "Hub") { yield return EsperarAte(() => Cena == "Hub" && Camp != null, 12, "voltar ao Hub"); continue; }
            if (Campanha.Acabou && Perfis.Ativo.viuFinal && HubLivre) break;
            ConferirObjetivo($"passo {passo}");
            if (Campanha.DiaAtual != etapaAntes)
            {
                etapaAntes = Campanha.DiaAtual;
                L($"== ETAPA {etapaAntes}: barra \"{Barra}\" objetivo \"{Objetivo}\"");
                yield return Foto("barra_etapa_" + etapaAntes);
            }
            if (Objetivo == Campanha.Dados.objetivoAbrirOAlbum)
            {
                Clicar("Botao_Album");
                yield return EsperarAte(() => Cena == "Album_Glotransito", 6, "abrir o Álbum");
                yield return 0.8f;
                yield return 2f; // o Hub carrega por trás enquanto o Álbum está aberto
                float tv = Time.realtimeSinceStartup;
                Clicar("Botao_Voltar");
                yield return EsperarAte(() => Cena == "Hub" && Camp != null, 8, "voltar do Álbum");
                L($"Voltar do Álbum: Hub na tela em {Time.realtimeSinceStartup - tv:0.00} s");
                yield return 1.2f;
                L($"Álbum aberto: tutorial feito={Campanha.P.tutorialFeito}");
                continue;
            }
            if (Campanha.MaeTemConversa)
            {
                var mae = Camp.Npc(QuemFala.Mae);
                L($"vai até a mãe (objetivo \"{Objetivo}\")");
                yield return Perto(mae);
                yield return Conversar("mae");
                continue;
            }
            if (!testouMeio && Campanha.DiaAtual == 2 && Campanha.P.diaAberto >= 2)
            {
                testouMeio = true;
                yield return TestesDoMeio();
                continue;
            }
            var ativa = Campanha.Ativa;
            if (ativa != null)
            {
                ultimaMissao = ativa.id;
                int moedas = Loja.Moedas;
                string antes = Barra;
                yield return SeguirTrilha(GameObject.Find(ativa.areaDoHub).transform.position, ativa.cena);
                yield return EsperarAte(() => Cena == ativa.cena, 10, "a missão abrir " + ativa.cena);
                if (Cena != ativa.cena) { Nota("a missão " + ativa.id + " não abriu a cena"); continue; }
                yield return 1f;
                var sel = UnityEngine.Object.FindAnyObjectByType<TelaSelecaoDeNivel>();
                if (sel != null && sel.gameObject.activeInHierarchy) Nota("a missão " + ativa.id + " abriu a seleção em vez do nível");
                var mb = UnityEngine.Object.FindAnyObjectByType<MinigameBase>();
                if (mb != null && (mb.NivelAtual != ativa.nivel || mb.nomeDaArea != ativa.nomeDaArea)) Nota($"missão {ativa.id} abriu {mb.nomeDaArea} nível {mb.NivelAtual}");
                yield return TerminarNivel("missão " + ativa.id);
                jogadas++;
                yield return Resolver();
                L($"missão {ativa.id} feita ({jogadas}): moedas {moedas} -> {Loja.Moedas}; barra \"{antes}\" -> \"{Barra}\"");
                ConferirConsertos("depois de " + ativa.id);
                continue;
            }
            var sug = Campanha.Sugerida;
            if (sug == null) { Nota($"sem missão sugerida nem ativa (etapa {Campanha.DiaAtual}, acabou={Campanha.Acabou})"); break; }
            var npc = Camp.Npc(sug.npc);
            var vp = Camera.main.WorldToViewportPoint(npc.transform.position + Vector3.up);
            bool naVista = vp.z > 0 && vp.x > 0 && vp.x < 1 && vp.y > 0 && vp.y < 1;
            L($"-> {sug.id}: objetivo \"{Objetivo}\", exclamação {npc.exclamacao.gameObject.activeSelf}, NPC na vista {naVista}, seta na borda {Camp.SetaNaBordaVisivel}");
            if (!naVista && !Camp.SetaNaBordaVisivel) Nota("NPC fora da vista e sem seta na borda: " + sug.npc);
            if (naVista && Camp.SetaNaBordaVisivel) Nota("seta na borda com o NPC na vista: " + sug.npc);
            yield return Perto(npc);
            yield return Conversar(sug.id);
            if (Campanha.Ativa == null) Nota("depois da conversa a missão " + sug.id + " não ficou aceita");
        }
        yield return Resolver();
        L($"== fim da campanha: missões {jogadas}, feitas {Campanha.QuantasFeitas}/{Campanha.Total}, barra \"{Barra}\", acabou={Campanha.Acabou}, viuFinal={Perfis.Ativo.viuFinal}, sem objetivo {semObjetivo} vez(es)");
        if (!Barra.Contains("100%")) Nota("a barra não chegou a 100%: " + Barra);
        yield return TestesDepoisDoFinal();
    }

    static TelaSelecaoDeNivel Selecao()
    {
        var s = UnityEngine.Object.FindAnyObjectByType<TelaSelecaoDeNivel>();
        return s != null && s.gameObject.activeInHierarchy ? s : null;
    }

    static string Cadeados(TelaSelecaoDeNivel s) =>
        string.Join("", s.botoes.Select(b => b.cadeado.activeSelf ? "#" : (b.botao.interactable ? "o" : "x")));

    // Etapa 2 aberta: o guarda (missão da etapa 1 feita, nenhuma da etapa 2) oferece jogar de novo.
    static IEnumerator TestesDoMeio()
    {
        L("== testes do meio (etapa 2)");
        var guarda = Camp.Npc(QuemFala.Guarda);
        yield return SeguirTrilha(Frente(guarda));
        Clicar(Botao("Botao_Conversar"), "Conversar com o guarda");
        yield return 0.6f;
        bool agoraNao = Camp.botaoAgoraNao != null && Camp.botaoAgoraNao.gameObject.activeInHierarchy;
        L($"guarda: \"{Camp.textoDaFala.text}\" [{Camp.textoDoSeguir.text}] Agora não visível: {agoraNao}");
        if (Camp.textoDaFala.text != Campanha.Dados.falaJaAjudou || !agoraNao) Nota("o guarda não ofereceu jogar de novo");
        yield return Foto("jogar_de_novo_pergunta");
        Clicar(Camp.botaoAgoraNao, "Agora não");
        yield return 0.5f;
        L($"depois do Agora não: conversando={Camp.Conversando} cena={Cena} objetivo \"{Objetivo}\"");
        if (Camp.Conversando || Cena != "Hub") Nota("Agora não não fechou a conversa");
        Clicar(Botao("Botao_Conversar"), "Conversar com o guarda de novo");
        yield return 0.6f;
        Clicar(Camp.botaoSeguir, "Jogar de novo");
        yield return EsperarAte(() => Cena == "Minigame_Sinais" && Selecao() != null, 10, "abrir a seleção do Motorista Mirim");
        yield return 1f;
        var sel = Selecao();
        if (sel == null) { Nota("Jogar de novo não abriu a seleção de níveis"); yield break; }
        L($"seleção ({SinaisManager.Modo}): cadeados {Cadeados(sel)} (o=aberto, #=cadeado)");
        Clicar(sel.botoes[1].botao, "nível 2 (etapa futura)");
        yield return 0.6f;
        L($"nível 2: dica \"{sel.dica.text}\"; ainda na seleção: {Selecao() != null}");
        if (!sel.dica.text.Contains(Campanha.Dados.falaEtapaFutura) || Selecao() == null) Nota("o nível de etapa futura abriu ou não explicou");
        yield return Foto("nivel_futuro_bloqueado");
        Clicar(sel.botoes[0].botao, "nível 1 (já feito)");
        yield return EsperarAte(() => Selecao() == null, 8, "abrir o nível 1 de novo");
        yield return TerminarNivel("rejogar Motorista 1");
        yield return Resolver();
        // Pela estação: a Central de Sinais abre a seleção normal.
        yield return SeguirTrilha(GameObject.Find("Area_CruzamentoCentral").transform.position, "Minigame_Sinais");
        yield return EsperarAte(() => Cena == "Minigame_Sinais" && Selecao() != null, 10, "a estação abrir a seleção");
        yield return 0.8f;
        L($"pela estação: cena {Cena}, seleção aberta {Selecao() != null}" + (Selecao() != null ? ", cadeados " + Cadeados(Selecao()) : ""));
        if (Selecao() == null) Nota("a estação não abriu a seleção de níveis");
        Clicar("Botao_VoltarAoHub");
        yield return EsperarAte(() => Cena == "Hub" && Camp != null, 10, "voltar ao Hub");
        yield return 1.5f;
        L($"depois dos testes do meio: objetivo \"{Objetivo}\" barra \"{Barra}\"");
    }

    // Tabela dos consertos (2026-12-04): cada grupo Conserto_<id>[__N] mostra o "depois" só se a missão estiver feita.
    static void ConferirConsertos(string onde)
    {
        var raiz = GameObject.Find("Campanha/Consertos");
        if (raiz == null) { Nota("sem Campanha/Consertos"); return; }
        int ok = 0, ruins = 0;
        foreach (var m in Campanha.Todas())
        {
            bool feita = Campanha.Feita(m);
            foreach (Transform g in raiz.transform)
            {
                if (g.name != "Conserto_" + m.id && !g.name.StartsWith("Conserto_" + m.id + "__")) continue;
                var erros = new List<string>();
                var a = g.Find("Antes"); var d = g.Find("Depois");
                if (a != null && a.gameObject.activeSelf == feita) erros.Add("Antes " + (feita ? "ligado" : "desligado"));
                if (d != null && d.gameObject.activeSelf != feita) erros.Add("Depois " + (feita ? "desligado" : "ligado"));
                var oc = g.GetComponent<ObjetosDoConserto>();
                if (oc != null)
                {
                    foreach (var o in oc.aparecem) if (o != null && o.activeSelf != feita) erros.Add(o.name + (feita ? " não apareceu" : " já aparece"));
                    foreach (var o in oc.somem) if (o != null && o.activeSelf == feita) erros.Add(o.name + (feita ? " não sumiu" : " já sumiu"));
                }
                if (erros.Count == 0) ok++;
                else { ruins++; Nota($"conserto {g.name} ({(feita ? "feita" : "não feita")}) {onde}: {string.Join(", ", erros.Take(4))}"); }
            }
        }
        L($"consertos {onde}: {ok} grupos certos, {ruins} errados");
    }

    // A tela "Etapa concluída" lista exatamente o "reconstruido" das missões daquela etapa.
    static void ConferirTelaDaEtapa(string texto)
    {
        int etapa = 0;
        foreach (var d in Campanha.Dados.dias) if (!string.IsNullOrEmpty(d.titulo) && texto.Contains(d.titulo)) etapa = d.numero;
        if (etapa == 0) { Nota("não achei de qual etapa é a tela"); return; }
        var daEtapa = Campanha.Dados.dias.Where(x => x.numero == etapa).SelectMany(x => x.missoes).Select(x => x.reconstruido).ToList();
        foreach (var d in Campanha.Dados.dias)
            foreach (var m in d.missoes)
            {
                if (string.IsNullOrEmpty(m.reconstruido)) { if (d.numero == etapa) Nota("missão sem 'reconstruido': " + m.id); continue; }
                bool tem = texto.Contains(m.reconstruido);
                if (d.numero == etapa && !tem) Nota($"etapa {etapa}: falta \"{m.reconstruido}\" ({m.id})");
                if (d.numero != etapa && tem && !daEtapa.Any(r => r != null && r.Contains(m.reconstruido)))
                    Nota($"etapa {etapa}: lista \"{m.reconstruido}\", que é da etapa {d.numero}");
            }
        L($"tela da etapa {etapa} conferida");
    }

    // Depois do final: a mãe avisa da festa (só perto), a trilha leva ao Corre, Correndo!, que abre; paredes do Eixo e "Ir".
    static IEnumerator FestaEPrecos()
    {
        var festa = Camp.FestaDoFim;
        L($"festa ligada: {(festa != null && festa.activeInHierarchy)}; objetivo \"{Objetivo}\"");
        if (festa == null || !festa.activeInHierarchy) Nota("a festa não apareceu depois do final");
        var mae = Camp.Npc(QuemFala.Mae);
        if (Objetivo == Campanha.Dados.objetivoFalarComAMaeDaFesta)
        {
            yield return Perto(mae);
            yield return 1.2f;
            yield return Conversar("mae (festa)");
        }
        else Nota("depois do final o objetivo não é falar com a mãe da festa: " + Objetivo);
        L($"objetivo: \"{Objetivo}\"");
        if (Objetivo != Campanha.Dados.objetivoIrAFesta) Nota("o objetivo não virou ir à festa");
        var corre = GameObject.Find("Area_CorreCorrendo");
        if (corre == null) { Nota("sem Area_CorreCorrendo"); yield break; }
        yield return Foto("festa_objetivo");
        yield return SeguirTrilha(corre.transform.position, "Minigame_CorreCorrendo");
        yield return EsperarAte(() => Cena == "Minigame_CorreCorrendo", 12, "abrir o Corre, Correndo!");
        L($"Corre, Correndo! abriu: {Cena == "Minigame_CorreCorrendo"}");
        yield return 1.5f;
        yield return Foto("corre_da_festa");
        Clicar("Botao_VoltarAoHub");
        yield return EsperarAte(() => Cena == "Hub" && Camp != null, 12, "voltar ao Hub");
        yield return 1.5f;

        // Paredes: da calçada norte do Eixo, empurrar pro sul (atravessar a pista fora da faixa) e pelo Eixão.
        var jog = GameObject.Find("Player");
        var cc = jog.GetComponent<CharacterController>();
        IEnumerator Empurrar(Vector3 de, Vector3 dir, string oque)
        {
            cc.enabled = false; jog.transform.position = de; cc.enabled = true;
            yield return 0.2f;
            for (int i = 0; i < 90; i++) { cc.Move(dir * .2f + Vector3.down * .1f); yield return null; }
            Vector3 p = jog.transform.position;
            L($"parede ({oque}): de {de} andou até {p}");
            if (dir.z < 0 && p.z < 117.5f) Nota($"atravessou a pista ({oque}): z {p.z:0.0}");
            if (p.y > 1.6f) Nota($"subiu em algo ({oque}): y {p.y:0.00}");
        }
        yield return Empurrar(new Vector3(-170f, .6f, 121f), Vector3.back, "Eixo, longe da faixa");
        yield return Empurrar(new Vector3(-60f, .6f, 121f), Vector3.back, "Eixo, do lado da festa");
        yield return Empurrar(new Vector3(-135f, .6f, 118.9f), Vector3.right, "calçada até o Eixão, fora da faixa");
        if (jog.transform.position.x > -128f) Nota("atravessou o Eixão fora da faixa");
        yield return Empurrar(new Vector3(-135f, .6f, 121.5f), Vector3.right, "pela faixa do Eixão");
        if (jog.transform.position.x < -120f) Nota("não deu pra atravessar o Eixão pela faixa");

        // Postes: andar contra um poste perto do caminho e pedir o "Ir" em cima dele.
        var postes = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude)
            .Where(c => !c.isTrigger && (c.name.StartsWith("Poste") || (c.transform.parent != null && c.transform.parent.name.StartsWith("Poste"))))
            .Where(c => LimitesDoEixo.Instancia != null && LimitesDoEixo.Instancia.Andavel(c.bounds.center + Vector3.left * 3f))
            .Where(c => UnityEngine.Object.FindObjectsByType<AreaTrigger>(FindObjectsInactive.Exclude).All(a => Vector3.Distance(a.transform.position, c.bounds.center) > 9f))
            .Take(3).ToList();
        L($"postes perto do caminho: {postes.Count}");
        foreach (var poste in postes)
        {
            Vector3 c = poste.bounds.center; c.y = .6f;
            yield return Empurrar(c + Vector3.left * 3f, Vector3.right, "contra " + poste.name);
            Vector3 q = MapaDoHub.PontoLivre(jog.transform, new Vector3(c.x, 0f, c.z));
            bool dentro = Physics.CheckCapsule(new Vector3(q.x, .8f, q.z), new Vector3(q.x, 1.7f, q.z), .45f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            L($"Ir em cima de {poste.name} {c}: ponto livre {q}, colado no poste {dentro}, andável {LimitesDoEixo.Instancia.Andavel(q)}");
            if (dentro || !LimitesDoEixo.Instancia.Andavel(q)) Nota("o Ir caiu em cima do poste ou fora do caminho: " + poste.name);
        }
        cc.enabled = false; jog.transform.position = GameObject.Find("PontoDeRetorno").transform.position; cc.enabled = true;
        yield return 0.5f;
    }


    static IEnumerator TestesDepoisDoFinal()
    {
        L("== depois do final");
        yield return 1f;
        ConferirConsertos("depois do final");
        yield return FestaEPrecos();
        ConferirObjetivo("depois do final");
        L($"objetivo \"{Objetivo}\" | barra \"{Barra}\"");
        yield return Foto("depois_do_final");
        int fechados = 0;
        foreach (string area in new[] { "Oficina de Veículos", "Obras da Cidade", "Planejar a rua", "Motorista Mirim", "Sinaleiro", "Rua Viva", "Pedalada" })
            for (int n = 1; n <= 5; n++)
            {
                bool existe = Campanha.DoNivel(area, n) != null;
                if (!existe) continue;
                if (!GameProgress.NivelDesbloqueado(area, n) || MinigameBase.MotivoDoBloqueio?.Invoke(area, n) != null) { fechados++; Nota($"depois do final ainda fechado: {area} {n}"); }
            }
        L($"níveis da campanha fechados depois do final: {fechados}");
        // Estação qualquer: seleção com tudo aberto.
        yield return SeguirTrilha(GameObject.Find("Area_ObrasDaCidade").transform.position, "Minigame_Obras");
        yield return EsperarAte(() => Cena == "Minigame_Obras" && Selecao() != null, 10, "seleção das Obras");
        yield return 0.8f;
        if (Selecao() != null) { L("Obras depois do final: cadeados " + Cadeados(Selecao())); yield return Foto("obras_tudo_livre"); }
        Clicar("Botao_VoltarAoHub");
        yield return EsperarAte(() => Cena == "Hub" && Camp != null, 10, "voltar ao Hub");
        yield return 1.5f;
        var ze = Camp.Npc(QuemFala.Mecanico);
        yield return SeguirTrilha(Frente(ze));
        Clicar(Botao("Botao_Conversar"), "Conversar com o Zé");
        yield return 0.6f;
        L($"Zé depois do final: \"{Camp.textoDaFala.text}\" [{Camp.textoDoSeguir.text}]");
        if (Camp.Conversando) Clicar(Camp.botaoAgoraNao, "Agora não");
        yield return 0.5f;
        ConferirObjetivo("depois do final, Zé");
    }

    // Modo do professor: botão no menu, código errado, código certo, Hub com tudo feito e aberto.
    static IEnumerator Professor()
    {
        L("== professor");
        if (Cena != "Menu_Inicial") { SceneManager.LoadScene("Menu_Inicial"); yield return EsperarAte(() => Cena == "Menu_Inicial", 10); }
        yield return 1.5f;
        Clicar("Entrar");
        yield return 0.8f;
        var nomes = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).Where(b => b.name.StartsWith("Perfil_")).Select(b => b.name).ToList();
        L("lista de perfis: " + string.Join(", ", nomes));
        if (nomes.Any(n => n.Contains("Professor"))) Nota("o perfil Professor aparece na lista das crianças");
        SceneManager.LoadScene("Menu_Inicial");
        yield return EsperarAte(() => Cena == "Menu_Inicial", 10);
        yield return 1.5f;
        yield return Foto("menu_com_professor");
        Clicar("Botao_Professor");
        yield return 0.6f;
        foreach (char c in "1234") { Clicar("Tecla_Professor_" + c); yield return 0.15f; }
        Clicar("Tecla_Professor_OK");
        yield return 0.5f;
        var recado = GameObject.Find("Painel_Do_Professor")?.transform.Find("Cartao/Recado")?.GetComponent<Text>();
        L($"código errado: recado \"{recado?.text}\", ainda no menu: {Cena == "Menu_Inicial"}");
        yield return Foto("professor_codigo_errado");
        foreach (char c in ModoDoProfessor.Codigo) { Clicar("Tecla_Professor_" + c); yield return 0.15f; }
        Clicar("Tecla_Professor_OK");
        yield return EsperarAte(() => Cena == "Hub" && Camp != null, 12, "o professor entrar no Hub");
        yield return 2.5f;
        var filme = Filme();
        L($"professor: perfil \"{Perfis.Ativo.nome}\" professor={Perfis.Ativo.professor}, filme rodando={(filme != null && filme.Rodando)}, tutorial dos controles={(TutorialDosControles.Atual != null)}, acabou={Campanha.Acabou}, feitas {Campanha.QuantasFeitas}/{Campanha.Total}, objetivo \"{Objetivo}\", barra \"{Barra}\", pular visível {(Botao("Botao_Pular_Tutorial") != null)}");
        if (TutorialDosControles.Atual != null || (filme != null && filme.Rodando) || !Campanha.Acabou) Nota("o professor não entrou direto com tudo feito");
        yield return Foto("professor_hub");
        yield return SeguirTrilha(GameObject.Find("Area_RuaViva").transform.position, "Minigame_RuaViva_Carro");
        yield return EsperarAte(() => Cena == "Minigame_RuaViva_Carro" && Selecao() != null, 10, "seleção da Rua Viva");
        yield return 0.8f;
        if (Selecao() != null) L("Rua Viva (professor): cadeados " + Cadeados(Selecao()));
        else Nota("a estação da Rua Viva não abriu a seleção para o professor");
        yield return Foto("professor_selecao");
        Clicar("Botao_VoltarAoHub");
        yield return EsperarAte(() => Cena == "Hub", 10, "voltar ao Hub");
    }

    // Fim do dia: falar com a mãe. (A mãe é buscada de novo: o Hub foi recarregado a cada missão.)
    static IEnumerator FimDoDia1()
    {
        yield return EsperarAte(() => Cena == "Hub" && Camp != null, 10, "Hub");
        yield return 1f;
        var mae = Camp.Npc(QuemFala.Mae);
        L($"== fim do Dia 1; objetivo: {Objetivo}; mãe com exclamação: {mae.exclamacao.gameObject.activeSelf}");
        yield return SeguirTrilha(Frente(mae));
        yield return Conversar("mae_fim");
        L($"Dia atual={Campanha.DiaAtual} acabou={Campanha.Acabou} feitas={string.Join(",", Campanha.P.missoesFeitas)}");
        yield return Foto("fim_do_dia_1");

        // Missão feita pode ser jogada de novo: entra na Oficina e vê a seleção de níveis.
        yield return SeguirTrilha(GameObject.Find("Area_Oficina").transform.position, "Minigame_Oficina");
        yield return EsperarAte(() => Cena == "Minigame_Oficina", 8, "jogar de novo a Oficina");
        var selecao = UnityEngine.Object.FindAnyObjectByType<TelaSelecaoDeNivel>();
        L("rejogar Oficina: cena=" + Cena + " seleção aberta=" + (selecao != null && selecao.gameObject.activeInHierarchy));
        Clicar("Botao_VoltarAoHub");
        yield return EsperarAte(() => Cena == "Hub", 8, "voltar ao Hub");
    }

    // Mapa novo do Hub (2026-11-26): anda entre as 4 áreas pela trilha (medindo o tempo de cada trecho), parando
    // na frente do marcador; depois abre o Mapa pelo botão e pela tecla M e viaja tocando numa área.
    static IEnumerator HubNovo()
    {
        L("== hub novo: andar entre as áreas, Mapa");
        yield return EsperarAte(() => Cena == "Hub" && Camp != null, 10, "Hub");
        yield return 1.5f;
        var player = GameObject.Find("Player");
        string[] areas = { "Area_CruzamentoCentral", "Area_RuaViva", "Area_ObrasDaCidade", "Area_Oficina", "Area_RuaViva", "Area_Oficina", "Area_CruzamentoCentral" };
        foreach (string nome in areas)
        {
            var a = GameObject.Find(nome).transform;
            Vector3 frente = a.position + a.rotation * Vector3.back * 3.6f;
            Vector3 de = player.transform.position;
            float t0 = Time.unscaledTime;
            var caminho = Camp.Caminho(de, frente);
            float metros = 0f;
            for (int i = 1; i < caminho.Count; i++) metros += Vector3.Distance(Achatar(caminho[i - 1]), Achatar(caminho[i]));
            yield return SeguirTrilha(frente);
            if (Cena != "Hub") { Nota("entrou numa área sem querer indo pra " + nome); Clicar("Botao_VoltarAoHub"); yield return EsperarAte(() => Cena == "Hub", 10); yield break; }
            float tempo = Time.unscaledTime - t0;
            L($"andou até {nome}: {metros:0} m de trilha em {tempo:0.0} s ({metros / 5f:0.0} s a 5 m/s); ficou a {Vector3.Distance(Achatar(player.transform.position), Achatar(frente)):0.0} m");
            if (metros / 5f > 15f) Nota($"trecho até {nome} passa de 15 s andando ({metros:0} m)");
            if (Camp.Conversando) { Clicar(Camp.botaoSeguir, "Seguir"); yield return 0.5f; }
        }
        yield return Foto("hub_novo_chao");

        var mapa = UnityEngine.Object.FindAnyObjectByType<MapaDoHub>();
        Clicar("Botao_Mapa");
        yield return 0.6f;
        L($"Mapa aberto pelo botão: {mapa.Aberto}; jogo parado: {Time.timeScale == 0f}; você está aqui em {mapa.voceEstaAqui.anchoredPosition:F0}");
        yield return Foto("mapa_aberto");
        Clicar("Lugar_Area_ObrasDaCidade");
        yield return 1.2f;
        var obras = GameObject.Find("Area_ObrasDaCidade").transform;
        L($"viajou pras Obras: a {Vector3.Distance(Achatar(player.transform.position), Achatar(obras.position)):0.0} m do marcador; mapa fechado: {!mapa.Aberto}; cena {Cena}");
        yield return Foto("depois_do_mapa_obras");
        yield return Tecla(KeyCode.M);
        yield return 0.5f;
        L("Mapa aberto pela tecla M: " + mapa.Aberto);
        // No quadro ampliado da superquadra (2026-11-30).
        Clicar("Detalhe_Area_RuaViva");
        yield return 1.2f;
        L($"viajou pra Rua Viva pelo quadro ampliado: a {Vector3.Distance(Achatar(player.transform.position), Achatar(GameObject.Find("Area_RuaViva").transform.position)):0.0} m; cena {Cena}");
        yield return Foto("depois_do_mapa_ruaviva");
        yield return Tecla(KeyCode.M);
        yield return 0.4f;
        yield return Tecla(KeyCode.M);
        yield return 0.4f;
        L("M de novo fecha: " + !mapa.Aberto + "; jogo andando: " + (Time.timeScale > 0f));
    }

    // "Mais jogos" (2026-11-30): no menu inicial, abre a tela dos extras, entra em cada um, e o "voltar" leva de
    // volta ao menu (não ao Hub). Joga como Visitante se não houver perfil.
    static IEnumerator MaisJogos()
    {
        L("== mais jogos");
        if (Cena != "Menu_Inicial") { SceneManager.LoadScene("Menu_Inicial"); yield return EsperarAte(() => Cena == "Menu_Inicial", 8, "voltar ao menu"); }
        yield return 1f;
        foreach (var (botao, cena) in new[] { ("Botao_Jogar_Travessia", "Minigame_TravessiaSegura"), ("Botao_Jogar_Corre", "Minigame_CorreCorrendo") })
        {
            Clicar("Botao_Mais_Jogos");
            yield return 0.8f;
            yield return Foto("mais_jogos");
            Clicar(botao);
            yield return EsperarAte(() => Cena == cena, 8, "abrir " + cena);
            L($"{botao}: abriu {Cena}");
            yield return 1.5f;
            yield return Foto("extra_" + cena);
            Clicar("Botao_VoltarAoHub");
            yield return EsperarAte(() => Cena != cena, 8, "sair de " + cena);
            L($"voltar de {cena} levou pra {Cena}");
            if (Cena != "Menu_Inicial") Nota($"voltar de {cena} foi pra {Cena}, não pro menu");
            yield return EsperarAte(() => Cena == "Menu_Inicial", 8, "voltar ao menu");
            yield return 1f;
        }
    }

    // Perfil antigo (sem campanha no JSON, com níveis feitos): entra direto no dia certo, sem tutorial.
    static IEnumerator CampanhaPerfilAntigo()
    {
        L("== campanha: perfil antigo");
        var p = Perfis.Criar("Antigo", 1, new[] { 0, 1, 2 });
        Perfis.Entrar(p);
        GameProgress.FinalizarNivel("Oficina de Veículos", 1, 100, 2, true);
        GameProgress.FinalizarNivel("Obras da Cidade", 1, 100, 3, true);
        // Grava sem o campo "campanha", como um perfil de antes da campanha, e lê de novo do disco.
        string arquivo = Path.Combine(Perfis.Pasta, "perfil_" + p.id + ".json");
        Perfis.SalvarAtivo();
        string json = File.ReadAllText(arquivo);
        json = System.Text.RegularExpressions.Regex.Replace(json, @",\s*""campanha"":\s*\{[^}]*\}", "");
        File.WriteAllText(arquivo, json);
        L("JSON tem campanha: " + File.ReadAllText(arquivo).Contains("\"campanha\""));
        var lido = Perfis.Listar().First(x => x.id == p.id);
        Perfis.Entrar(lido);
        SceneManager.LoadScene("Hub");
        yield return EsperarAte(() => Cena == "Hub" && Camp != null, 10, "Hub do perfil antigo");
        yield return 2f;
        L($"perfil antigo: tutorial feito={Campanha.P.tutorialFeito} dia={Campanha.DiaAtual} aberto={Campanha.P.diaAberto} feitas: oficina={Campanha.Feita(Campanha.Buscar("d1_oficina"))} pontes={Campanha.Feita(Campanha.Buscar("d1_pontes"))}");
        L("objetivo: " + Objetivo + " | pular visível: " + (Botao("Botao_Pular_Tutorial") != null));
        var conserto = GameObject.Find("Campanha/Consertos/Conserto_d1_oficina");
        L("conserto da oficina já aplicado: " + (conserto != null && conserto.transform.Find("Depois").gameObject.activeSelf));
        yield return Foto("perfil_antigo");
        L("perfil antigo em " + arquivo + " (apagar depois)");
    }

    // ------------------------------------------------------------------ jogos

    // ------------------------------------------------------------------ todos os níveis de um minigame (2026-12-04)
    // Abre a cena direto (Visitante), joga o nível 1 e segue pelo "Próximo nível" até o último.
    static int limiteDeNiveis;

    static IEnumerator TodosOsNiveis(string cena, string aba, int quantos, Func<int, IEnumerator> jogo)
    {
        bool cortado = limiteDeNiveis > 0 && limiteDeNiveis < quantos;
        if (cortado) quantos = limiteDeNiveis;
        L($"== todos os níveis: {cena} ({aba ?? "-"})");
        // Visitante (só na memória) com tudo liberado, como o professor: senão a campanha tranca os níveis.
        if (Perfis.Ativo.visitante) Perfis.Ativo.professor = true;
        MinigameBase.EsquecerNivelEscolhido();
        if (cena == "Minigame_Sinais") SinaisManager.DefinirModo(aba == "Sinaleiro" ? 1 : 0);
        if (cena == "Minigame_Obras") ObrasManager.DefinirModo(aba == "Planejar a rua" ? 1 : 0);
        SceneManager.LoadScene(cena);
        yield return EsperarAte(() => Cena == cena, 15, "abrir " + cena);
        yield return 2f;
        Clicar("Nivel_1");
        for (int n = 1; n <= quantos; n++)
        {
            yield return 2f;
            var mb = UnityEngine.Object.FindAnyObjectByType<MinigameBase>();
            if (mb == null || mb.NivelAtual != n) { Nota($"{cena}: esperava o nível {n}, está no {(mb != null ? mb.NivelAtual : -1)}"); }
            L($"-- nível {n}");
            yield return jogo(n);
            SoltarTudo();
            Toque.PararDeSimular();
            yield return EsperarAte(() => UnityEngine.Object.FindAnyObjectByType<TelaFimDeJogo>() != null, 8, "tela de fim");
            yield return 1.5f;
            var fim = UnityEngine.Object.FindAnyObjectByType<TelaFimDeJogo>();
            if (fim == null) { Nota($"{cena} nível {n}: sem tela de fim"); yield break; }
            L($"fim nível {n}: " + string.Join(" | ", fim.GetComponentsInChildren<Text>().Select(t => t.text.Replace("\n", " ")).Where(t => t.Length > 0)));
            yield return Foto($"fim_nivel_{n}");
            if (n == quantos)
            {
                if (!cortado && fim.botaoProximoNivel != null && fim.botaoProximoNivel.gameObject.activeInHierarchy) Nota($"{cena}: 'Próximo nível' aparece depois do último");
                break;
            }
            if (fim.botaoProximoNivel == null || !fim.botaoProximoNivel.gameObject.activeInHierarchy) { Nota($"{cena}: sem 'Próximo nível' depois do {n}"); yield break; }
            Clicar(fim.botaoProximoNivel, "Próximo nível");
            yield return EsperarAte(() => { var m = UnityEngine.Object.FindAnyObjectByType<MinigameBase>(); return m != null && m.NivelAtual == n + 1 && !m.Finalizado; }, 15, "nível " + (n + 1));
        }
    }

    static IEnumerator OficinaNivel(int nivel)
    {
        var m = UnityEngine.Object.FindAnyObjectByType<OficinaManager>();
        if (nivel == 1)
        {
            L("nomes das peças: " + string.Join(", ", m.config.nomesDasPecas));
            if (!m.config.nomesDasPecas.Contains("faróis") || m.config.nomesDasPecas.Contains("luzes")) Nota("a peça Luzes não virou Faróis");
        }
        float t0 = Time.unscaledTime;
        var tentativas = new Dictionary<PecaDaOficina, int>();
        var receitasVistas = new HashSet<string>();
        bool testouSetas = nivel != 1;
        while (!m.Finalizado && Time.unscaledTime - t0 < 300f)
        {
            if (CartaoVerbete.EstaAberto) { SoltarTudo(); yield return FecharCartao(); continue; }
            if (m.EtapaAtual == OficinaManager.Etapa.Montando && m.Receita != null)
            {
                if (receitasVistas.Add(m.Receita.idDoVerbete))
                {
                    yield return 0.8f;
                    yield return Foto("montando_" + m.Receita.idDoVerbete);
                    if (m.Receita.idDoVerbete == "caminhao_de_bombeiro")
                    {
                        bool tem = m.Pecas.Any(p => p != null && p.tipo == TipoDePeca.Mangueira);
                        L($"bombeiro: mangueira na prateleira {tem}");
                        if (!tem) Nota("o caminhão de bombeiro não tem a mangueira na prateleira");
                    }
                }
                var peca = m.Pecas.FirstOrDefault(p => p != null && p.NaPrateleira && !p.EmMovimento && m.Receita.ItemQueAceita(p.tipo) != null
                    && m.Receita.Proibida(p.tipo) == null && !m.Receita.extrasAceitos.Contains(p.tipo) && (!tentativas.ContainsKey(p) || tentativas[p] < 2));
                if (peca == null) { yield return 0.3f; continue; }
                tentativas[peca] = tentativas.TryGetValue(peca, out int k) ? k + 1 : 1;
                yield return Arrastar(NaTela(peca.transform.position), NaTela(m.bancada.position + Vector3.up), 0.5f, "peça " + peca.tipo);
                yield return 0.6f;
                if (m.EtapaAtual != OficinaManager.Etapa.Montando) yield return Foto("montado_" + m.Receita.idDoVerbete);
                continue;
            }
            if (m.EtapaAtual == OficinaManager.Etapa.Testando && m.pista.Ativa)
            {
                if (m.pista.EsperandoEngate) { Clicar("Botao_Engatar"); yield return 1.5f; continue; }
                Transform carro = m.pista.Guiado;
                if (!testouSetas)
                {
                    testouSetas = true;
                    yield return 1f;
                    L($"dica da seta de frente visível: {m.hud.DicaDaFrenteVisivel}");
                    if (!m.hud.DicaDaFrenteVisivel) Nota("a dica da seta de andar pra frente não apareceu no primeiro veículo");
                    yield return Foto("dica_da_frente");
                    // Só a seta da direita (sem acelerar): tem de andar.
                    Vector3 a = carro.position; float g = carro.eulerAngles.y;
                    Segurar(Botao("Botao_Direita"), true, "Direita");
                    yield return 1.2f;
                    Segurar(Botao("Botao_Direita"), false, "Direita");
                    L($"só a seta da direita: andou {Vector3.Distance(a, carro.position):0.00} m, virou {Mathf.DeltaAngle(g, carro.eulerAngles.y):0} graus");
                    if (Vector3.Distance(a, carro.position) < 0.5f) Nota("a seta da direita sozinha não faz o veículo andar");
                    L($"dica ainda visível depois de só virar: {m.hud.DicaDaFrenteVisivel}");
                    // Mouse: segurar o clique num ponto da pista, à esquerda do veículo.
                    yield return 0.8f;
                    a = carro.position;
                    Vector3 alvo = carro.position + carro.forward * 4f - carro.right * 3f;
                    for (int i = 0; i < 40; i++) { Toque.Simular(NaTela(alvo), true); yield return null; }
                    yield return 0.6f;
                    Toque.Simular(NaTela(alvo), false); yield return null; Toque.PararDeSimular();
                    L($"dirigindo com o mouse: andou {Vector3.Distance(a, carro.position):0.00} m");
                    if (Vector3.Distance(a, carro.position) < 0.8f) Nota("segurar o clique na pista não faz o veículo andar");
                    L($"dica visível depois de andar pra frente: {m.hud.DicaDaFrenteVisivel}");
                    if (m.hud.DicaDaFrenteVisivel) Nota("a dica da seta de frente não sumiu depois de andar pra frente");
                }
                var moeda = m.pista.moedas.Where(x => x.activeSelf).OrderBy(x => Vector3.Distance(x.transform.position, carro.position)).FirstOrDefault();
                Segurar(Botao("Botao_Acelerar"), true, "Acelerar");
                float angulo = moeda != null ? Vector3.SignedAngle(carro.forward, Achatar(moeda.transform.position - carro.position), Vector3.up) : 0f;
                Segurar(Botao("Botao_Direita"), angulo > 10f, "Direita");
                Segurar(Botao("Botao_Esquerda"), angulo < -10f, "Esquerda");
                yield return 0.05f;
                continue;
            }
            SoltarTudo();
            yield return 0.2f;
        }
        L($"oficina nível {nivel}: finalizado={m.Finalizado} erros={m.Erros} veículos={string.Join(",", receitasVistas)}");
        if (!m.Finalizado) Nota($"oficina nível {nivel} não terminou");
    }

    static IEnumerator MotoristaNivel(int nivel)
    {
        var g = UnityEngine.Object.FindAnyObjectByType<SinaisManager>();
        var mo = g.motorista;
        if (nivel == 1)
        {
            var onibus = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t => t.name.StartsWith("Onibus")).ToList();
            L($"ônibus na cena: {onibus.Count}");
            if (onibus.Count > 0) Nota("ainda tem ônibus no Motorista Mirim: " + string.Join(",", onibus.Select(o => o.name)));
            var pessoas = UnityEngine.Object.FindObjectsByType<SinaisCruzamento>(FindObjectsInactive.Include).SelectMany(c => c.pedestres).Where(x => x != null).ToList();
            L("escala das pessoas: " + string.Join(", ", pessoas.Select(p => p.transform.lossyScale.y.ToString("0.00")).Distinct()));
        }
        var obra = GameObject.Find("Mundo_Motorista/Lugar_Obra");
        var obstaculos = obra == null ? new List<Renderer>() : obra.GetComponentsInChildren<Renderer>(true)
            .Where(r => r.name.Contains("Cone") || r.name.Contains("Barreira") || r.name == "Terra" || (r.transform.parent != null && (r.transform.parent.name.Contains("Cone") || r.transform.parent.name.Contains("Barreira") || r.transform.parent.name.Contains("Trabalhador")))).ToList();
        var outros = obra == null ? new Transform[0] : obra.GetComponent<SinaisCruzamento>().carros;
        var visiveis = outros.ToDictionary(c => c, c => c.gameObject.activeSelf);
        float menorObra = 99f, menorCarro = 99f;
        var acelerar = Botao("Botao_Acelerar");
        var frear = Botao("Botao_Frear");
        float t0 = Time.unscaledTime;
        var corFotografada = new HashSet<CorDoSinal>();
        bool fotoObra = false;
        while (!g.Finalizado && Time.unscaledTime - t0 < 240f)
        {
            if (CartaoVerbete.EstaAberto) { SoltarTudo(); yield return FecharCartao(); continue; }
            Vector3 eu = mo.carro.position;
            if (obra != null && obra.activeInHierarchy)
            {
                foreach (var r in obstaculos)
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    Vector3 c = r.bounds.ClosestPoint(new Vector3(eu.x, r.bounds.center.y, eu.z));
                    float d = Vector2.Distance(new Vector2(c.x, c.z), new Vector2(eu.x, eu.z));
                    if (d < menorObra) menorObra = d;
                }
                foreach (var c in outros)
                {
                    bool v = c.gameObject.activeSelf;
                    if (v && !visiveis[c])
                    {
                        Vector3 p = Camera.main.WorldToViewportPoint(c.position);
                        bool naTela = p.z > 0 && p.x > 0 && p.x < 1 && p.y > 0 && p.y < 1;
                        L($"carro da outra mão apareceu a {Vector3.Distance(c.position, Camera.main.transform.position):0} m da câmera, na tela {naTela}, escala {c.localScale.x:0.00}");
                        if (naTela && Vector3.Distance(c.position, Camera.main.transform.position) < 45f) Nota("carro da outra mão surgiu dentro da tela, perto");
                    }
                    visiveis[c] = v;
                    if (v) menorCarro = Mathf.Min(menorCarro, Vector3.Distance(c.position, eu));
                }
                Vector3 local = obra.transform.InverseTransformPoint(eu);
                if (!fotoObra && local.z > 8f && local.z < 12f && Mathf.Abs(local.x) < 6f) { fotoObra = true; SoltarTudo(); yield return Foto("desviando_da_obra"); }
            }
            var cz = mo.ProximoCruzamento;
            bool acel = true, freio = false;
            if (cz != null)
            {
                float dist = cz.sDaLinha - mo.S;
                var cor = cz.sinal.Cor;
                if (dist < 26f && dist > 0f && corFotografada.Add(cor)) { SoltarTudo(); yield return Foto("sinal_" + cor); continue; }
                if (cor == CorDoSinal.Amarelo && dist < 30f && dist > -1f) { acel = mo.Velocidade < 2.5f; freio = mo.Velocidade > 4f; }
                else if (cor == CorDoSinal.Vermelho && dist < 35f && dist > -0.5f)
                {
                    float parada = 2.5f + mo.Velocidade * mo.Velocidade / 10f + mo.Velocidade * 0.25f;
                    acel = dist > parada + 6f && mo.Velocidade < 6f;
                    freio = dist <= parada + 1f;
                }
            }
            Segurar(acelerar, acel && !freio, "Acelerar");
            Segurar(frear, freio, "Frear");
            yield return 0.05f;
        }
        SoltarTudo();
        bool usaObra = obra != null && obstaculos.Count > 0 && menorObra < 98f;
        L($"motorista nível {nivel}: finalizado={g.Finalizado} erros={g.Erros}" + (usaObra ? $"; menor distância do carrinho às coisas da obra {menorObra:0.00} m, aos carros da outra mão {menorCarro:0.0} m" : ""));
        if (usaObra && menorObra < 0.9f) Nota($"motorista nível {nivel}: o carrinho passou a {menorObra:0.00} m das coisas da obra");
        if (usaObra && menorCarro < 3f) Nota($"motorista nível {nivel}: um carro da outra mão chegou a {menorCarro:0.0} m do carrinho");
        if (!g.Finalizado) Nota($"motorista nível {nivel} não terminou");
    }

    static IEnumerator SinaleiroNivel(int nivel)
    {
        var g = UnityEngine.Object.FindAnyObjectByType<SinaisManager>();
        var s = g.sinaleiro;
        yield return 1f;
        L($"seta no começo: {(g.hud.BotaoApontado != null ? g.hud.BotaoApontado.name : "nenhuma")}; carros {s.TotalDeCarros}, pedestres {s.TotalDePedestres}");
        if (nivel <= 3 && g.hud.BotaoApontado == null) Nota($"sinaleiro nível {nivel}: sem seta no começo");
        if (nivel == 1) yield return Foto("seta_do_sinaleiro");
        BotaoDeSinal Achar(int grupo, CorDoSinal cor) => UnityEngine.Object.FindObjectsByType<BotaoDeSinal>(FindObjectsInactive.Exclude).FirstOrDefault(b => b.grupo == grupo && b.cor == cor);
        if (nivel == 2)
        {
            // Dois verdes: abrir a via azul e tentar abrir a laranja.
            Clicar(Achar(0, CorDoSinal.Verde).GetComponent<Selectable>(), "verde da via azul");
            yield return 0.5f;
            int antes = s.Recusas;
            Clicar(Achar(1, CorDoSinal.Verde).GetComponent<Selectable>(), "verde da via laranja (com a azul aberta)");
            yield return 0.4f;
            L($"dois verdes: recusas {antes} -> {s.Recusas}; via laranja {s.sinaisDasVias[1].Cor}; seta em {(g.hud.BotaoApontado != null ? g.hud.BotaoApontado.name : "nada")}");
            if (s.sinaisDasVias[1].Cor != CorDoSinal.Vermelho) Nota("o jogo deixou dois verdes de vias que se cruzam");
            yield return Foto("dois_verdes_recusado");
        }
        float t0 = Time.unscaledTime, ultimo = -9f;
        int violacoes = 0, cliques = 0;
        float maiorParado = 0f, paradoDesde = Time.unscaledTime;
        int passaram = 0;
        while (!g.Finalizado && Time.unscaledTime - t0 < 150f)
        {
            if (CartaoVerbete.EstaAberto) { yield return FecharCartao(); continue; }
            bool a = s.sinaisDasVias[0].Cor != CorDoSinal.Vermelho, b = s.sinaisDasVias[1].Cor != CorDoSinal.Vermelho;
            bool p = s.sinalDePedestre != null && s.sinalDePedestre.Cor == CorDoSinal.Verde;
            if ((a && b) || (a && p)) { violacoes++; if (violacoes == 1) Nota($"sinaleiro nível {nivel}: dois verdes que se cruzam"); }
            int agora = s.CarrosQuePassaram + s.PedestresQuePassaram;
            if (agora != passaram) { passaram = agora; maiorParado = Mathf.Max(maiorParado, Time.unscaledTime - paradoDesde); paradoDesde = Time.unscaledTime; }
            var sug = s.BotaoSugerido();
            if (sug != null && Time.unscaledTime - ultimo > 0.6f)
            {
                Clicar(sug.GetComponent<Selectable>(), $"sugerido g{sug.grupo} {sug.cor}");
                cliques++;
                ultimo = Time.unscaledTime;
            }
            yield return 0.25f;
        }
        float duracao = Time.unscaledTime - t0;
        L($"sinaleiro nível {nivel}: finalizado={g.Finalizado} erros={g.Erros} carros={s.CarrosQuePassaram}/{s.TotalDeCarros} pedestres={s.PedestresQuePassaram}/{s.TotalDePedestres} recusas={s.Recusas} cliques={cliques} duração {duracao:0} s, maior tempo sem ninguém passar {maiorParado:0.0} s, violações {violacoes}");
        if (!g.Finalizado) Nota($"sinaleiro nível {nivel} não terminou");
    }

    static IEnumerator Oficina()
    {
        var m = UnityEngine.Object.FindAnyObjectByType<OficinaManager>();
        bool fotoMontando = false, fotoPista = false;
        float t0 = Time.unscaledTime;
        var tentativas = new Dictionary<PecaDaOficina, int>();
        while (!m.Finalizado && Time.unscaledTime - t0 < 240f)
        {
            if (CartaoVerbete.EstaAberto) { yield return FecharCartao(); continue; }
            if (m.EtapaAtual == OficinaManager.Etapa.Montando && m.Receita != null)
            {
                if (!fotoMontando) { fotoMontando = true; yield return Foto("montando"); yield return Medir("montando"); }
                var peca = m.Pecas.FirstOrDefault(p => p != null && p.NaPrateleira && !p.EmMovimento && m.Receita.ItemQueAceita(p.tipo) != null
                    && m.Receita.Proibida(p.tipo) == null && (!tentativas.ContainsKey(p) || tentativas[p] < 2));
                if (peca == null) { yield return 0.3f; continue; }
                tentativas[peca] = tentativas.TryGetValue(peca, out int n) ? n + 1 : 1;
                yield return Arrastar(NaTela(peca.transform.position), NaTela(m.bancada.position + Vector3.up), 0.5f, "peça " + peca.tipo);
                yield return 0.6f;
                continue;
            }
            if (m.EtapaAtual == OficinaManager.Etapa.Testando && m.pista.Ativa)
            {
                if (!fotoPista) { fotoPista = true; yield return 0.8f; yield return Foto("pista"); }
                if (m.pista.EsperandoEngate) { Clicar("Botao_Engatar"); yield return 1.5f; continue; }
                Transform carro = m.pista.Guiado;
                var moeda = m.pista.moedas.Where(x => x.activeSelf).OrderBy(x => Vector3.Distance(x.transform.position, carro.position)).FirstOrDefault();
                Segurar(Botao("Botao_Acelerar"), true, "Acelerar");
                float angulo = moeda != null ? Vector3.SignedAngle(carro.forward, Achatar(moeda.transform.position - carro.position), Vector3.up) : 0f;
                Segurar(Botao("Botao_Direita"), angulo > 10f, "Direita");
                Segurar(Botao("Botao_Esquerda"), angulo < -10f, "Esquerda");
                yield return 0.05f;
                continue;
            }
            SoltarTudo();
            yield return 0.2f;
        }
        L($"oficina: finalizado={m.Finalizado} erros={m.Erros}");
    }

    // Carros das Obras: nenhum pode sumir (voltar ao começo) dentro da tela.
    static readonly Dictionary<Transform, Vector3> ultimaPosicaoDoCarro = new Dictionary<Transform, Vector3>();
    static int carrosSumindoNaTela, voltasDeCarro;
    static bool NaVista(Camera cam, Vector3 p)
    {
        Vector3 v = cam.WorldToViewportPoint(p);
        return v.z > 0f && v.x > -.03f && v.x < 1.03f && v.y > -.03f && v.y < 1.03f;
    }
    static void ConferirCarrosDasObras()
    {
        var cam = Camera.main;
        foreach (var t in UnityEngine.Object.FindObjectsByType<ObraTransito>(FindObjectsInactive.Exclude))
            foreach (var c in t.carros)
            {
                if (c == null) continue;
                if (ultimaPosicaoDoCarro.TryGetValue(c, out Vector3 antes) && (c.position - antes).magnitude > 40f)
                {
                    voltasDeCarro++;
                    if (NaVista(cam, antes) || NaVista(cam, c.position))
                    {
                        carrosSumindoNaTela++;
                        Nota($"carro {c.name} sumiu/apareceu na tela: de {antes} pra {c.position}");
                    }
                }
                ultimaPosicaoDoCarro[c] = c.position;
            }
    }

    static IEnumerator ObrasNivel(int nivel)
    {
        var m = UnityEngine.Object.FindAnyObjectByType<ObrasManager>();
        ultimaPosicaoDoCarro.Clear();
        carrosSumindoNaTela = 0; voltasDeCarro = 0;
        yield return 1f;
        L($"obras modo {ObrasManager.Modo} nível {nivel}: {m.Lotes.Count} problemas: " + string.Join(", ", m.Lotes.Select(l => l.problema.name + " @" + l.raiz.localPosition)));
        // Vias em X (pontes) e ruas em Z (planejar): as pontas ficam fora da tela?
        var cam = Camera.main;
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            if (!(r.name == "Asfalto" || r.name == "Piso" || r.name == "Agua") || r.transform.root.name != "Mapa") continue;
            if (r.transform.parent != null && r.transform.parent.name.StartsWith("Pecas")) continue;
            var b = r.bounds;
            bool emX = b.size.x > b.size.z;
            Vector3 a = emX ? new Vector3(b.min.x, b.center.y, b.center.z) : new Vector3(b.center.x, b.center.y, b.min.z);
            Vector3 z = emX ? new Vector3(b.max.x, b.center.y, b.center.z) : new Vector3(b.center.x, b.center.y, b.max.z);
            if ((emX ? b.size.x : b.size.z) < 60f) continue;
            if (NaVista(cam, a) || NaVista(cam, z)) Nota($"nível {nivel}: a ponta de {r.transform.parent.name}/{r.name} aparece na tela");
        }
        float t0 = Time.unscaledTime;
        int fotos = 0;
        while (!m.Finalizado && Time.unscaledTime - t0 < 240f)
        {
            ConferirCarrosDasObras();
            if (CartaoVerbete.EstaAberto) { yield return FecharCartao(); continue; }
            var p = m.ProblemaAtual;
            var lote = m.IndiceDoProblema >= 0 ? m.Lotes[m.IndiceDoProblema] : null;
            if (p == null || lote == null || lote.resolvido || m.EtapaAtual != ObrasManager.Etapa.Escolhendo) { yield return 0.3f; continue; }
            yield return 0.8f;
            yield return Foto($"obras_m{ObrasManager.Modo}_n{nivel}_{p.name}_antes");
            if (p.obstaculo == ObstaculoDaObra.BeiraDaRua)
            {
                var cp = lote.raiz.Find("Obstaculo/Calcada_Da_Direita");
                bool lig = cp != null && cp.gameObject.activeInHierarchy;
                L($"{p.name}: calçada da direita pronta {lig} (ciclista {p.quemPassa == QuemPassaNaObra.Ciclista})");
                if (lig != (p.quemPassa == QuemPassaNaObra.Ciclista)) Nota($"{p.name}: calçada da direita errada");
            }
            var palavra = VerbeteDatabase.Instancia.Buscar(p.correta).palavra;
            var botao = UnityEngine.Object.FindObjectsByType<BotaoDeEstrutura>(FindObjectsInactive.Exclude).FirstOrDefault(b => b.nome != null && b.nome.text.ToLower() == palavra.ToLower());
            if (botao == null) { Nota("não achei o botão da estrutura " + palavra); yield return 0.5f; continue; }
            if (m.EstruturaEscolhida != p.correta) { Clicar(botao.GetComponent<Selectable>() ?? botao.GetComponentInChildren<Selectable>(), "estrutura " + palavra); yield return 0.6f; }
            yield return Tocar(NaTela(lote.local.transform.position), "lugar da obra");
            float espera = Time.unscaledTime, maiorDesvio = 0f;
            bool fotoNoMeio = false;
            while (!lote.resolvido && Time.unscaledTime - espera < 25f)
            {
                ConferirCarrosDasObras();
                if (CartaoVerbete.EstaAberto) yield return FecharCartao();
                Vector3 q = lote.raiz.InverseTransformPoint(lote.quem.position);
                if (Mathf.Abs(q.z) < 4.5f && lote.obra != null)
                {
                    maiorDesvio = Mathf.Max(maiorDesvio, Mathf.Abs(q.x - lote.obra.transform.localPosition.x));
                    if (!fotoNoMeio) { fotoNoMeio = true; yield return Foto($"obras_m{ObrasManager.Modo}_n{nivel}_{p.name}_passando"); }
                }
                yield return 0.1f;
            }
            if (!lote.resolvido) { Nota($"{p.name}: a obra não ficou pronta ({palavra})"); continue; }
            L($"{p.name}: {palavra} pronta; quem passa se afastou do meio da obra até {maiorDesvio:0.00} m; obra em x {lote.obra.transform.localPosition.x:0.00}");
            if (p.correta == "ponte" && p.quemPassa != QuemPassaNaObra.Veiculo && maiorDesvio < 1.4f) Nota($"{p.name}: o pedestre não foi pela calçada da ponte ({maiorDesvio:0.00} m)");
            if (fotos++ < 3) yield return Foto($"obras_m{ObrasManager.Modo}_n{nivel}_{p.name}_pronta");
            yield return 0.5f;
        }
        L($"obras nível {nivel}: finalizado={m.Finalizado} erros={m.Erros} resolvidos={m.Resolvidos}; carros que voltaram ao começo {voltasDeCarro}, na tela {carrosSumindoNaTela}");
        L("quem passou: " + string.Join(", ", m.Lotes.Select(l => l.problema.name + (l.quem != null && l.quem.gameObject.activeInHierarchy ? " ficou" : " foi embora"))));
    }

    static IEnumerator Obras()
    {
        var m = UnityEngine.Object.FindAnyObjectByType<ObrasManager>();
        float t0 = Time.unscaledTime;
        bool foto = false;
        int tentativas = 0;
        while (!m.Finalizado && Time.unscaledTime - t0 < 200f)
        {
            if (CartaoVerbete.EstaAberto) { yield return FecharCartao(); continue; }
            var p = m.ProblemaAtual;
            var lote = m.IndiceDoProblema >= 0 ? m.Lotes[m.IndiceDoProblema] : null;
            if (p == null || lote == null || lote.resolvido) { yield return 0.3f; continue; }
            if (!foto) { foto = true; yield return Foto("problema"); yield return Medir("obra"); }
            var palavra = VerbeteDatabase.Instancia.Buscar(p.correta).palavra;
            var botao = UnityEngine.Object.FindObjectsByType<BotaoDeEstrutura>(FindObjectsInactive.Exclude).FirstOrDefault(b => b.nome != null && b.nome.text.ToLower() == palavra.ToLower());
            if (botao == null) { Nota("não achei o botão da estrutura " + palavra); yield return 0.5f; continue; }
            if (m.EstruturaEscolhida != p.correta) { Clicar(botao.GetComponent<Selectable>() ?? botao.GetComponentInChildren<Selectable>(), "estrutura " + palavra); yield return 0.6f; }
            if (++tentativas == 1) yield return Foto("escolheu_estrutura");
            yield return Tocar(NaTela(lote.local.transform.position), "lugar da obra");
            float esperaObra = Time.unscaledTime;
            while (!lote.resolvido && Time.unscaledTime - esperaObra < 18f)
            {
                if (CartaoVerbete.EstaAberto) yield return FecharCartao();
                yield return 0.2f;
            }
            if (!lote.resolvido) Nota("a obra não ficou pronta depois de tocar no lugar (" + palavra + ")");
            if (tentativas == 1) yield return Foto("obra_pronta");
            yield return 0.5f;
        }
        L($"obras: finalizado={m.Finalizado} erros={m.Erros} resolvidos={m.Resolvidos}");
    }

    static IEnumerator Motorista()
    {
        var g = UnityEngine.Object.FindAnyObjectByType<SinaisManager>();
        var mo = g.motorista;
        var acelerar = Botao("Botao_Acelerar");
        var frear = Botao("Botao_Frear");
        float t0 = Time.unscaledTime;
        var corFotografada = new HashSet<CorDoSinal>();
        while (!g.Finalizado && Time.unscaledTime - t0 < 200f)
        {
            if (CartaoVerbete.EstaAberto) { SoltarTudo(); yield return FecharCartao(); continue; }
            var c = mo.ProximoCruzamento;
            bool acel = true, freio = false;
            if (c != null)
            {
                float dist = c.sDaLinha - mo.S;
                var cor = c.sinal.Cor;
                if (dist < 26f && dist > 0f && corFotografada.Add(cor)) { SoltarTudo(); yield return Foto("sinal_" + cor); continue; }
                if (cor == CorDoSinal.Amarelo && dist < 30f && dist > -1f) { acel = mo.Velocidade < 2.5f; freio = mo.Velocidade > 4f; }
                else if (cor == CorDoSinal.Vermelho && dist < 35f && dist > -0.5f)
                {
                    float parada = 2.5f + mo.Velocidade * mo.Velocidade / 10f + mo.Velocidade * 0.25f;
                    acel = dist > parada + 6f && mo.Velocidade < 6f;
                    freio = dist <= parada + 1f;
                }
            }
            Segurar(acelerar, acel && !freio, "Acelerar");
            Segurar(frear, freio, "Frear");
            yield return 0.05f;
        }
        SoltarTudo();
        L($"motorista: finalizado={g.Finalizado} erros={g.Erros}");
    }

    static IEnumerator Sinaleiro()
    {
        var g = UnityEngine.Object.FindAnyObjectByType<SinaisManager>();
        var s = g.sinaleiro;
        yield return 1f;
        yield return Foto("cruzamento");
        var verdeA = UnityEngine.Object.FindObjectsByType<BotaoDeSinal>(FindObjectsInactive.Exclude).FirstOrDefault(b => b.grupo == 0 && b.cor == CorDoSinal.Verde);
        if (verdeA == null) { Nota("não achei o botão verde da via azul"); yield break; }
        Clicar(verdeA.GetComponent<Selectable>(), "verde da via azul");
        float t0 = Time.unscaledTime;
        bool foto = false;
        while (!g.Finalizado && Time.unscaledTime - t0 < 120f)
        {
            if (CartaoVerbete.EstaAberto) { yield return FecharCartao(); continue; }
            if (!foto && s.CarrosQuePassaram > 0) { foto = true; yield return Foto("carros_passando"); }
            yield return 0.3f;
        }
        L($"sinaleiro: finalizado={g.Finalizado} erros={g.Erros} carros={s.CarrosQuePassaram}/{s.TotalDeCarros}");
    }

    static IEnumerator Carro()
    {
        var m = UnityEngine.Object.FindAnyObjectByType<RuaVivaCarroManager>();
        yield return EsperarAte(() => m.EtapaAtual == RuaVivaCarroManager.Etapa.Missao, 5, "cartão da missão");
        yield return Foto("missao");
        Clicar("Botao_Vamos");
        float t0 = Time.unscaledTime;
        bool fotoCinto = false, fotoChave = false, fotoPasseio = false;
        var pedidosTocados = new HashSet<ObjetoDoSafari>();
        while (!m.Finalizado && Time.unscaledTime - t0 < 200f)
        {
            if (CartaoVerbete.EstaAberto) { yield return FecharCartao(); continue; }
            switch (m.EtapaAtual)
            {
                case RuaVivaCarroManager.Etapa.Cintos:
                    if (m.EsperandoCinto && m.CintoDaVez != null)
                    {
                        if (!fotoCinto) { fotoCinto = true; yield return Foto("cinto_antes"); yield return Medir("dentro_do_carro"); }
                        var c = m.CintoDaVez;
                        yield return Arrastar(NaTela(c.fivela.position), NaTela(c.fecho.position), 0.7f, "fivela do assento " + m.AssentoDaVez);
                        yield return 0.8f;
                        if (!c.Preso) Nota($"arrastar a fivela até o fecho não prendeu o cinto do assento {m.AssentoDaVez}");
                    }
                    break;
                case RuaVivaCarroManager.Etapa.Chave:
                    if (!fotoChave) { fotoChave = true; yield return Foto("todos_de_cinto"); }
                    yield return Tocar(NaTela(m.carro.chave.bounds.center), "chave");
                    yield return 1.5f;
                    break;
                case RuaVivaCarroManager.Etapa.Passeio:
                case RuaVivaCarroManager.Etapa.Parada:
                    if (!fotoPasseio && m.TempoGasto > 3f) { fotoPasseio = true; yield return Foto("passeio"); yield return Medir("passeio"); }
                    var obj = m.ObjetoPedido;
                    if (obj != null && Visivel(obj.transform.position + Vector3.up) && !m.Pausado)
                    {
                        if (pedidosTocados.Add(obj)) yield return Foto("pedido_" + m.VerbetePedido);
                        int antes = m.Acertos;
                        yield return Tocar(NaTela(obj.transform.position + Vector3.up), "safari " + m.VerbetePedido);
                        yield return 0.4f;
                        if (m.Acertos == antes && m.ObjetoPedido == obj) L("toque no safari não acertou ainda: " + m.VerbetePedido);
                    }
                    break;
            }
            yield return 0.15f;
        }
        L($"carro: finalizado={m.Finalizado} acertos={m.Acertos}/{m.Pedidos} toquesErrados={m.ToquesErrados} cintos={m.CintosPresos}");
    }

    // ------------------------------------------------------------------ Rua Viva, todos os níveis (2026-12-04)

    static IEnumerator CarroNivel(int nivel)
    {
        var m = UnityEngine.Object.FindAnyObjectByType<RuaVivaCarroManager>();
        yield return EsperarAte(() => m.EtapaAtual == RuaVivaCarroManager.Etapa.Missao, 8, "cartão da missão");
        {
            float prev = 0f, maior = 0f, onde = 0f;
            foreach (float s in m.Momentos.Concat(new[] { m.Fim }))
            {
                if (s - prev > maior) { maior = s - prev; onde = prev; }
                prev = Mathf.Max(prev, s);
            }
            float v = m.Nivel.velocidade;
            L($"planejado: {m.Momentos.Count} acontecimentos até {m.Fim:0} m; maior trecho sem nada {maior:0} m = {maior / v:0.0} s (a partir de {onde:0} m)");
            if (maior / v > 8.5f) Nota($"carro nível {nivel}: {maior / v:0.0} s sem nada acontecer (a partir de {onde:0} m)");
        }
        yield return Foto("missao");
        Clicar("Botao_Vamos");
        float t0 = Time.unscaledTime;
        bool fotoCinto = false, fotoChave = false, fotoPasseio = false, fotoSoltos = false, mediuMaos = false;
        var pedidosTocados = new HashSet<ObjetoDoSafari>();
        var buzinadas = new HashSet<PessoaDistraida>();
        string ultimo = "";
        float ultimoEm = -1f, maiorSemNada = 0f, ondeSemNada = 0f, sAgora = 0f; string oqueSemNada = "";
        while (!m.Finalizado && Time.unscaledTime - t0 < 260f)
        {
            if (CartaoVerbete.EstaAberto) { yield return FecharCartao(); continue; }
            bool passeando = m.EtapaAtual == RuaVivaCarroManager.Etapa.Passeio || m.EtapaAtual == RuaVivaCarroManager.Etapa.Parada;
            if (passeando && !m.Pausado)
            {
                string agora = m.UltimoRecado + "|" + m.UltimoBalao + "|" + m.VerbetePedido + "|" + (m.PessoaEmPerigo != null) + "|" + m.EtapaAtual + "|" + m.UltimoRadio;
                if (agora != ultimo || ultimoEm < 0f)
                {
                    if (ultimoEm >= 0f && Time.time - ultimoEm > maiorSemNada) { maiorSemNada = Time.time - ultimoEm; ondeSemNada = sAgora; oqueSemNada = ultimo; }
                    ultimo = agora; ultimoEm = Time.time; sAgora = m.percurso.S;
                }
            }
            // Quem entra no carro numa parada (ou na chegada) também precisa do cinto.
            if (m.EsperandoCinto && m.CintoDaVez != null && m.EtapaAtual != RuaVivaCarroManager.Etapa.Cintos && !m.Pausado)
            {
                var c = m.CintoDaVez;
                int assento = m.AssentoDaVez;
                yield return 0.6f;
                yield return Foto("cinto_de_quem_entrou_" + assento);
                yield return Arrastar(NaTela(c.fivela.position), NaTela(c.fecho.position), 0.7f, "fivela de quem entrou, assento " + assento);
                yield return 0.8f;
                if (!c.Preso) Nota($"carro nível {nivel}: não prendeu o cinto de quem entrou (assento {assento})");
                continue;
            }
            switch (m.EtapaAtual)
            {
                case RuaVivaCarroManager.Etapa.Soltos:
                    if (!fotoSoltos) { fotoSoltos = true; yield return 0.8f; yield return Foto("soltos_de_perto"); }
                    var solto = m.CoisasSoltas.FirstOrDefault(o => o != null && o.activeInHierarchy && Visivel(o.transform.position));
                    if (solto != null)
                    {
                        yield return Tocar(NaTela(solto.transform.position), "coisa solta " + solto.name);
                        yield return 1.2f;
                        if (m.SoltosParaGuardar > 0) yield return Foto("soltos_proxima");
                    }
                    else { L("nenhuma coisa solta visível na tela"); yield return 0.5f; }
                    break;
                case RuaVivaCarroManager.Etapa.Cintos:
                    if (m.EsperandoCinto && m.CintoDaVez != null)
                    {
                        if (!fotoCinto) { fotoCinto = true; yield return Foto("cinto_antes"); }
                        var c = m.CintoDaVez;
                        int assento = m.AssentoDaVez;
                        yield return Arrastar(NaTela(c.fivela.position), NaTela(c.fecho.position), 0.7f, "fivela do assento " + assento);
                        yield return 0.8f;
                        if (!c.Preso) Nota($"arrastar a fivela até o fecho não prendeu o cinto do assento {assento}");
                        else if (nivel == 1) yield return Foto("cinto_preso_" + assento);
                    }
                    break;
                case RuaVivaCarroManager.Etapa.Chave:
                    if (!fotoChave)
                    {
                        fotoChave = true;
                        yield return Foto("todos_de_cinto");
                        // O cinto de cada um, de perto (a tira tem de passar por cima do corpo).
                        // O jogo leva a câmera até a pose da chave a cada quadro: leva a pose por um instante.
                        var pose = m.carro.poseDaChave;
                        Vector3 p0 = pose.position; Quaternion r0 = pose.rotation;
                        for (int i = 0; i < m.carro.cintos.Length; i++)
                        {
                            if (m.carro.cintos[i] == null || !m.carro.cintos[i].Preso || m.carro.posesDoCinto[i] == null) continue;
                            pose.SetPositionAndRotation(m.carro.posesDoCinto[i].position, m.carro.posesDoCinto[i].rotation);
                            yield return 1.2f;
                            yield return Foto($"cinto_n{nivel}_assento_{i}");
                        }
                        pose.SetPositionAndRotation(p0, r0);
                        yield return 1f;
                    }
                    yield return Tocar(NaTela(m.carro.chave.bounds.center), "chave");
                    yield return 1.5f;
                    break;
                case RuaVivaCarroManager.Etapa.Passeio:
                case RuaVivaCarroManager.Etapa.Parada:
                case RuaVivaCarroManager.Etapa.Chegada:
                    if (!mediuMaos && m.TempoGasto > 1f)
                    {
                        mediuMaos = true;
                        var pai = m.carro.assentos[0].GetComponentInChildren<OcupanteDoCarro>();
                        Transform Osso(string n) => pai != null ? pai.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == n) : null;
                        var e = Osso("Fist.L"); var d = Osso("Fist.R");
                        float de = e != null ? Vector3.Distance(e.position, m.carro.maoEsquerdaNoVolante.position) : -1f;
                        float dd = d != null ? Vector3.Distance(d.position, m.carro.maoDoMotorista.position) : -1f;
                        L($"mãos do motorista: esquerda a {de:0.000} m do aro, direita a {dd:0.000} m");
                        if (de < 0f || de > 0.06f || dd < 0f || dd > 0.06f) Nota($"as mãos do motorista não chegam no volante ({de:0.00} / {dd:0.00} m)");
                    }
                    if (!fotoPasseio && m.TempoGasto > 3f) { fotoPasseio = true; yield return Foto("passeio"); }
                    var p = m.PessoaEmPerigo;
                    if (p != null && buzinadas.Add(p))
                    {
                        yield return Tocar(NaTela(m.carro.botaoDaBuzina.position), "buzina");
                        yield return 0.25f;
                        yield return Foto("buzina");
                    }
                    var obj = m.ObjetoPedido;
                    if (obj != null && Visivel(obj.transform.position + Vector3.up) && !m.Pausado)
                    {
                        if (pedidosTocados.Add(obj)) yield return Foto("pedido_" + m.VerbetePedido);
                        yield return Tocar(NaTela(obj.transform.position + Vector3.up), "safari " + m.VerbetePedido);
                        yield return 0.4f;
                    }
                    break;
            }
            yield return 0.15f;
        }
        L($"carro nível {nivel}: finalizado={m.Finalizado} acertos={m.Acertos}/{m.Pedidos} toquesErrados={m.ToquesErrados} cintos={m.CintosPresos} buzinadas={m.BuzinadasCertas}/{m.PessoasDistraidas} freadas={m.Freadas} voaram={m.ObjetosQueVoaram}; maior tempo sem nada novo na tela {maiorSemNada:0.0} s");
        L($"  (a pausa mais longa começou em {ondeSemNada:0} m, com: {oqueSemNada})");
        if (maiorSemNada > 9f) Nota($"carro nível {nivel}: {maiorSemNada:0.0} s sem nada novo na tela");
        if (!m.Finalizado) Nota($"carro nível {nivel} não terminou");
    }

    static IEnumerator PedaladaNivel(int nivel)
    {
        var m = UnityEngine.Object.FindAnyObjectByType<PedaladaManager>();
        yield return EsperarAte(() => m.EtapaAtual == PedaladaManager.Etapa.Roteiro, 8, "cartão do roteiro");
        Clicar("Botao_Vamos");
        yield return 0.8f;
        // Mouse em cima de cada coisa da cabeça: aparece o nome.
        foreach (var coisa in m.coisasDaCabeca.Where(c => c.gameObject.activeInHierarchy))
        {
            Toque.Simular(NaTela(coisa.transform.position + Vector3.up * 0.1f), false);
            yield return 0.3f;
            var et = m.hud.etiqueta;
            bool mostra = et != null && et.gameObject.activeInHierarchy && m.hud.textoDaEtiqueta.text == coisa.nome;
            L($"mouse em cima de {coisa.id}: etiqueta \"{(et != null && et.gameObject.activeInHierarchy ? m.hud.textoDaEtiqueta.text : "-")}\"");
            if (!mostra) Nota($"pedalada: a etiqueta não mostrou \"{coisa.nome}\"");
            if (coisa.id == "capacete" && nivel == 1) yield return Foto("capacete_com_nome");
        }
        Toque.PararDeSimular();
        var capacete = m.coisasDaCabeca.First(c => c.id == "capacete");
        yield return Tocar(NaTela(capacete.transform.position + Vector3.up * 0.1f), "capacete");
        yield return EsperarAte(() => m.EtapaAtual == PedaladaManager.Etapa.Pedalando, 10, "começar a pedalar");
        yield return 0.3f;
        if (nivel == 1) yield return Foto("capacete_na_cabeca");
        var tr = m.Roteiro.trechos;
        float t0 = Time.unscaledTime;
        bool foto = false, testouCarro = nivel != 2, fotoJam = false, testouFila = false;
        float menorAoPedestre = 99f, menorAoCarro = 99f, menorAFila = 99f;
        int esperas = 0;
        var esperando = new HashSet<Transform>();
        while (!m.Finalizado && Time.unscaledTime - t0 < 150f)
        {
            if (CartaoVerbete.EstaAberto) { yield return FecharCartao(); continue; }
            Vector3 bici = m.Rota.transform.InverseTransformPoint(m.ciclista.position);
            foreach (var pe in m.Rota.pedestres)
            {
                Vector3 l = m.Rota.transform.InverseTransformPoint(pe.position);
                menorAoPedestre = Mathf.Min(menorAoPedestre, new Vector2(l.x - bici.x, l.z - bici.z).magnitude);
                var an = pe.GetComponentInChildren<Animator>();
                bool parado = an != null && an.GetFloat("Velocidade") < 0.1f;
                if (parado && esperando.Add(pe)) esperas++;
                if (!parado) esperando.Remove(pe);
            }
            foreach (var c in m.carrosDoTransito.Where(c => c.gameObject.activeSelf))
            {
                Vector3 l = m.Rota.transform.InverseTransformPoint(c.position);
                if (Mathf.Abs(l.z - bici.z) < 3f) menorAoCarro = Mathf.Min(menorAoCarro, Mathf.Abs(l.x - bici.x));
            }
            foreach (var c in m.Rota.engarrafamento.Where(c => c != null))
            {
                Vector3 l = m.Rota.transform.InverseTransformPoint(c.position);
                if (Mathf.Abs(l.z - bici.z) < 2.5f) menorAFila = Mathf.Min(menorAFila, Mathf.Abs(l.x - bici.x));
            }
            if (m.EtapaAtual == PedaladaManager.Etapa.Engarrafamento)
            {
                if (!fotoJam) { fotoJam = true; yield return 1f; yield return Foto("engarrafamento"); }
                yield return Tecla(KeyCode.Return);
                yield return 0.5f;
                continue;
            }
            if (m.EtapaAtual == PedaladaManager.Etapa.Pedalando)
            {
                if (!foto && m.S > 20f) { foto = true; yield return Foto("pedalando"); }
                // Depois do engarrafamento: tentar entrar no meio da fila (não pode).
                if (m.ViuOEngarrafamento && !testouFila && m.Rota.engarrafamento.Any(c => c != null && Mathf.Abs(m.Rota.transform.InverseTransformPoint(c.position).z - bici.z) < 3f))
                {
                    testouFila = true;
                    int faixaAntes = m.Faixa, batidasAntes = m.BatidasEmCarro;
                    yield return Tecla(m.Faixa >= 0 ? KeyCode.LeftArrow : KeyCode.RightArrow);
                    yield return 0.8f;
                    L($"teste: tentou entrar na fila do engarrafamento; faixa {faixaAntes} -> {m.Faixa}, batidas em carro {batidasAntes} -> {m.BatidasEmCarro}");
                    if (m.Faixa != faixaAntes) Nota("pedalada: a bicicleta entrou na fila do engarrafamento");
                    yield return Foto("tentou_entrar_na_fila");
                    continue;
                }
                int k = m.TrechoAtual;
                float inicioProx = 0f; for (int i = 0; i <= k; i++) inicioProx += tr[i].comprimento;
                int alvo = (k + 1 < tr.Length && inicioProx - m.S <= 11f) ? tr[k + 1].FaixaCerta : tr[k].FaixaCerta;
                // Buraco/cone no meio do trecho, na faixa certa: desviar pra faixa do lado (como a criança faz).
                if (m.Rota.obstaculos.Length > k && m.Rota.obstaculos[k] != null && alvo == tr[k].FaixaCerta)
                {
                    float zObs = inicioProx - tr[k].comprimento * 0.5f;
                    if (m.S > zObs - 5f && m.S < zObs + 1f)
                        foreach (int f in new[] { alvo - 1, alvo + 1 })
                            if (f >= -1 && f <= 1 && tr[k].Faixa(f) != TipoDeFaixa.Grama) { alvo = f; break; }
                }
                // Nível 2: uma vez, entrar de propósito na frente de um carro que está passando do lado (tem de contar batida).
                if (!testouCarro && m.Faixa == 1 && alvo == 1)
                {
                    var ao = m.carrosDoTransito.Where(c => c.gameObject.activeSelf).FirstOrDefault(c =>
                    {
                        Vector3 l = m.Rota.transform.InverseTransformPoint(c.position);
                        return Mathf.Abs(l.x) < 0.5f && Mathf.Abs(l.z - bici.z) < 1.5f;
                    });
                    if (ao != null)
                    {
                        testouCarro = true;
                        int antes = m.BatidasEmCarro;
                        yield return Tecla(KeyCode.LeftArrow);
                        yield return 0.6f;
                        L($"teste: virou pra cima do carro ao lado; batidas em carro {antes} -> {m.BatidasEmCarro}");
                        if (m.BatidasEmCarro == antes) Nota("pedalada: entrou no carro do lado e não contou batida");
                        yield return Foto("batida_no_carro");
                        continue;
                    }
                }
                if (m.Faixa < alvo) yield return Tecla(KeyCode.RightArrow);
                else if (m.Faixa > alvo) yield return Tecla(KeyCode.LeftArrow);
            }
            yield return 0.1f;
        }
        L($"pedalada nível {nivel}: finalizado={m.Finalizado} lugarErrado={m.VezesNoLugarErrado} batidas={m.Batidas} (em carro {m.BatidasEmCarro}, em pedestre {m.BatidasEmPedestre}) " +
          $"menor distância a pedestre {menorAoPedestre:0.00} m, ao lado de carro {menorAoCarro:0.00} m, à fila {menorAFila:0.00} m; pedestres que pararam {esperas}; travessias {m.Rota.travessias.Length}");
        if (!testouCarro) L("pedalada nível 2: não apareceu carro do lado pra testar a batida");
        if (m.BatidasEmPedestre > 0) Nota($"pedalada nível {nivel}: a bicicleta encostou em pedestre jogando certo");
        if (nivel != 2 && m.Batidas > 0) Nota($"pedalada nível {nivel}: {m.Batidas} batidas jogando certo");
        if (!m.Finalizado) Nota($"pedalada nível {nivel} não terminou");
    }

    static IEnumerator Pedalada()
    {
        var m = UnityEngine.Object.FindAnyObjectByType<PedaladaManager>();
        yield return EsperarAte(() => m.EtapaAtual == PedaladaManager.Etapa.Roteiro, 5, "cartão do roteiro");
        yield return Foto("roteiro");
        Clicar("Botao_Vamos");
        yield return 0.6f;
        yield return Foto("capacete");
        var capacete = m.coisasDaCabeca.First(c => c.id == "capacete");
        yield return Tocar(NaTela(capacete.transform.position + Vector3.up * 0.1f), "capacete");
        yield return EsperarAte(() => m.EtapaAtual == PedaladaManager.Etapa.Pedalando, 10, "começar a pedalar");
        var tr = m.Roteiro.trechos;
        float t0 = Time.unscaledTime;
        bool foto = false;
        while (!m.Finalizado && Time.unscaledTime - t0 < 120f)
        {
            if (CartaoVerbete.EstaAberto) { yield return FecharCartao(); continue; }
            if (m.EtapaAtual == PedaladaManager.Etapa.Pedalando)
            {
                if (!foto && m.S > 20f) { foto = true; yield return Foto("pedalando"); yield return Medir("pedalando"); }
                int k = m.TrechoAtual;
                float inicioProx = 0f; for (int i = 0; i <= k; i++) inicioProx += tr[i].comprimento;
                int alvo = (k + 1 < tr.Length && inicioProx - m.S <= 11f) ? tr[k + 1].FaixaCerta : tr[k].FaixaCerta;
                // Teclado: setas (a criança com teclado).
                if (m.Faixa < alvo) yield return Tecla(KeyCode.RightArrow);
                else if (m.Faixa > alvo) yield return Tecla(KeyCode.LeftArrow);
            }
            yield return 0.1f;
        }
        L($"pedalada: finalizado={m.Finalizado} lugarErrado={m.VezesNoLugarErrado} batidas={m.Batidas}");
    }

    static IEnumerator Travessia()
    {
        var m = UnityEngine.Object.FindAnyObjectByType<TravessiaManager>();
        yield return 1f;
        yield return Foto("calcada");
        float t0 = Time.unscaledTime;
        bool foto = false;
        while (!m.Finalizado && Time.unscaledTime - t0 < 90f)
        {
            if (CartaoVerbete.EstaAberto) { yield return FecharCartao(); continue; }
            if (!m.Olhou) { Clicar("Botao_Olhar"); yield return 1.5f; continue; }
            int pista = Mathf.Clamp(m.Posicao, 0, m.trafego.pistas.Count - 1);
            if (m.Posicao <= m.trafego.pistas.Count && m.trafego.TempoAteAFaixa(pista) > 2.2f)
            {
                yield return Tecla(KeyCode.UpArrow);
                if (!foto) { foto = true; yield return Foto("atravessando"); }
                yield return 0.8f;
            }
            yield return 0.1f;
        }
        L($"travessia: finalizado={m.Finalizado} vidas={m.Vidas} tropeços={m.Tropecos}");
    }

    static IEnumerator Corre()
    {
        var m = UnityEngine.Object.FindAnyObjectByType<CorreManager>();
        yield return 1f;
        float t0 = Time.unscaledTime;
        bool foto = false;
        while (!m.Finalizado && Time.unscaledTime - t0 < 120f)
        {
            if (CartaoVerbete.EstaAberto) { yield return FecharCartao(); continue; }
            if (!foto && m.pista.Distancia > 20f) { foto = true; yield return Foto("correndo"); yield return Medir("correndo"); }
            float larg = 2.4f;
            int faixa = m.jogador.Faixa;
            bool Bloqueada(int f) => m.pista.objetos.Any(o => o != null && !o.resolvido && o.categoria == CorreObjeto.Categoria.Obstaculo
                && Mathf.RoundToInt(o.x / larg) == f && o.z > 0.5f && o.z < 10f);
            if (Bloqueada(faixa))
            {
                int[] opcoes = { faixa - 1, faixa + 1 };
                int livre = opcoes.Where(f => f >= -1 && f <= 1).FirstOrDefault(f => !Bloqueada(f) && !Bloqueada((f + faixa) / 2));
                if (livre != 0 || (faixa != 0 && !Bloqueada(0)))
                    Clicar(livre > faixa ? "Botao_Direita" : "Botao_Esquerda");
                else
                    Clicar("Botao_Pular");
                yield return 0.35f;
            }
            yield return 0.05f;
        }
        L($"corre: finalizado={m.Finalizado} escudos={m.Escudos} batidas={m.Batidas} moedas={m.Moedas}");
    }

    // Corre, Correndo! (2026-12-04): pula TUDO que dá pra pular na própria faixa (buraco, poça, cones, barreira),
    // em momentos diferentes (cedo, no meio, tarde), e desvia do resto. Nenhum pulo pode gastar escudo.
    static IEnumerator CorrePulos(int nivel)
    {
        var m = UnityEngine.Object.FindAnyObjectByType<CorreManager>();
        yield return 1f;
        float t0 = Time.unscaledTime;
        int pulos = 0, batidasNoPulo = 0, n = 0;
        var pulados = new HashSet<CorreObjeto>();
        bool foto = false;
        while (!m.Finalizado && Time.unscaledTime - t0 < 150f)
        {
            if (CartaoVerbete.EstaAberto) { yield return FecharCartao(); continue; }
            if (!m.Correndo) { yield return 0.1f; continue; }
            float larg = 2.4f;
            int faixa = m.jogador.Faixa;
            var naFrente = m.pista.objetos.Where(o => o != null && !o.resolvido && o.categoria == CorreObjeto.Categoria.Obstaculo
                && Mathf.RoundToInt(o.x / larg) == faixa && o.z > 0.3f && o.z < 9f).OrderBy(o => o.z).FirstOrDefault();
            if (naFrente != null && naFrente.tipo.pulavel && !pulados.Contains(naFrente))
            {
                // Distância do pulo: varia de 1,2 a 3,6 m (a criança aperta em momentos diferentes).
                float quando = 1.2f + (n % 3) * 1.2f;
                if (naFrente.z <= quando)
                {
                    pulados.Add(naFrente); n++;
                    int antes = m.Batidas;
                    m.Pular(); pulos++;
                    if (!foto) { foto = true; yield return 0.25f; yield return Foto($"corre_n{nivel}_pulando_{naFrente.tipo.id}"); }
                    yield return 1.0f;
                    if (m.Batidas > antes)
                    {
                        batidasNoPulo++;
                        var perto = m.pista.objetos.Where(o => o != null && o.resolvido && o.categoria == CorreObjeto.Categoria.Obstaculo && Mathf.Abs(o.z) < 14f)
                            .Select(o => $"{o.tipo.id}(faixa {Mathf.RoundToInt(o.x / larg)}, z {o.z:0.0})");
                        Nota($"corre nível {nivel}: pulou {naFrente.tipo.id} a {quando:0.0} m e bateu; resolvidos perto: {string.Join(", ", perto)}; faixa {m.jogador.Faixa}");
                    }
                    continue;
                }
            }
            else if (naFrente != null && !naFrente.tipo.pulavel && naFrente.z < 7f)
            {
                if (naFrente.tipo.deslizavel) { m.Deslizar(); yield return 0.9f; continue; }
                bool Bloq(int f) => m.pista.objetos.Any(o => o != null && !o.resolvido && o.categoria == CorreObjeto.Categoria.Obstaculo
                    && !o.tipo.pulavel && Mathf.RoundToInt(o.x / larg) == f && o.z > -1f && o.z < 9f);
                int livre = new[] { faixa - 1, faixa + 1 }.Where(f => f >= -1 && f <= 1).FirstOrDefault(f => !Bloq(f));
                if (livre < faixa) m.IrParaAEsquerda(); else m.IrParaADireita();
                yield return 0.35f;
                continue;
            }
            yield return 0.03f;
        }
        L($"corre nível {nivel}: {pulos} pulos, {batidasNoPulo} batidas pulando, batidas no total {m.Batidas}, escudos {m.Escudos}, finalizado {m.Finalizado}");
    }

    static IEnumerator Album()
    {
        yield return EsperarAte(() => Cena == "Hub", 10);
        yield return 1f;
        Clicar("Botao_Album");
        yield return EsperarAte(() => Cena == "Album_Glotransito", 6, "abrir o álbum");
        yield return 1f;
        yield return Foto("album");
        var fig = UnityEngine.Object.FindObjectsByType<FigurinhaDoAlbum>(FindObjectsInactive.Exclude).FirstOrDefault(f => f.bloqueado != null && !f.bloqueado.activeSelf);
        if (fig != null) { Clicar(fig.botao, "figurinha " + fig.nome.text); yield return 1.2f; yield return Foto("album_cartao"); yield return FecharCartao(); }
        else Nota("nenhuma figurinha desbloqueada no álbum depois de jogar");
        var abas = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).Where(b => b.name.StartsWith("Aba_")).OrderBy(b => b.name).ToList();
        if (abas.Count > 1) { Clicar(abas[1], abas[1].name); yield return 0.5f; yield return Foto("album_aba_2"); }
        Clicar("Botao_Voltar");
        yield return EsperarAte(() => Cena == "Hub", 6, "voltar do álbum");
    }

    static IEnumerator LojaDoHub()
    {
        yield return 1f;
        L("moedas antes da loja: " + Loja.Moedas);
        Clicar("Botao_Loja");
        yield return 0.6f;
        yield return Foto("loja");
        var item = Loja.Catalogo.itens.Where(i => i.preco <= Loja.Moedas).OrderByDescending(i => i.tipo == TipoDeItemDaLoja.Acessorio).FirstOrDefault();
        if (item == null) { Nota($"com {Loja.Moedas} moedas não dá pra comprar nada depois de jogar o nível 1 de tudo"); item = Loja.Catalogo.itens[0]; }
        var botao = GameObject.Find("Item_" + item.id)?.transform.Find("Botao")?.GetComponent<Button>();
        Clicar(botao, "Comprar " + item.nome);
        yield return 0.4f;
        Clicar(botao, "Vestir " + item.nome);
        yield return 0.4f;
        yield return Foto("loja_vestido");
        Clicar(GameObject.Find("Painel_Da_Loja")?.transform.Find("Cartao/Botao_Voltar")?.GetComponent<Button>(), "fechar a loja");
        yield return 1f;
        yield return Foto("hub_vestido");
        L($"loja: tem {item.id}={Loja.Tem(item.id)} vestido={Loja.Vestido(item.id)} moedas={Loja.Moedas}");
    }

    // Loja maior (2026-12-04): perfil novo, moedas dadas pelo código, compra e veste camiseta, calça,
    // cabelo, acessório e óculos juntos; troca o acessório; recarrega o Hub e confere que ficou.
    static IEnumerator LojaVarios()
    {
        if (Cena != "Menu_Inicial") { SceneManager.LoadScene("Menu_Inicial"); yield return EsperarAte(() => Cena == "Menu_Inicial", 10); }
        var p = Perfis.Criar("Piloto", 0, new[] { 0, 1, 2 });
        p.viuAbertura = true;
        Perfis.Salvar(p);
        Perfis.Entrar(p);
        SceneManager.LoadScene("Hub");
        yield return EsperarAte(() => Cena == "Hub" && GameObject.Find("Player") != null, 15, "Hub");
        yield return 2f;
        if (TutorialDosControles.Atual != null) { TutorialDosControles.Atual.Terminar(); yield return 0.6f; }
        var cat = Loja.Catalogo;
        int total = cat.itens.Sum(i => i.preco);
        L($"loja: {cat.itens.Count} itens, preços de {cat.itens.Min(i => i.preco)} a {cat.itens.Max(i => i.preco)}, total {total}");
        if (cat.itens.Count < 15 || cat.itens.Count > 18) Nota("a loja não tem de 15 a 18 itens");
        Clicar("Botao_Loja");
        yield return 0.8f;
        yield return Foto("loja_sem_moedas");
        // Comprar sem moedas.
        var b0 = BotaoDoItem("coroa");
        Clicar(b0, "Comprar coroa sem moedas");
        yield return 0.4f;
        L($"sem moedas: tem coroa={Loja.Tem("coroa")} recado \"{Recado()}\"");
        if (Loja.Tem("coroa")) Nota("comprou sem moedas");
        // Cartões dentro do painel.
        var painel = GameObject.Find("Painel_Da_Loja");
        var cartoes = painel.GetComponentsInChildren<RectTransform>(true).Where(t => t.name.StartsWith("Item_")).ToList();
        var cantos = new Vector3[4];
        var grade = cartoes.Count > 0 ? cartoes[0].parent as RectTransform : null;
        if (grade != null)
        {
            grade.GetWorldCorners(cantos);
            var area = new Rect(cantos[0].x - 2, cantos[0].y - 2, cantos[2].x - cantos[0].x + 4, cantos[2].y - cantos[0].y + 4);
            int fora = 0;
            foreach (var c in cartoes)
            {
                var cc = new Vector3[4]; c.GetWorldCorners(cc);
                if (!area.Contains(cc[0]) || !area.Contains(cc[2])) fora++;
            }
            L($"cartões na tela: {cartoes.Count}, fora da grade: {fora}");
            if (cartoes.Count != cat.itens.Count) Nota("nem todo item virou cartão");
            if (fora > 0) Nota($"{fora} cartões saem da grade da loja");
        }
        Loja.Ganhar(1200);
        yield return 0.4f;
        L("moedas dadas: " + Loja.Moedas);
        string[] compra = { "camiseta_laranja", "calca_jeans", "cabelo_loiro", "coroa", "oculos" };
        foreach (string id in compra)
        {
            Clicar(BotaoDoItem(id), "Comprar " + id);
            yield return 0.4f;
            Clicar(BotaoDoItem(id), "Vestir " + id);
            yield return 0.4f;
        }
        yield return Foto("loja_varios_vestidos");
        string Estado() => string.Join(", ", compra.Select(i => $"{i}={(Loja.Vestido(i) ? "vestido" : Loja.Tem(i) ? "comprado" : "não")}"));
        L("depois de vestir: " + Estado() + $" | moedas {Loja.Moedas}");
        foreach (string id in compra) if (!Loja.Vestido(id)) Nota(id + " não ficou vestido junto com os outros");
        var jogador = GameObject.Find("Player");
        var corpo = jogador.GetComponentInChildren<SkinnedMeshRenderer>();
        var cabelo = jogador.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Cabelo")?.GetComponent<Renderer>();
        L($"no boneco: camiseta {corpo.sharedMaterials[0].name}, calça {corpo.sharedMaterials[2].name}, cabelo {(cabelo != null ? cabelo.sharedMaterial.name : "SEM CABELO")}, acessórios {string.Join(",", jogador.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Acessorio_")).Select(t => t.name))}");
        if (corpo.sharedMaterials[0] != cat.Buscar("camiseta_laranja").corDaRoupa) Nota("a camiseta não mudou no boneco");
        if (corpo.sharedMaterials[2] != cat.Buscar("calca_jeans").corDaRoupa) Nota("a calça não mudou no boneco");
        if (cabelo == null || cabelo.sharedMaterial != cat.Buscar("cabelo_loiro").corDaRoupa) Nota("o cabelo não mudou no boneco");
        // Trocar o acessório: mochila no lugar da coroa.
        Clicar(BotaoDoItem("mochila"), "Comprar mochila");
        yield return 0.4f;
        Clicar(BotaoDoItem("mochila"), "Vestir mochila");
        yield return 0.4f;
        L($"mochila vestida={Loja.Vestido("mochila")} coroa vestida={Loja.Vestido("coroa")} óculos={Loja.Vestido("oculos")}");
        if (!Loja.Vestido("mochila") || Loja.Vestido("coroa") || !Loja.Vestido("oculos")) Nota("trocar o acessório não funcionou como esperado");
        Clicar(BotaoDoItem("mochila"), "Tirar mochila");
        yield return 0.3f;
        Clicar(BotaoDoItem("coroa"), "Vestir coroa de novo");
        yield return 0.4f;
        Clicar(painel.transform.Find("Cartao/Botao_Voltar")?.GetComponent<Button>(), "fechar a loja");
        yield return 1f;
        yield return FotoDoJogador("jogador_vestido");
        // Recarrega o Hub.
        SceneManager.LoadScene("Hub");
        yield return EsperarAte(() => Cena == "Hub" && GameObject.Find("Player") != null, 15, "Hub de novo");
        yield return 2f;
        var p2 = JsonUtility.FromJson<Perfil>(File.ReadAllText(Path.Combine(Perfis.Pasta, "perfil_" + p.id + ".json")));
        L($"relido do disco: camiseta {p2.roupaVestida}, calça {p2.calcaVestida}, cabelo {p2.cabeloVestido}, acessório {p2.acessorioVestido}, rosto {p2.rostoVestido}, moedas {p2.moedas}");
        if (p2.roupaVestida != "camiseta_laranja" || p2.calcaVestida != "calca_jeans" || p2.cabeloVestido != "cabelo_loiro" || p2.acessorioVestido != "coroa" || p2.rostoVestido != "oculos") Nota("o perfil não guardou tudo que estava vestido");
        yield return FotoDoJogador("jogador_vestido_depois_de_recarregar");
    }

    static Button BotaoDoItem(string id) => GameObject.Find("Item_" + id)?.transform.Find("Botao")?.GetComponent<Button>();
    static string Recado() => UnityEngine.Object.FindAnyObjectByType<LojaDoHub>()?.mensagem?.text ?? "";

    // Foto de perto do personagem da criança, de frente.
    static IEnumerator FotoDoJogador(string nome)
    {
        var j = GameObject.Find("Player");
        if (j == null) yield break;
        var go = new GameObject("Camera_Da_Foto");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 30;
        Vector3 alvo = j.transform.position + Vector3.up * 1f;
        go.transform.position = alvo + j.transform.forward * 3.2f + Vector3.up * .3f + j.transform.right * .6f;
        go.transform.LookAt(alvo);
        var rt = new RenderTexture(1200, 1200, 24);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1200, 1200, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1200, 1200), 0, 0); tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(PastaDasFotos, $"{++fotos:000}_{nome}.png"), tex.EncodeToPNG());
        UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(rt);
        yield return 0f;
    }

    static IEnumerator Sair()
    {
        Clicar("Botao_Trocar_De_Perfil");
        yield return EsperarAte(() => Cena == "Menu_Inicial", 6, "voltar ao menu");
        yield return Foto("menu_de_novo");
        Clicar("Entrar");
        yield return 0.6f;
        yield return Foto("lista_de_perfis");
    }
}
