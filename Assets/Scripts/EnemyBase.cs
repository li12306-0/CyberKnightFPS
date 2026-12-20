using System;
using System.Collections;
using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 敌人基类：管理血量、专属敌对轮廓高亮材质、全槽位受击白闪、死亡爆裂特效与房间计数通知。
    /// </summary>
    public abstract class EnemyBase : MonoBehaviour
    {
        public int maxHp = 60;
        protected int CurrentHp;
        protected Transform PlayerTarget;

        public float HealthNormalized => maxHp > 0 ? Mathf.Clamp01((float)CurrentHp / maxHp) : 0f;
        public bool IsDamaged => CurrentHp > 0 && CurrentHp < maxHp;
        public virtual Vector3 HealthBarWorldPos => transform.position + Vector3.up * 1.35f;
        protected virtual EnemyVisualTheme VisualTheme => EnemyVisualTheme.DroneMagenta;

        public event Action<EnemyBase> OnDied;

        private Renderer[] _renderers;
        private Material[][] _originalMaterialArrays;
        private Coroutine _flashRoutine;
        protected bool IsDead;

        public virtual void Initialize(Transform playerTarget)
        {
            PlayerTarget = playerTarget;
            CurrentHp = maxHp;
            BuildModel();
            ApplyVisualTheme(VisualTheme);
        }

        protected abstract void BuildModel();

        protected void ApplyVisualTheme(EnemyVisualTheme theme)
        {
            CyberMaterials.ApplyEnemyMaterials(gameObject, theme);
            CacheRenderers();
        }

        public void RefreshHitFlashRenderers()
        {
            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _flashRoutine = null;
            }
            CacheRenderers();
        }

        private void CacheRenderers()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _originalMaterialArrays = new Material[_renderers.Length][];
            for (int i = 0; i < _renderers.Length; i++)
            {
                _originalMaterialArrays[i] = _renderers[i].sharedMaterials;
            }
        }

        public virtual bool HasActiveShield => false;

        public virtual int TakeDamage(int amount, float shieldMultiplier)
        {
            TakeDamage(amount);
            return amount;
        }

        public virtual void TakeDamage(int amount)
        {
            if (IsDead) return;

            CurrentHp -= amount;
            TriggerHitFlash();

            if (CurrentHp <= 0)
            {
                Die();
            }
        }

        protected void TriggerHitFlash()
        {
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(HitFlash());
        }

        private IEnumerator HitFlash()
        {
            Material flash = CyberMaterials.HitFlashMat;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null || _originalMaterialArrays[i] == null) continue;
                int count = _originalMaterialArrays[i].Length;
                var arr = new Material[count];
                for (int m = 0; m < count; m++) arr[m] = flash;
                _renderers[i].sharedMaterials = arr;
            }

            yield return new WaitForSeconds(0.055f);

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _originalMaterialArrays[i] != null)
                {
                    _renderers[i].sharedMaterials = _originalMaterialArrays[i];
                }
            }
            _flashRoutine = null;
        }

        protected virtual void Die()
        {
            IsDead = true;
            CyberAudio.PlayEnemyExplode();

            bool isWarmExplosion = (this is CyberTurret) || (this is CyberBlader);
            Vector3 deathCenter = transform.position + (isWarmExplosion ? Vector3.up * 1.0f : Vector3.zero);
            EnemyDeathEffect.Spawn(deathCenter, isWarmExplosion);

            // 通知 HUD 触发击杀确认红金准星反馈 + 飘字，并触发 26ms 利落击杀微顿帧与镜头微震
            CyberHUD.TriggerKillFeedback(deathCenter + Vector3.up * 0.6f);
            CyberJuice.TriggerKillHitstop();
            if (PlayerTarget != null)
            {
                var pc = PlayerTarget.GetComponent<PlayerController>();
                if (pc != null) pc.AddShake(0.09f);
            }

            OnDied?.Invoke(this);
            Destroy(gameObject);
        }

        protected GameObject CreatePart(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider) Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
