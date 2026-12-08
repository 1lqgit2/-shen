using UnityEngine;
using UnityEngine.SceneManagement;
using _Content.InGame.Characters;
using _Content.InGame.Enemies;

namespace LightShoal
{
    /// <summary>
    /// 循光踏过险滩 —— 角色与怪物重塑。
    ///
    /// 主角：保留 Mixamo 骨骼动画（跑/待机不变形），在骨骼上挂「竹编斗笠 + 破披风 + 腰间布 + 左手提灯」，
    ///       从现代休闲小人变成提灯渡滩的行者。
    /// 怪物：隐藏原来的食物模型（豆子/番茄/胡萝卜…），用程序化几何重新拼成浅滩水灵四种形态：
    ///       水母灵（伞盖+触须）/ 鳞鱼怪（横身鱼）/ 灯芯怪（灯笼成精）/ 礁蟹（石壳+大钳），全部带发光金眼。
    ///
    /// 全部运行时生成，不改任何 prefab，不需要重新导入资源。
    /// </summary>
    public static class ShoalActors
    {
        static bool _booted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_booted) return;
            _booted = true;
            var go = new GameObject("__ShoalActorRunner");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<ShoalActorRunner>();
        }
    }

    public class ShoalActorRunner : MonoBehaviour
    {
        Transform _ground;
        float _scanTimer;
        bool _playerDone;

        void OnEnable() { SceneManager.sceneLoaded += OnScene; }
        void OnDisable() { SceneManager.sceneLoaded -= OnScene; }

        void OnScene(Scene s, LoadSceneMode m)
        {
            _playerDone = false;
            _scanTimer = 0f;
            _ground = null;
        }

        bool InLevel()
        {
            if (_ground != null) return true;
            var go = GameObject.Find("GroundCollider");
            if (go != null) { _ground = go.transform; return true; }
            return false;
        }

        void Update()
        {
            if (!InLevel()) return;

            if (!_playerDone)
            {
                try { _playerDone = ActorSkin.DressPlayer(); }
                catch (System.Exception e) { _playerDone = true; Debug.Log("[ShoalActors] player: " + e.Message); }
            }

            _scanTimer -= Time.unscaledDeltaTime;
            if (_scanTimer > 0f) return;
            _scanTimer = 0.6f;

            try { ReskinEnemies(); }
            catch (System.Exception e) { Debug.Log("[ShoalActors] enemies: " + e.Message); }
        }

        void ReskinEnemies()
        {
            var all = Object.FindObjectsOfType<SimpleEnemyController>();
            if (all == null || all.Length == 0) return;
            for (int i = 0; i < all.Length; i++)
            {
                var e = all[i];
                if (e == null) continue;
                var body = e.transform.Find("Body");
                if (body == null) body = e.transform;
                if (body.Find("__shoal_skin") != null) continue;
                try { ActorSkin.ReskinEnemy(body); }
                catch (System.Exception ex) { Debug.Log("[ShoalActors] enemy skin: " + ex.Message); }
            }
        }
    }

    /// <summary>造型生成器。</summary>
    public static class ActorSkin
    {
        // ---- 配色：深青玉 / 青碧 / 暖金 / 象牙 / 湿石 ----
        static readonly Color JADE     = new Color(0.20f, 0.55f, 0.56f, 1f);
        static readonly Color JADE_LIT = new Color(0.38f, 0.78f, 0.74f, 1f);
        static readonly Color DEEP     = new Color(0.10f, 0.27f, 0.32f, 1f);
        static readonly Color GOLD     = new Color(1f, 0.78f, 0.42f, 1f);
        static readonly Color IVORY    = new Color(1f, 0.96f, 0.86f, 1f);
        static readonly Color STONE    = new Color(0.44f, 0.50f, 0.49f, 1f);
        static readonly Color MOSS     = new Color(0.30f, 0.44f, 0.34f, 1f);
        static readonly Color CLOTH    = new Color(0.16f, 0.24f, 0.30f, 1f);
        static readonly Color BAMBOO   = new Color(0.66f, 0.53f, 0.33f, 1f);

        static Material _mJade, _mJadeLit, _mDeep, _mGold, _mIvory, _mStone, _mMoss, _mCloth, _mBamboo, _mBambooDark, _mGlow;

        static void Ready()
        {
            if (_mJade != null) return;
            _mJade       = Lit(JADE, 0.30f);
            _mJadeLit    = Lit(JADE_LIT, 0.36f);
            _mDeep       = Lit(DEEP, 0.22f);
            _mGold       = Lit(GOLD, 0.55f);
            _mIvory      = Lit(IVORY, 0.40f);
            _mStone      = Lit(STONE, 0.18f);
            _mMoss       = Lit(MOSS, 0.14f);
            _mCloth      = Lit(CLOTH, 0.12f);
            _mBamboo     = Lit(BAMBOO, 0.20f);
            _mBambooDark = Lit(new Color(0.44f, 0.34f, 0.20f, 1f), 0.16f);
            _mGlow       = Emissive(GOLD, 2.4f);

            // 布片/披风是单面 Quad，统一开双面剔除，省得纠结朝向
            Material[] all = { _mJade, _mJadeLit, _mDeep, _mGold, _mIvory, _mStone, _mMoss, _mCloth, _mBamboo, _mBambooDark, _mGlow };
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].HasProperty("_Cull")) all[i].SetFloat("_Cull", 0f);
            }
        }

        // =====================================================================
        //  主角
        // =====================================================================
        public static bool DressPlayer()
        {
            var hero = Object.FindObjectOfType<Character>();
            if (hero == null) return false;

            var anim = hero.GetComponentInChildren<Animator>();
            if (anim == null) anim = hero.GetComponent<Animator>();
            if (anim == null || !anim.isHuman) return false;

            var root = anim.transform;
            if (root.Find("__shoal_gear") != null) return true;

            var smr = hero.GetComponentInChildren<SkinnedMeshRenderer>();
            float height = smr != null ? smr.bounds.size.y : 1.8f;
            if (height < 0.9f || height > 3.2f) height = 1.8f;

            Ready();

            var gear = new GameObject("__shoal_gear");
            gear.transform.SetParent(root, false);

            // 原模型材质轻微转青玉调（保留调色板贴图，只做乘色）
            if (smr != null)
            {
                var mats = smr.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    if (m.HasProperty("_BaseColor"))
                    {
                        var c = m.GetColor("_BaseColor");
                        m.SetColor("_BaseColor", new Color(c.r * 0.92f, c.g * 1.0f, c.b * 1.03f, c.a));
                    }
                }
                smr.materials = mats;
            }

            var head = anim.GetBoneTransform(HumanBodyBones.Head);
            var chest = anim.GetBoneTransform(HumanBodyBones.Chest);
            if (chest == null) chest = anim.GetBoneTransform(HumanBodyBones.Spine);
            var hips = anim.GetBoneTransform(HumanBodyBones.Hips);
            var hand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
            if (hand == null) hand = anim.GetBoneTransform(HumanBodyBones.RightHand);

            if (head != null) BuildHat(head, height);
            if (chest != null) BuildCloak(chest, height);
            if (hips != null) BuildBelt(hips, height);
            if (hand != null) BuildHandLantern(hand, height);
            BuildLegWraps(anim, height);

            Debug.Log("[ShoalActors] player dressed, height=" + height.ToString("0.00"));
            return true;
        }

        static void BuildHat(Transform head, float hh)
        {
            float r = hh * 0.145f;             // 头半径近似
            var node = new GameObject("__shoal_hat");
            node.transform.SetParent(head, false);
            node.transform.localPosition = new Vector3(0f, r * 0.10f, 0f);

            // 三层递减的扁圆盘 = 竹编斗笠
            float[] mult = { 2.35f, 1.80f, 1.26f };
            float[] lift = { 0.00f, 0.15f, 0.28f };
            for (int i = 0; i < 3; i++)
            {
                var t = Disc(node.transform, r * mult[i], r * 0.14f, r * lift[i], i == 1 ? _mBambooDark : _mBamboo);
                t.name = "hat_layer";
            }

            // 帽顶金珠
            var bead = Ball(node.transform, r * 0.24f, _mGold);
            bead.transform.localPosition = new Vector3(0f, r * 0.42f, 0f);

            // 帽檐下垂的一圈布边
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f;
                var q = Quad(node.transform, r * 0.36f, r * 0.17f, _mCloth);
                q.transform.localPosition = new Vector3(Mathf.Sin(a) * r * 1.30f, -r * 0.11f, Mathf.Cos(a) * r * 1.30f);
                q.transform.localRotation = Quaternion.Euler(74f, a * Mathf.Rad2Deg, 0f);
            }
        }

        static void BuildCloak(Transform chest, float hh)
        {
            var node = new GameObject("__shoal_cloak");
            node.transform.SetParent(chest, false);

            // 背面 210° 共 7 片布，中间有缝，像被风吹破的旧披风
            const int N = 7;
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)(N - 1);
                float a = Mathf.Lerp(-105f, 105f, t) * Mathf.Deg2Rad + Mathf.PI;
                float rr = hh * 0.125f;

                var q = Quad(node.transform, hh * 0.105f, hh * 0.38f, i % 3 == 1 ? _mDeep : _mCloth);
                Vector3 outward = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                q.transform.localPosition = outward * rr;
                q.transform.localRotation = Quaternion.LookRotation(-outward) * Quaternion.Euler(-10f, 0f, 0f);
            }

            // 领口一圈金环（用 8 个小方块拼成）
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                var bead = Ball(node.transform, hh * 0.012f, _mGold);
                bead.transform.localPosition = new Vector3(Mathf.Sin(a) * hh * 0.10f, hh * 0.055f, Mathf.Cos(a) * hh * 0.085f);
            }
        }

        static void BuildBelt(Transform hips, float hh)
        {
            var node = new GameObject("__shoal_belt");
            node.transform.SetParent(hips, false);
            node.transform.localPosition = new Vector3(0f, hh * 0.01f, 0f);

            var band = Disc(node.transform, hh * 0.245f, hh * 0.032f, 0f, _mCloth);
            band.name = "belt";
            // 腰前一块金扣 + 两片垂布
            var buckle = Ball(node.transform, hh * 0.020f, _mGold);
            buckle.transform.localPosition = new Vector3(0f, 0f, hh * 0.125f);

            for (int i = 0; i < 2; i++)
            {
                var strip = Quad(node.transform, hh * 0.045f, hh * 0.18f, _mDeep);
                strip.transform.localPosition = new Vector3((i == 0 ? -1f : 1f) * hh * 0.040f, -hh * 0.09f, hh * 0.115f);
                strip.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            }
        }

        static void BuildLegWraps(Animator anim, float hh)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var bone = anim.GetBoneTransform(s < 0
                    ? HumanBodyBones.LeftLowerLeg
                    : HumanBodyBones.RightLowerLeg);
                if (bone == null) continue;

                var node = new GameObject("__shoal_wrap");
                node.transform.SetParent(bone, false);
                node.transform.localPosition = new Vector3(0f, -hh * 0.10f, 0f);

                for (int i = 0; i < 3; i++)
                {
                    var band = Cyl(node.transform, hh * (0.062f - i * 0.004f), hh * 0.022f, i % 2 == 0 ? _mCloth : _mDeep);
                    band.transform.localPosition = new Vector3(0f, hh * 0.035f * i, 0f);
                }
            }
        }

        static void BuildHandLantern(Transform hand, float hh)
        {
            var node = new GameObject("__shoal_lantern");
            node.transform.SetParent(hand, false);
            node.transform.localPosition = new Vector3(0f, -hh * 0.05f, 0f);

            // 提梁
            var handle = Cyl(node.transform, hh * 0.008f, hh * 0.05f, _mGold);
            handle.transform.localPosition = new Vector3(0f, -hh * 0.03f, 0f);

            // 灯身（六棱柱）
            var body = Cyl(node.transform, hh * 0.046f, hh * 0.105f, _mDeep);
            body.name = "lantern_body";
            body.transform.localPosition = new Vector3(0f, -hh * 0.105f, 0f);
            body.transform.localRotation = Quaternion.Euler(0f, 30f, 0f);

            // 上下金箍
            var capT = Cyl(node.transform, hh * 0.050f, hh * 0.012f, _mGold);
            capT.transform.localPosition = new Vector3(0f, -hh * 0.055f, 0f);
            var capB = Cyl(node.transform, hh * 0.050f, hh * 0.012f, _mGold);
            capB.transform.localPosition = new Vector3(0f, -hh * 0.155f, 0f);

            // 灯芯：发光球，略微露出灯身
            var core = Ball(node.transform, hh * 0.052f, _mGlow);
            core.name = "lantern_core";
            core.transform.localPosition = new Vector3(0f, -hh * 0.105f, 0f);
            core.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 灯下垂的一缕光（很淡，靠 Bloom）
            var halo = Ball(node.transform, hh * 0.09f, _mGlow);
            halo.transform.localPosition = new Vector3(0f, -hh * 0.105f, 0f);
            halo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // =====================================================================
        //  怪物
        // =====================================================================
        enum Kind { Bubble, Eel, Lamp, Rock }

        public static void ReskinEnemy(Transform body)
        {
            Ready();

            // 1) 量尺寸 + 关掉原食物模型
            float size = 0.9f;
            bool has = false;
            Bounds bb = default;
            var rends = body.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null) continue;
                if (r is SpriteRenderer) continue;          // 软阴影 / 冲刺指示器
                if (KeepRenderer(r.transform.name)) continue;
                if (!has) { bb = r.bounds; has = true; }
                else bb.Encapsulate(r.bounds);
                r.enabled = false;
            }
            if (has)
            {
                Vector3 ls = body.lossyScale;
                float sx = Mathf.Max(0.0001f, Mathf.Abs(ls.x));
                float sy = Mathf.Max(0.0001f, Mathf.Abs(ls.y));
                float sz = Mathf.Max(0.0001f, Mathf.Abs(ls.z));
                size = Mathf.Max(bb.size.x / sx, bb.size.y / sy, bb.size.z / sz);
            }
            size = Mathf.Clamp(size, 0.35f, 2.6f);

            // 2) 定形态
            var kind = Classify(body);
            var node = new GameObject("__shoal_skin");
            node.transform.SetParent(body, false);

            int seed = body.name.GetHashCode();
            var rng = new System.Random(seed);
            float R = size * 0.5f;

            switch (kind)
            {
                case Kind.Bubble: BuildBubble(node.transform, R, rng); break;
                case Kind.Eel:    BuildEel(node.transform, R, rng); break;
                case Kind.Lamp:   BuildLamp(node.transform, R, rng); break;
                default:          BuildRock(node.transform, R, rng); break;
            }

            // 阴影贴地（原模型自带 HC_SoftShadow 精灵，保留不动）
        }

        static bool KeepRenderer(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            string k = n.ToLowerInvariant();
            return k.Contains("indicator") || k.Contains("shadow") || k.Contains("fx") ||
                   k.Contains("effect") || k.Contains("hit") || k.Contains("damage");
        }

        static Kind Classify(Transform body)
        {
            string n = body.name.ToLowerInvariant();
            var p = body.parent;
            int guard = 0;
            while (p != null && guard++ < 4)
            {
                n += " " + p.name.ToLowerInvariant();
                p = p.parent;
            }

            if (Contains(n, "lemon") || Contains(n, "chilli") || Contains(n, "chili") ||
                Contains(n, "pineapple") || Contains(n, "onion")) return Kind.Lamp;
            if (Contains(n, "carrot") || Contains(n, "pickle") || Contains(n, "chicken"))
                return Kind.Eel;
            if (Contains(n, "bean") || Contains(n, "pea") || Contains(n, "blueberry") ||
                Contains(n, "strawberry") || Contains(n, "tomato")) return Kind.Bubble;
            return Kind.Rock;
        }

        static bool Contains(string s, string k) { return s.IndexOf(k, System.StringComparison.Ordinal) >= 0; }

        // ---- 形态一：水母灵（伞盖 + 触须） ----
        static void BuildBubble(Transform parent, float R, System.Random rng)
        {
            var bell = Ball(parent, R * 1.90f, _mJade);
            bell.name = "bell";
            bell.transform.localPosition = new Vector3(0f, R * 1.16f, 0f);
            bell.transform.localScale = new Vector3(R * 1.90f, R * 1.48f, R * 1.90f);

            var dome = Ball(parent, R * 0.60f, _mJadeLit);
            dome.transform.localPosition = new Vector3(0f, R * 1.56f, 0f);

            // 伞盖下沿一圈小泡
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                var b = Ball(parent, R * 0.28f, _mDeep);
                b.transform.localPosition = new Vector3(Mathf.Sin(a) * R * 0.80f, R * 0.56f, Mathf.Cos(a) * R * 0.80f);
            }

            // 六条触须
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.3f;
                float len = R * (0.42f + (i % 3) * 0.10f);
                var t = Cyl(parent, R * 0.09f, len, _mDeep);
                t.transform.localPosition = new Vector3(Mathf.Sin(a) * R * 0.46f, R * 0.56f - len * 0.5f, Mathf.Cos(a) * R * 0.46f);
                t.transform.localRotation = Quaternion.Euler((i % 3) * 8f - 8f, 0f, -((i % 2) * 12f - 6f));
            }

            Eyes(parent, R, 0.28f, 1.06f, 0.84f);
        }

        // ---- 形态二：鳞鱼怪（横身，头朝前） ----
        static void BuildEel(Transform parent, float R, System.Random rng)
        {
            var body = Ball(parent, R * 1.84f, _mJade);
            body.name = "body";
            body.transform.localPosition = new Vector3(0f, R * 0.92f, 0f);
            body.transform.localScale = new Vector3(R * 1.12f, R * 1.04f, R * 1.84f);

            var head = Ball(parent, R * 0.84f, _mJade);
            head.transform.localPosition = new Vector3(0f, R * 0.94f, R * 0.78f);

            // 背鳍
            var fin = Quad(parent, R * 0.90f, R * 0.34f, _mDeep);
            fin.transform.localPosition = new Vector3(0f, R * 1.42f, -R * 0.05f);
            fin.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            // 尾鳍
            for (int s = -1; s <= 1; s += 2)
            {
                var tail = Quad(parent, R * 0.44f, R * 0.40f, _mDeep);
                tail.transform.localPosition = new Vector3(s * R * 0.22f, R * 0.92f, -R * 1.02f);
                tail.transform.localRotation = Quaternion.Euler(0f, s * 90f, s * 32f);
            }

            // 侧鳍
            for (int s = -1; s <= 1; s += 2)
            {
                var sf = Quad(parent, R * 0.34f, R * 0.24f, _mDeep);
                sf.transform.localPosition = new Vector3(s * R * 0.52f, R * 0.70f, R * 0.10f);
                sf.transform.localRotation = Quaternion.Euler(-16f, s * 90f, 0f);
            }

            // 头顶发光鞭
            var lure = Ball(parent, R * 0.20f, _mGlow);
            lure.transform.localPosition = new Vector3(0f, R * 1.42f, R * 0.55f);
            lure.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Eyes(parent, R, 0.30f, 1.05f, 0.98f);
        }

        // ---- 形态三：灯芯怪（灯笼成精） ----
        static void BuildLamp(Transform parent, float R, System.Random rng)
        {
            var shell = Cyl(parent, R * 0.92f, R * 1.18f, _mDeep);
            shell.name = "body";
            shell.transform.localPosition = new Vector3(0f, R * 0.98f, 0f);
            shell.transform.localRotation = Quaternion.Euler(0f, 30f, 0f);

            var top = Cyl(parent, R * 1.04f, R * 0.08f, _mGold);
            top.transform.localPosition = new Vector3(0f, R * 1.60f, 0f);
            var bot = Cyl(parent, R * 0.98f, R * 0.07f, _mGold);
            bot.transform.localPosition = new Vector3(0f, R * 0.36f, 0f);

            var core = Ball(parent, R * 0.68f, _mGlow);
            core.transform.localPosition = new Vector3(0f, R * 0.98f, 0f);
            core.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var handle = Cyl(parent, R * 0.20f, R * 0.20f, _mGold);
            handle.transform.localPosition = new Vector3(0f, R * 1.78f, 0f);

            // 四根灯骨
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f + 0.78f;
                var rib = Cyl(parent, R * 0.11f, R * 1.18f, _mGold);
                rib.transform.localPosition = new Vector3(Mathf.Sin(a) * R * 0.46f, R * 0.98f, Mathf.Cos(a) * R * 0.46f);
            }

            // 底部飘带
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f;
                var t = Quad(parent, R * 0.24f, R * 0.36f, _mDeep);
                t.transform.localPosition = new Vector3(Mathf.Sin(a) * R * 0.22f, R * 0.10f, Mathf.Cos(a) * R * 0.22f);
                t.transform.localRotation = Quaternion.Euler(70f, a * Mathf.Rad2Deg, 0f);
            }

            Eyes(parent, R, 0.26f, 0.82f, 0.44f);
        }

        // ---- 形态四：礁蟹（圆石壳 + 两只大钳） ----
        static void BuildRock(Transform parent, float R, System.Random rng)
        {
            var shell = Ball(parent, R * 1.60f, _mStone);
            shell.name = "shell";
            shell.transform.localPosition = new Vector3(0f, R * 0.66f, 0f);
            shell.transform.localScale = new Vector3(R * 1.60f, R * 1.12f, R * 1.40f);

            var moss = Ball(parent, R * 0.92f, _mMoss);
            moss.transform.localPosition = new Vector3(-R * 0.22f, R * 0.98f, -R * 0.12f);
            moss.transform.localScale = new Vector3(R * 0.92f, R * 0.52f, R * 0.76f);

            var boulder = Cube(parent, R * 0.36f, R * 0.22f, R * 0.30f, _mStone);
            boulder.transform.localPosition = new Vector3(R * 0.34f, R * 0.96f, R * 0.02f);
            boulder.transform.localRotation = Quaternion.Euler(12f, 34f, 0f);

            var chip = Cube(parent, R * 0.26f, R * 0.20f, R * 0.24f, _mStone);
            chip.transform.localPosition = new Vector3(-R * 0.60f, R * 0.86f, R * 0.18f);
            chip.transform.localRotation = Quaternion.Euler(0f, -28f, 0f);

            for (int s = -1; s <= 1; s += 2)
            {
                // 钳根
                var knuckle = Ball(parent, R * 0.48f, _mStone);
                knuckle.transform.localPosition = new Vector3(s * R * 0.74f, R * 0.62f, R * 0.18f);

                // 钳臂
                var arm = Cyl(parent, R * 0.38f, R * 0.44f, _mMoss);
                arm.transform.localPosition = new Vector3(s * R * 0.84f, R * 0.62f, R * 0.54f);
                arm.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                // 钳口上下两片
                for (int k = -1; k <= 1; k += 2)
                {
                    var claw = Cube(parent, R * 0.15f, R * 0.11f, R * 0.36f, _mStone);
                    claw.transform.localPosition = new Vector3(s * R * 0.84f, R * (0.62f + k * 0.16f), R * 0.84f);
                    claw.transform.localRotation = Quaternion.Euler(k * 20f, 0f, 0f);
                }

                // 小腿
                for (int k = -1; k <= 1; k += 2)
                {
                    var leg = Cyl(parent, R * 0.17f, R * 0.38f, _mDeep);
                    leg.transform.localPosition = new Vector3(s * R * 0.46f, R * 0.22f, k * R * 0.32f);
                    leg.transform.localRotation = Quaternion.Euler(0f, 0f, -s * 24f);
                }
            }

            Eyes(parent, R, 0.24f, 0.74f, 0.56f);
        }

        static void Eyes(Transform parent, float R, float spread, float y, float z)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var eye = Ball(parent, R * 0.20f, _mGlow);
                eye.name = "eye";
                eye.transform.localPosition = new Vector3(s * R * spread, R * y, R * z);
                eye.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // =====================================================================
        //  基础几何
        // =====================================================================
        static GameObject Ball(Transform p, float d, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.transform.SetParent(p, false);
            g.transform.localScale = Vector3.one * d;
            Strip(g);
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        static GameObject Cyl(Transform p, float d, float h, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.transform.SetParent(p, false);
            g.transform.localScale = new Vector3(d, h * 0.5f, d);
            Strip(g);
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        static GameObject Cube(Transform p, float sx, float sy, float sz, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.transform.SetParent(p, false);
            g.transform.localScale = new Vector3(sx, sy, sz);
            Strip(g);
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        static GameObject Disc(Transform p, float d, float h, float y, Material m)
        {
            var g = Cyl(p, d, h, m);
            g.transform.localPosition = new Vector3(0f, y, 0f);
            return g;
        }

        static GameObject Quad(Transform p, float w, float h, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
            g.transform.SetParent(p, false);
            g.transform.localScale = new Vector3(w, h, 1f);
            Strip(g);
            var mr = g.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        static void Strip(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);
        }

        static Material Lit(Color c, float smoothness)
        {
            var m = new Material(FindShader());
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        static Shader FindShader()
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) sh = Shader.Find("Standard");
            return sh;
        }

        static Material Emissive(Color c, float power)
        {
            var m = new Material(FindShader());
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.5f);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(c.r * power, c.g * power, c.b * power, 1f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return m;
        }
    }
}
