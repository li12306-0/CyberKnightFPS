using System.Collections.Generic;
using UnityEngine;

namespace CyberKnight
{
    public enum EnemyVisualTheme
    {
        DroneMagenta,
        TurretOrange,
        BladerCrimson,
        BossShielded,
        BossEnraged
    }

    /// <summary>
    /// 现代硬核工业赛博 PBR 材质与视觉体系库：
    /// - 严格遵循「冷暗低饱和场景 vs 高饱和暖色边缘发光敌人」前景/背景强分离原则；
    /// - 内置 64×64 程序化工业棚顶灯反射 Cubemap（零帧率损耗，让所有枪械与金属甲自带真实高光反射）；
    /// - 贴图内烘焙接缝 AO 暗影与细腻拉丝倒角，即使在「极速/流畅」档无后处理也拥有电影级立体质感；
    /// - 敌方兵种统一搭载 CyberEnemyArmor 自定义 Fresnel 轮廓高亮着色器，0.1 秒视觉锁定。
    /// </summary>
    public static class CyberMaterials
    {
        public static readonly Color PaletteFloorDark = new Color(0.10f, 0.13f, 0.18f);
        public static readonly Color PaletteWallSteel = new Color(0.15f, 0.19f, 0.26f);
        public static readonly Color PaletteCeramicWhite = new Color(0.76f, 0.81f, 0.88f);
        public static readonly Color PaletteGunMetal = new Color(0.13f, 0.16f, 0.22f);
        public static readonly Color PaletteCyan = new Color(0.08f, 0.90f, 1.00f);
        public static readonly Color PaletteMagenta = new Color(1.00f, 0.12f, 0.48f);
        public static readonly Color PaletteCrimson = new Color(1.00f, 0.14f, 0.18f);
        public static readonly Color PaletteOrange = new Color(1.00f, 0.44f, 0.08f);
        public static readonly Color PaletteGold = new Color(1.00f, 0.80f, 0.18f);
        public static readonly Color PaletteViolet = new Color(0.64f, 0.34f, 1.00f);
        public static readonly Color PaletteFog = new Color(0.042f, 0.058f, 0.092f);

        private static Shader _standardShader;
        private static Shader _enemyArmorShader;
        private static Shader _volumetricBeamShader;
        private static Shader _holoLensShader;
        private static Shader _energyAddShader;
        private static Texture2D _brushedNormalTex;
        private static Cubemap _studioCubemap;

        private static Material _floorMat;
        private static Material _wallMat;
        private static Material _ceilingMat;
        private static Material _pillarMat;
        private static Material _deckLightMat;
        private static Material _hazardStripeMat;
        private static Material _gunBodyMat;
        private static Material _gunAccentMat;
        private static Material _gunGripMat;
        private static Material _gunCopperMat;
        private static Material _holoLensMat;
        private static Material _neonCyan;
        private static Material _neonMagenta;
        private static Material _neonCrimson;
        private static Material _neonOrange;
        private static Material _neonGold;
        private static Material _neonViolet;
        private static Material _neonWhite;
        private static Material _envCyan;
        private static Material _envMagenta;
        private static Material _envGold;
        private static Material _envViolet;
        private static Material _envWhite;
        private static Material _hitFlashMat;
        private static Material _plasmaCoreMat;
        private static readonly Dictionary<string, Material> _enemyMatCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Material> _beamMatCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Material> _energyMatCache = new Dictionary<string, Material>();
        private static Texture2D _weatheredGunAlbedo;
        private static Texture2D _weatheredGunNormal;
        private static Texture2D _weatheredTitanAlbedo;

        private static Shader HoloLensShader
        {
            get
            {
                if (_holoLensShader == null)
                {
                    _holoLensShader = Resources.Load<Shader>("Shaders/CyberHoloLens");
                    if (_holoLensShader == null) _holoLensShader = Shader.Find("CyberKnight/HoloLens");
                }
                return _holoLensShader;
            }
        }

        private static Shader EnergyAddShader
        {
            get
            {
                if (_energyAddShader == null)
                {
                    _energyAddShader = Resources.Load<Shader>("Shaders/CyberEnergyAdd");
                    if (_energyAddShader == null) _energyAddShader = Shader.Find("CyberKnight/EnergyAdd");
                }
                return _energyAddShader;
            }
        }

        private static Shader StandardShader =>
            _standardShader != null ? _standardShader : (_standardShader = Shader.Find("Standard"));

        private static Shader EnemyArmorShader
        {
            get
            {
                if (_enemyArmorShader == null)
                {
                    _enemyArmorShader = Resources.Load<Shader>("Shaders/CyberEnemyArmor");
                    if (_enemyArmorShader == null) _enemyArmorShader = Shader.Find("CyberKnight/EnemyArmor");
                    if (_enemyArmorShader == null) _enemyArmorShader = StandardShader;
                }
                return _enemyArmorShader;
            }
        }

        private static Shader VolumetricBeamShader
        {
            get
            {
                if (_volumetricBeamShader == null)
                {
                    _volumetricBeamShader = Resources.Load<Shader>("Shaders/CyberVolumetricBeam");
                    if (_volumetricBeamShader == null) _volumetricBeamShader = Shader.Find("CyberKnight/VolumetricBeam");
                }
                return _volumetricBeamShader;
            }
        }

        public static Cubemap StudioCubemap =>
            _studioCubemap != null ? _studioCubemap : (_studioCubemap = GenerateStudioReflectionCubemap(64));

        private static Texture2D BrushedMetalNormal =>
            _brushedNormalTex != null ? _brushedNormalTex : (_brushedNormalTex = GenerateBrushedMetalNormal(256));

