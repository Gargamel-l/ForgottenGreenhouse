using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Wish;

namespace ForgottenGreenhouse
{
    internal sealed class GreenhouseWeather : IDisposable
    {
        private static readonly FieldInfo[] Emitters =
        {
            ParticleField("curRainParticles"), ParticleField("curSnowParticles"),
            ParticleField("curFogParticles"), ParticleField("curWindParticles")
        };
        private static readonly FieldInfo[] WeatherAudio =
        {
            ParticleField("rainAudio"), ParticleField("muffledRainAudio"),
            ParticleField("windAudio"), ParticleField("barrenWindAudio"), ParticleField("foggyWindAudio")
        };
        private static readonly FieldInfo RainOverlay = ParticleField("rainOverlay");
        private static readonly FieldInfo FrostOverlay = ParticleField("frostOverlay");

        private readonly bool outdoors;
        private readonly Vector3 center;
        private readonly Dictionary<GameObject, Vector3> moved = new Dictionary<GameObject, Vector3>();
        private readonly HashSet<GameObject> hidden = new HashSet<GameObject>();
        private readonly HashSet<AudioSource> muted = new HashSet<AudioSource>();
        private PlayerParticles particles;
        private int previousWeather = -1;

        internal GreenhouseWeather(bool outdoors, Vector3 center)
        {
            this.outdoors = outdoors;
            this.center = center;
        }

        internal void Update(Player player)
        {
            if (particles == null) particles = player.GetComponent<PlayerParticles>();
            DayCycle cycle = DayCycle.Instance;
            if (particles == null || cycle == null) return;

            int weather = WeatherState(cycle.Season, cycle.Raining, cycle.LightSnow, cycle.Foggy, cycle.Windy,
                Settings.DisableSeasonalParticleEffects, Settings.WeatherOverlays);
            if (previousWeather >= 0 && previousWeather != weather)
            {
                RestoreNativeEffects();
                particles.SetWeatherEffects();
            }
            previousWeather = weather;

            // Native precipitation is centered on ForestA. Move the live effect with its original height.
            foreach (FieldInfo field in Emitters)
            {
                var effect = (GameObject)field.GetValue(particles);
                if (effect == null) continue;
                if (outdoors)
                {
                    if (!effect.activeSelf || moved.ContainsKey(effect)) continue;
                    Vector3 origin = effect.transform.position;
                    moved.Add(effect, origin);
                    MoveEmitter(effect, new Vector3(center.x, center.y, origin.z));
                }
                else Hide(effect);
            }

            if (outdoors) return;

            Hide((GameObject)FrostOverlay.GetValue(particles));
            var overlays = (GameObject[])RainOverlay.GetValue(particles);
            if (overlays != null)
                foreach (GameObject overlay in overlays) Hide(overlay);
            foreach (FieldInfo field in WeatherAudio)
            {
                var source = (AudioSource)field.GetValue(particles);
                if (source == null || source.mute) continue;
                muted.Add(source);
                source.mute = true;
            }
        }

        private static FieldInfo ParticleField(string name)
        {
            return AccessTools.Field(typeof(PlayerParticles), name);
        }

        private static int WeatherState(Season season, bool rain, bool snow, bool fog, bool wind,
            bool particlesDisabled, bool overlaysEnabled)
        {
            return (int)season | (rain ? 4 : 0) | (snow ? 8 : 0) | (fog ? 16 : 0) | (wind ? 32 : 0)
                | (particlesDisabled ? 64 : 0) | (overlaysEnabled ? 128 : 0);
        }

        private void Hide(GameObject effect)
        {
            if (effect == null || !effect.activeSelf) return;
            hidden.Add(effect);
            effect.SetActive(false);
        }

        private static void MoveEmitter(GameObject effect, Vector3 position)
        {
            effect.transform.position = position;
            foreach (ParticleSystem system in effect.GetComponentsInChildren<ParticleSystem>(true))
                system.Clear(false);
        }

        private void RestoreNativeEffects()
        {
            foreach (var effect in moved)
                if (effect.Key != null) MoveEmitter(effect.Key, effect.Value);
            foreach (GameObject effect in hidden)
                if (effect != null) effect.SetActive(true);
            foreach (AudioSource source in muted)
                if (source != null) source.mute = false;

            moved.Clear();
            hidden.Clear();
            muted.Clear();
        }

        public void Dispose()
        {
            RestoreNativeEffects();
        }
    }
}
