using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SeaPower;
using UnityEngine;

namespace Napalm
{
    /// <summary>What the game does not have: a bomb of ours (nap_*) leaves a strip that burns on and hurts, with the game's own damage model, what is in it.</summary>
    internal static class Fires
    {
        const float M = 0.0148809375f, Metres = 67.200066f, Tick = 4f;

        sealed class Fire
        {
            public GeoPosition At; public Vector3[] P; public Strip.Point[] S; public GameObject[] G; public bool[] Blast; public float T, Next = 1.5f, Seconds, Radius; public Vector3 Dir; public AmmunitionParameters Ap; public ObjectBase From; public bool Water; public int Lost;
        }

        static readonly List<Fire> All = new List<Fire>();
        static readonly Dictionary<string, AmmunitionParameters> Burn = new Dictionary<string, AmmunitionParameters>();
        static readonly System.Random Rnd = new System.Random();
        static readonly MethodInfo Clone = AccessTools.Method(typeof(object), "MemberwiseClone");
        static readonly FieldInfo BlastAp = AccessTools.Field(typeof(Blastzone), "_ap"), Malfunction = AccessTools.Field(typeof(WeaponBase), "_warheadMalfunction"), Launched = AccessTools.Field(typeof(WeaponBase), "_isLaunched");
        static bool _morning;

        public static void Install(Harmony h)
        {
            void Patch(Type t, string m, string pre, string post)
            {
                try
                {
                    MethodInfo o = AccessTools.Method(t, m); if (o == null) { Plugin.Log("Not found: " + t.Name + "." + m); return; }
                    h.Patch(o, pre != null ? new HarmonyMethod(typeof(Fires), pre) : null, post != null ? new HarmonyMethod(typeof(Fires), post) : null);
                }
                catch (Exception e) { Plugin.Log("Patch " + m + ": " + e.Message); }
            }
            Patch(typeof(WeaponBase), "CreateDesctructionEffects", nameof(Hit), null);
            Patch(typeof(Blastzone), "CreateExplosion", nameof(SetFire), null);
            Patch(typeof(Bomb), "OnFixedUpdate", null, nameof(Tumble));
        }

        static bool Ours(AmmunitionParameters ap) => ap != null && ap._ammunitionFileName != null && ap._ammunitionFileName.StartsWith("nap_", StringComparison.OrdinalIgnoreCase);

        public static void Reset() { All.Clear(); Burn.Clear(); _morning = false; }

        /// <summary>A direct hit sets the ship on fire.</summary>
        static void SetFire(Blastzone __instance)
        {
            try { var ap = (AmmunitionParameters)BlastAp.GetValue(__instance); if (Ours(ap) && ap._addFire == 0) ap._addFire = 2; } catch { }
        }

        /// <summary>No fins: the can tumbles as it falls.</summary>
        static void Tumble(Bomb __instance)
        {
            try
            {
                if (!(bool)Launched.GetValue(__instance) || __instance.IsDestroyed || !Ours(__instance._ap) || GameTime.IsPaused()) return;
                GameObject g = __instance._weaponInstance?._mainMesh; if (g != null) g.transform.Rotate(new Vector3(260f, 0f, 35f) * GameTime.fixedDeltaTime, Space.Self);
            }
            catch { }
        }

        static float Ground(Vector3 p)
        {
            try { float h = TerrainUtils.GetHeightAt(Utils.worldPositionFromUnityToLongLat(p, Globals._currentCenterTile)); return h < -70f ? -1f : h; } catch { return -1f; }
        }

