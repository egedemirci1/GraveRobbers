using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GraveRobbers.Player
{
    /// <summary>
    /// Owner-only stamina. Sprint drains it while the player is actually moving.
    /// An empty bar stops sprint until a partial reserve returns.
    /// A camera-facing quad and a soft vignette ease in only as the bar runs out.
    /// </summary>
    public class PlayerStamina : NetworkBehaviour
    {
        static readonly int BlurIntensityId = Shader.PropertyToID("_BlurIntensity");
        static readonly int VignetteId = Shader.PropertyToID("_Vignette");

        [Header("Stamina")]
        [SerializeField] float maxStamina = 100f;
        [SerializeField] float drainPerSecond = 18.1f;
        [SerializeField, Range(0f, .5f)] float heavyLoadPenalty = .20f;
        [SerializeField] float regenPerSecond = 10f;
        [SerializeField] float restRegenPerSecond = 12f;
        [SerializeField] float seatRegenPerSecond = 15f;
        [SerializeField] float regenDelay = .8f;
        [SerializeField] float resumeAt = 25f;

        [Header("Exhaustion look")]
        [SerializeField] Shader exhaustionShader;
        [SerializeField] float effectStartNormalized = .55f;
        [SerializeField] float effectFadeInSpeed = 2.2f;
        [SerializeField] float effectFadeOutSpeed = .85f;
        [SerializeField] float maxBlurIntensity = .55f;
        [SerializeField, Range(0f, 1f)] float maxVignetteIntensity = .8f;
        [SerializeField, Range(0f, 1f)] float vignetteSmoothness = .4f;

        float _stamina;
        float _regenDelayLeft;
        bool _exhausted;
        bool _drivesEffects;
        float _effect;
        Camera _camera;
        UniversalAdditionalCameraData _cameraData;
        GameObject _overlay;
        MeshRenderer _overlayRenderer;
        Material _blurMaterial;

        public float Normalized => maxStamina <= 0.01f ? 0f : _stamina / maxStamina;
        public bool CanSprint => !_exhausted && _stamina > 0.5f;

        [ClientRpc]
        internal void ZombieHitClientRpc()
        {
            if (!IsOwner) return;
            _stamina = Mathf.Max(0, _stamina - 35f);
            _regenDelayLeft = Mathf.Max(regenDelay, 1.5f);
            if (_stamina <= .5f) _exhausted = true;
        }
        internal void RestoreAfterDeath()
        {
            if (!IsOwner) return;
            _stamina = maxStamina;
            _regenDelayLeft = _effect = 0;
            _exhausted = false;
            ApplyVisual(0);
        }

        internal bool CanSpendMelee(float cost) => IsOwner && !_exhausted && _stamina>=cost;
        internal bool TrySpendMelee(float cost)
        {
            if (!CanSpendMelee(cost)) return false;
            _stamina -= cost;
            _regenDelayLeft = regenDelay;
            _exhausted = _stamina <= .5f;
            return true;
        }

        void Awake()
        {
            _stamina = maxStamina;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (!IsOwner)
            {
                enabled = false;
                return;
            }

            _drivesEffects = true;
            _stamina = maxStamina;
            _regenDelayLeft = _effect = 0f;
            _exhausted = false;
            EnsureOverlay();
            ApplyVisual(0f);
        }

        public override void OnNetworkDespawn()
        {
            if (_drivesEffects)
            {
                ApplyVisual(0f);
                _drivesEffects = false;
            }

            DestroyOverlay();
            base.OnNetworkDespawn();
        }

        void OnDisable()
        {
            if (_drivesEffects)
                ApplyVisual(0f);
        }

        /// <summary>
        /// Owner movement tick. Pass true only on a frame that actually sprints.
        /// </summary>
        public void TickSprint(bool sprinting, bool moving, bool crouched, bool seated, float load)
        {
            if (_drivesEffects == false && IsSpawned && !IsOwner)
                return;

            if (sprinting && moving && !seated && !crouched && CanSprint)
            {
                float cost = drainPerSecond * (1f + heavyLoadPenalty * Mathf.Clamp01(load));
                _stamina = Mathf.Max(0f, _stamina - cost * Time.deltaTime);
                _regenDelayLeft = regenDelay;
                if (_stamina <= 0.5f)
                {
                    _stamina = 0f;
                    _exhausted = true;
                }
            }
            else
            {
                float delay = Mathf.Min(_regenDelayLeft, Time.deltaTime);
                _regenDelayLeft -= delay;
                float rate = seated ? seatRegenPerSecond
                    : crouched || !moving ? restRegenPerSecond : regenPerSecond;
                _stamina = Mathf.Min(maxStamina, _stamina + rate * (Time.deltaTime - delay));

                if (_exhausted && _stamina >= resumeAt)
                    _exhausted = false;
            }

            UpdateEffects();
        }

        void UpdateEffects()
        {
            float target = 0f;
            float normalized = Normalized;
            if (normalized < effectStartNormalized)
            {
                float t = Mathf.InverseLerp(effectStartNormalized, 0f, normalized);
                target = t * t * (3f - 2f * t);
            }

            float fadeSpeed = target > _effect ? effectFadeInSpeed : effectFadeOutSpeed;
            _effect = Mathf.MoveTowards(_effect, target, fadeSpeed * Time.deltaTime);
            ApplyVisual(_effect);
        }

        void ApplyVisual(float amount)
        {
            bool visible = amount > 0.001f;

            if (_overlayRenderer != null)
            {
                _overlayRenderer.enabled = visible;
                if (visible)
                    FitOverlay();
            }

            if (!visible || !_blurMaterial) return;
            // A small breathing variation only at the end of the sprint.
            float strain = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.20f, 0f, Normalized));
            float breath = 1f - strain * .04f * (1f + Mathf.Sin(Time.time * 4.8f));
            _blurMaterial.SetFloat(VignetteId, amount * maxVignetteIntensity * breath);
            float blur = _cameraData && _cameraData.requiresColorTexture ? amount * amount * maxBlurIntensity : 0f;
            _blurMaterial.SetFloat(BlurIntensityId, blur);
        }

        void EnsureOverlay()
        {
            if (_overlay != null)
                return;

            _camera = GetComponentInChildren<Camera>(true);
            if (_camera == null)
                return;

            _cameraData = _camera.GetComponent<UniversalAdditionalCameraData>();

            var shader = exhaustionShader ? exhaustionShader : Shader.Find("GraveRobbers/StaminaEdgeBlur");
            if (shader == null)
            {
                Debug.LogError("PlayerStamina: StaminaEdgeBlur shader is missing.", this);
                return;
            }

            _blurMaterial = new Material(shader)
            {
                hideFlags = HideFlags.HideAndDontSave,
                name = "StaminaEdgeBlurRuntime"
            };
            _blurMaterial.SetFloat(BlurIntensityId, 0f);
            _blurMaterial.SetFloat("_InnerRadius", Mathf.Lerp(.55f, .2f, vignetteSmoothness));
            _blurMaterial.SetFloat("_OuterRadius", 1.14f);
            _blurMaterial.SetFloat("_SampleRadius", 0.008f);

            _overlay = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _overlay.name = "StaminaEdgeBlur";
            _overlay.hideFlags = HideFlags.HideAndDontSave;
            _overlay.transform.SetParent(_camera.transform, false);

            var collider = _overlay.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);

            _overlayRenderer = _overlay.GetComponent<MeshRenderer>();
            _overlayRenderer.sharedMaterial = _blurMaterial;
            _overlayRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _overlayRenderer.receiveShadows = false;
            _overlayRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            _overlayRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            _overlayRenderer.enabled = false;
            FitOverlay();
        }

        void FitOverlay()
        {
            if (_camera == null || _overlay == null)
                return;

            float distance = Mathf.Max(0.2f, _camera.nearClipPlane + 0.08f);
            float height = 2f * distance * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float width = height * Mathf.Max(0.1f, _camera.aspect);
            _overlay.transform.localPosition = new Vector3(0f, 0f, distance);
            _overlay.transform.localRotation = Quaternion.identity;
            _overlay.transform.localScale = new Vector3(width * 1.05f, height * 1.05f, 1f);
        }

        void DestroyOverlay()
        {
            if (_overlay != null)
            {
                Destroy(_overlay);
                _overlay = null;
                _overlayRenderer = null;
            }

            if (_blurMaterial != null)
            {
                Destroy(_blurMaterial);
                _blurMaterial = null;
            }
        }

    }
}
