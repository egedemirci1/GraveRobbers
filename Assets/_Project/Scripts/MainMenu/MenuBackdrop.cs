using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using System.Collections;

namespace GraveRobbers.MainMenu
{
    public sealed class MenuBackdrop : MonoBehaviour
    {
        [SerializeField] VideoClip clip;
        [SerializeField] Texture2D fallback;
        [SerializeField] Shader effectShader;
        VideoPlayer player;
        RenderTexture texture;
        Material effect;
        RawImage image;
        float nextFlicker, flickerStart, flickerDuration, flickerDepth;
        bool ready;

        public void Initialize(RawImage target)
        {
            image = target;
            image.texture = fallback;
            if (clip == null || effectShader == null)
            {
                Debug.LogError("Menu video or shader is missing.", this);
                return;
            }
            texture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
            texture.Create();
            effect = new Material(effectShader);
            effect.SetTexture("_Glass", fallback);
            image.material = effect;
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.clip = clip;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = texture;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.waitForFirstFrame = true;
            player.isLooping = true;
            player.errorReceived += OnVideoError;
            StartCoroutine(StartVideo());
        }

        IEnumerator StartVideo()
        {
            player.Prepare();
            float deadline = Time.realtimeSinceStartup + 15f;
            while (!player.isPrepared && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!player.isPrepared)
            {
                Debug.LogWarning("Menu video unavailable; keeping still background.", this);
                yield break;
            }
            player.Play();
            while (player.frame < 0 && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (player.frame < 0) yield break;
            image.texture = texture;
            ready = true;
            nextFlicker = Time.unscaledTime + Random.Range(7f, 15f);
        }

        void OnVideoError(VideoPlayer source, string message)
        {
            ready = false;
            image.texture = fallback;
            Debug.LogWarning("Menu video: " + message, this);
        }

        void Update()
        {
            if (!ready || effect == null) return;
            float now = Time.unscaledTime;
            if (now >= nextFlicker)
            {
                flickerStart = now;
                flickerDuration = Random.Range(0.35f, 0.7f);
                flickerDepth = Random.Range(0.35f, 0.75f);
                nextFlicker = now + Random.Range(8f, 18f);
            }
            float t = Mathf.Clamp01((now - flickerStart) / Mathf.Max(0.01f, flickerDuration));
            effect.SetFloat("_Dim", Mathf.Sin(t * Mathf.PI) * flickerDepth);
        }

        void OnDestroy()
        {
            if (player != null) player.errorReceived -= OnVideoError;
            if (texture != null) { texture.Release(); Destroy(texture); }
            if (effect != null) Destroy(effect);
        }
    }
}