        static void Hit(WeaponBase __instance, Vector3 position, Quaternion rotation)
        {
            try
            {
                if (!Plugin.Enabled.Value || !(__instance is Bomb) || !Ours(__instance._ap) || Malfunction != null && (bool)Malfunction.GetValue(__instance)) return;
                Vector3 v = __instance._velocityVecInUnity, dir = new Vector3(v.x, 0f, v.z); if (dir.sqrMagnitude < 1e-8f) dir = rotation * Vector3.forward; dir.y = 0f; dir.Normalize();
                Vector3 right = new Vector3(dir.z, 0f, -dir.x), at = new Vector3(position.x, 0f, position.z);
                float slope = v.sqrMagnitude > 1e-8f ? Mathf.Atan2(-v.y, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg : 30f, ground = Ground(at); bool water = ground <= 0f;
                if (position.y - Mathf.Max(0f, ground) > 60f * M) return;                    // shot down in the air
                float kg = __instance._ap._massInKg;
                var f = new Fire { At = Utils.worldPositionFromUnityToLongLat(at, Globals._currentCenterTile), Dir = dir, Water = water, From = __instance._launchPlatform, Seconds = water ? Plugin.WaterSeconds.Value : Plugin.LandSeconds.Value, Ap = BurnOf(__instance._ap), Radius = 15f * Mathf.Pow(kg / 340f, 1f / 3f) };
                f.S = Strip.Lay(slope, __instance._velocityInKnots, kg, water, Rnd); f.P = new Vector3[f.S.Length]; f.G = new GameObject[f.S.Length]; f.Blast = new bool[f.S.Length];
                for (int i = 0; i < f.S.Length; i++)
                {
                    Vector3 p = (dir * f.S[i].Along + right * f.S[i].Side) * M; f.P[i] = p; f.P[i].y = Mathf.Max(0f, Ground(at + p));
                }
                All.Add(f);
                Plugin.Log($"{__instance._ap._ammunitionFileName}: {f.S.Length} fires on {(water ? "water" : "land")}, slope {slope:0} deg, {__instance._velocityInKnots:0} kn");
                Smell(__instance._launchPlatform);
            }
            catch (Exception e) { Plugin.Log("Hit: " + e); }
        }

        static void Smell(ObjectBase from)
        {
            if (_morning || from == null || !from.IsPlayerObject) return;
            try
            {
                int h = Singleton<SeaPower.Environment>.Instance.TimeZoneAdjustedHour; if (h < 5 || h > 9) return;
                _morning = true; Globals._mainGameViewModel?.RaiseAlert(from, "You can smell it from here. In the morning, too.");
            }
            catch { }
        }

        /// <summary>The fire as a weapon: the bomb's own data with little power, no crater, and it sets ships alight.</summary>
        static AmmunitionParameters BurnOf(AmmunitionParameters ap)
        {
            if (Burn.TryGetValue(ap._ammunitionFileName, out AmmunitionParameters b)) return b;
            b = (AmmunitionParameters)Clone.Invoke(ap, null);
            b._warheadPower = Plugin.BurnPower.Value; b._warheadDudPower = 0f; b._impactSizeUnity = 15f * M; b._addFire = 1; b._groundDecalClass = ""; b._decalClass = ""; b._displayedName = "Napalm";
            return Burn[ap._ammunitionFileName] = b;
        }

        static GameObject Spawn(string cls, Vector3 at, float yaw, float scale)
        {
            EffectsManager em = Singleton<EffectsManager>.Instance; GameObject pre = em.getRandomEffectFromClass(cls); if (pre == null) return null;
            GameObject g = em.SpawnEffectObject(pre, at, Quaternion.Euler(0f, yaw, 0f)); if (g == null) return null;
            g.transform.SetParent(null); if (Mathf.Abs(scale - 1f) > 0.01f) g.transform.localScale = Vector3.one * scale;
            ParticleUtils.SetAutoDestroyAndCustomWorldSpace(g); em._activeEffectsForRelocation.Add(g); em._spawnedEffects.Add(g); em.PlayEffectAudio(g, pre); return g;
        }

        /// <summary>A stick of cans: one big fire for each spot, and never more than the graphics can bear.</summary>
        static bool Room(Vector3 p)
        {
            int n = 0;
            foreach (Fire f in All) foreach (GameObject g in f.G)
            {
                if (g == null) continue; if (++n >= Plugin.MaxFires.Value) return false;
                Vector3 d = g.transform.position - p; d.y = 0f; if (d.sqrMagnitude < 81f * M * M) return false;
            }
            return true;
        }

        /// <summary>Effects are used again by the game when they end: ours only while it is where we put it.</summary>
        static bool Still(GameObject g, Vector3 p) => g.activeInHierarchy && (g.transform.position - p).sqrMagnitude < 4f * 4f * M * M * 4f;

        static void Stop(GameObject g)
        {
            if (g == null) return;
            // the smoke drifts away and the game takes the object back by itself
            foreach (ParticleSystem p in g.GetComponentsInChildren<ParticleSystem>(true)) p.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        public static void Update(float dt, List<ObjectBase> units)
        {
            for (int k = All.Count - 1; k >= 0; k--)
            {
                Fire f = All[k]; f.T += dt; Vector3 o = f.At.ToUnity(); o.y = 0f; int n = f.P.Length; float yaw = Mathf.Atan2(f.Dir.x, f.Dir.z) * Mathf.Rad2Deg; bool any = false;
                for (int i = 0; i < n; i++)
                {
                    if (!f.Blast[i] && f.T >= f.S[i].Delay)
                    {
                        f.Blast[i] = true; if (i > 0) Spawn(Plugin.BlastEffect.Value, o + f.P[i], yaw, 0.8f + 0.5f * (float)Rnd.NextDouble());
                        if (Room(o + f.P[i])) f.G[i] = Spawn(Plugin.FireEffect.Value, o + f.P[i], (float)Rnd.NextDouble() * 360f, Plugin.FireScale.Value * (0.8f + 0.4f * (float)Rnd.NextDouble()));
                    }
                    bool burns = Strip.Burning(f.T, f.Seconds, i, n); any |= burns;
                    if (f.G[i] != null && !Still(f.G[i], o + f.P[i])) { f.G[i] = null; f.Lost++; if (burns && f.Lost < 60) f.G[i] = Spawn(Plugin.FireEffect.Value, o + f.P[i], (float)Rnd.NextDouble() * 360f, Plugin.FireScale.Value); }
                    if (!burns && f.G[i] != null) { Stop(f.G[i]); f.G[i] = null; }
                }
                if (!any) { All.RemoveAt(k); continue; }
                if (f.T >= f.Next) { f.Next = f.T + Tick; Hurt(f, o, units); }
            }
        }

        /// <summary>The game is asked for damage only where something stands in the fire.</summary>
        static void Hurt(Fire f, Vector3 o, List<ObjectBase> units)
        {
            for (int i = 0; i < f.P.Length; i++)
            {
                if (!Strip.Burning(f.T, f.Seconds, i, f.P.Length)) continue; Vector3 p = o + f.P[i]; bool near = false;
                for (int u = 0; u < units.Count && !near; u++)
                {
                    ObjectBase b = units[u]; if (b == null || b.IsDestroyed || !(b is Vessel || b is LandUnit)) continue;
                    Vector3 d = b.transform.position - p; d.y = 0f; float r = (f.Radius + 0.5f * Mathf.Max(20f, b._obp != null ? b._obp._length : 20f)) * M; near = d.sqrMagnitude < r * r;
                }
                if (near) new Blastzone(f.Ap, p + Vector3.up * (1.5f * M), f.Dir, f.From != null ? f.From : null).CreateExplosion();
            }
        }
    }

    internal sealed class Runner : MonoBehaviour
    {
        object _mission; bool _live; float _err;
        void Update()
        {
            try
            {
                ObjectsManager om = Singleton<ObjectsManager>.InstanceExists() ? Singleton<ObjectsManager>.Instance : null;
                bool live = om != null && om._listOfAllUnits != null && om._listOfAllUnits.Count > 0 && Globals._mainGameViewModel != null;
                if (!live || Globals._playerTaskforce != _mission) { if (_live || live) Fires.Reset(); _live = live; _mission = live ? Globals._playerTaskforce : null; if (!live) return; }
                float dt = GameTime.deltaTime; if (dt > 0f && !GameTime.IsPaused()) Fires.Update(dt, om._listOfAllUnits);
            }
            catch (Exception e) { if (Time.unscaledTime > _err) { _err = Time.unscaledTime + 10f; Plugin.Log("Runner: " + e); } }
        }
    }
}
