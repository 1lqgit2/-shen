using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LightShoal
{
    /// <summary>
    /// 循光踏过险滩 —— 运行时氛围（晴日青滩版）。
    /// 目标：明亮通透的水滩日光，而不是夜色。主光暖、补光冷、雾淡、整体提亮。
    /// 每一步单独 try/catch，失败不影响玩法。
    /// </summary>
    public static class LightShoalMood
    {
        static bool _booted;
        static readonly List<Sprite> _glowCache = new List<Sprite>();

        static readonly Color SKY_MID   = new Color(0.60f, 0.84f, 0.86f, 1f);
        static readonly Color WATER     = new Color(0.42f, 0.74f, 0.74f, 1f);
        static readonly Color SAND      = new Color(0.72f, 0.78f, 0.66f, 1f);
        static readonly Color SUN_WARM  = new Color(1f, 0.945f, 0.855f, 1f);
        static readonly Color FILL_COOL = new Color(0.62f, 0.85f, 0.95f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_booted) return;
            _booted = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Apply();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => Apply();

        static void Apply()
        {
            Safe(ApplyAtmosphere, "atmosphere");
            Safe(ApplyLights, "lights");
            Safe(ApplyPostProcessing, "post");
            Safe(SpawnFireflies, "fireflies");
        }

        static void Safe(System.Action a, string tag)
        {
            try { a(); }
            catch (System.Exception e) { Debug.Log("[LightShoal] " + tag + " skipped: " + e.Message); }
        }

        // ---------------- 雾与环境光（整体提亮的关键） ----------------
        static void ApplyAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0085f;                  // 薄雾：远处发白而不是发黑
            RenderSettings.fogColor = new Color(0.74f, 0.88f, 0.89f, 1f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = SKY_MID;
            RenderSettings.ambientEquatorColor = WATER;
            RenderSettings.ambientGroundColor = SAND;
            RenderSettings.ambientIntensity = 1.0f;

            RenderSettings.reflectionIntensity = 1f;
        }

        // ---------------- 灯光：暖主光 + 冷补光 ----------------
        static void ApplyLights()
        {
            int dirCount = 0;
            var lights = Object.FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                var l = lights[i];
                if (l == null) continue;
                if (l.type == LightType.Directional)
                {
                    dirCount++;
                    l.color = SUN_WARM;
                    l.intensity = 1.85f;
                    l.shadowStrength = 0.42f;
                }
                else if (l.type == LightType.Point)
                {
                    l.color = Color.Lerp(l.color, new Color(1f, 0.84f, 0.58f, 1f), 0.45f);
                    l.intensity *= 1.15f;
                }
            }

            // 冷色补光：从镜头侧后方补亮角色与地面暗部
            if (GameObject.Find("__LightShoalFill") == null)
            {
                var fill = new GameObject("__LightShoalFill");
                Object.DontDestroyOnLoad(fill);
                var fl = fill.AddComponent<Light>();
                fl.type = LightType.Directional;
                fl.color = FILL_COOL;
                fl.intensity = 0.75f;
                fl.shadows = LightShadows.None;
                fl.transform.rotation = Quaternion.Euler(24f, 156f, 0f);
            }

            RenderSettings.sun = null;
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    RenderSettings.sun = lights[i];
                    break;
                }
            }
        }

        // ---------------- 后处理：提亮、去灰 ----------------
        static void ApplyPostProcessing()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var cams = Object.FindObjectsOfType<Camera>();
                if (cams != null && cams.Length > 0) cam = cams[0];
            }
            if (cam == null) return;

            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }

            var host = GameObject.Find("__LightShoalPost");
            if (host == null)
            {
                host = new GameObject("__LightShoalPost");
                Object.DontDestroyOnLoad(host);
            }
            var vol = host.GetComponent<Volume>();
            if (vol == null) vol = host.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 120f;

            if (vol.sharedProfile != null)
            {
                ColorAdjustments ca0;
                if (vol.sharedProfile.TryGet(out ca0))
                {
                    ca0.postExposure.overrideState = true;
                    ca0.postExposure.value = 0.62f;
                }
                return;
            }

            var prof = ScriptableObject.CreateInstance<VolumeProfile>();

            var bloom = prof.Add<Bloom>(true);
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.55f;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.05f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.62f;
            bloom.tint.overrideState = true;
            bloom.tint.value = new Color(1f, 0.96f, 0.88f, 1f);

            var vig = prof.Add<Vignette>(true);
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.20f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.62f;
            vig.color.overrideState = true;
            vig.color.value = new Color(0.36f, 0.56f, 0.60f, 1f);

            var ca = prof.Add<ColorAdjustments>(true);
            ca.postExposure.overrideState = true;
            ca.postExposure.value = 0.62f;
            ca.contrast.overrideState = true;
            ca.contrast.value = 6f;
            ca.saturation.overrideState = true;
            ca.saturation.value = 16f;
            ca.colorFilter.overrideState = true;
            ca.colorFilter.value = new Color(1f, 1f, 0.99f, 1f);

            var white = prof.Add<WhiteBalance>(true);
            white.temperature.overrideState = true;
            white.temperature.value = 10f;
            white.tint.overrideState = true;
            white.tint.value = -4f;

            var tm = prof.Add<Tonemapping>(true);
            tm.mode.overrideState = true;
            tm.mode.value = TonemappingMode.Neutral;

            vol.sharedProfile = prof;
        }

        // ---------------- 白日浮尘 / 水汽亮点 ----------------
        static void SpawnFireflies()
        {
            if (GameObject.Find("__LightShoalFireflies") != null) return;

            var root = new GameObject("__LightShoalFireflies");
            Object.DontDestroyOnLoad(root);

            var sprite = GetGlowSprite();
            var rng = new System.Random(20261202);

            Vector3 center = Vector3.zero;
            var gc = GameObject.Find("GroundCollider");
            if (gc != null) center = gc.transform.position;

            for (int i = 0; i < 34; i++)
            {
                var go = new GameObject("mote");
                go.transform.SetParent(root.transform, false);

                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float rad = 2.5f + (float)rng.NextDouble() * 10f;
                float y = 0.8f + (float)rng.NextDouble() * 3.6f;
                go.transform.position = center + new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = 20;
                float s = 0.09f + (float)rng.NextDouble() * 0.14f;
                go.transform.localScale = new Vector3(s, s, 1f);
                sr.color = new Color(1f, 0.96f, 0.86f, 0.55f + (float)rng.NextDouble() * 0.3f);
            }
        }

        static Sprite GetGlowSprite()
        {
            if (_glowCache.Count > 0 && _glowCache[0] != null) return _glowCache[0];

            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[S * S];
            float c = (S - 1) * 0.5f;
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    a = Mathf.Pow(a, 1.6f);
                    px[y * S + x] = new Color32(255, 250, 232, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);

            var sp = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "LightShoalGlow";
            _glowCache.Clear();
            _glowCache.Add(sp);
            return sp;
        }
    }
}
