using UnityEngine;
using UnityEngine.SceneManagement;

namespace LightShoal
{
    /// <summary>
    /// 循光踏过险滩 —— 场景重塑。
    /// 在关卡里铺一条「踏石 + 提灯」的光路：石头边缘发光，灯柱带暖色点光源，
    /// 让地图本身就能读出「循着灯，踏过险滩」。
    /// 纯代码生成，不依赖额外美术资源；每一步独立 try/catch。
    /// </summary>
    public static class ShoalWorld
    {
        const string ROOT = "__ShoalWorld";
        static bool _booted;

        static readonly Color STONE      = new Color(0.52f, 0.60f, 0.58f, 1f);
        static readonly Color STONE_DARK = new Color(0.36f, 0.44f, 0.44f, 1f);
        static readonly Color GLOW_GOLD  = new Color(1f, 0.79f, 0.42f, 1f);
        static readonly Color WOOD       = new Color(0.30f, 0.24f, 0.20f, 1f);
        static readonly Color LAMP_IRON  = new Color(0.16f, 0.24f, 0.26f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_booted) return;
            _booted = true;
            var go = new GameObject("__ShoalRunner");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<ShoalRunner>();
        }

        static void Safe(System.Action a, string tag)
        {
            try { a(); }
            catch (System.Exception e) { Debug.Log("[ShoalWorld] " + tag + " skipped: " + e.Message); }
        }

        /// <summary>返回 false 表示场景环境还没实例化，稍后重试。</summary>
        internal static bool Build()
        {
            if (GameObject.Find(ROOT) != null) return true;

            // 只有真正进了关卡（有地面碰撞体）才铺光路，避免在主菜单/启动场景乱放
            var gc = FindByName("GroundCollider");
            if (gc == null) return false;

            var root = new GameObject(ROOT);

            Vector3 center = gc.transform.position;
            float radius = 9f;

            // 优先用水面 Plane 的实际包围盒推可玩半径（GroundCollider 的 600x600 只是兜底挡板）
            var plane = FindByName("Plane");
            if (plane != null)
            {
                var rend = plane.GetComponent<Renderer>();
                if (rend != null)
                {
                    var b = rend.bounds;
                    center = new Vector3(b.center.x, gc.transform.position.y, b.center.z);
                    radius = Mathf.Min(b.extents.x, b.extents.z) * 0.92f;
                }
            }
            radius = Mathf.Clamp(radius, 4f, 11f);

            var stoneMat = Lit(STONE, 0.35f, 0.05f);
            var stoneDarkMat = Lit(STONE_DARK, 0.28f, 0.05f);
            var glowMat = Emissive(GLOW_GOLD, 1.9f);
            var woodMat = Lit(WOOD, 0.18f, 0f);
            var ironMat = Lit(LAMP_IRON, 0.45f, 0.35f);

            BuildSteppingTrail(root.transform, center, radius, stoneMat, stoneDarkMat, glowMat);
            BuildLanterns(root.transform, center, radius, woodMat, ironMat, glowMat);
            Safe(HideFarmProps, "hide");
            return true;
        }

        // ---------------- 摘掉农场道具，让场景只剩滩涂------------
        static readonly string[] FARM_KEYS =
        {
            "Cabbage", "Carrot", "SeedBed", "HayHeap", "HayCart", "Barn",
            "Kennel", "DogBowl", "WheelieBin", "RecyclingBin", "GasCyclinder",
            "FoodTruck", "FarmRoadPatch", "Spade", "Hammer", "WhiteFence", "Fence_"
        };

        static void HideFarmProps()
        {
            int n = 0;
            var all = Object.FindObjectsOfType<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                var tr = all[i];
                if (tr == null) continue;
                if (tr.name.StartsWith("__")) continue;
                string nm = tr.name;
                for (int k = 0; k < FARM_KEYS.Length; k++)
                {
                    if (nm.IndexOf(FARM_KEYS[k], System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (tr.gameObject.activeSelf)
                        {
                            tr.gameObject.SetActive(false);
                            n++;
                        }
                        break;
                    }
                }
            }
            Debug.Log("[ShoalWorld] farm props hidden: " + n);
        }

