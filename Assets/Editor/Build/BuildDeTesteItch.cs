using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CidadeViva.EditorArte
{
    // Build WebGL leve pra versão de teste no itch.io (2026-12-03, pedido da usuária).
    // Guarda as configurações do projeto em Temp/build_itch_antes.json, aplica as do build leve, gera
    // Builds/WebGL_itch e Builds/CidadeViva_itch.zip (index.html na raiz) e volta tudo como estava:
    // Player Settings, alvo ativo e os .meta dos sons (a configuração do áudio pro WebGL é por arquivo,
    // então os .meta são copiados antes pra Temp/build_itch_metas e devolvidos depois).
    // Nada de asset é apagado. As texturas ficam em no máximo 1024 só no build (overrideMaxTextureSize).
    public static class BuildDeTesteItch
    {
        const string Saida = "Builds/WebGL_itch";
        const string Zip = "Builds/CidadeViva_itch.zip";
        const string Log = "Temp/build_itch_log.txt";
        const string Antes = "Temp/build_itch_antes.json";
        const string PastaMetas = "Temp/build_itch_metas";

        [Serializable]
        class Configuracao
        {
            public string compressao, excecoes, template, stripping, alvo, alvoGrupo;
            public bool fallback, cache, stripEngine, desenvolvimento;
            public int maxTextura;
            public List<string> metas = new List<string>();
        }

        static void L(string s)
        {
            File.AppendAllText(Log, DateTime.Now.ToString("HH:mm:ss") + " " + s + "\n");
        }

        [MenuItem("Cidade Viva/Build/Versão de teste WebGL (itch.io)")]
        public static void Fazer()
        {
            File.WriteAllText(Log, "");
            var inicio = DateTime.Now;
            try
            {
                Guardar();
                Aplicar();
                var cenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                L("cenas: " + string.Join(", ", cenas));
                if (Directory.Exists(Saida)) Directory.Delete(Saida, true);
                var op = new BuildPlayerOptions
                {
                    scenes = cenas,
                    locationPathName = Saida,
                    target = BuildTarget.WebGL,
                    targetGroup = BuildTargetGroup.WebGL,
                    options = BuildOptions.None,
                    extraScriptingDefines = new[] { "VERSAO_DE_TESTE" },
                };
                L("build começou");
                BuildReport r = BuildPipeline.BuildPlayer(op);
                int avisos = r.steps.Sum(s => s.messages.Count(m => m.type == LogType.Warning));
                int erros = r.steps.Sum(s => s.messages.Count(m => m.type == LogType.Error || m.type == LogType.Exception));
                L($"resultado {r.summary.result}, {erros} erros, {avisos} avisos, {(DateTime.Now - inicio).TotalMinutes:0.0} min");
                foreach (var s in r.steps)
                    foreach (var m in s.messages.Where(m => m.type == LogType.Error || m.type == LogType.Exception).Take(20))
                        L("ERRO: " + m.content);
                if (r.summary.result == BuildResult.Succeeded)
                {
                    foreach (var f in Directory.GetFiles(Saida, "*", SearchOption.AllDirectories))
                        L($"  {f.Replace('\\', '/').Substring(Saida.Length + 1)}: {new FileInfo(f).Length / 1048576.0:0.00} MB");
                    if (File.Exists(Zip)) File.Delete(Zip);
                    ZipFile.CreateFromDirectory(Saida, Zip, System.IO.Compression.CompressionLevel.Optimal, false);
                    L($"zip {Zip}: {new FileInfo(Zip).Length / 1048576.0:0.00} MB");
                }
            }
            catch (Exception e)
            {
                L("EXCEÇÃO: " + e);
            }
            finally
            {
                try { Voltar(); } catch (Exception e) { L("EXCEÇÃO ao voltar: " + e); }
                L("FIM");
            }
        }

        static void Guardar()
        {
            if (File.Exists(Antes)) { L("já havia configuração guardada (de um build que não voltou): uso ela"); return; }
            var w = NamedBuildTarget.WebGL;
            var c = new Configuracao
            {
                compressao = PlayerSettings.WebGL.compressionFormat.ToString(),
                fallback = PlayerSettings.WebGL.decompressionFallback,
                excecoes = PlayerSettings.WebGL.exceptionSupport.ToString(),
                cache = PlayerSettings.WebGL.dataCaching,
                template = PlayerSettings.WebGL.template,
                stripEngine = PlayerSettings.stripEngineCode,
                stripping = PlayerSettings.GetManagedStrippingLevel(w).ToString(),
                desenvolvimento = EditorUserBuildSettings.development,
                maxTextura = EditorUserBuildSettings.overrideMaxTextureSize,
                alvo = EditorUserBuildSettings.activeBuildTarget.ToString(),
                alvoGrupo = EditorUserBuildSettings.selectedBuildTargetGroup.ToString(),
            };
            Directory.CreateDirectory(PastaMetas);
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                string meta = p + ".meta";
                if (!File.Exists(meta)) continue;
                string copia = Path.Combine(PastaMetas, g + ".meta");
                File.Copy(meta, copia, true);
                c.metas.Add(p);
            }
            File.WriteAllText(Antes, JsonUtility.ToJson(c, true));
            L($"guardado: compressão {c.compressao}, fallback {c.fallback}, exceções {c.excecoes}, cache {c.cache}, template {c.template}, strip {c.stripEngine}, managed {c.stripping}, dev {c.desenvolvimento}, max textura {c.maxTextura}, alvo {c.alvo}, {c.metas.Count} .meta de som");
        }

        static void Aplicar()
        {
            var w = NamedBuildTarget.WebGL;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "PROJECT:CidadeViva";
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(w, ManagedStrippingLevel.High);
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.overrideMaxTextureSize = 1024;

            // Áudio: Vorbis qualidade média; música em streaming.
            int n = 0;
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(p) as AudioImporter;
                if (imp == null) continue;
                var s = imp.defaultSampleSettings;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.5f;
                bool musica = p.Contains("/Musica/");
                s.loadType = musica ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
                imp.SetOverrideSampleSettings("WebGL", s);
                imp.SaveAndReimport();
                n++;
            }
            L($"aplicado: Gzip + fallback, exceções explícitas, cache, template CidadeViva, strip engine, managed High, max textura 1024, {n} sons em Vorbis 0,5 (música em streaming)");
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Cidade Viva/Build/Voltar as configurações de antes do build de teste")]
        public static void Voltar()
        {
            if (!File.Exists(Antes)) { L("nada guardado pra voltar"); return; }
            var c = JsonUtility.FromJson<Configuracao>(File.ReadAllText(Antes));
            var w = NamedBuildTarget.WebGL;
            PlayerSettings.WebGL.compressionFormat = (WebGLCompressionFormat)Enum.Parse(typeof(WebGLCompressionFormat), c.compressao);
            PlayerSettings.WebGL.decompressionFallback = c.fallback;
            PlayerSettings.WebGL.exceptionSupport = (WebGLExceptionSupport)Enum.Parse(typeof(WebGLExceptionSupport), c.excecoes);
            PlayerSettings.WebGL.dataCaching = c.cache;
            PlayerSettings.WebGL.template = c.template;
            PlayerSettings.stripEngineCode = c.stripEngine;
            PlayerSettings.SetManagedStrippingLevel(w, (ManagedStrippingLevel)Enum.Parse(typeof(ManagedStrippingLevel), c.stripping));
            EditorUserBuildSettings.development = c.desenvolvimento;
            EditorUserBuildSettings.overrideMaxTextureSize = c.maxTextura;

            // .meta dos sons de volta, letra por letra
            int n = 0;
            foreach (var p in c.metas)
            {
                string g = AssetDatabase.AssetPathToGUID(p);
                string copia = Path.Combine(PastaMetas, g + ".meta");
                if (!File.Exists(copia)) continue;
                File.Copy(copia, p + ".meta", true);
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
                n++;
            }
            AssetDatabase.SaveAssets();
            L($"voltou: Player Settings, max textura {c.maxTextura}, {n} .meta de som");

            var alvo = (BuildTarget)Enum.Parse(typeof(BuildTarget), c.alvo);
            if (EditorUserBuildSettings.activeBuildTarget != alvo)
            {
                var grupo = BuildPipeline.GetBuildTargetGroup(alvo);
                EditorUserBuildSettings.SwitchActiveBuildTarget(grupo, alvo);
                L("alvo ativo de volta: " + alvo);
            }
            File.Delete(Antes);
            // pasta que o Burst deixa na raiz depois do build WebGL
            if (Directory.Exists("Data/Plugins") && Directory.GetFileSystemEntries("Data").Length == 1)
            {
                Directory.Delete("Data", true);
                L("pasta Data/Plugins do Burst apagada");
            }
        }
    }
}
