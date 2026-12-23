using System.Collections.Generic;
using UnityEngine;
using IranHighway.Core;

namespace IranHighway.World
{
    /// <summary>
    /// Keeps a fixed ring of road segments around the player. Segments behind the player are
    /// moved in front, so the highway looks endless and memory stays constant.
    /// </summary>
    public class RoadSystem : MonoBehaviour
    {
        readonly List<RoadSegment> _segments = new List<RoadSegment>();
        Transform _player;
        float _furthestEndZ;
        int _nextIndex;
        System.Random _rng = new System.Random(20241223);

        public int SegmentCount { get; private set; }
        public float TotalLength => SegmentCount * RoadLayout.SegmentLength;

        Transform _holder;
        QualityPreset _quality = QualityPreset.High;

        public void Initialize(Transform player, QualityPreset quality, float startZ = -60f)
        {
            _player = player;
            _quality = quality;
            SegmentCount = QualityProfile.SegmentCount(quality);

            if (_holder == null)
            {
                _holder = new GameObject("Highway").transform;
                _holder.SetParent(transform, false);
            }
            var holder = _holder;

            float z = startZ;
            for (int i = 0; i < SegmentCount; i++)
            {
                _segments.Add(new RoadSegment(holder, z, _nextIndex++, _rng, quality));
                _furthestEndZ = z + RoadLayout.SegmentLength;
                z += RoadLayout.SegmentLength;
            }
        }

        /// <summary>Rebuilds the ring, for example after a graphics quality change.</summary>
        public void Rebuild(QualityPreset quality)
        {
            for (int i = 0; i < _segments.Count; i++)
                if (_segments[i].Root != null) Destroy(_segments[i].Root);
            _segments.Clear();
            _nextIndex = 0;
            float start = _player != null ? _player.position.z - RoadLayout.SegmentLength : -60f;
            Initialize(_player, quality, start);
        }

        void Update()
        {
            if (_player == null || _segments.Count == 0) return;
            float playerZ = _player.position.z;
            float recycleBehind = playerZ - RoadLayout.SegmentLength;

            // move every segment that is fully behind the player to the far end
            for (int i = 0; i < _segments.Count; i++)
            {
                var seg = _segments[i];
                if (seg.EndZ < recycleBehind)
                {
                    seg.SetStartZ(_furthestEndZ);
                    _furthestEndZ += RoadLayout.SegmentLength;
                    seg.Root.name = "RoadSegment_" + (_nextIndex++);
                }
            }
        }
    }

    /// <summary>Sky, sun, fog, ambient light and the distant mountain ring.</summary>
    public class EnvironmentSetup : MonoBehaviour
    {
        Transform _player;
        Transform _horizon;
        Transform _farGround;
        Light _sun;

        public Light Sun => _sun;

        QualityPreset _quality = QualityPreset.High;

        public void Initialize(Transform player, QualityPreset quality)
        {
            _player = player;
            _quality = quality;
            MaterialLibrary.Initialize();

            // Sky with sun disc and realistic haze.
            var skyMat = new Material(Shader.Find("Skybox/Procedural")) { name = "IranHighwaySky" };
            skyMat.SetFloat("_SunSize", 0.045f);
            skyMat.SetFloat("_SunSizeConvergence", 5f);
            skyMat.SetFloat("_AtmosphereThickness", 1.15f);
            skyMat.SetColor("_SkyTint", new Color(0.52f, 0.60f, 0.72f));
            skyMat.SetColor("_GroundColor", new Color(0.42f, 0.38f, 0.32f));
            skyMat.SetFloat("_Exposure", 1.15f);
            RenderSettings.skybox = skyMat;

            // Late afternoon sun from the right side of the road.
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            sunGo.transform.rotation = Quaternion.Euler(34f, 118f, 0f);
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.color = new Color(1f, 0.955f, 0.87f);
            _sun.intensity = 1.45f;
            _sun.shadows = QualityProfile.RealTimeShadows(quality) ? LightShadows.Soft : LightShadows.None;
            _sun.shadowStrength = 0.82f;
            _sun.shadowBias = 0.035f;
            _sun.shadowNormalBias = 0.35f;
            RenderSettings.sun = _sun;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.58f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.40f, 0.40f, 0.37f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.19f, 0.16f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.85f;

            ApplyRenderQuality(quality);
            BuildHorizon();
            BuildFarGround();
        }

        public void ApplyRenderQuality(QualityPreset quality)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.70f, 0.74f, 0.80f);
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = QualityProfile.FogEnd(quality);

            QualitySettings.shadowDistance = QualityProfile.ShadowDistance(quality);
            QualitySettings.shadowCascades = quality == QualityPreset.High ? 4 : 2;
            QualitySettings.antiAliasing = QualityProfile.AntiAliasing(quality);
            QualitySettings.pixelLightCount = quality == QualityPreset.High ? 4 : 2;
            QualitySettings.lodBias = quality == QualityPreset.High ? 1.6f : 1f;
            if (_sun != null)
                _sun.shadows = QualityProfile.RealTimeShadows(quality) ? LightShadows.Soft : LightShadows.None;
        }

        /// <summary>Re-applies quality after the player changes it in the menu.</summary>
        public void Rebuild(QualityPreset quality)
        {
            _quality = quality;
            if (_horizon != null) Destroy(_horizon.gameObject);
            if (_farGround != null) Destroy(_farGround.gameObject);
            BuildHorizon();
            BuildFarGround();
            ApplyRenderQuality(quality);
        }

        void BuildHorizon()
        {
            var mb = new MeshBuilder();
            const int spikes = 96;
            const float radius = 1150f;
            var rng = new System.Random(99);
            for (int i = 0; i < spikes; i++)
            {
                float a0 = (float)i / spikes * Mathf.PI * 2f;
                float a1 = (float)(i + 1) / spikes * Mathf.PI * 2f;
                float h0 = 60f + (float)rng.NextDouble() * 150f;
                float h1 = 60f + (float)rng.NextDouble() * 150f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, -20f, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, -20f, Mathf.Sin(a1) * radius);
                Vector3 t0 = p0 + Vector3.up * (h0 + 20f);
                Vector3 t1 = p1 + Vector3.up * (h1 + 20f);
                mb.AddTriangle(p0, p1, t1, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1));
                mb.AddTriangle(p0, t1, t0, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 1));
            }
            var go = BuildUtil.CreateMeshObject("Horizon", transform, mb.Build("HorizonMesh"), MaterialLibrary.Mountain, false);
            var mr = go.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _horizon = go.transform;
        }

        void BuildFarGround()
        {
            var mb = new MeshBuilder();
            mb.AddQuad(new Vector3(-1500f, -0.4f, -1500f), new Vector3(1500f, -0.4f, -1500f),
                       new Vector3(1500f, -0.4f, 1500f), new Vector3(-1500f, -0.4f, 1500f), 0.01f);
            var go = BuildUtil.CreateMeshObject("FarGround", transform, mb.Build("FarGroundMesh"), MaterialLibrary.Ground, false);
            _farGround = go.transform;
        }

        void LateUpdate()
        {
            if (_player == null) return;
            Vector3 p = _player.position;
            if (_horizon != null) _horizon.position = new Vector3(0f, 0f, p.z);
            if (_farGround != null) _farGround.position = new Vector3(0f, 0f, p.z);
            if (_sun != null)
            {
                // Keep the shadow frustum near the player.
                _sun.transform.position = new Vector3(p.x - 40f, 60f, p.z - 40f);
            }
        }
    }
}