        // ---------------- 踏石光路 ----------------
        static void BuildSteppingTrail(Transform parent, Vector3 center, float radius,
                                       Material stoneMat, Material stoneDarkMat, Material glowMat)
        {
            var rng = new System.Random(70117);

            // 先按弧长均匀采样，避免内圈石头挤在一起
            const int N = 12;
            float r0 = 1.9f, r1 = radius * 0.94f;
            float a0 = -104f * Mathf.Deg2Rad, a1 = 66f * Mathf.Deg2Rad;

            Vector3[] path = new Vector3[600];
            float[] acc = new float[600];
            float total = 0f;
            for (int i = 0; i < 600; i++)
            {
                float t = i / 599f;
                float ang = Mathf.Lerp(a0, a1, t);
                float r = Mathf.Lerp(r0, r1, t);
                path[i] = new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                if (i > 0) total += Vector3.Distance(path[i], path[i - 1]);
                acc[i] = total;
            }

            for (int n = 0; n < N; n++)
            {
                float want = total * n / (float)(N - 1);
                int idx = 0;
                while (idx < 598 && acc[idx + 1] < want) idx++;

                Vector3 pos = center + path[idx];
                float size = 0.95f + (float)rng.NextDouble() * 0.22f;

                // 发光底碟：比石头大一圈，只露出边缘 -> 石头周围一圈金色辉光
                var halo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                halo.name = "stone_glow";
                halo.transform.SetParent(parent, false);
                halo.transform.position = new Vector3(pos.x, center.y + 0.012f, pos.z);
                halo.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                halo.transform.localScale = new Vector3(size * 1.26f, 0.01f, size * 1.14f);
                Strip(halo);
                halo.GetComponent<Renderer>().sharedMaterial = glowMat;

                // 石头本体
                var stone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stone.name = "stone";
                stone.transform.SetParent(parent, false);
                stone.transform.position = new Vector3(pos.x, center.y + 0.05f, pos.z);
                stone.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                stone.transform.localScale = new Vector3(size, 0.045f, size * 0.92f);
                Strip(stone);
                var mr = stone.GetComponent<MeshRenderer>();
                mr.sharedMaterial = (n % 3 == 0) ? stoneDarkMat : stoneMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

                // 一小块露头碎石，破掉"圆饼"感
                if (n % 2 == 0)
                {
                    var chip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    chip.name = "stone_chip";
                    chip.transform.SetParent(parent, false);
                    chip.transform.position = new Vector3(
                        pos.x + ((float)rng.NextDouble() - 0.5f) * size * 0.5f,
                        center.y + 0.11f,
                        pos.z + ((float)rng.NextDouble() - 0.5f) * size * 0.5f);
                    chip.transform.rotation = Quaternion.Euler(
                        (float)rng.NextDouble() * 24f - 12f,
                        (float)rng.NextDouble() * 360f,
                        (float)rng.NextDouble() * 24f - 12f);
                    float s = size * 0.26f;
                    chip.transform.localScale = new Vector3(s, s * 0.7f, s * 1.2f);
                    Strip(chip);
                    chip.GetComponent<MeshRenderer>().sharedMaterial = stoneDarkMat;
                }
            }
        }

        // ---------------- 提灯 ----------------
        static void BuildLanterns(Transform parent, Vector3 center, float radius,
                                  Material woodMat, Material ironMat, Material glowMat)
        {
            const int N = 6;
            for (int i = 0; i < N; i++)
            {
                float ang = (i / (float)N) * Mathf.PI * 2f + 0.35f;
                float r = radius * 0.86f;
                Vector3 pos = center + new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);

                var post = new GameObject("lantern");
                post.transform.SetParent(parent, false);
                post.transform.position = pos;

                // 木桩
                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "pole";
                pole.transform.SetParent(post.transform, false);
                pole.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                pole.transform.localScale = new Vector3(0.11f, 0.85f, 0.11f);
                Strip(pole);
                pole.GetComponent<MeshRenderer>().sharedMaterial = woodMat;

                // 横臂
                var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                arm.name = "arm";
                arm.transform.SetParent(post.transform, false);
                arm.transform.localPosition = new Vector3(0f, 1.62f, 0f);
                arm.transform.localScale = new Vector3(0.36f, 0.06f, 0.06f);
                Strip(arm);
                arm.GetComponent<MeshRenderer>().sharedMaterial = ironMat;

                // 灯罩（发光）
                var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                lamp.name = "lamp";
                lamp.transform.SetParent(post.transform, false);
                lamp.transform.localPosition = new Vector3(0f, 1.44f, 0f);
                lamp.transform.localScale = Vector3.one * 0.30f;
                Strip(lamp);
                lamp.GetComponent<MeshRenderer>().sharedMaterial = glowMat;

                // 暖色点光
                var lt = post.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = new Color(1f, 0.80f, 0.52f, 1f);
                lt.range = 7.5f;
                lt.intensity = 2.2f;
                lt.shadows = LightShadows.None;
                lt.transform.localPosition = new Vector3(0f, 1.44f, 0f);

                // 灯下水面的一圈倒影光斑
                var pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pool.name = "lamp_pool";
                pool.transform.SetParent(post.transform, false);
                pool.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                pool.transform.localScale = new Vector3(1.9f, 0.008f, 1.9f);
                Strip(pool);
                var pm = new Material(glowMat);
                Color poolCol = new Color(1f, 0.72f, 0.36f, 1f);
                if (pm.HasProperty("_BaseColor")) pm.SetColor("_BaseColor", poolCol);
                if (pm.HasProperty("_Color")) pm.SetColor("_Color", poolCol);
                pool.GetComponent<MeshRenderer>().sharedMaterial = pm;
            }
        }

        // ---------------- 工具 ----------------
        static GameObject FindByName(string n)
        {
            var all = Object.FindObjectsOfType<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == n) return all[i].gameObject;
            }
            return null;
        }

        static void Strip(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);
        }

        static Material Lit(Color c, float smoothness, float metallic)
        {
            var m = new Material(FindLitShader());
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            return m;
        }

        static Shader FindLitShader()
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) sh = Shader.Find("Standard");
            return sh;
        }

        static Material Emissive(Color c, float power)
        {
            var m = new Material(FindLitShader());
            Color e = new Color(c.r * power, c.g * power, c.b * power, 1f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.5f);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", e);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return m;
        }
    }
}
