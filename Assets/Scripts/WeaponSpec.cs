using UnityEngine;

namespace CyberKnight
{
    public enum WeaponKind
    {
        Pistol = 0,
        PulseRifle = 1,
        PlasmaShotgun = 2,
        RailSniper = 3
    }

    public struct WeaponSpec
    {
        public WeaponKind Kind;
        public string CodeName;
        public string DisplayName;
        public string TierTag;
        public string RoleSummary;
        public int DamagePerPellet;
        public int PelletCount;
        public float FireRate;
        public int MaxAmmo;
        public float ReloadDuration;
        public float HipSpread;
        public float AdsSpread;
        public float AdsFovDrop;
        public bool Piercing;
        public Color AccentColor;
    }

    public static class WeaponCatalog
    {
        public static WeaponSpec GetSpec(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.PulseRifle:
                    return new WeaponSpec
                    {
                        Kind = WeaponKind.PulseRifle,
                        CodeName = "PULSE RIFLE",
                        DisplayName = "赛博脉冲步枪",
                        TierTag = "T2",
                        RoleSummary = "30发全自动高射速 · 瞄准零散射持续压制",
                        DamagePerPellet = 14,
                        PelletCount = 1,
                        FireRate = 0.085f,
                        MaxAmmo = 30,
                        ReloadDuration = 1.15f,
                        HipSpread = 0.011f,
                        AdsSpread = 0f,
                        AdsFovDrop = 20f,
                        Piercing = false,
                        AccentColor = CyberMaterials.PaletteViolet
                    };
                case WeaponKind.PlasmaShotgun:
                    return new WeaponSpec
                    {
                        Kind = WeaponKind.PlasmaShotgun,
                        CodeName = "PLASMA SHOTGUN",
                        DisplayName = "等离子霰弹枪",
                        TierTag = "T2",
                        RoleSummary = "7连发炽橙散射 · 对护盾1.5×破盾 · 瞄准收束",
                        DamagePerPellet = 11,
                        PelletCount = 7,
                        FireRate = 0.62f,
                        MaxAmmo = 6,
                        ReloadDuration = 1.25f,
                        HipSpread = 0.048f,
                        AdsSpread = 0.024f,
                        AdsFovDrop = 14f,
                        Piercing = false,
                        AccentColor = CyberMaterials.PaletteOrange
                    };
                case WeaponKind.RailSniper:
                    return new WeaponSpec
                    {
                        Kind = WeaponKind.RailSniper,
                        CodeName = "RAIL SNIPER",
                        DisplayName = "电磁轨炮",
                        TierTag = "T2",
                        RoleSummary = "点射速发 / 长按1~3s电磁蓄力贯穿(每穿1敌-10%伤)",
                        DamagePerPellet = 55,
                        PelletCount = 1,
                        FireRate = 0.52f,
                        MaxAmmo = 5,
                        ReloadDuration = 1.35f,
                        HipSpread = 0.008f,
                        AdsSpread = 0f,
                        AdsFovDrop = 28f,
                        Piercing = false,
                        AccentColor = CyberMaterials.PaletteGold
                    };
                default:
                    return new WeaponSpec
                    {
                        Kind = WeaponKind.Pistol,
                        CodeName = "CYBER PISTOL",
                        DisplayName = "赛博手枪",
                        TierTag = "T1",
                        RoleSummary = "轻便精准初始配枪 · 稳定点射",
                        DamagePerPellet = 20,
                        PelletCount = 1,
                        FireRate = 0.15f,
                        MaxAmmo = 12,
                        ReloadDuration = 1.0f,
                        HipSpread = 0f,
                        AdsSpread = 0f,
                        AdsFovDrop = 14f,
                        Piercing = false,
                        AccentColor = CyberMaterials.PaletteCyan
                    };
            }
        }

    }
}