        public static Material FloorMat => _floorMat != null ? _floorMat : (_floorMat = BuildFloorMaterial());
        public static Material WallMat => _wallMat != null ? _wallMat : (_wallMat = BuildWallMaterial());
        public static Material CeilingMat => _ceilingMat != null ? _ceilingMat : (_ceilingMat = CreateMatte(new Color(0.055f, 0.070f, 0.105f), 0.22f, 0.34f));
        public static Material PillarMat => _pillarMat != null ? _pillarMat : (_pillarMat = BuildPillarMaterial());
        public static Material DeckLightMat => _deckLightMat != null ? _deckLightMat : (_deckLightMat = BuildDeckLightMaterial());
        public static Material HazardStripeMat => _hazardStripeMat != null ? _hazardStripeMat : (_hazardStripeMat = BuildHazardStripeMaterial());
        public static Material GunBodyMat => _gunBodyMat != null ? _gunBodyMat : (_gunBodyMat = BuildWeatheredGunMaterial(isTitanium: false));
        public static Material GunAccentMat => _gunAccentMat != null ? _gunAccentMat : (_gunAccentMat = BuildWeatheredGunMaterial(isTitanium: true));
        public static Material GunGripMat => _gunGripMat != null ? _gunGripMat : (_gunGripMat = BuildCarbonKnurledGripMaterial());
        public static Material GunCopperMat => _gunCopperMat != null ? _gunCopperMat : (_gunCopperMat = BuildMetalArmorMat(new Color(0.66f, 0.46f, 0.25f), 0.86f, 0.72f, 0.14f));
        public static Material HoloLensMat => _holoLensMat != null ? _holoLensMat : (_holoLensMat = BuildHoloLensMaterial());

        public static Material GetEnergyBeamMat(Color hdrColor, float coreBoost = 1.35f)
        {
            string key = $"{hdrColor.r:F2}_{hdrColor.g:F2}_{hdrColor.b:F2}_{hdrColor.a:F2}_{coreBoost:F2}";
            if (_energyMatCache.TryGetValue(key, out var cached) && cached != null) return cached;

            Shader sh = EnergyAddShader;
            Material mat;
            if (sh != null)
            {
                mat = new Material(sh);
                mat.SetColor("_TintColor", hdrColor);
                mat.SetFloat("_CoreBoost", coreBoost);
            }
            else
            {
                mat = CreateEmissive(hdrColor, hdrColor, 2.2f);
            }
            _energyMatCache[key] = mat;
            return mat;
        }

        private static Material BuildHoloLensMaterial()
        {
            Shader sh = HoloLensShader;
            if (sh == null) return CreateEmissive(PaletteCyan, PaletteCyan, 1.5f);
            var mat = new Material(sh);
            mat.SetColor("_GlassColor", new Color(0.05f, 0.28f, 0.40f, 0.18f));
            mat.SetColor("_ReticleColor", new Color(0.25f, 2.4f, 2.8f, 1.0f));
            return mat;
        }

        // 战斗前景高辨识度自发光（敌方核心/武器/弹幕）
        public static Material NeonCyan => _neonCyan != null ? _neonCyan : (_neonCyan = CreateEmissive(PaletteCyan, PaletteCyan, 2.3f));
        public static Material NeonMagenta => _neonMagenta != null ? _neonMagenta : (_neonMagenta = CreateEmissive(PaletteMagenta, PaletteMagenta, 2.8f));
        public static Material NeonCrimson => _neonCrimson != null ? _neonCrimson : (_neonCrimson = CreateEmissive(PaletteCrimson, PaletteCrimson, 3.0f));
        public static Material NeonOrange => _neonOrange != null ? _neonOrange : (_neonOrange = CreateEmissive(PaletteOrange, PaletteOrange, 2.8f));
        public static Material NeonGold => _neonGold != null ? _neonGold : (_neonGold = CreateEmissive(PaletteGold, PaletteGold, 2.4f));
        public static Material NeonViolet => _neonViolet != null ? _neonViolet : (_neonViolet = CreateEmissive(PaletteViolet, PaletteViolet, 2.3f));
        public static Material NeonWhite => _neonWhite != null ? _neonWhite : (_neonWhite = CreateEmissive(new Color(0.90f, 0.96f, 1f), new Color(0.84f, 0.94f, 1f), 1.6f));
        public static Material PlasmaCoreMat => _plasmaCoreMat != null ? _plasmaCoreMat : (_plasmaCoreMat = CreateEmissive(Color.white, new Color(1f, 0.97f, 0.90f), 3.4f));

        // 场景建筑低干扰克制导引光带（勾勒空间轮廓，绝不刺眼、绝不抢敌人视觉焦点）
        public static Material EnvCyan => _envCyan != null ? _envCyan : (_envCyan = CreateEmissive(new Color(0.08f, 0.62f, 0.78f), PaletteCyan, 0.85f));
        public static Material EnvMagenta => _envMagenta != null ? _envMagenta : (_envMagenta = CreateEmissive(new Color(0.76f, 0.14f, 0.42f), PaletteMagenta, 0.88f));
        public static Material EnvGold => _envGold != null ? _envGold : (_envGold = CreateEmissive(new Color(0.82f, 0.64f, 0.18f), PaletteGold, 0.85f));
        public static Material EnvViolet => _envViolet != null ? _envViolet : (_envViolet = CreateEmissive(new Color(0.46f, 0.26f, 0.78f), PaletteViolet, 0.82f));
        public static Material EnvWhite => _envWhite != null ? _envWhite : (_envWhite = CreateEmissive(new Color(0.72f, 0.84f, 0.96f), new Color(0.62f, 0.80f, 0.96f), 0.78f));
        public static Material HitFlashMat => _hitFlashMat != null ? _hitFlashMat : (_hitFlashMat = CreateEmissive(Color.white, Color.white, 3.0f));

