using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CidadeViva.EditorArte
{
    // Desde 2026-12-01 a cena do Hub é editada À MÃO no Unity. Este menu é o que se roda depois de cada sessão de
    // edição: ele NÃO move, NÃO apaga e NÃO recria nada; só lê a cena como ela está e atualiza o que o jogo calcula
    // a partir dela:
    //   1. colisor nos objetos novos que ainda não têm (pra criança não atravessar; quem já tem fica como está);
    //   2. a direção pra onde cada NPC olha (o "Ir" e a conversa usam a frente do NPC);
    //   3. a grade da trilha de setas (cobrindo todas as áreas, NPCs e o jogador, onde quer que estejam);
    //   4. o desenho do mapa (foto de cima da cena) e as bolinhas das áreas no mapa.
    public static partial class HubConstrutor
    {
        [MenuItem("Cidade Viva/Hub/Atualizar depois de editar à mão")]
        public static void AtualizarDepoisDeEditar() => AtualizarDepoisDeEditar(true);

        public static void AtualizarDepoisDeEditar(bool mostrarJanela)
        {
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Cidade Viva", "Saia do Play antes (botão ▶ lá em cima).", "OK"); return; }
            var cena = EditorSceneManager.GetActiveScene();
            if (cena.path != CaminhoDaCena)
            {
                if (!EditorUtility.DisplayDialog("Cidade Viva", "A cena aberta não é o Hub. Abrir o Hub agora?", "Abrir", "Cancelar")) return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(CaminhoDaCena);
            }

            Colisores();
            int npcs = AtualizarNpcs();
            AssarGradeQueCobreTudo();
            string mapa = AtualizarMapa();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            string msg = $"Hub atualizado e salvo.\n\nNPCs: {npcs}\nTrilha de setas: refeita\nMapa: {mapa}";
            Debug.Log("[Hub] " + msg.Replace("\n", " "));
            if (mostrarJanela) EditorUtility.DisplayDialog("Cidade Viva", msg, "OK");
        }

        // A frente de cada NPC (o lado pra onde ele está virado na cena) vira o "olhar de sempre" dele.
        static int AtualizarNpcs()
        {
            int n = 0;
            foreach (var npc in Object.FindObjectsByType<NpcDaCampanha>(FindObjectsInactive.Include))
            {
                Vector3 f = npc.transform.forward; f.y = 0f;
                if (f.sqrMagnitude < .01f) continue;
                npc.olharPadrao = f.normalized;
                EditorUtility.SetDirty(npc);
                n++;
            }
            return n;
        }

        // A grade usa a mesma regra de sempre (CampanhaConstrutor.AssarGrade), num retângulo que cobre a zona de
        // sempre e mais todas as áreas, NPCs e o jogador onde estiverem (com 8 m de folga).
        public static void AssarGradeQueCobreTudo()
        {
            var c = Object.FindAnyObjectByType<CampanhaNoHub>();
            if (c == null) return;
            var lugares = Object.FindObjectsByType<AreaTrigger>(FindObjectsInactive.Exclude).Select(a => a.transform.position)
                .Concat(c.npcs.Where(x => x != null).Select(x => x.transform.position)).ToList();
            if (c.jogador != null) lugares.Add(c.jogador.position);
            // Desde 2026-12-02 a zona é só onde estão as áreas, os NPCs e o jogador (a tenda Glotec), com folga.
            Rect zona = new Rect(lugares[0].x, lugares[0].z, 0f, 0f);
            foreach (var p in lugares)
                zona = Rect.MinMaxRect(Mathf.Min(zona.xMin, p.x - 12f), Mathf.Min(zona.yMin, p.z - 12f), Mathf.Max(zona.xMax, p.x + 12f), Mathf.Max(zona.yMax, p.z + 12f));
            // Desde 2026-12-04 também a calçada norte do Eixo e o gramado da festa (onde fica o Corre, Correndo!).
            zona = Rect.MinMaxRect(Mathf.Min(zona.xMin, -285f), Mathf.Min(zona.yMin, 115f), Mathf.Max(zona.xMax, 0f), Mathf.Max(zona.yMax, 250f));
            CampanhaConstrutor.AssarGrade(zona);
            Rect grade = new Rect(c.origemDaGrade, new Vector2(c.largura * c.passoDaGrade, c.altura * c.passoDaGrade));
            var pontos = Object.FindObjectsByType<AreaTrigger>(FindObjectsInactive.Exclude).Select(a => (a.name, a.transform.position))
                .Concat(c.npcs.Where(x => x != null).Select(x => (x.name, x.transform.position)));
            foreach (var (nome, p) in pontos)
                if (!grade.Contains(new Vector2(p.x, p.z)))
                    Debug.LogWarning($"[Hub] {nome} está fora da área da trilha de setas (x {grade.xMin:0} a {grade.xMax:0}, z {grade.yMin:0} a {grade.yMax:0}): a trilha não chega lá. Traga pra dentro.");
        }

        // Redesenha as duas imagens do mapa com uma foto de cima da cena (como ela está agora) e põe as bolinhas
        // das áreas onde as áreas estão. Os nomes escritos no mapa (Rotulo) ficam onde estavam.
        static string AtualizarMapa()
        {
            var mapa = Object.FindAnyObjectByType<MapaDoHub>(FindObjectsInactive.Include);
            if (mapa == null) return "não achei o MapaDoHub no UI_Hub";
            Fotografar(mapa.desenho, mapa.mundo);
            Fotografar(mapa.desenhoDetalhe, mapa.mundoDetalhe);
            foreach (var l in mapa.lugares)
            {
                if (l.area == null) continue;
                Mover(l.botao, mapa.desenho, mapa.mundo, l.area.position);
                Mover(l.botaoNoDetalhe, mapa.desenhoDetalhe, mapa.mundoDetalhe, l.area.position);
            }
            EditorUtility.SetDirty(mapa);
            return "redesenhado";
        }

        static void Mover(UnityEngine.UI.Button b, RectTransform desenho, Rect mundo, Vector3 p)
        {
            if (b == null || desenho == null) return;
            var rt = (RectTransform)b.transform;
            rt.anchoredPosition = MapaDoHub.NoDesenho(p, desenho, mundo);
            EditorUtility.SetDirty(rt);
        }

        static void Fotografar(RectTransform desenho, Rect mundo)
        {
            if (desenho == null) return;
            var imagem = desenho.GetComponent<UnityEngine.UI.Image>();
            if (imagem == null || imagem.sprite == null) return;
            string caminho = AssetDatabase.GetAssetPath(imagem.sprite.texture);
            if (string.IsNullOrEmpty(caminho)) return;
            int w = imagem.sprite.texture.width, h = imagem.sprite.texture.height;

            bool neblina = RenderSettings.fog;
            RenderSettings.fog = false;
            // O mapa mostra o chão: o toldo e as tendas da Glotec (2026-12-02) saem da foto.
            var tetos = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                .Where(g => g.activeSelf && (g.name.StartsWith("Toldo") || g.name.StartsWith("Tenda_De_Feira"))).ToList();
            foreach (var g in tetos) g.SetActive(false);
            var go = new GameObject("Camera_Do_Mapa_Temporaria");
            try
            {
                var cam = go.AddComponent<Camera>();
                if (Camera.main != null) cam.CopyFrom(Camera.main);
                cam.orthographic = true;
                cam.orthographicSize = mundo.height / 2f;
                cam.aspect = (float)w / h;
                cam.nearClipPlane = 1f;
                cam.farClipPlane = 600f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(.55f, .72f, .45f);
                cam.rect = new Rect(0, 0, 1, 1);
                go.transform.SetPositionAndRotation(new Vector3(mundo.center.x, 300f, mundo.center.y), Quaternion.Euler(90f, 0f, 0f));
                var rt = new RenderTexture(w, h, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes(caminho, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(rt);
            }
            finally
            {
                Object.DestroyImmediate(go);
                RenderSettings.fog = neblina;
                foreach (var g in tetos) g.SetActive(true);
            }
            AssetDatabase.ImportAsset(caminho, ImportAssetOptions.ForceUpdate);
        }
    }
}
