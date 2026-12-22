using System;
using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 元气骑士风格血量与护盾系统：优先扣护盾，脱战后护盾自动回复，滑铲期间无敌。
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        public int maxHp = 6;
        public int maxShield = 6;
        public float shieldRegenDelay = 3.5f;
        public float shieldRegenInterval = 0.85f;

        public int CurrentHp { get; private set; }
        public int CurrentShield { get; private set; }
        public int TimesHit { get; private set; }
        public bool IsDead => CurrentHp <= 0;
        public bool IsShieldInterfered { get; private set; }
        public float DamageFlashAlpha { get; private set; }
        public float DodgeFlashAlpha { get; private set; }

        public event Action OnPlayerDied;

        private PlayerController _controller;
        private float _lastDamageTime;
        private float _regenTimer;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            ResetHealth();
        }

        public void ResetHealth()
        {
            CurrentHp = maxHp;
            CurrentShield = maxShield;
            TimesHit = 0;
            IsShieldInterfered = false;
            DamageFlashAlpha = 0f;
            DodgeFlashAlpha = 0f;
            _lastDamageTime = -99f;
            _regenTimer = 0f;
            if (_controller != null) _controller.SetAlive(true);
        }

        public void RestoreFull()
        {
            CurrentHp = maxHp;
            CurrentShield = maxShield;
            _regenTimer = 0f;
            _lastDamageTime = -99f;
            CyberAudio.PlayShieldRegen();
        }

        public void SetShieldInterference(bool active)
        {
            IsShieldInterfered = active;
        }

        private void Update()
        {
            if (DamageFlashAlpha > 0f)
                DamageFlashAlpha = Mathf.MoveTowards(DamageFlashAlpha, 0f, Time.deltaTime * 2.5f);

            if (DodgeFlashAlpha > 0f)
                DodgeFlashAlpha = Mathf.MoveTowards(DodgeFlashAlpha, 0f, Time.deltaTime * 3.0f);

            if (IsDead) return;

            // 脱战护盾自动回复（Boss 电磁干扰力场下延迟拉长且回复速度减半）
            float activeDelay = IsShieldInterfered ? shieldRegenDelay + 2.0f : shieldRegenDelay;
            float activeInterval = IsShieldInterfered ? shieldRegenInterval * 2.15f : shieldRegenInterval;

            if (CurrentShield < maxShield && Time.time - _lastDamageTime >= activeDelay)
            {
                _regenTimer += Time.deltaTime;
                if (_regenTimer >= activeInterval)
                {
                    _regenTimer = 0f;
                    CurrentShield = Mathf.Min(maxShield, CurrentShield + 1);
                    CyberAudio.PlayShieldRegen();
                }
            }
        }

        public void TakeDamage(int amount)
        {
            if (IsDead) return;

            // 折跃枪盾芯：开镜展开前向能量枪盾时优先硬挡敌弹！
            var pistol = GetComponent<CyberPistol>();
            if (pistol != null && pistol.TryBlockWithGunShield())
            {
                DodgeFlashAlpha = 0.65f;
                return;
            }

            // 战术冲刺无敌帧极限闪避：触发 0.62s 赛博子弹时间 + 当前弹匣 +1 发！
            if (_controller != null && _controller.IsInvulnerable)
            {
                DodgeFlashAlpha = 0.68f;
                CyberAudio.PlayDodge();
                if (CyberJuice.TriggerPerfectDodge())
                {
                    var weapon = GetComponent<CyberPistol>();
                    if (weapon != null) weapon.AddAmmoInstant(1);
                    CyberHUD.SpawnFloatingBanner(transform.position + transform.forward * 3.5f + Vector3.up * 1.4f, "PERFECT DODGE  ·  子弹时间 +1发", CyberUguiFactory.AccentTeal);
                }
                return;
            }

            _lastDamageTime = Time.time;
            _regenTimer = 0f;
            TimesHit++;
            DamageFlashAlpha = 0.55f;
            if (_controller != null) _controller.AddShake(0.18f);

            int prevShield = CurrentShield;
            int remaining = amount;
            if (CurrentShield > 0)
            {
                int absorbed = Mathf.Min(CurrentShield, remaining);
                CurrentShield -= absorbed;
                remaining -= absorbed;
            }

            bool shieldJustBroke = prevShield > 0 && CurrentShield == 0;
            CyberAudio.PlayPlayerHit(shieldJustBroke);

            if (remaining > 0)
            {
                CurrentHp = Mathf.Max(0, CurrentHp - remaining);
            }

            if (CurrentHp <= 0)
            {
                if (_controller != null) _controller.SetAlive(false);
                OnPlayerDied?.Invoke();
            }
        }
    }
}
