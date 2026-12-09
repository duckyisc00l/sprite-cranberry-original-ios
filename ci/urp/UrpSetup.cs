// Editor step of the HDRP -> URP move (copied into Assets/Editor/CI/ by the workflow;
// ci/urp/convert.py has already rewritten materials, volumes and lights).
// Creates the URP pipeline asset, makes every quality level use it, and goes through
// each scene: post-processing on for every camera, fog and ambient from fog.json.
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CI
{
    public static class UrpSetup
    {
        const string Dir = "Assets/URP";

        [System.Serializable] class FogEntry { public string scene; public float light_scale; public float fog_density; public string fog_mode; public float[] fog_color; public float[] sky_top; public float[] sky_middle; public float[] sky_bottom; }

        public static void Run()
        {
            Directory.CreateDirectory(Dir);
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Dir + "/URP.asset");
            if (asset == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, Dir + "/URP_Renderer.asset");
                asset = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(asset, Dir + "/URP.asset");
            }
            asset.supportsHDR = true;
            asset.shadowDistance = 40f;
            asset.renderScale = 1f;
            asset.msaaSampleCount = 2;
            asset.maxAdditionalLightsCount = 8;
            // Fewer shader variants to compile: switch off URP features this game never used in HDRP
            // either way on a phone (URP strips the variants of features that are off).
            var so = new SerializedObject(asset);
            void SetB(string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; else Debug.Log("CI URP: no field " + n); }
            // the house's ceiling spots cast shadows in the original (HDRP); keep them on an iPhone-sized atlas
            SetB("m_AdditionalLightShadowsSupported", true);
            var atlas = so.FindProperty("m_AdditionalLightsShadowmapResolution"); if (atlas != null) atlas.intValue = 2048;
            SetB("m_MainLightShadowsSupported", true);
            SetB("m_SoftShadowsSupported", true);
            SetB("m_SupportsLightLayers", false);
            SetB("m_ReflectionProbeBlending", false);
            SetB("m_ReflectionProbeBoxProjection", false);
            SetB("m_SupportsLightCookies", false);
            SetB("m_UseFastSRGBLinearConversion", false);
            SetB("m_ConservativeEnclosingSphere", true);
            var strip = so.FindProperty("m_ShaderVariantLogLevel"); if (strip != null) strip.intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            GraphicsSettings.renderPipelineAsset = asset;
            var names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("CI URP: pipeline asset set for " + names.Length + " quality levels");
            AddAmbientOcclusion(asset);
            RefreshMaterials();

            // fog.json is written by convert.py: { "Assets/SCENES/x.unity": {...}, ... }
            var fogText = File.Exists("Assets/Editor/CI/fog.json") ? File.ReadAllText("Assets/Editor/CI/fog.json") : "{}";
            foreach (var sc in EditorBuildSettings.scenes.Select(s => s.path).Concat(AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)).Distinct())
            {
                if (!File.Exists(sc)) continue;
                var scene = EditorSceneManager.OpenScene(sc, OpenSceneMode.Single);
                int cams = 0;
                foreach (var cam in Object.FindObjectsOfType<Camera>(true))
                {
                    var d = cam.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                    d.renderPostProcessing = true;
                    d.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                    if (cam.clearFlags == CameraClearFlags.Skybox && RenderSettings.skybox == null)
                    {
                        cam.clearFlags = CameraClearFlags.SolidColor;
                        cam.backgroundColor = new Color(0.035f, 0.04f, 0.055f);   // HDRP's gradient sky at -2 EV: near-black night blue
                    }
                    cams++;
                }
                // HDRP drew the hands and held item with a second camera that didn't clear the screen. A
                // URP base camera always clears, so that camera hid the whole house (black screen with the
                // flashlight showing). Stack it on the main camera as an overlay instead.
                var screenCams = Object.FindObjectsOfType<Camera>(true).Where(c => c.targetTexture == null).OrderBy(c => c.depth).ToList();
                if (screenCams.Count > 1)
                {
                    var bd = screenCams[0].GetUniversalAdditionalCameraData();
                    bd.renderType = CameraRenderType.Base;
                    foreach (var c in screenCams.Skip(1))
                    {
                        var od = c.GetUniversalAdditionalCameraData();
                        od.renderType = CameraRenderType.Overlay;
                        od.renderPostProcessing = false;   // the main camera's post effects already run once
                        if (!bd.cameraStack.Contains(c)) bd.cameraStack.Add(c);
                        Debug.Log("CI URP: " + sc + ": camera " + c.name + " (depth " + c.depth + ") stacked on " + screenCams[0].name + " (depth " + screenCams[0].depth + ")");
                    }
                }
                var e = FindEntry(fogText, sc);
                if (e != null && e.fog_density > 0)
                {
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = e.fog_mode == "exp" ? FogMode.Exponential : FogMode.ExponentialSquared;
                    RenderSettings.fogDensity = e.fog_density;
                    if (e.fog_color != null && e.fog_color.Length >= 3) RenderSettings.fogColor = new Color(e.fog_color[0], e.fog_color[1], e.fog_color[2]);
                }
                if (e != null && e.sky_top != null && e.sky_top.Length >= 3)
                {
                    RenderSettings.ambientMode = AmbientMode.Trilight;
                    RenderSettings.ambientSkyColor = new Color(e.sky_top[0], e.sky_top[1], e.sky_top[2]);
                    if (e.sky_middle != null) RenderSettings.ambientEquatorColor = new Color(e.sky_middle[0], e.sky_middle[1], e.sky_middle[2]);
                    if (e.sky_bottom != null) RenderSettings.ambientGroundColor = new Color(e.sky_bottom[0], e.sky_bottom[1], e.sky_bottom[2]);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("CI URP: " + sc + ": " + cams + " cameras" + (e != null ? ", fog " + e.fog_density : ""));
            }
        }

        // URP's own inspector code sets each material's keywords, queue, passes and tags from its
        // properties (what happens when a material is edited by hand). Called by name, so a URP
        // version without one of these methods only logs it.
        static void RefreshMaterials()
        {
            System.Type FindT(string n) => System.AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } })
                .FirstOrDefault(x => x.Name == n && x.Namespace != null && x.Namespace.StartsWith("UnityEditor"));
            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            var baseKw = FindT("BaseShaderGUI")?.GetMethods(flags).FirstOrDefault(m => m.Name == "SetMaterialKeywords" && m.GetParameters().Length == 3);
            System.Action<Material> One(string type)
            {
                var mi = FindT(type)?.GetMethod("SetMaterialKeywords", flags, null, new[] { typeof(Material) }, null);
                return mi == null ? null : (System.Action<Material>)System.Delegate.CreateDelegate(typeof(System.Action<Material>), mi);
            }
            var lit = One("LitGUI"); var litDetail = One("LitDetailGUI"); var particle = One("ParticleGUI");
            Debug.Log("CI URP: material keyword setup " + (baseKw != null ? "found" : "MISSING") + " (lit " + (lit != null) + ", particles " + (particle != null) + ")");
            int done = 0, textured = 0, failed = 0;
            foreach (var path in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null || m.shader == null) continue;
                var sn = m.shader.name;
                if (!sn.StartsWith("Universal Render Pipeline/")) continue;
                try
                {
                    if (baseKw != null)
                    {
                        if (sn == "Universal Render Pipeline/Lit") baseKw.Invoke(null, new object[] { m, lit, litDetail });
                        else if (sn.StartsWith("Universal Render Pipeline/Particles")) baseKw.Invoke(null, new object[] { m, null, particle });
                        else if (sn == "Universal Render Pipeline/Unlit") baseKw.Invoke(null, new object[] { m, null, null });
                    }
                    EditorUtility.SetDirty(m);
                    done++;
                    if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) textured++;
                }
                catch (System.Exception ex) { failed++; Debug.Log("CI URP: keywords failed on " + path + ": " + (ex.InnerException?.Message ?? ex.Message)); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("CI URP: materials set up " + done + " (with a base texture " + textured + ", failed " + failed + ")");
        }

        // HDRP's ambient occlusion (intensity 0.85 in the game's volume): URP's screen-space AO feature.
        static void AddAmbientOcclusion(UniversalRenderPipelineAsset asset)
        {
            try
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Dir + "/URP_Renderer.asset");
                if (data == null) { Debug.Log("CI URP: no renderer data for AO"); return; }
                if (data.rendererFeatures.Any(f => f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion")) return;
                var t = typeof(ScriptableRendererFeature).Assembly.GetTypes().FirstOrDefault(x => x.Name == "ScreenSpaceAmbientOcclusion");
                if (t == null) { Debug.Log("CI URP: no SSAO feature in this URP"); return; }
                var f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(t);
                f.name = "SSAO";
                AssetDatabase.AddObjectToAsset(f, data);
                data.rendererFeatures.Add(f);
                var so = new SerializedObject(f);
                void SetF(string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; }
                void SetB(string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; }
                SetF("m_Settings.Intensity", 1.2f);
                SetF("m_Settings.DirectLightingStrength", 0.4f);
                SetF("m_Settings.Radius", 0.3f);
                SetB("m_Settings.Downsample", true);
                so.ApplyModifiedPropertiesWithoutUndo();
                var dso = new SerializedObject(data);
                var map = dso.FindProperty("m_RendererFeatureMap");
                if (map != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out string _, out long localId))
                { map.arraySize = data.rendererFeatures.Count; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId; dso.ApplyModifiedPropertiesWithoutUndo(); }
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
                Debug.Log("CI URP: SSAO added");
            }
            catch (System.Exception ex) { Debug.Log("CI URP: SSAO not added: " + ex.Message); }
        }

        static FogEntry FindEntry(string json, string scene)
        {
            // tiny lookup without a JSON library: cut out the object that follows the scene path
            int i = json.IndexOf("\"" + scene + "\"");
            if (i < 0) return null;
            int a = json.IndexOf('{', i), depth = 0, b = a;
            for (; b < json.Length; b++) { if (json[b] == '{') depth++; else if (json[b] == '}' && --depth == 0) break; }
            return JsonUtility.FromJson<FogEntry>(json.Substring(a, b - a + 1));
        }
    }
}