        public static Material CreateMatte(Color color, float metallic = 0.20f, float smoothness = 0.45f)
        {
            var mat = new Material(StandardShader);
            mat.color = color;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);
            mat.enableInstancing = true;
            return mat;
        }

        public static Material CreateEmissive(Color baseColor, Color emissionColor, float intensity = 2.2f)
        {
            var mat = new Material(StandardShader);
            mat.color = baseColor;
            mat.SetFloat("_Metallic", 0.06f);
            mat.SetFloat("_Glossiness", 0.80f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor * intensity);
            mat.enableInstancing = true;
            return mat;
        }

        public static Material GetVolumetricBeamMat(Color color, float edgeFade = 1.85f, float topFade = 0.18f, float bottomFade = 0.48f, bool hideCaps = false)
        {
            string key = $"{color.r:F2}_{color.g:F2}_{color.b:F2}_{color.a:F2}_{edgeFade:F2}_{topFade:F2}_{bottomFade:F2}_{hideCaps}";
            if (_beamMatCache.TryGetValue(key, out var cached) && cached != null) return cached;

            Shader sh = VolumetricBeamShader;
            Material mat;
            if (sh != null)
            {
                mat = new Material(sh);
                mat.SetColor("_Color", color);
                mat.SetFloat("_EdgeFade", edgeFade);
                mat.SetFloat("_TopFade", topFade);
                mat.SetFloat("_BottomFade", bottomFade);
                mat.SetFloat("_HideCaps", hideCaps ? 1f : 0f);
            }
            else
            {
                mat = CreateEmissive(color, color, 0.6f);
            }
            _beamMatCache[key] = mat;
            return mat;
        }

        public static Material GetEnemyArmorMat(string key, Color baseColor, Color rimColor, float metallic, float smoothness, float rimPower, float rimIntensity, Color emission = default)
        {
            if (_enemyMatCache.TryGetValue(key, out var cached) && cached != null) return cached;

            var mat = new Material(EnemyArmorShader);
            mat.SetColor("_Color", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetColor("_RimColor", rimColor);
            mat.SetFloat("_RimPower", rimPower);
            mat.SetFloat("_RimIntensity", rimIntensity);
            mat.SetColor("_EmissionColor", emission);
            mat.enableInstancing = true;
            _enemyMatCache[key] = mat;
            return mat;
        }

        /// <summary>
        /// 为敌方兵种（无人机 / 炮台 / 双刃兵 / Boss）统一赋予高对比曜石暗甲 + 炽热敌方 Fresnel 轮廓光，
        /// 彻底告别“敌人跟柱子白墙同色看不见”，在冷暗工业赛博大厅中 0.1 秒瞬间锁定！
        /// </summary>
        public static void ApplyEnemyMaterials(GameObject root, EnemyVisualTheme theme)
        {
            if (root == null) return;

            Color primaryArmor;
            Color secondaryArmor;
            Color rimColor;
            Material coreEmissive;
            float rimPower = 3.85f;
            float rimInt = 0.95f;

            switch (theme)
            {
                case EnemyVisualTheme.DroneMagenta:
                    primaryArmor = new Color(0.15f, 0.14f, 0.19f);
                    secondaryArmor = new Color(0.30f, 0.12f, 0.22f);
                    rimColor = new Color(1.0f, 0.22f, 0.58f);
                    coreEmissive = NeonMagenta;
                    rimPower = 3.65f;
                    rimInt = 1.05f;
                    break;

                case EnemyVisualTheme.TurretOrange:
                    primaryArmor = new Color(0.18f, 0.17f, 0.19f);
                    secondaryArmor = new Color(0.36f, 0.18f, 0.10f);
                    rimColor = new Color(1.0f, 0.52f, 0.16f);
                    coreEmissive = NeonOrange;
                    rimPower = 3.80f;
                    rimInt = 0.92f;
                    break;

                case EnemyVisualTheme.BladerCrimson:
                    primaryArmor = new Color(0.16f, 0.15f, 0.18f);
                    secondaryArmor = new Color(0.34f, 0.12f, 0.14f);
                    rimColor = new Color(1.0f, 0.22f, 0.26f);
                    coreEmissive = NeonCrimson;
                    rimPower = 3.90f;
                    rimInt = 0.96f;
                    break;

                case EnemyVisualTheme.BossShielded:
                    primaryArmor = new Color(0.16f, 0.18f, 0.23f);
                    secondaryArmor = new Color(0.28f, 0.24f, 0.16f);
                    rimColor = new Color(0.24f, 0.88f, 1.0f);
                    coreEmissive = NeonCyan;
                    rimPower = 3.70f;
                    rimInt = 1.02f;
                    break;

                default: // BossEnraged
                    primaryArmor = new Color(0.18f, 0.12f, 0.14f);
                    secondaryArmor = new Color(0.38f, 0.12f, 0.14f);
                    rimColor = new Color(1.0f, 0.20f, 0.26f);
                    coreEmissive = NeonCrimson;
                    rimPower = 3.55f;
                    rimInt = 1.12f;
                    break;
            }

            EnsureWeatheredGunTextures();
            Material bodyMat = GetEnemyArmorMat($"EBody_{theme}", primaryArmor, rimColor, 0.58f, 0.64f, rimPower, rimInt);
            bodyMat.SetTexture("_MainTex", _weatheredTitanAlbedo);
            bodyMat.SetTexture("_BumpMap", _weatheredGunNormal);
            bodyMat.SetFloat("_BumpScale", 0.35f);

            Material plateMat = GetEnemyArmorMat($"EPlate_{theme}", secondaryArmor, rimColor, 0.46f, 0.58f, rimPower * 0.95f, rimInt * 1.15f);
            plateMat.SetTexture("_MainTex", _weatheredTitanAlbedo);
            plateMat.SetTexture("_BumpMap", _weatheredGunNormal);
            plateMat.SetFloat("_BumpScale", 0.35f);

            Material gripMat = GetEnemyArmorMat($"EGrip_{theme}", new Color(0.18f, 0.18f, 0.22f), rimColor, 0.25f, 0.35f, rimPower + 0.3f, rimInt * 0.7f);

            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                string objName = renderer.gameObject.name.ToLowerInvariant();
                // 跳过半透明能量盾、发光核心与能量刃等特殊 FX 材质，杜绝被不透明护甲材质覆盖成黑球或白板！
                if (objName.Contains("shieldpanel") || objName.Contains("energyshield") ||
                    objName.Contains("backcoreglow") || objName.Contains("halberdcrimsonedge") ||
                    objName.Contains("reactorcoreglow"))
                {
                    continue;
                }

                var mats = renderer.sharedMaterials;
                var replaced = new Material[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    Material orig = mats[i];
                    if (orig != null && orig.shader != null && orig.shader.name.Contains("EnergyAdd"))
                    {
                        replaced[i] = orig;
                        continue;
                    }
                    string n = orig != null ? orig.name.ToLowerInvariant() : "";

                    // 如果导入模型自带真实的 2K/4K 贴图（如 Adam / Guard / TransformingRobot），完整保留其原版漫反射与法线细节并叠加敌方轮廓光！
                    Texture origMain = (orig != null && orig.HasProperty("_MainTex")) ? orig.GetTexture("_MainTex") : null;
                    Texture origBump = (orig != null && orig.HasProperty("_BumpMap")) ? orig.GetTexture("_BumpMap") : null;
                    if (origMain != null && !n.Contains("glow") && !n.Contains("neon"))
                    {
                        string texKey = $"ETex_{theme}_{orig.GetInstanceID()}";
                        Color texTint = theme == EnemyVisualTheme.BossShielded
                            ? new Color(0.92f, 0.96f, 1.00f)
                            : new Color(0.98f, 0.93f, 0.94f);
                        Material texEnemyMat = GetEnemyArmorMat(texKey, texTint, rimColor, 0.46f, 0.56f, rimPower + 0.15f, rimInt * 0.85f);
                        texEnemyMat.SetTexture("_MainTex", origMain);
                        if (origBump != null)
                        {
                            texEnemyMat.SetTexture("_BumpMap", origBump);
                            texEnemyMat.SetFloat("_BumpScale", 1.0f);
                        }
                        replaced[i] = texEnemyMat;
                        continue;
                    }

                    if (n.Contains("magenta") || n.Contains("crimson") || n.Contains("red"))
                        replaced[i] = theme == EnemyVisualTheme.BossShielded ? NeonCyan : (theme == EnemyVisualTheme.DroneMagenta ? NeonMagenta : NeonCrimson);
                    else if (n.Contains("orange"))
                        replaced[i] = NeonOrange;
                    else if (n.Contains("gold"))
                        replaced[i] = NeonGold;
                    else if (n.Contains("cyan") || n.Contains("violet") || n.Contains("glow") || n.Contains("eye") || n.Contains("core") || n.Contains("blade"))
                        replaced[i] = coreEmissive;
                    else if (n.Contains("white") || n.Contains("ceramic") || n.Contains("shell") || n.Contains("accent"))
                        replaced[i] = plateMat;
                    else if (n.Contains("grip") || n.Contains("rubber"))
                        replaced[i] = gripMat;
                    else
                        replaced[i] = bodyMat;
                }
                renderer.sharedMaterials = replaced;
            }
        }

