using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberKnight
{
    public partial class CyberPistol
    {
        private void AttachTacticalArms(WeaponKind kind, Transform slotParent)
        {
            // 按每把武器的握把与前护木结构精确标定右手（扳机握把）与左手（前托护木）位置与角度
            Vector3 rPos, rRot, lPos, lRot;
            switch (kind)
            {
                case WeaponKind.PulseRifle:
                    rPos = new Vector3(0.025f, -0.075f, -0.06f);
                    rRot = new Vector3(12f, -6f, -14f);
                    lPos = new Vector3(-0.048f, -0.055f, 0.24f);
                    lRot = new Vector3(10f, 34f, 48f);
                    break;
                case WeaponKind.PlasmaShotgun:
                    rPos = new Vector3(0.026f, -0.078f, -0.07f);
                    rRot = new Vector3(14f, -6f, -16f);
                    lPos = new Vector3(-0.042f, -0.058f, 0.22f);
                    lRot = new Vector3(12f, 30f, 54f);
                    break;
                case WeaponKind.RailSniper:
                    rPos = new Vector3(0.028f, -0.078f, -0.07f);
                    rRot = new Vector3(12f, -6f, -14f);
                    lPos = new Vector3(-0.052f, -0.062f, 0.27f);
                    lRot = new Vector3(8f, 32f, 46f);
                    break;
                default: // Pistol
                    rPos = new Vector3(0.016f, -0.072f, -0.045f);
                    rRot = new Vector3(14f, -4f, -12f);
                    lPos = new Vector3(-0.022f, -0.095f, -0.025f);
                    lRot = new Vector3(18f, 26f, 34f);
                    break;
            }

            var rightArm = CyberModelLoader.TryInstantiate("CyberRightArm", slotParent, rPos, rRot, Vector3.one * 0.96f);
            if (rightArm != null)
            {
                foreach (var r in rightArm.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var leftArm = CyberModelLoader.TryInstantiate("CyberLeftArm", slotParent, lPos, lRot, Vector3.one * 0.96f);
            if (leftArm != null)
            {
                foreach (var r in leftArm.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _leftArmMap[kind] = leftArm.transform;
                _leftArmBaseMap[kind] = lPos;
            }
        }

        private void ResetAllMagTransforms()
        {
            foreach (var kv in _magMap)
            {
                if (kv.Value != null && _magBaseMap.TryGetValue(kv.Key, out var basePos))
                {
                    kv.Value.localPosition = basePos;
                }
            }
            foreach (var kv in _leftArmMap)
            {
                if (kv.Value != null && _leftArmBaseMap.TryGetValue(kv.Key, out var basePos))
                {
                    kv.Value.localPosition = basePos;
                }
            }
        }

        private Vector3 GetHipPos(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.PulseRifle: return new Vector3(0.23f, -0.22f, 0.42f);
                case WeaponKind.PlasmaShotgun: return new Vector3(0.24f, -0.23f, 0.42f);
                case WeaponKind.RailSniper: return new Vector3(0.23f, -0.22f, 0.40f);
                default: return new Vector3(0.24f, -0.20f, 0.44f);
            }
        }

        private Vector3 GetAdsPos(WeaponKind k)
        {
            // 所有武器瞄准时均精准居中并压低在准星下方，确保正前方 100% 无遮挡，配合内置全息瞄具极度通透！
            switch (k)
            {
                case WeaponKind.PulseRifle: return new Vector3(0.0f, -0.205f, 0.46f);
                case WeaponKind.PlasmaShotgun: return new Vector3(0.0f, -0.185f, 0.46f);
                case WeaponKind.RailSniper: return new Vector3(0.0f, -0.215f, 0.48f);
                default: return new Vector3(0.0f, -0.155f, 0.46f);
            }
        }

        private void BuildAllWeaponModels()
        {
            var pivotObj = new GameObject("WeaponHolderPivot");
            _weaponPivot = pivotObj.transform;
            _weaponPivot.SetParent(_cam.transform, false);
            _weaponPivot.localPosition = GetHipPos(WeaponKind.Pistol);

            BuildOneWeapon(WeaponKind.Pistol, "CyberPistol", new Vector3(0f, 0.036f, 0.27f));
            BuildOneWeapon(WeaponKind.PulseRifle, "CyberRifle", new Vector3(0f, 0.044f, 0.62f));
            BuildOneWeapon(WeaponKind.PlasmaShotgun, "CyberShotgun", new Vector3(0f, 0.052f, 0.58f));
            BuildOneWeapon(WeaponKind.RailSniper, "CyberRailgun", new Vector3(0f, 0.045f, 0.78f));

            var lightObj = new GameObject("WeaponMuzzleLight");
            lightObj.transform.SetParent(_muzzleMap[WeaponKind.Pistol], false);
            _muzzleLight = lightObj.AddComponent<Light>();
            _muzzleLight.type = LightType.Point;
            _muzzleLight.color = CyberMaterials.PaletteCyan;
            _muzzleLight.range = 6.5f;
            _muzzleLight.intensity = 0f;

            // 第一人称武器专属近距金属质感轮廓补光（让导轨齿、铜线圈、掉漆边缘在暗处也流光溢彩，1.35m 极短距不干扰场景）
            var vmLightObj = new GameObject("ViewmodelRimFillLight");
            vmLightObj.transform.SetParent(_cam.transform, false);
            vmLightObj.transform.localPosition = new Vector3(0.32f, 0.28f, 0.12f);
            var vmLight = vmLightObj.AddComponent<Light>();
            vmLight.type = LightType.Point;
            vmLight.color = new Color(0.84f, 0.93f, 1.0f);
            vmLight.range = 1.45f;
            vmLight.intensity = 0.78f;
            vmLight.shadows = LightShadows.None;
        }

        private void BuildOneWeapon(WeaponKind kind, string fbxName, Vector3 muzzleLocalPos)
        {
            var slotObj = new GameObject($"{fbxName}Slot");
            slotObj.transform.SetParent(_weaponPivot, false);
            _modelRoots[kind] = slotObj;

            var fbx = CyberModelLoader.TryInstantiate(fbxName, slotObj.transform, Vector3.zero, Vector3.zero, Vector3.one);
            if (fbx != null)
            {
                foreach (var r in fbx.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                var mag = CyberModelLoader.FindChildRecursive(fbx.transform, "Mag_Upper")
                       ?? CyberModelLoader.FindChildRecursive(fbx.transform, "Mag_Base")
                       ?? CyberModelLoader.FindChildRecursive(fbx.transform, "Rail_Mag");
                if (mag != null)
                {
                    _magMap[kind] = mag;
                    _magBaseMap[kind] = mag.localPosition;
                }
            }

            var muzObj = new GameObject($"{fbxName}Muzzle");
            muzObj.transform.SetParent(slotObj.transform, false);
            muzObj.transform.localPosition = muzzleLocalPos;
            _muzzleMap[kind] = muzObj.transform;

            // 第一人称科幻装甲战术双手（轻量化低模，贴合每把武器握把与前托）
            AttachTacticalArms(kind, slotObj.transform);

            if (kind == WeaponKind.RailSniper)
            {
                // 收集轨道炮枪身内置电磁导轨/电容自发光材质，蓄力时让枪身自身由内而外发亮升温！
                _railEmissiveMats.Clear();
                foreach (var r in slotObj.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.materials;
                    bool modified = false;
                    for (int mi = 0; mi < mats.Length; mi++)
                    {
                        var m = mats[mi];
                        if (m == null) continue;
                        string mn = (m.name + " " + r.name).ToLowerInvariant();
                        if (mn.Contains("glow") || mn.Contains("energy") || mn.Contains("track") || mn.Contains("rail_cap") || mn.Contains("neon") || mn.Contains("emiss"))
                        {
                            m.EnableKeyword("_EMISSION");
                            _railEmissiveMats.Add(m);
                            modified = true;
                        }
                    }
                    if (modified) r.materials = mats;
                }

                // 枪口内吸电磁流光粒子涡流（彻底取代廉价白色圆球！）
                var vortexObj = new GameObject("RailChargeVortex");
                vortexObj.transform.SetParent(muzObj.transform, false);
                vortexObj.transform.localPosition = new Vector3(0f, 0f, -0.04f);
                var ps = vortexObj.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.loop = true;
                main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(-2.2f, -1.1f); // 负速度向枪口内吸汇聚！
                main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.026f);
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.maxParticles = 48;

                var emission = ps.emission;
                emission.rateOverTime = 0f;

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.24f;
                shape.radiusThickness = 0.25f;

                var colOverLife = ps.colorOverLifetime;
                colOverLife.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.35f), new GradientAlphaKey(0f, 1f) }
                );
                colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

                var psr = vortexObj.GetComponent<ParticleSystemRenderer>();
                psr.renderMode = ParticleSystemRenderMode.Stretch;
                psr.lengthScale = 3.2f;
                psr.velocityScale = 0.06f;
                psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                psr.material = CyberMaterials.GetEnergyBeamMat(new Color(0.25f, 1.8f, 2.4f, 0.95f), coreBoost: 1.8f);

                _railChargeVortex = ps;
                _railChargeVortexRenderer = psr;
            }
        }

        private void ResetRailBodyEmission()
        {
            Color baseEm = CyberMaterials.PaletteGold * 1.15f;
            for (int i = 0; i < _railEmissiveMats.Count; i++)
            {
                if (_railEmissiveMats[i] != null && _railEmissiveMats[i].HasProperty("_EmissionColor"))
                {
                    _railEmissiveMats[i].SetColor("_EmissionColor", baseEm);
                }
            }
        }

        private void UpdateRailChargeVisuals()
        {
            int stage = RailChargeStage;
            float norm = RailChargeNormalized;
            CyberAudio.UpdateRailChargeLoop(true, norm, stage);

            Color stageCol = stage == 2 ? new Color(1.0f, 0.94f, 0.68f)
                           : (stage == 1 ? CyberMaterials.PaletteGold : CyberMaterials.PaletteCyan);
            float pulse = stage == 2 ? (1f + Mathf.Sin(Time.time * 24f) * 0.26f)
                        : (stage == 1 ? (1f + Mathf.Sin(Time.time * 12f) * 0.12f) : 1f);

            // 1. 驱动枪身内置导轨与电容槽由内而外发亮升温（青蓝 -> 炽金 -> 白金过载）
            float emMult = Mathf.Lerp(1.2f, stage >= 2 ? 5.2f : 3.4f, norm) * pulse;
            Color emCol = stageCol * emMult;
            for (int i = 0; i < _railEmissiveMats.Count; i++)
            {
                if (_railEmissiveMats[i] != null && _railEmissiveMats[i].HasProperty("_EmissionColor"))
                {
                    _railEmissiveMats[i].SetColor("_EmissionColor", emCol);
                }
            }

            // 2. 枪口内吸电磁火花涡流（无粗糙实体球，纯汇聚能量丝线）
            if (_railChargeVortex != null && _railChargeVortexRenderer != null)
            {
                if (!_railChargeVortex.isPlaying) _railChargeVortex.Play();
                var em = _railChargeVortex.emission;
                em.rateOverTime = stage >= 2 ? 42f : Mathf.Lerp(10f, 30f, norm);
                float boost = stage >= 2 ? 2.8f : (stage == 1 ? 2.2f : 1.7f);
                _railChargeVortexRenderer.sharedMaterial = CyberMaterials.GetEnergyBeamMat(
                    new Color(stageCol.r * boost, stageCol.g * boost, stageCol.b * boost, 0.92f), coreBoost: boost);
            }

            // 3. 动态枪口点光投射到枪身金属导轨与周围舱壁
            if (_muzzleLight != null)
            {
                _muzzleLight.color = stageCol;
                float minInt = (stage == 2 ? 3.8f : (stage == 1 ? 2.2f : Mathf.Lerp(0.35f, 1.5f, norm * 3f))) * pulse;
                if (_muzzleLight.intensity < minInt) _muzzleLight.intensity = minInt;
            }
        }

        private IEnumerator SpawnTracer(Vector3 start, Vector3 end, bool isCrit, WeaponKind kind, int railStage = 0)
        {
            var go = new GameObject("LaserTracer");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.numCapVertices = 4;

            bool isRail = kind == WeaponKind.RailSniper;
            bool isShotgun = kind == WeaponKind.PlasmaShotgun;

            Color baseCol = isRail && railStage >= 2 ? new Color(1.0f, 0.95f, 0.68f)
                          : (isCrit || (isRail && railStage == 1) ? CyberMaterials.PaletteGold
                          : (kind == WeaponKind.PulseRifle ? CyberMaterials.PaletteViolet
                          : (isShotgun ? CyberMaterials.PaletteOrange : CyberMaterials.PaletteCyan)));

            float railStartW = railStage >= 2 ? 0.145f : (railStage == 1 ? 0.095f : 0.050f);
            float railEndW = railStage >= 2 ? 0.088f : (railStage == 1 ? 0.056f : 0.028f);
            lr.startWidth = isRail ? railStartW : (isCrit ? 0.045f : (isShotgun ? 0.030f : 0.028f));
            lr.endWidth = isRail ? railEndW : (isCrit ? 0.022f : 0.012f);
            float coreBoost = isRail ? (railStage >= 2 ? 2.8f : (railStage == 1 ? 2.2f : 1.6f)) : 1.55f;
            lr.material = CyberMaterials.GetEnergyBeamMat(new Color(baseCol.r * 2.4f, baseCol.g * 2.4f, baseCol.b * 2.4f, 0.95f), coreBoost: coreBoost);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;

            // 枪口瞬态星芒电弧闪光
            var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.name = "MuzzleEnergyFlash";
            Destroy(flash.GetComponent<Collider>());
            flash.transform.position = start;
            flash.transform.localScale = Vector3.one * (isRail ? (railStage >= 2 ? 0.24f : 0.14f) : 0.09f);
            var fr = flash.GetComponent<Renderer>();
            fr.sharedMaterial = CyberMaterials.GetEnergyBeamMat(new Color(baseCol.r * 2.6f, baseCol.g * 2.6f, baseCol.b * 2.6f, 0.9f), coreBoost: 2.0f);
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Destroy(flash, 0.045f);

            float life = isRail ? (railStage >= 2 ? 0.30f : (railStage == 1 ? 0.22f : 0.11f)) : (kind == WeaponKind.PulseRifle ? 0.05f : 0.07f);
            float t = 0f;
            float baseStartW = lr.startWidth;
            float baseEndW = lr.endWidth;
            while (t < life)
            {
                t += Time.deltaTime;
                float k = 1f - Mathf.Clamp01(t / life);
                lr.startWidth = baseStartW * k;
                lr.endWidth = baseEndW * k;
                lr.startColor = new Color(1f, 1f, 1f, k);
                lr.endColor = new Color(1f, 1f, 1f, k * 0.65f);
                yield return null;
            }
            Destroy(go);
        }

        private void SpawnImpactBurst(Vector3 pos, Vector3 normal, bool isCrit, WeaponKind kind, int count)
        {
            // 高温拉伸流光金属飞溅电火花（ParticleSystem Stretch 模式，彻底取代粗糙方块飞溅！）
            int burstCount = isCrit ? 18 : (kind == WeaponKind.PlasmaShotgun ? 5 : 11);
            Color baseCol = isCrit ? CyberMaterials.PaletteGold
                          : (kind == WeaponKind.PulseRifle ? new Color(0.75f, 0.50f, 1.0f)
                          : (kind == WeaponKind.PlasmaShotgun ? CyberMaterials.PaletteOrange : CyberMaterials.PaletteCyan));

            var sparkObj = new GameObject("MetalImpactSparks");
            sparkObj.transform.position = pos + normal * 0.03f;
            sparkObj.transform.rotation = Quaternion.LookRotation(normal.sqrMagnitude > 0.001f ? normal : Vector3.up);

            var ps = sparkObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.35f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, isCrit ? 13.5f : 9.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, isCrit ? 0.065f : 0.045f);
            main.startColor = Color.white;
            main.gravityModifier = 1.35f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 44f;
            shape.radius = 0.03f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(baseCol, 0.35f), new GradientColorKey(CyberMaterials.PaletteOrange, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var psr = sparkObj.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.lengthScale = 3.4f;
            psr.velocityScale = 0.08f;
            psr.material = CyberMaterials.GetEnergyBeamMat(new Color(baseCol.r * 2.4f, baseCol.g * 2.4f, baseCol.b * 2.4f, 1f), coreBoost: 1.8f);
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            ps.Play();
            Destroy(sparkObj, 0.45f);
        }

        private IEnumerator EjectShellCasing(WeaponKind kind)
        {
            if (_weaponPivot == null || _cam == null) yield break;

            var shell = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shell.name = "EjectedShell";
            Destroy(shell.GetComponent<Collider>());

            bool isShotgun = kind == WeaponKind.PlasmaShotgun;
            shell.transform.position = _weaponPivot.TransformPoint(new Vector3(0.055f, 0.048f, isShotgun ? 0.12f : 0.08f));
            shell.transform.rotation = _weaponPivot.rotation * Quaternion.Euler(0f, 0f, 90f);
            shell.transform.localScale = isShotgun ? new Vector3(0.015f, 0.026f, 0.015f) : new Vector3(0.008f, 0.017f, 0.008f);

            var r = shell.GetComponent<Renderer>();
            r.sharedMaterial = isShotgun ? CyberMaterials.NeonOrange : CyberMaterials.GunCopperMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Vector3 vel = _cam.transform.right * Random.Range(1.45f, 2.25f)
                        + _cam.transform.up * Random.Range(0.95f, 1.55f)
                        + _cam.transform.forward * Random.Range(-0.25f, 0.45f);
            Vector3 spin = new Vector3(Random.Range(420f, 760f), Random.Range(260f, 540f), Random.Range(320f, 680f));

            float t = 0f;
            while (t < 0.48f && shell != null)
            {
                float dt = Time.deltaTime;
                t += dt;
                vel += Vector3.down * (9.8f * dt);
                shell.transform.position += vel * dt;
                shell.transform.Rotate(spin * dt, Space.Self);
                yield return null;
            }
            if (shell != null) Destroy(shell);
        }
    }
}
