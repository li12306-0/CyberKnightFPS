using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using U = CyberKnight.CyberUguiFactory;

namespace CyberKnight
{
    public partial class CyberHUD
    {
        public static void SpawnDamageNumber(Vector3 worldPos, int damage, bool isCrit = false, bool isShieldBonus = false)
        {
            if (_instance == null) return;
            string txt = isShieldBonus
                ? (isCrit ? $"破盾暴击 -{damage}" : $"破盾×1.5 -{damage}")
                : (isCrit ? $"CRIT -{damage}" : $"-{damage}");
            Color col = isShieldBonus ? U.AccentTeal : (isCrit ? U.AccentAmber : U.TextPrimary);
            _instance.ActivatePopup(worldPos + Random.insideUnitSphere * 0.14f, txt, col, (isCrit || isShieldBonus) ? 26 : 20, (isCrit || isShieldBonus) ? 0.88f : 0.62f);
        }

        public static void SpawnFloatingBanner(Vector3 worldPos, string text, Color color)
        {
            if (_instance == null) return;
            _instance.ActivatePopup(worldPos, text, color, 30, 1.25f);
        }

        public static void TriggerKillFeedback(Vector3 worldPos)
        {
            if (_instance == null) return;
            _instance._killMarkerAlpha = 1f;
            _instance.ActivatePopup(worldPos, "ELIMINATED", U.AccentCoral, 24, 0.90f);
        }

        private void ActivatePopup(Vector3 worldPos, string text, Color col, int fontSize, float life)
        {
            DamagePopupData chosen = null;
            float lowestRem = float.MaxValue;
            for (int i = 0; i < _popupPool.Count; i++)
            {
                if (!_popupPool[i].Active) { chosen = _popupPool[i]; break; }
                if (_popupPool[i].TimeLeft < lowestRem) { lowestRem = _popupPool[i].TimeLeft; chosen = _popupPool[i]; }
            }
            if (chosen == null) return;

            chosen.Active = true;
            chosen.WorldPos = worldPos;
            chosen.TimeLeft = life;
            chosen.MaxTime = life;
            chosen.BaseColor = col;
            chosen.Label.text = text;
            chosen.Label.fontSize = fontSize;
            chosen.Label.color = col;
            chosen.Label.gameObject.SetActive(true);
        }

        private void HideWorldMarkers()
        {
            for (int i = 0; i < _enemyBars.Count; i++) _enemyBars[i].Root.SetActive(false);
            for (int i = 0; i < _edgeChevrons.Count; i++) _edgeChevrons[i].Root.SetActive(false);
        }

        private void UpdateEnemyMarkers()
        {
            Camera cam = _player.PlayerCamera;
            if (!CyberSettings.ShowEnemyMarkers || cam == null || _room.AliveEnemies == null)
            {
                HideWorldMarkers();
                return;
            }

            float cw = _canvasRt.rect.width;
            float ch = _canvasRt.rect.height;
            int barIdx = 0;
            int chevIdx = 0;

            for (int i = 0; i < _room.AliveEnemies.Count; i++)
            {
                EnemyBase enemy = _room.AliveEnemies[i];
                if (enemy == null) continue;
                bool isBoss = enemy is CyberBoss;

                // 注意：3D 主摄像机在 RenderScale < 100% 时渲染到缩小后的 RenderTexture，
                // 此时 WorldToScreenPoint 返回的是 RT 像素（会随渲染精度缩放），不能用 Screen.width/height 归一化，
                // 否则血条、飘字会整体向左下偏移。WorldToViewportPoint 始终是 0~1 的视口坐标，天然免疫分辨率与渲染精度。
                Vector3 vp = cam.WorldToViewportPoint(enemy.HealthBarWorldPos);
                float nx = vp.x;
                float ny = vp.y;
                bool onScreen = vp.z > 0f && nx > 0.04f && nx < 0.96f && ny > 0.05f && ny < 0.95f;

                if (onScreen)
                {
                    // 仅在普通敌人受伤（或护盾受损）后显示极简血条（画面零冗余杂物！）
                    if (!isBoss && enemy.ShowOverheadBar && barIdx < _enemyBars.Count)
                    {
                        var b = _enemyBars[barIdx++];
                        b.Root.SetActive(true);
                        b.Rect.anchoredPosition = new Vector2((nx - 0.5f) * cw, (ny - 0.5f) * ch + 14f);
                        b.Fill.fillAmount = enemy.HealthNormalized;
                        b.Fill.color = U.AccentCoral;
                        float shieldN = enemy.UsesShield ? enemy.ShieldNormalized : 0f;
                        b.ShieldFill.fillAmount = shieldN;
                        b.ShieldFill.enabled = shieldN > 0.001f;
                    }
                }
                else if (chevIdx < _edgeChevrons.Count)
                {
                    // 屏幕外敌人仅用极简低饱和小箭头指示方位，无丑陋矩形贴纸！
                    Vector3 localDir = _player.transform.InverseTransformPoint(enemy.transform.position);
                    Vector2 dir2D = new Vector2(localDir.x, localDir.z).normalized;
                    if (dir2D.sqrMagnitude < 0.001f) dir2D = Vector2.down;

                    float rx = cw * 0.44f;
                    float ry = ch * 0.42f;
                    float sc = Mathf.Min(
                        Mathf.Abs(dir2D.x) > 0.001f ? rx / Mathf.Abs(dir2D.x) : 9999f,
                        Mathf.Abs(dir2D.y) > 0.001f ? ry / Mathf.Abs(dir2D.y) : 9999f);

                    var c = _edgeChevrons[chevIdx++];
                    c.Root.SetActive(true);
                    c.Rect.anchoredPosition = new Vector2(dir2D.x * sc, dir2D.y * sc);
                    float ang = Mathf.Atan2(dir2D.y, dir2D.x) * Mathf.Rad2Deg - 90f;
                    c.Rect.localRotation = Quaternion.Euler(0, 0, ang);
                    c.Img.color = isBoss ? new Color(U.AccentAmber.r, U.AccentAmber.g, U.AccentAmber.b, 0.85f)
                                         : new Color(U.AccentCoral.r, U.AccentCoral.g, U.AccentCoral.b, 0.46f);
                }
            }

            for (int i = barIdx; i < _enemyBars.Count; i++) _enemyBars[i].Root.SetActive(false);
            for (int i = chevIdx; i < _edgeChevrons.Count; i++) _edgeChevrons[i].Root.SetActive(false);
        }

