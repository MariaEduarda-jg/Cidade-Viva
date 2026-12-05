using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CidadeViva.EditorArte
{
    // Fundo do menu inicial editável (2026-12-05, pedido da usuária: "uma visão de cima do Eixo Monumental,
    // pegando bem os monumentos").
    // 1. "Pôr a câmera do fundo do menu no Hub": cria (uma vez) o objeto Camera_Do_Fundo_Do_Menu na raiz do Hub,
    //    com a câmera desligada (não aparece no jogo). A usuária move e gira essa câmera à vontade
    //    (dica: selecionar, olhar a cena pelo ângulo desejado e usar GameObject > Align With View).
    // 2. "Tirar a foto do fundo do menu": fotografa o Hub por essa câmera (1920 x 1080, cidade como está no
    //    editor, normalmente a arrumada) e grava em Assets/Art/UI/Menu/fundo_do_menu.png, a imagem do
    //    Fundo_Do_Menu da cena do menu. Se a cena do menu estiver aberta, liga o Fundo_Do_Menu e desliga o
    //    Cenario 3D (sem salvar: quem salva é ela).
    // Nada da cidade muda; só se acrescenta a câmera no Hub.
    public static class FotoDoFundoDoMenu
    {
        const string CaminhoDoHub = "Assets/Scenes/Hub.unity";
        const string CaminhoDaFoto = "Assets/Art/UI/Menu/fundo_do_menu.png";
        const string NomeDaCamera = "Camera_Do_Fundo_Do_Menu";

        [MenuItem("Cidade Viva/Menu/Fundo do menu: 1. Pôr a câmera do fundo no Hub")]
        public static void PorCamera()
        {
            Scene hub = AbrirHub();
            Camera cam = AcharCamera(hub);
            if (cam == null)
            {
                var go = new GameObject(NomeDaCamera);
                SceneManager.MoveGameObjectToScene(go, hub);
                Undo.RegisterCreatedObjectUndo(go, "Câmera do fundo do menu");
                cam = go.AddComponent<Camera>();
                cam.enabled = false;           // só serve pra foto; não desenha no jogo
                cam.fieldOfView = 40f;
                cam.farClipPlane = 2000f;
                go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
                // Começo: alto, a oeste da tenda, olhando o Eixo inteiro até o Congresso.
                go.transform.position = new Vector3(-360f, 150f, 30f);
                go.transform.LookAt(new Vector3(-20f, 0f, 100f));
                EditorSceneManager.MarkSceneDirty(hub);
                EditorSceneManager.SaveScene(hub);
            }
            Selection.activeGameObject = cam.gameObject;
            EditorGUIUtility.PingObject(cam.gameObject);
            Debug.Log("[Fundo do menu] câmera pronta no Hub: mova e gire o " + NomeDaCamera +
                      " e depois use Cidade Viva > Menu > Fundo do menu: 2. Tirar a foto.");
        }

        [MenuItem("Cidade Viva/Menu/Fundo do menu: 2. Tirar a foto e pôr no menu")]
        public static void TirarFoto()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Fundo do menu] saia do Play antes."); return; }
            Scene hub = AbrirHub();
            Camera cam = AcharCamera(hub);
            if (cam == null) { PorCamera(); cam = AcharCamera(hub); }

            Scene ativa = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(hub);   // céu, luz ambiente e neblina do Hub
            // As outras cenas abertas (o menu) somem durante a foto: o sol e os objetos delas não entram.
            var escondidos = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s == hub || !s.isLoaded) continue;
                foreach (GameObject g in s.GetRootGameObjects()) if (g.activeSelf) { g.SetActive(false); escondidos.Add(g); }
            }
            bool neblina = RenderSettings.fog;
            RenderSettings.fog = false;          // de cima, a neblina do jogo tapa a cidade
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var antes = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();
                System.IO.File.WriteAllBytes(CaminhoDaFoto, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = antes;
                rt.Release();
                Object.DestroyImmediate(rt);
                RenderSettings.fog = neblina;
                // Volta a cena ativa ANTES de religar o menu: o AmbientePadrao do menu aplica o sol e o céu
                // na cena ativa quando liga, e trocaria o sol do Hub pelo do menu.
                if (ativa.IsValid() && ativa.isLoaded) SceneManager.SetActiveScene(ativa);
                foreach (GameObject g in escondidos) if (g != null) g.SetActive(true);
            }
            AssetDatabase.ImportAsset(CaminhoDaFoto, ImportAssetOptions.ForceUpdate);

            // Cena do menu aberta: mostra a foto no lugar do cenário 3D (sem salvar).
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded || !s.path.EndsWith("Menu_Inicial.unity")) continue;
                foreach (GameObject raiz in s.GetRootGameObjects())
                {
                    if (raiz.name == "Fundo_Do_Menu" && !raiz.activeSelf) { Undo.RecordObject(raiz, "Fundo do menu"); raiz.SetActive(true); EditorSceneManager.MarkSceneDirty(s); }
                    if (raiz.name == "Cenario" && raiz.activeSelf) { Undo.RecordObject(raiz, "Fundo do menu"); raiz.SetActive(false); EditorSceneManager.MarkSceneDirty(s); }
                }
            }
            // Fecha o Hub: aberto junto com o menu, a interface e o cenário dele aparecem por cima do menu.
            // Se a câmera (ou outra coisa) mudou no Hub, pergunta antes se quer salvar.
            if (hub.isLoaded && SceneManager.sceneCount > 1)
            {
                if (hub.isDirty && !EditorSceneManager.SaveModifiedScenesIfUserWantsTo(new[] { hub }))
                {
                    Debug.Log("[Fundo do menu] foto gravada; o Hub continua aberto (salvar cancelado).");
                    return;
                }
                if (SceneManager.GetActiveScene() == hub)
                    for (int i = 0; i < SceneManager.sceneCount; i++)
                        if (SceneManager.GetSceneAt(i) != hub && SceneManager.GetSceneAt(i).isLoaded) { SceneManager.SetActiveScene(SceneManager.GetSceneAt(i)); break; }
                EditorSceneManager.CloseScene(hub, true);
            }
            Debug.Log("[Fundo do menu] foto gravada em " + CaminhoDaFoto + ". Salve a cena do menu (Ctrl+S) pra guardar.");
        }

        static Scene AbrirHub()
        {
            Scene hub = SceneManager.GetSceneByPath(CaminhoDoHub);
            if (!hub.isLoaded) hub = EditorSceneManager.OpenScene(CaminhoDoHub, OpenSceneMode.Additive);
            return hub;
        }

        static Camera AcharCamera(Scene hub) =>
            hub.GetRootGameObjects().FirstOrDefault(g => g.name == NomeDaCamera)?.GetComponent<Camera>();
    }
}
