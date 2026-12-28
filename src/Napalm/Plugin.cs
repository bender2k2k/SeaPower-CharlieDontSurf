using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Napalm
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.silvio.seapower.napalm", Name = "Napalm", Version = "1.0.0";
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<float> LandSeconds, WaterSeconds, BurnPower, FireScale;
        internal static ConfigEntry<string> BlastEffect, FireEffect;
        internal static ConfigEntry<int> MaxFires;
        static StreamWriter _file;

        void Awake()
        {
            Enabled = Config.Bind("General", "Enabled", true, "Fire bombs leave a burning strip. Off: they are plain bombs.");
            LandSeconds = Config.Bind("Fire", "SecondsOnLand", 80f, "How long the strip burns ashore (game seconds).");
            WaterSeconds = Config.Bind("Fire", "SecondsOnWater", 30f, "How long it burns on the water.");
            BurnPower = Config.Bind("Fire", "BurnPower", 1.6f, "Damage of the fire to what stands in it, every four seconds (warhead power of the game).");
            BlastEffect = Config.Bind("Look", "BlastEffectClass", "LargeShipHitExplosion", "Effect class (effects/effects.ini) of the fireballs rolling forward.");
            FireEffect = Config.Bind("Look", "FireEffectClass", "OilTankFire", "Effect class of the fire that goes on burning.");
            FireScale = Config.Bind("Look", "FireScale", 1f, "Size of the fires.");
            MaxFires = Config.Bind("Look", "MaxFires", 48, "No more than this many fires seen at once (the damage goes on without them).");
            try
            {
                string dir = Path.Combine(Paths.BepInExRootPath, "Napalm"); Directory.CreateDirectory(dir);
                _file = new StreamWriter(Path.Combine(dir, "Napalm.log"), false) { AutoFlush = true };
            }
            catch { }
            Fires.Install(new Harmony(Guid));
            var go = new GameObject("Napalm_Runner") { hideFlags = HideFlags.HideAndDontSave }; DontDestroyOnLoad(go); go.AddComponent<Runner>();
            Log(Name + " " + Version + " loaded"); Logger.LogWarning(Name + " " + Version + " loaded");
        }

        internal static void Log(string m) { try { _file?.WriteLine(DateTime.Now.ToString("HH:mm:ss") + " " + m); } catch { } }
    }
}
