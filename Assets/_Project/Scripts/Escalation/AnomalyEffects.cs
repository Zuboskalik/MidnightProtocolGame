using MidnightProtocol.Store;
using UnityEngine;

namespace MidnightProtocol.Escalation
{
    public sealed class AnomalyEffects : MonoBehaviour
    {
        [SerializeField, RequiredReference] private LightSwitch hallSwitch;
        [SerializeField] private Light[] hallLights;
        [SerializeField] private Transform[] cans;
        [SerializeField, RequiredReference] private AudioSource ambience;
        [SerializeField, RequiredReference] private AudioSource cues;
        [SerializeField, RequiredReference] private AudioSource storageKnocks;
        [SerializeField, RequiredReference] private AudioClip knockClip;

        private Color[] lightColors;
        private float[] lightIntensities;
        private AudioClip hum;
        private AudioClip whisper;
        private AudioClip hunt;
        private AudioClip attack;
        private AudioClip impact;
        private int level;
        private float muteUntil;
        private float nextKnock;
        private int knocksLeft;
        private float ambienceVolume;

        private void Awake()
        {
            lightColors = new Color[hallLights.Length];
            lightIntensities = new float[hallLights.Length];
            for (var index = 0; index < hallLights.Length; index++)
            {
                lightColors[index] = hallLights[index].color;
                lightIntensities[index] = hallLights[index].intensity;
            }

            hum = AnomalyAudio.CreateHum();
            whisper = AnomalyAudio.CreateWhisper();
            hunt = AnomalyAudio.CreateGrowl("Сигнал охоты", 1.35f, 53f);
            attack = AnomalyAudio.CreateGrowl("Финал атаки", 0.38f, 86f);
            impact = AnomalyAudio.CreateImpact();
            ambience.clip = hum;
            ambienceVolume = ambience.volume;
        }

        private void Start() => ambience.Play();

        public void ApplyLevel(int nextLevel, bool recovered = false)
        {
            level = nextLevel;
            switch (nextLevel)
            {
                case 1:
                    cues.PlayOneShot(whisper, GamePreferences.Sfx);
                    DropTwoCans();
                    break;
                case 2 when !recovered:
                    muteUntil = Time.time + 15f;
                    ambience.mute = true;
                    break;
                case 3:
                    cues.PlayOneShot(hunt, GamePreferences.Sfx);
                    break;
            }

            UpdateLights();
        }

        public void KnockOnStorage()
        {
            knocksLeft = 3;
            nextKnock = Time.time;
        }

        public void PlayAttack()
        {
            cues.Stop();
            cues.PlayOneShot(attack, GamePreferences.Sfx);
            ambience.mute = true;
            level = 0;
        }

        private void Update()
        {
            ambience.volume = ambienceVolume * GamePreferences.Ambient;
            if (level > 0)
            {
                UpdateLights();
                ambience.mute = Time.time < muteUntil;
            }

            if (knocksLeft == 0 || Time.time < nextKnock)
                return;

            storageKnocks.PlayOneShot(knockClip, GamePreferences.Sfx);
            knocksLeft--;
            nextKnock = Time.time + 1f;
        }

        public void EndShift()
        {
            level = 0;
            knocksLeft = 0;
            ambience.Stop();
            cues.Stop();
            storageKnocks.Stop();
        }

        private void UpdateLights()
        {
            for (var index = 0; index < hallLights.Length; index++)
            {
                var lamp = hallLights[index];
                lamp.enabled = hallSwitch.IsOn && (level != 2 || index % 2 == 0);
                lamp.color = level == 3 ? new Color(1f, 0.12f, 0.07f) : lightColors[index];
                var brightness = level == 3
                    ? 0.28f + 0.72f * Mathf.Abs(Mathf.Sin(Time.time * 4f + index * 0.65f))
                    : level == 1 && index < 2 && Mathf.Repeat(Time.time + index * 0.47f, 1.7f) < 0.2f ? 0.12f : 1f;
                lamp.intensity = lightIntensities[index] * brightness;
            }
        }

        private void DropTwoCans()
        {
            var first = Random.Range(0, cans.Length);
            var second = (first + Random.Range(1, cans.Length)) % cans.Length;
            Drop(cans[first]);
            Drop(cans[second]);
        }

        private void Drop(Transform can)
        {
            var side = can.right;
            can.position += side * 0.13f;
            var collider = can.gameObject.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.068f, 0f);
            collider.height = 0.138f;
            collider.radius = 0.038f;
            var body = can.gameObject.AddComponent<Rigidbody>();
            body.mass = 0.11f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            can.gameObject.AddComponent<CanImpact>().Configure(impact);
            body.AddForce((side + Vector3.up * 0.21f) * 1.55f, ForceMode.VelocityChange);
            body.AddTorque(can.forward * 3f, ForceMode.VelocityChange);
        }

        private void OnDestroy()
        {
            Destroy(hum);
            Destroy(whisper);
            Destroy(hunt);
            Destroy(attack);
            Destroy(impact);
        }
    }
}
