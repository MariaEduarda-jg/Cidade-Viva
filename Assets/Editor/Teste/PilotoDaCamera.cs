using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Piloto da câmera do Hub (2026-12-03): confere o controle novo, que nunca prende o mouse.
// Uso: abrir o Hub, entrar em Play e chamar PilotoDaCamera.Comecar(). Resultado em Temp/piloto_camera_log.txt.
public static class PilotoDaCamera
{
    const string Log = "Temp/piloto_camera_log.txt";
    static readonly Stack<IEnumerator> pilha = new Stack<IEnumerator>();
    static float esperaAte;
    static int falhas;

    static void L(string s) { File.AppendAllText(Log, s + "\n"); }
    static void Confere(bool ok, string o_que) { if (!ok) falhas++; L((ok ? "OK    " : "FALHOU ") + o_que); }

    public static void Comecar()
    {
        File.WriteAllText(Log, "");
        falhas = 0;
        pilha.Clear();
        pilha.Push(Roteiro());
        esperaAte = 0;
        EditorApplication.update -= Passo;
        EditorApplication.update += Passo;
    }

    static void Passo()
    {
        if (!EditorApplication.isPlaying) { L("TIMEOUT: saiu do Play"); EditorApplication.update -= Passo; return; }
        if (Time.realtimeSinceStartup < esperaAte) return;
        try
        {
            while (pilha.Count > 0)
            {
                var it = pilha.Peek();
                if (!it.MoveNext()) { pilha.Pop(); continue; }
                if (it.Current is IEnumerator sub) { pilha.Push(sub); continue; }
                if (it.Current is float f) esperaAte = Time.realtimeSinceStartup + f;
                return;
            }
        }
        catch (System.Exception e) { L("EXCEÇÃO: " + e); }
        Toque.PararDeSimular();
        L($"FIM ({falhas} falhas)");
        EditorApplication.update -= Passo;
    }

    // Tutorial dos controles: um visitante novo no Hub (Play no Hub direto). pular = aperta "Pular tutorial" no 1º passo.
    public static void ComecarTutorial(bool pular)
    {
        File.WriteAllText(Log, "");
        falhas = 0;
        pilha.Clear();
        pilha.Push(Tutorial(pular));
        esperaAte = 0;
        EditorApplication.update -= Passo;
        EditorApplication.update += Passo;
    }

    static IEnumerator Foto(string nome)
    {
        Directory.CreateDirectory("Temp/tutorial_controles");
        ScreenCapture.CaptureScreenshot("Temp/tutorial_controles/" + nome + ".png");
        yield return 0.3f;
    }

    static IEnumerator EsperarPasso(int n, float max = 8f)
    {
        float t0 = Time.realtimeSinceStartup;
        while (TutorialDosControles.Atual != null && TutorialDosControles.Atual.Passo < n && Time.realtimeSinceStartup - t0 < max) yield return 0.1f;
    }

