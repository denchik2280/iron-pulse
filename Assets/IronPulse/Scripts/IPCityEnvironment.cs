using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace IronPulse
{
    /// <summary>Smoke-filled urban daylight, fire bounce and the infected nest's cold interior.</summary>
    public sealed class IPCityEnvironment : MonoBehaviour
    {
        public const string RigName = "IronPulse // Infected city lighting";
        public const float ExposureEV = 9f;

        public static void Configure()
        {
            var existing = Object.FindFirstObjectByType<IPCityEnvironment>();
            var rig = existing ? existing.gameObject : new GameObject(RigName);
            if (!rig.GetComponent<IPCityEnvironment>()) rig.AddComponent<IPCityEnvironment>();
            foreach (var source in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (source.gameObject.scene == rig.scene && !source.transform.IsChildOf(rig.transform) &&
                    !source.GetComponentInParent<IPPlayer>()) source.enabled = false;

            var sun = Lamp(rig.transform, "01 | Ash-filtered sun", LightType.Directional,
                new Vector3(-22, 35, -20), new Vector3(31, -30, 0), new Color(1f, .76f, .55f), 10800, 160, true);
            sun.GetComponent<HDAdditionalLightData>().angularDiameter = 1.8f;
            Lamp(rig.transform, "02 | Blue grey urban fill", LightType.Directional,
                new Vector3(20, 35, 20), new Vector3(64, 145, 0), new Color(.42f, .54f, .66f), 2300, 160, false);

            Spot(rig.transform, "03 | Parking flood", new Vector3(-15, 14, -8), new Vector3(0, 1, 1),
                new Color(1f, .76f, .56f), 106000, 40, 86, true);
            Spot(rig.transform, "04 | Fallen hotel flood", new Vector3(15, 12, 14), new Vector3(5, 3, 18),
                new Color(1f, .67f, .46f), 78000, 38, 88, true);
            Spot(rig.transform, "05 | Living nest downlight", new Vector3(0, 16, 20), new Vector3(0, 3, 16),
                new Color(1f, .57f, .30f), 85000, 38, 105, true);

            Lamp(rig.transform, "06 | Nest violet cavity", LightType.Point, new Vector3(0, 5.2f, 18),
                Vector3.zero, new Color(.45f, .10f, 1f), 1500, 10, false);
            Lamp(rig.transform, "07 | Broken blue conduit", LightType.Point, new Vector3(4.8f, 2.1f, 17),
                Vector3.zero, new Color(.12f, .68f, 1f), 650, 10, false);
            Lamp(rig.transform, "08 | Parking lower emergency lamp", LightType.Point, new Vector3(-16, 2.7f, 1),
                Vector3.zero, new Color(.14f, .55f, .70f), 620, 11, false);
            Lamp(rig.transform, "09 | Parking upper emergency lamp", LightType.Point, new Vector3(-16, 2.7f, 10),
                Vector3.zero, new Color(.13f, .47f, .65f), 520, 10, false);
            Lamp(rig.transform, "10 | Entry overcast bounce", LightType.Point, new Vector3(0, 5.5f, -34),
                Vector3.zero, new Color(.70f, .77f, .80f), 1400, 16, false);
            Lamp(rig.transform, "11 | West wreck fire", LightType.Point, new Vector3(-22, 1.4f, -15),
                Vector3.zero, new Color(1f, .31f, .075f), 1550, 13, false);
            Lamp(rig.transform, "12 | Intersection fire", LightType.Point, new Vector3(12, 1.4f, 7),
                Vector3.zero, new Color(1f, .26f, .055f), 1450, 12, false);
            Lamp(rig.transform, "13 | Hotel rupture fire", LightType.Point, new Vector3(25, 1.5f, 17),
                Vector3.zero, new Color(1f, .30f, .065f), 1850, 14, false);
            Lamp(rig.transform, "14 | Lava fissure spill", LightType.Point, new Vector3(-8.5f, 1.7f, 28),
                Vector3.zero, new Color(1f, .23f, .035f), 2200, 16, false);
        }

        static void Spot(Transform rig, string name, Vector3 position, Vector3 target,
            Color color, float intensity, float range, float angle, bool shadows)
        {
            var light = Lamp(rig, name, LightType.Spot, position,
                Quaternion.LookRotation(target - position).eulerAngles, color, intensity, range, shadows);
            light.spotAngle = angle;
            light.GetComponent<HDAdditionalLightData>().SetSpotAngle(angle, 72);
        }

        static Light Lamp(Transform rig, string name, LightType type, Vector3 position, Vector3 euler,
            Color color, float intensity, float range, bool shadows)
        {
            var found = rig.Find(name);
            var go = found ? found.gameObject : new GameObject(name);
            go.transform.SetParent(rig, false); go.transform.localPosition = position; go.transform.localEulerAngles = euler;
            var light = go.GetComponent<Light>(); if (!light) light = go.AddComponent<Light>();
            light.type = type; light.color = color; light.range = range; light.enabled = true;
            light.useColorTemperature = false; light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = .92f; light.bounceIntensity = 1f;
            var hd = go.GetComponent<HDAdditionalLightData>(); if (!hd) hd = go.AddComponent<HDAdditionalLightData>();
            light.lightUnit = type == LightType.Directional ? LightUnit.Lux : LightUnit.Candela;
            light.intensity = intensity; light.useColorTemperature = false;
            hd.SetShadowResolution(type == LightType.Directional ? 2048 : 1024);
            hd.SetShadowUpdateMode(ShadowUpdateMode.EveryFrame);
            hd.shadowDimmer = .92f; hd.normalBias = .2f; hd.slopeBias = .45f;
            hd.shadowNearPlane = .12f; hd.fadeDistance = range; hd.shapeRadius = .22f;
            hd.affectsVolumetric = false;
            hd.useContactShadow.useOverride = true; hd.useContactShadow.@override = shadows;
            return light;
        }

        public static void ConfigureVolume(VolumeProfile profile)
        {
            if (!profile) return;
            // The shared gameplay profile supplies SMAA-friendly AO and contact shadows.
            IPEnvironment.ConfigureVolume(profile);
            profile.TryGet<Exposure>(out var exposure); exposure.fixedExposure.Override(ExposureEV);
            profile.TryGet<GradientSky>(out var sky);
            sky.top.Override(new Color(.36f, .14f, .055f));
            sky.middle.Override(new Color(.62f, .30f, .11f));
            sky.bottom.Override(new Color(.115f, .105f, .11f));
            sky.exposure.Override(9.4f); sky.gradientDiffusion.Override(.85f);
            profile.TryGet<HDShadowSettings>(out var shadows); shadows.maxShadowDistance.Override(125f);
            if (!profile.TryGet<Fog>(out var fog)) fog = profile.Add<Fog>(true);
            fog.enabled.Override(true); fog.colorMode.Override(FogColorMode.ConstantColor);
            fog.color.Override(new Color(.30f, .14f, .075f));
            fog.meanFreePath.Override(230f); fog.baseHeight.Override(-3f); fog.maximumHeight.Override(38f);
            fog.maxFogDistance.Override(180f); fog.enableVolumetricFog.Override(false);
        }
    }
}