        private void UpdateDamagePopups()
        {
            Camera cam = _player.PlayerCamera;
            if (cam == null) return;
            float cw = _canvasRt.rect.width;
            float ch = _canvasRt.rect.height;

            for (int i = 0; i < _popupPool.Count; i++)
            {
                var p = _popupPool[i];
                if (!p.Active) continue;

                p.TimeLeft -= Time.deltaTime;
                p.WorldPos += Vector3.up * (1.25f * Time.deltaTime);
                if (p.TimeLeft <= 0f)
                {
                    p.Active = false;
                    p.Label.gameObject.SetActive(false);
                    continue;
                }

                Vector3 vp = cam.WorldToViewportPoint(p.WorldPos);
                if (vp.z <= 0f)
                {
                    p.Label.enabled = false;
                    continue;
                }

                p.Label.enabled = true;
                float a = Mathf.Clamp01(p.TimeLeft / p.MaxTime);
                p.Label.color = new Color(p.BaseColor.r, p.BaseColor.g, p.BaseColor.b, a);
                p.Rect.anchoredPosition = new Vector2((vp.x - 0.5f) * cw, (vp.y - 0.5f) * ch);
            }
        }

        private void UpdateInteractAndToast()
        {
            var nearCore = MonsterCorePickup.NearestToPlayer;
            bool nearChest = _room.IsNearChest;
            _interactPromptRoot.SetActive(nearCore != null || nearChest);
            if (nearCore != null)
            {
                string key = CyberSettings.FormatKey(CyberSettings.InteractKey);
                var sp = nearCore.Spec;
                string slotTag = sp.Slot == CoreSlotKind.Elite ? "精英槽" : "小怪槽";
                SetTextIfChanged(_interactPromptText, $"按 [{key}] 拔取【{sp.DisplayName}】({slotTag}) · {sp.EffectDesc}");
            }
            else if (nearChest)
            {
                string key = CyberSettings.FormatKey(CyberSettings.InteractKey);
                SetTextIfChanged(_interactPromptText, _room.IsChestOpened
                    ? $"按  [{key}]  重开军械箱 · 更换 T2 武器"
                    : $"按  [{key}]  开启军械箱 · T2 武器三选一");
            }

            if (_room.RifleBannerTimer > 0f && !string.IsNullOrEmpty(_room.LastPickedWeaponName))
            {
                _toastRoot.SetActive(true);
                Color ac = _pistol.ActiveSpec.AccentColor;
                _toastAccentLine.color = ac;
                _toastTitleText.color = ac;
                _toastTitleText.text = $"已装备  ·  {_room.LastPickedWeaponName} [T2]";
                _toastSubText.text = "滚轮随时切换武器 · 穿过北侧观景走廊进入 2 号琥珀冷却甲板";
            }
            else if (_room.Stage == ArenaStage.SecondCorridorUnlocked)
            {
                _toastRoot.SetActive(true);
                _toastAccentLine.color = U.AccentAmber;
                _toastTitleText.color = U.AccentAmber;
                _toastTitleText.text = "DECK 2 CLEARED  //  护盾与生命已补满";
                _toastSubText.text = "穿过北侧气密门进入核心反应堆厅，迎战 AEGIS-09！";
            }
            else if (_room.Stage == ArenaStage.CorridorUnlocked && !_room.IsChestOpened)
            {
                _toastRoot.SetActive(true);
                _toastAccentLine.color = U.AccentMint;
                _toastTitleText.color = U.AccentMint;
                _toastTitleText.text = "ROOM 1 CLEARED  //  北侧气密门已解锁";
                _toastSubText.text = "前往大厅中央开启军械补给箱，领取 T2 高阶武器后前往 2 号冷却甲板";
            }
            else
            {
                _toastRoot.SetActive(false);
            }
        }

    }
}