    static IEnumerator Tutorial(bool pular)
    {
        yield return 2f;
        var camp = Object.FindAnyObjectByType<CampanhaNoHub>();
        var t = TutorialDosControles.Atual;
        Confere(camp != null && TutorialDosControles.Rodando && t != null, "visitante novo: o tutorial dos controles começa sozinho");
        if (t == null) yield break;
        Confere(!camp.barraDoObjetivo.activeSelf, "objetivo da mãe escondido durante os controles");
        Confere(camp.botaoPular.gameObject.activeInHierarchy, "\"Pular tutorial\" visível");
        L($"passo {t.Passo}: {t.TituloAtual} | {t.TextoAtual}");
        yield return Foto("1_andar");
        if (pular)
        {
            camp.botaoPular.onClick.Invoke();
            yield return 0.5f;
            Confere(!TutorialDosControles.Rodando && Campanha.P.controlesFeitos && !Campanha.P.tutorialFeito, "Pular nos controles pula só os controles");
            Confere(camp.textoDoObjetivo.text == Campanha.Dados.objetivoAndarAteAMae, "objetivo depois de pular: " + camp.textoDoObjetivo.text);
            Confere(GameObject.Find("Tutorial_Dos_Controles") == null, "o cartão do tutorial sumiu");
            yield return Foto("pulou");
            // não volta: sair do Hub e voltar não mostra de novo
            UnityEngine.SceneManagement.SceneManager.LoadScene("Hub");
            yield return 3f;
            Confere(!TutorialDosControles.Rodando, "recarregando o Hub, os controles não aparecem de novo");
            camp = Object.FindAnyObjectByType<CampanhaNoHub>();
            Confere(camp != null && camp.textoDoObjetivo.text == Campanha.Dados.objetivoAndarAteAMae, "e o objetivo continua ir até a mãe");
            yield break;
        }

        // 1. andar com as setas: só pra frente ainda não basta
        yield return Segurar(new[] { KeyCode.UpArrow }, 0.6f);
        Confere(t.Passo == 0, "só ir pra frente ainda não passa");
        yield return Segurar(new[] { KeyCode.DownArrow }, 0.6f);
        yield return Segurar(new[] { KeyCode.LeftArrow }, 0.6f);
        yield return Foto("1b_andar_tres_setas");
        yield return Segurar(new[] { KeyCode.RightArrow }, 0.6f);
        yield return 0.2f;
        L("depois das 4: " + t.TextoAtual);
        Confere(t.TextoAtual == TutorialDosControles.Parabens[0], "parabéns de andar");
        yield return Foto("1c_muito_bem");
        yield return EsperarPasso(1);
        L($"passo {t.Passo}: {t.TituloAtual} | {t.TextoAtual}");
        Confere(t.Passo == 1, "passou pra olhar em volta");
        yield return Foto("2_olhar");

        // 2. olhar: um arrasto e a tecla Q
        var vazio = PontoVazio();
        yield return Arrastar(vazio, vazio + new Vector2(300, 0));
        Confere(t.Passo == 1, "um arrasto curto ainda não passa");
        yield return Segurar(new[] { KeyCode.Q }, 0.9f);
        yield return 0.2f;
        Confere(t.TextoAtual == TutorialDosControles.Parabens[1], "parabéns de olhar");
        yield return EsperarPasso(2);

        // 3. zoom
        Confere(t.Passo == 2, "passou pra rodinha");
        yield return Foto("3_zoom");
        Cam.Aproximar(1); yield return 0.2f; Cam.Aproximar(-1); yield return 0.2f;
        Confere(t.TextoAtual == TutorialDosControles.Parabens[2], "parabéns do zoom");
        yield return EsperarPasso(3);

        // 4. botões: um com Enter, os outros clicando "Entendi!"
        string[] nomes = { "objetivo", "mapa", "album", "loja", "conversar", "pular" };
        for (int i = 0; i < nomes.Length; i++)
        {
            yield return 0.4f;
            Confere(t.MostrandoEntendi, $"botões ({nomes[i]}): \"Entendi!\" na tela; molduras {t.Molduras}");
            L("  " + t.TextoAtual);
            yield return Foto("4_" + (i + 1) + "_" + nomes[i]);
            if (nomes[i] == "album")
            {
                // a criança toca no Álbum (outra tela) e volta: o tutorial continua daqui, não do começo
                int etapaAntes = TutorialDosControles.EtapaGuardada;
                GameObject.Find("Botao_Album").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return 2.5f;
                L("cena depois de tocar no Álbum: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                var voltar = Object.FindAnyObjectByType<VoltarAoHub>();
                if (voltar != null) voltar.Voltar();
                yield return 3.5f;
                camp = Object.FindAnyObjectByType<CampanhaNoHub>();
                t = TutorialDosControles.Atual;
                Confere(t != null && t.Passo == 3 && t.TextoAtual == TutorialDosControles.TextoAlbum, $"voltando do Álbum o tutorial continua no Álbum (etapa {etapaAntes} -> {TutorialDosControles.EtapaGuardada}; texto: {(t != null ? t.TextoAtual : "-")})");
                yield return Foto("4_3b_voltou_do_album");
                if (t == null) yield break;
            }
            if (i == 0) yield return Segurar(new[] { KeyCode.Return }, 0.1f);
            else GameObject.Find("Botao_Entendi").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return 0.2f;
        }
        yield return 0.3f;
        L($"fim: {t.TextoAtual}");
        Confere(t.Passo == 4 && t.TextoAtual == TutorialDosControles.TextoFim, "mensagem final");
        yield return Foto("5_fim");
        GameObject.Find("Botao_Entendi").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        yield return 0.5f;
        Confere(!TutorialDosControles.Rodando && Campanha.P.controlesFeitos && !Campanha.P.tutorialFeito, "acabou e segue o tutorial da mãe");
        Confere(camp.barraDoObjetivo.activeSelf && camp.textoDoObjetivo.text == Campanha.Dados.objetivoAndarAteAMae, "objetivo: " + camp.textoDoObjetivo.text);
        Confere(GameObject.Find("Tutorial_Dos_Controles") == null && GameObject.Find("Seta_Do_Tutorial") == null, "cartão e molduras sumiram");
        yield return 1f;
        yield return Foto("6_depois");
    }

    static CameraFollow Cam => Object.FindAnyObjectByType<CameraFollow>();
    static bool CursorLivre => Cursor.lockState == CursorLockMode.None && Cursor.visible;

    static bool SobreUI(Vector2 p)
    {
        Toque.Simular(p, false);
        return Toque.SobreAInterface();
    }

    static Vector2 PontoVazio()
    {
        for (float y = 0.45f; y < 0.8f; y += 0.05f)
            for (float x = 0.3f; x < 0.75f; x += 0.05f)
            {
                var p = new Vector2(Screen.width * x, Screen.height * y);
                if (!SobreUI(p)) return p;
            }
        return new Vector2(Screen.width * .5f, Screen.height * .6f);
    }

    static IEnumerator Arrastar(Vector2 de, Vector2 ate, int botaoPassos = 20)
    {
        Toque.Simular(de, true);
        yield return 0.06f;
        for (int i = 1; i <= botaoPassos; i++)
        {
            Toque.Simular(Vector2.Lerp(de, ate, i / (float)botaoPassos), true);
            yield return 0.03f;
        }
        Toque.Simular(ate, false);
        yield return 0.08f;
    }

    static IEnumerator Segurar(KeyCode[] teclas, float s)
    {
        foreach (var k in teclas) Teclado.Simular(k, true);
        yield return s;
        foreach (var k in teclas) Teclado.Simular(k, false);
        yield return 0.05f;
    }

    static float Dif(float a, float b) => Mathf.Abs(Mathf.DeltaAngle(a, b));

    static IEnumerator Roteiro()
    {
        yield return 1.5f;
        if (TutorialDosControles.Atual != null) { L("(tutorial dos controles terminado: ele tem piloto próprio)"); TutorialDosControles.Atual.Terminar(); yield return 0.5f; }
        var cam = Cam;
        var player = GameObject.Find("Player");
        Confere(cam != null && player != null, "câmera e jogador no Hub");
        if (cam == null || player == null) yield break;
        var camp = Object.FindAnyObjectByType<CampanhaNoHub>();
        L($"tela {Screen.width}x{Screen.height}, giro {cam.Giro:F0}, inclinação {cam.Inclinacao:F0}, zoom {cam.DistanciaDoZoom:F1}");
        Confere(CursorLivre, "cursor livre e visível ao abrir o Hub");
        float inc0 = cam.Inclinacao;

        var vazio = PontoVazio();
        L("ponto vazio do cenário: " + vazio);

        // 1. clique simples no cenário: não prende o mouse, não gira
        float g0 = cam.Giro;
        Toque.Simular(vazio, true); yield return 0.1f;
        Toque.Simular(vazio, false); yield return 0.1f;
        Confere(CursorLivre, "depois de clicar no cenário o cursor continua livre");
        Confere(Dif(cam.Giro, g0) < 0.5f, "clique simples não gira");

        // 2. mexer 5 px segurando (abaixo do limiar de 8): continua clique
        g0 = cam.Giro;
        yield return Arrastar(vazio, vazio + new Vector2(5, 0), 5);
        Confere(Dif(cam.Giro, g0) < 0.5f, "segurar e mexer 5 px não gira (é clique)");

        // 3. arrastar 300 px pra direita: gira
        g0 = cam.Giro;
        bool viuArrastando = false;
        Toque.Simular(vazio, true); yield return 0.06f;
        for (int i = 1; i <= 20; i++) { Toque.Simular(vazio + new Vector2(15 * i, 0), true); yield return 0.03f; viuArrastando |= CameraFollow.Arrastando; }
        Toque.Simular(vazio + new Vector2(300, 0), false); yield return 0.1f;
        float girou = Mathf.DeltaAngle(g0, cam.Giro);
        Confere(viuArrastando && girou > 20f, $"arrastar 300 px pra direita gira ({girou:F0}°)");
        Confere(CursorLivre, "cursor livre depois do arrasto");
        Confere(!CameraFollow.Arrastando, "soltou: não está mais arrastando");

        // 4. arrastar de volta: gira pro outro lado
        g0 = cam.Giro;
        yield return Arrastar(vazio + new Vector2(300, 0), vazio);
        Confere(Mathf.DeltaAngle(g0, cam.Giro) < -20f, $"arrastar pra esquerda gira pro outro lado ({Mathf.DeltaAngle(g0, cam.Giro):F0}°)");

        // 5. arrasto que começa em cima da interface (botão do Álbum) não gira
        var album = GameObject.Find("Botao_Album");
        if (album != null)
        {
            Vector2 pAlbum = RectTransformUtility.WorldToScreenPoint(null, album.transform.position);
            Confere(SobreUI(pAlbum), "ponto do Álbum é interface");
            g0 = cam.Giro;
            yield return Arrastar(pAlbum, pAlbum + new Vector2(-300, -200));
            Confere(Dif(cam.Giro, g0) < 0.5f, "arrastar começando no botão do Álbum não gira");
            L("cena depois: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Hub") { L("o arrasto no Álbum abriu o Álbum (botão aceita o clique solto em cima dele? não deveria)"); yield break; }
        }
        else L("(sem Botao_Album na cena)");

        // 6. teclado: setas andam (← → pros lados, sem girar); Q/E giram
        Vector3 pos0 = player.transform.position;
        g0 = cam.Giro;
        yield return Segurar(new[] { KeyCode.RightArrow }, 0.6f);
        Confere(Vector3.Distance(pos0, player.transform.position) > 1f, $"seta direita anda de lado ({Vector3.Distance(pos0, player.transform.position):F2} m)");
        Confere(Dif(cam.Giro, g0) < 2f, $"seta direita não gira a câmera ({Mathf.DeltaAngle(g0, cam.Giro):F0}°)");
        pos0 = player.transform.position;
        yield return Segurar(new[] { KeyCode.LeftArrow }, 0.6f);
        Confere(Vector3.Distance(pos0, player.transform.position) > 1f, "seta esquerda anda de lado");
        g0 = cam.Giro;
        yield return Segurar(new[] { KeyCode.Q }, 0.5f);
        Confere(Mathf.DeltaAngle(g0, cam.Giro) < -30f, $"Q gira ({Mathf.DeltaAngle(g0, cam.Giro):F0}°)");
        bool perto = camp != null && camp.botaoConversar.gameObject.activeInHierarchy;
        g0 = cam.Giro;
        yield return Segurar(new[] { KeyCode.E }, 0.5f);
        if (perto) Confere(Dif(cam.Giro, g0) < 0.5f, "E perto de alguém não gira (é Conversar)");
        else Confere(Mathf.DeltaAngle(g0, cam.Giro) > 30f, $"E gira ({Mathf.DeltaAngle(g0, cam.Giro):F0}°)");
        if (camp != null && camp.Conversando) { L("(E abriu conversa; fechando)"); for (int i = 0; i < 8 && camp.Conversando; i++) yield return Segurar(new[] { KeyCode.Return }, 0.1f); }
        pos0 = player.transform.position;
        yield return Segurar(new[] { KeyCode.D }, 0.5f);
        Confere(Vector3.Distance(pos0, player.transform.position) > 1f, "D continua andando de lado");

        // 7. zoom com limites
        float z0 = cam.DistanciaDoZoom;
        for (int i = 0; i < 30; i++) cam.Aproximar(1);
        float zPerto = cam.DistanciaDoZoom;
        for (int i = 0; i < 30; i++) cam.Aproximar(-1);
        float zLonge = cam.DistanciaDoZoom;
        Confere(Mathf.Approximately(zPerto, cam.distanciaMinimaDoZoom) && Mathf.Approximately(zLonge, cam.distanciaMaximaDoZoom), $"zoom para nos limites ({zPerto:F1} m e {zLonge:F1} m; começou em {z0:F1})");
        yield return 0.4f;
        Vector3 foco = player.transform.position + Vector3.up * cam.lookHeightOffset;
        L($"câmera no zoom máximo a {Vector3.Distance(Camera.main.transform.position, foco):F1} m do foco");
        for (int i = 0; i < 30; i++) cam.Aproximar(1);
        yield return 0.6f;
        float dPerto = Vector3.Distance(Camera.main.transform.position, foco = player.transform.position + Vector3.up * cam.lookHeightOffset);
        Confere(dPerto > 2.5f, $"no zoom mínimo a câmera fica fora do personagem ({dPerto:F1} m do foco)");
        cam.Aproximar(-(z0 - cam.DistanciaDoZoom) / cam.metrosPorClique);
        L($"zoom de volta: {cam.DistanciaDoZoom:F1}");

        // 8. voltar pra trás: inclina pra baixo arrastando, depois anda na diagonal
        yield return Arrastar(vazio, vazio + new Vector2(0, -200));
        float incl = cam.Inclinacao;
        L($"inclinação depois de arrastar pra baixo: {incl:F0}");
        g0 = cam.Giro;
        Teclado.Simular(KeyCode.W, true); Teclado.Simular(KeyCode.D, true);
        yield return 1.0f;
        float g1 = cam.Giro;
        yield return 1.8f;
        float g2 = cam.Giro;
        Teclado.Simular(KeyCode.W, false); Teclado.Simular(KeyCode.D, false);
        yield return 0.1f;
        Confere(Dif(g1, g0) < 2f, $"no primeiro 1 s andando a câmera ainda não volta ({Mathf.DeltaAngle(g0, g1):F0}°)");
        Confere(Mathf.DeltaAngle(g1, g2) > 10f, $"depois a câmera vai pra trás de quem anda na diagonal ({Mathf.DeltaAngle(g1, g2):F0}°)");
        Confere(Mathf.Abs(cam.Inclinacao - inc0) < Mathf.Abs(incl - inc0), $"a inclinação volta pra perto da de começo ({incl:F0}° -> {cam.Inclinacao:F0}°)");
        // parado não mexe
        g0 = cam.Giro;
        yield return 2f;
        Confere(Dif(cam.Giro, g0) < 0.5f, "parado, a câmera fica quieta");

        // 9. NPC: tocar abre a conversa; arrastar começando nele não abre
        if (camp != null)
        {
            var mae = camp.Npc(QuemFala.Mae);
            if (mae != null)
            {
                var cc = player.GetComponent<CharacterController>();
                cc.enabled = false;
                Vector3 frente = mae.transform.position + mae.transform.forward * 2.2f;
                player.transform.position = new Vector3(frente.x, player.transform.position.y, frente.z);
                cc.enabled = true;
                Vector3 paraMae = mae.transform.position - player.transform.position; paraMae.y = 0;
                cam.Giro = Quaternion.LookRotation(paraMae).eulerAngles.y;
                yield return 1.2f;
                Vector2 pMae = Camera.main.WorldToScreenPoint(mae.transform.position + Vector3.up * 1.0f);
                L($"mãe na tela em {pMae}, sobre UI {SobreUI(pMae)}");
                g0 = cam.Giro;
                yield return Arrastar(pMae, pMae + new Vector2(250, 0));
                yield return 0.3f;
                Confere(!camp.Conversando && Dif(cam.Giro, g0) > 10f, $"arrastar começando na mãe gira e não abre conversa (conversa {camp.Conversando}, {Mathf.DeltaAngle(g0, cam.Giro):F0}°)");
                cam.Giro = g0;
                yield return 1.0f;
                pMae = Camera.main.WorldToScreenPoint(mae.transform.position + Vector3.up * 1.0f);
                Toque.Simular(pMae, true); yield return 0.1f;
                Toque.Simular(pMae, false); yield return 0.4f;
                Confere(camp.Conversando, "tocar na mãe abre a conversa");
                Confere(CursorLivre, "cursor livre com a conversa aberta");
                // Seguir pelo clique no botão (o EventSystem recebe o toque simulado como clique de interface)
                var seguir = camp.painelDaConversa.GetComponentsInChildren<UnityEngine.UI.Button>(false);
                L("botões na conversa: " + string.Join(", ", System.Array.ConvertAll(seguir, b => b.name)));
            }
        }
        Confere(CursorLivre, "no fim, cursor livre");
    }
}