        public static void SetNormalMapsEnabled(bool enabled)
        {
            Material[] mats = { _floorMat, _wallMat, _pillarMat, _deckLightMat, _gunBodyMat, _gunAccentMat, _gunGripMat, _gunCopperMat };
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                if (enabled) mats[i].EnableKeyword("_NORMALMAP");
                else mats[i].DisableKeyword("_NORMALMAP");
            }

            foreach (var kv in _harmonizedEnvCache)
            {
                if (kv.Value == null) continue;
                if (enabled && kv.Value.HasProperty("_BumpMap") && kv.Value.GetTexture("_BumpMap") != null)
                    kv.Value.EnableKeyword("_NORMALMAP");
                else
                    kv.Value.DisableKeyword("_NORMALMAP");
            }
        }

        private static readonly Dictionary<Material, Material> _harmonizedEnvCache = new Dictionary<Material, Material>();

        /// <summary>
        /// 跨资源包 PBR 材质色温协调器：
        /// 完整保留免费包原始高清漫反射/法线/金属度/AO/自发光贴图，仅统一压低刺眼高亮并对齐至冷工业军工色温，
        /// 彻底消除不同作者资源包混搭时的“贴图割裂感”，同时全材质自动开启 GPU Instancing！
        /// </summary>
        public static void HarmonizeEnvironmentHierarchy(GameObject root, Color tint, bool disableShadows = false)
        {
            if (root == null) return;

            foreach (var rend in root.GetComponentsInChildren<Renderer>(true))
            {
                if (disableShadows)
                {
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }

                var mats = rend.sharedMaterials;
                var outMats = new Material[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    Material src = mats[i];
                    if (src == null)
                    {
                        outMats[i] = WallMat;
                        continue;
                    }

                    if (_harmonizedEnvCache.TryGetValue(src, out var cached) && cached != null)
                    {
                        outMats[i] = cached;
                        continue;
                    }

                    Material clone = new Material(src);
                    if (clone.shader == null || clone.shader.name.Contains("Universal") || clone.shader.name.Contains("HDRP") || clone.shader.name.Contains("Hidden/InternalError"))
                    {
                        clone.shader = StandardShader;
                    }

                    if (clone.HasProperty("_Color"))
                    {
                        Color orig = clone.color;
                        Color tinted = new Color(orig.r * tint.r, orig.g * tint.g, orig.b * tint.b, orig.a);
                        // 适度收敛建筑管道与墙面的过饱和杂色，呈现高端低饱和军工航天钢质感
                        float lum = tinted.r * 0.299f + tinted.g * 0.587f + tinted.b * 0.114f;
                        clone.color = new Color(
                            Mathf.Lerp(lum, tinted.r, 0.78f),
                            Mathf.Lerp(lum, tinted.g, 0.78f),
                            Mathf.Lerp(lum, tinted.b, 0.78f),
                            tinted.a);
                    }
                    bool isGlass = clone.name.ToLowerInvariant().Contains("glass") || clone.renderQueue >= 3000;
                    if (!isGlass)
                    {
                        if (clone.HasProperty("_Glossiness"))
                            clone.SetFloat("_Glossiness", Mathf.Clamp(clone.GetFloat("_Glossiness") * 0.75f, 0.18f, 0.42f));
                        if (clone.HasProperty("_GlossMapScale"))
                            clone.SetFloat("_GlossMapScale", Mathf.Clamp(clone.GetFloat("_GlossMapScale") * 0.72f, 0.18f, 0.44f));
                    }
                    clone.enableInstancing = true;

                    _harmonizedEnvCache[src] = clone;
                    outMats[i] = clone;
                }
                rend.sharedMaterials = outMats;
            }
        }

        private static Material BuildMetalArmorMat(Color color, float metallic, float smoothness, float bumpScale)
        {
            var mat = CreateMatte(color, metallic, smoothness);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_BumpMap", BrushedMetalNormal);
            mat.SetFloat("_BumpScale", bumpScale);
            mat.SetTextureScale("_BumpMap", new Vector2(4f, 4f));
            return mat;
        }

        public static void ApplyCyberMaterialsToHierarchy(GameObject root)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = renderer.sharedMaterials;
                var replaced = new Material[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if (n.Contains("hololens") || n.Contains("glass")) replaced[i] = HoloLensMat;
                    else if (n.Contains("cyan")) replaced[i] = NeonCyan;
                    else if (n.Contains("magenta")) replaced[i] = NeonMagenta;
                    else if (n.Contains("orange")) replaced[i] = NeonOrange;
                    else if (n.Contains("gold")) replaced[i] = NeonGold;
                    else if (n.Contains("violet")) replaced[i] = NeonViolet;
                    else if (n.Contains("copper") || n.Contains("brass")) replaced[i] = GunCopperMat;
                    else if (n.Contains("white") || n.Contains("ceramic") || n.Contains("shell") || n.Contains("accent")) replaced[i] = GunAccentMat;
                    else if (n.Contains("grip") || n.Contains("rubber")) replaced[i] = GunGripMat;
                    else replaced[i] = GunBodyMat;
                }
                renderer.sharedMaterials = replaced;
            }
        }

        private static Material BuildFloorMaterial()
        {
            // 深石墨冷钢防滑装甲地板（内置接缝 AO 暗影，反射棚顶流光，突出前景敌人与弹幕）
            BuildSciFiTextures(512,
                baseCol: new Color(0.085f, 0.108f, 0.152f),
                panelCol: new Color(0.118f, 0.148f, 0.205f),
                seamCol: new Color(0.032f, 0.042f, 0.062f),
                accentCol: new Color(0.09f, 0.36f, 0.48f),
                isWall: false,
                out Texture2D albedo, out Texture2D normal);

            var mat = CreateMatte(Color.white, 0.26f, 0.50f);
            mat.mainTexture = albedo;
            mat.mainTextureScale = new Vector2(18f, 18f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", 0.24f);
            mat.SetTextureScale("_BumpMap", new Vector2(18f, 18f));
            return mat;
        }

        private static Material BuildWallMaterial()
        {
            // 沉稳工业冷灰装甲墙板（告别泛白墙面）
            BuildSciFiTextures(512,
                baseCol: new Color(0.115f, 0.145f, 0.200f),
                panelCol: new Color(0.155f, 0.192f, 0.262f),
                seamCol: new Color(0.045f, 0.058f, 0.085f),
                accentCol: new Color(0.09f, 0.36f, 0.48f),
                isWall: true,
                out Texture2D albedo, out Texture2D normal);

            var mat = CreateMatte(Color.white, 0.24f, 0.44f);
            mat.mainTexture = albedo;
            mat.mainTextureScale = new Vector2(12f, 3f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", 0.28f);
            mat.SetTextureScale("_BumpMap", new Vector2(12f, 3f));
            return mat;
        }

        private static Material BuildPillarMaterial()
        {
            // 哑光深银钛灰承重结构板（彻底干掉惨白刺眼的 0.94 纯白块！既有明暗层次又绝不刺眼）
            BuildSciFiTextures(512,
                baseCol: new Color(0.24f, 0.29f, 0.37f),
                panelCol: new Color(0.32f, 0.38f, 0.47f),
                seamCol: new Color(0.095f, 0.12f, 0.165f),
                accentCol: new Color(0.12f, 0.48f, 0.62f),
                isWall: true,
                out Texture2D albedo, out Texture2D normal);

            var mat = CreateMatte(Color.white, 0.30f, 0.52f);
            mat.mainTexture = albedo;
            mat.mainTextureScale = new Vector2(1f, 2f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", 0.32f);
            mat.SetTextureScale("_BumpMap", new Vector2(1f, 2f));
            return mat;
        }

        private static Material BuildDeckLightMaterial()
        {
            // 工业钛钢高架走道甲板（沉稳中灰，带精致导流线条）
            BuildSciFiTextures(512,
                baseCol: new Color(0.19f, 0.23f, 0.30f),
                panelCol: new Color(0.25f, 0.30f, 0.38f),
                seamCol: new Color(0.075f, 0.095f, 0.135f),
                accentCol: new Color(0.56f, 0.44f, 0.16f),
                isWall: false,
                out Texture2D albedo, out Texture2D normal);

            var mat = CreateMatte(Color.white, 0.26f, 0.46f);
            mat.mainTexture = albedo;
            mat.mainTextureScale = new Vector2(4f, 10f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", 0.26f);
            mat.SetTextureScale("_BumpMap", new Vector2(4f, 10f));
            return mat;
        }

        private static Material BuildHazardStripeMaterial()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 8;

            // 克制的烤漆工业警示琥珀黄（告别刺眼荧光黄页游感）
            Color amber = new Color(0.68f, 0.48f, 0.10f);
            Color dark = new Color(0.075f, 0.090f, 0.120f);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float topBottomAo = Mathf.Clamp01(Mathf.Min(y, size - 1 - y) / 22f) * 0.22f + 0.78f;
                for (int x = 0; x < size; x++)
                {
                    bool stripe = ((x + y) / 48) % 2 == 0;
                    Color c = stripe ? amber : dark;
                    pixels[y * size + x] = new Color(c.r * topBottomAo, c.g * topBottomAo, c.b * topBottomAo, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, true);

            var mat = CreateMatte(Color.white, 0.20f, 0.42f);
            mat.mainTexture = tex;
            mat.mainTextureScale = new Vector2(6f, 1f);
            return mat;
        }

        /// <summary>
        /// 生成带「内置烘焙接缝 AO + 工业倒角 + 柔和拉丝过渡」的程序化高质量科幻 PBR 贴图。
        /// 即使不开启实时 SSAO，接缝与边角依然具备真实的深度阴影与金属厚重感！
        /// </summary>
        private static void BuildSciFiTextures(
            int size, Color baseCol, Color panelCol, Color seamCol, Color accentCol, bool isWall,
            out Texture2D albedoTex, out Texture2D normalTex)
        {
            float[] height = new float[size * size];
            Color[] albedoPixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int idx = y * size + x;
                    Color c = panelCol;
                    float h = 0.78f;

                    // 极其柔和的面板光照渐变（彻底杜绝高频像素闪点）
                    float softGrad = ((float)y / size - 0.5f) * 0.025f;

                    int distEdge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                    bool outerBorder = distEdge < 8;
                    bool innerBevel = !outerBorder && distEdge < 20;

                    // 贴图级烘焙假 AO：离缝隙越近自动柔和压暗，瞬间告别平涂塑料块！
                    float bakedAo = 1f;
                    if (!outerBorder && distEdge < 42)
                    {
                        float t = (distEdge - 8f) / 34f;
                        bakedAo = Mathf.Lerp(0.68f, 1.0f, t * t);
                    }

                    if (outerBorder)
                    {
                        c = seamCol;
                        h = 0.20f;
                    }
                    else if (innerBevel)
                    {
                        c = baseCol;
                        h = 0.54f;
                    }
                    else if (!isWall)
                    {
                        int dMidX = Mathf.Abs(x - size / 2);
                        int dMidY = Mathf.Abs(y - size / 2);
                        int dMid = Mathf.Min(dMidX, dMidY);
                        if (dMid < 4)
                        {
                            c = seamCol;
                            h = 0.24f;
                        }
                        else
                        {
                            if (dMid < 22)
                            {
                                float t = (dMid - 4f) / 18f;
                                bakedAo *= Mathf.Lerp(0.76f, 1.0f, t);
                            }

                            // 面板四角内嵌固定铆钉
                            bool rivet = (Mathf.Abs(x - 32) <= 4 && Mathf.Abs(y - 32) <= 4)
                                      || (Mathf.Abs(x - (size - 32)) <= 4 && Mathf.Abs(y - 32) <= 4)
                                      || (Mathf.Abs(x - 32) <= 4 && Mathf.Abs(y - (size - 32)) <= 4)
                                      || (Mathf.Abs(x - (size - 32)) <= 4 && Mathf.Abs(y - (size - 32)) <= 4);
                            if (rivet)
                            {
                                c = seamCol;
                                h = 0.36f;
                            }
                            else
                            {
                                bool cornerMark = (x > 26 && x < 42 && y > 44 && y < 52)
                                               || (x > size - 42 && x < size - 26 && y > size - 52 && y < size - 44);
                                if (cornerMark)
                                {
                                    c = accentCol;
                                    h = 0.68f;
                                }
                            }
                        }
                    }
                    else
                    {
                        int dH = Mathf.Min(Mathf.Abs(y - size / 2), Mathf.Min(Mathf.Abs(y - size / 4), Mathf.Abs(y - 3 * size / 4)));
                        if (dH < 5)
                        {
                            c = seamCol;
                            h = 0.22f;
                        }
                        else
                        {
                            if (dH < 24)
                            {
                                float t = (dH - 5f) / 19f;
                                bakedAo *= Mathf.Lerp(0.74f, 1.0f, t);
                            }

                            if (y > size / 2 - 24 && y < size / 2 - 14 && x > 42 && x < size - 42)
                            {
                                c = accentCol;
                                h = 0.56f;
                            }
                            else if (y % 64 < 10)
                            {
                                c = Color.Lerp(panelCol, baseCol, 0.34f);
                                h = 0.64f;
                            }
                        }
                    }

                    height[idx] = h;
                    albedoPixels[idx] = new Color(
                        Mathf.Clamp01((c.r + softGrad) * bakedAo),
                        Mathf.Clamp01((c.g + softGrad) * bakedAo),
                        Mathf.Clamp01((c.b + softGrad) * bakedAo),
                        1f);
                }
            }

            albedoTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            albedoTex.wrapMode = TextureWrapMode.Repeat;
            albedoTex.filterMode = FilterMode.Trilinear;
            albedoTex.anisoLevel = 8;
            albedoTex.SetPixels(albedoPixels);
            albedoTex.Apply(true, true);

            normalTex = HeightToNormalTexture(height, size, strength: 1.6f);
        }

        private static Cubemap GenerateStudioReflectionCubemap(int size)
        {
            // 程序化工业棚顶灯反射环境贴图：顶部明亮冷青棚灯条 + 柔和冷蓝灰地平线 + 深邃暗钢地面，
            // 让武器金属倒角、敌人暗甲和地面纹理免费获得真实 PBR 环境流光！
            var cube = new Cubemap(size, TextureFormat.RGBA32, true);
            CubemapFace[] faces =
            {
                CubemapFace.PositiveX, CubemapFace.NegativeX,
                CubemapFace.PositiveY, CubemapFace.NegativeY,
                CubemapFace.PositiveZ, CubemapFace.NegativeZ
            };

            Color[] pixels = new Color[size * size];
            for (int f = 0; f < faces.Length; f++)
            {
                CubemapFace face = faces[f];
                for (int y = 0; y < size; y++)
                {
                    float v = (y + 0.5f) / size * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f;
                        Vector3 dir = FaceUVToDir(face, u, v).normalized;
                        pixels[y * size + x] = SampleStudioEnv(dir);
                    }
                }
                cube.SetPixels(pixels, face);
            }
            cube.Apply(true, true);
            return cube;
        }

        private static Vector3 FaceUVToDir(CubemapFace face, float u, float v)
        {
            switch (face)
            {
                case CubemapFace.PositiveX: return new Vector3(1f, -v, -u);
                case CubemapFace.NegativeX: return new Vector3(-1f, -v, u);
                case CubemapFace.PositiveY: return new Vector3(u, 1f, v);
                case CubemapFace.NegativeY: return new Vector3(u, -1f, -v);
                case CubemapFace.PositiveZ: return new Vector3(u, -v, 1f);
                default: return new Vector3(-u, -v, -1f);
            }
        }

        private static Color SampleStudioEnv(Vector3 d)
        {
            // 顶部两条柔和赛博棚顶灯带（在枪械和装甲倒角上形成极为高级的流光高光！）
            if (d.y > 0.58f)
            {
                float stripA = Mathf.Exp(-Mathf.Pow((d.x - 0.32f) * 5.2f, 2f));
                float stripB = Mathf.Exp(-Mathf.Pow((d.x + 0.32f) * 5.2f, 2f));
                float lamp = Mathf.Clamp01((stripA + stripB) * Mathf.InverseLerp(0.58f, 0.78f, d.y));
                Color ceilBase = new Color(0.12f, 0.17f, 0.26f);
                Color lampCol = new Color(0.88f, 0.97f, 1.00f);
                return Color.Lerp(ceilBase, lampCol, lamp);
            }

            // 地平线冷蓝工业辉光带
            float horizonBand = Mathf.Exp(-Mathf.Pow(d.y * 4.5f, 2f));
            Color upperWall = new Color(0.16f, 0.22f, 0.33f);
            Color lowerFloor = new Color(0.055f, 0.072f, 0.110f);
            Color baseCol = d.y >= 0f ? Color.Lerp(upperWall, new Color(0.11f, 0.15f, 0.24f), d.y) : Color.Lerp(upperWall * 0.7f, lowerFloor, -d.y);
            Color cyanRim = new Color(0.24f, 0.56f, 0.72f);
            return Color.Lerp(baseCol, cyanRim, horizonBand * 0.42f);
        }

        private static void EnsureWeatheredGunTextures()
        {
            if (_weatheredGunAlbedo != null) return;

            const int size = 512;
            float[] height = new float[size * size];
            Color[] darkPixels = new Color[size * size];
            Color[] titanPixels = new Color[size * size];

            Color darkBase = new Color(0.14f, 0.165f, 0.205f);
            Color darkWear = new Color(0.46f, 0.51f, 0.58f);
            Color titanBase = new Color(0.40f, 0.45f, 0.52f);
            Color titanWear = new Color(0.76f, 0.81f, 0.88f);
            Color seamDark = new Color(0.045f, 0.055f, 0.075f);
            Color cautionAmber = new Color(0.82f, 0.56f, 0.12f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int idx = y * size + x;
                    // 细密水平金属拉丝纹
                    float streak = (Mathf.Sin(y * 0.42f + Mathf.Sin(x * 0.07f) * 2.5f) * 0.5f + 0.5f) * 0.035f;
                    float micro = (((x * 37 + y * 13) ^ (y * 29)) & 63) / 63f * 0.025f;

                    int gx = x % 128;
                    int gy = y % 128;
                    int distSeam = Mathf.Min(Mathf.Min(gx, 127 - gx), Mathf.Min(gy, 127 - gy));

                    float h = 0.72f + streak;
                    Color cd = darkBase;
                    Color ct = titanBase;

                    if (distSeam < 3)
                    {
                        // 精密机械装甲刻线沟槽
                        cd = seamDark;
                        ct = seamDark * 1.4f;
                        h = 0.16f;
                    }
                    else if (distSeam < 9)
                    {
                        // 刻线边缘金属掉漆高光磨损（硬表面写实灵魂！）
                        float wearMask = Mathf.Clamp01(1f - (distSeam - 3f) / 6f);
                        float scratchNoise = Mathf.Clamp01(Mathf.Sin(x * 0.31f + y * 0.19f) * 0.6f + 0.55f);
                        float wear = wearMask * scratchNoise * 0.68f;
                        cd = Color.Lerp(darkBase, darkWear, wear);
                        ct = Color.Lerp(titanBase, titanWear, wear);
                        h = 0.86f;
                    }
                    else
                    {
                        // 战术散热百叶槽 + 铆钉圆孔 + 军工警示色块
                        bool vent = (gy > 48 && gy < 80 && (gx % 16 < 6) && (x / 128) % 2 == 0);
                        bool rivet = (Mathf.Abs(gx - 18) <= 3 && Mathf.Abs(gy - 18) <= 3)
                                  || (Mathf.Abs(gx - 110) <= 3 && Mathf.Abs(gy - 110) <= 3);
                        bool stencil = (gy >= 96 && gy <= 104 && gx >= 28 && gx <= 68 && ((gx + gy) / 8) % 2 == 0 && (y / 128) == 1);

                        if (vent)
                        {
                            cd = seamDark;
                            ct = darkBase * 0.75f;
                            h = 0.25f;
                        }
                        else if (rivet)
                        {
                            cd = darkWear * 0.7f;
                            ct = seamDark * 1.8f;
                            h = 0.38f;
                        }
                        else if (stencil)
                        {
                            ct = cautionAmber;
                            cd = Color.Lerp(darkBase, cautionAmber, 0.75f);
                        }
                    }

                    height[idx] = h + micro * 0.3f;
                    darkPixels[idx] = new Color(Mathf.Clamp01(cd.r + streak + micro), Mathf.Clamp01(cd.g + streak + micro), Mathf.Clamp01(cd.b + streak + micro), 1f);
                    titanPixels[idx] = new Color(Mathf.Clamp01(ct.r + streak + micro), Mathf.Clamp01(ct.g + streak + micro), Mathf.Clamp01(ct.b + streak + micro), 1f);
                }
            }

            _weatheredGunAlbedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            _weatheredGunAlbedo.wrapMode = TextureWrapMode.Repeat;
            _weatheredGunAlbedo.filterMode = FilterMode.Trilinear;
            _weatheredGunAlbedo.anisoLevel = 8;
            _weatheredGunAlbedo.SetPixels(darkPixels);
            _weatheredGunAlbedo.Apply(true, true);

            _weatheredTitanAlbedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            _weatheredTitanAlbedo.wrapMode = TextureWrapMode.Repeat;
            _weatheredTitanAlbedo.filterMode = FilterMode.Trilinear;
            _weatheredTitanAlbedo.anisoLevel = 8;
            _weatheredTitanAlbedo.SetPixels(titanPixels);
            _weatheredTitanAlbedo.Apply(true, true);

            _weatheredGunNormal = HeightToNormalTexture(height, size, strength: 1.9f);
        }

        private static Material BuildWeatheredGunMaterial(bool isTitanium)
        {
            EnsureWeatheredGunTextures();
            var mat = CreateMatte(Color.white, isTitanium ? 0.56f : 0.72f, isTitanium ? 0.58f : 0.64f);
            mat.mainTexture = isTitanium ? _weatheredTitanAlbedo : _weatheredGunAlbedo;
            mat.mainTextureScale = new Vector2(1.6f, 1.6f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_BumpMap", _weatheredGunNormal);
            mat.SetFloat("_BumpScale", 0.45f);
            mat.SetTextureScale("_BumpMap", new Vector2(1.6f, 1.6f));
            return mat;
        }

        private static Material BuildCarbonKnurledGripMaterial()
        {
            const int size = 256;
            float[] height = new float[size * size];
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // 菱形防滑滚花碳纤维纹理
                    float d1 = Mathf.Abs(((x + y) % 16) - 8) / 8f;
                    float d2 = Mathf.Abs(((x - y + 256) % 16) - 8) / 8f;
                    float knurl = Mathf.Min(d1, d2);
                    float v = Mathf.Lerp(0.045f, 0.115f, knurl);
                    height[y * size + x] = knurl;
                    pixels[y * size + x] = new Color(v, v * 1.04f, v * 1.12f, 1f);
                }
            }

            var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            albedo.wrapMode = TextureWrapMode.Repeat;
            albedo.filterMode = FilterMode.Trilinear;
            albedo.SetPixels(pixels);
            albedo.Apply(true, true);

            var norm = HeightToNormalTexture(height, size, strength: 1.8f);
            var mat = CreateMatte(Color.white, 0.16f, 0.30f);
            mat.mainTexture = albedo;
            mat.mainTextureScale = new Vector2(4f, 4f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_BumpMap", norm);
            mat.SetFloat("_BumpScale", 0.55f);
            mat.SetTextureScale("_BumpMap", new Vector2(4f, 4f));
            return mat;
        }

        private static Texture2D GenerateBrushedMetalNormal(int size)
        {
            float[] height = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                float rowBias = (((y * 73) ^ (y * 17)) & 31) / 31f * 0.30f;
                for (int x = 0; x < size; x++)
                {
                    float streak = (((x * 7 + y * 53) ^ (y * 19)) & 31) / 31f * 0.15f;
                    height[y * size + x] = rowBias + streak;
                }
            }
            return HeightToNormalTexture(height, size, strength: 1.0f);
        }

        private static Texture2D HeightToNormalTexture(float[] height, int size, float strength)
        {
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;

                    float dx = (height[y * size + xp] - height[y * size + xm]) * strength;
                    float dy = (height[yp * size + x] - height[ym * size + x]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;

                    float nx = n.x * 0.5f + 0.5f;
                    float ny = n.y * 0.5f + 0.5f;
                    float nz = n.z * 0.5f + 0.5f;
                    pixels[y * size + x] = new Color(1f, ny, nz, nx);
                }
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 8;
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return tex;
        }
    }
}
