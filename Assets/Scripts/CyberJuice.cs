using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 战斗打击感与时间膨胀控制器：
    /// - 极限滑铲闪避触发 0.62s 赛博子弹时间（TimeScale 0.36x 平滑回弹）；
    /// - 击杀敌人触发 26ms 利落微顿帧（Hitstop），大幅强化枪械终结爽感；
    /// - 严格尊重 Esc 暂停状态（暂停时零干扰，保持 TimeScale = 0）。
    /// </summary>
    public class CyberJuice : MonoBehaviour
    {
        private static CyberJuice _instance;
        private static float _baseFixedDelta = 0.02f;

        private PlayerController _player;
        private float _bulletTimer;
        private float _bulletDuration = 0.62f;
        private float _bulletCooldown;
        private float _hitstopTimer;

        public static bool IsInBulletTime => _instance != null && _instance._bulletTimer > 0f;

        public static void AttachTo(PlayerController player)
        {
            if (player == null) return;
            var existing = player.GetComponent<CyberJuice>();
            _instance = existing != null ? existing : player.gameObject.AddComponent<CyberJuice>();
            _instance._player = player;
            _baseFixedDelta = Time.fixedDeltaTime > 0.001f ? Time.fixedDeltaTime : 0.02f;
        }

        public static bool TriggerPerfectDodge()
        {
            if (_instance == null || _instance._bulletCooldown > 0f) return false;
            _instance._bulletTimer = _instance._bulletDuration;
            _instance._bulletCooldown = 2.6f;
            _instance._hitstopTimer = 0f;
            return true;
        }

        public static void TriggerKillHitstop()
        {
            if (_instance == null || _instance._bulletTimer > 0f) return;
            _instance._hitstopTimer = 0.026f;
        }

        public static void ResetTimeEffects()
        {
            if (_instance == null) return;
            _instance._bulletTimer = 0f;
            _instance._hitstopTimer = 0f;
            _instance._bulletCooldown = 0f;
            Time.fixedDeltaTime = _baseFixedDelta;
        }

        private void Update()
        {
            float udt = Time.unscaledDeltaTime;
            if (_bulletCooldown > 0f) _bulletCooldown = Mathf.Max(0f, _bulletCooldown - udt);

            if (_player != null && (_player.IsPaused || _player.IsTitleCameraMode))
            {
                return;
            }

            if (_hitstopTimer > 0f)
            {
                _hitstopTimer -= udt;
                Time.timeScale = 0.06f;
                Time.fixedDeltaTime = _baseFixedDelta * 0.06f;
                if (_hitstopTimer <= 0f)
                {
                    Time.timeScale = 1f;
                    Time.fixedDeltaTime = _baseFixedDelta;
                }
                return;
            }

            if (_bulletTimer > 0f)
            {
                _bulletTimer -= udt;
                float rem = Mathf.Clamp01(_bulletTimer / _bulletDuration);
                // 前 60% 保持 0.36x 高燃慢动作，后 40% 丝滑平滑加速回 1.0x
                float scale = rem > 0.40f ? 0.36f : Mathf.Lerp(1.0f, 0.36f, rem / 0.40f);
                Time.timeScale = scale;
                Time.fixedDeltaTime = _baseFixedDelta * scale;
                if (_bulletTimer <= 0f)
                {
                    Time.timeScale = 1f;
                    Time.fixedDeltaTime = _baseFixedDelta;
                }
            }
        }
    }
}
