using UnityEngine;

namespace PowerFantasy.Runtime
{
    public sealed class FlightCombatAudioView : MonoBehaviour
    {
        private readonly AudioSource[] positionalEffects = new AudioSource[8];
        private FighterSimulationRunner runner;
        private AudioSource atmosphere;
        private AudioSource beat;
        private AudioSource flight;
        private AudioSource playerCharge;
        private AudioSource playerEffects;
        private AudioSource[] enemyCharges;
        private AudioClip dash;
        private AudioClip fire;
        private AudioClip interrupt;
        private int dashCount;
        private int interruptCount;
        private int nextVoice;

        public void Initialize(FighterSimulationRunner simulation)
        {
            runner = simulation;
            atmosphere = CreateSource(transform, "Music atmosphere", Load("Atmosphere"), true, false);
            beat = CreateSource(transform, "Music pulse", Load("CombatPulse"), true, false);
            flight = CreateSource(transform, "Flight wind", Load("Wind"), true, false);
            AudioClip arc = Load("Charge");
            playerCharge = CreateSource(transform, "Player charge", arc, true, false);
            playerEffects = CreateSource(transform, "Player effects", null, false, false);
            enemyCharges = new AudioSource[runner.EnemyCount];
            for (int index = 0; index < enemyCharges.Length; index++)
                enemyCharges[index] = CreateSource(runner.GetEnemyModel(index), "Sentinel charge", arc, true, true);

            for (int index = 0; index < positionalEffects.Length; index++)
                positionalEffects[index] = CreateSource(transform, "Positional combat effect", null, false, true);

            dash = Load("Dash");
            fire = Load("Fire");
            interrupt = Load("Interrupt");
            atmosphere.volume = .29f;
            beat.volume = 0f;
            flight.volume = 0f;
            double start = AudioSettings.dspTime + .08;
            atmosphere.PlayScheduled(start);
            beat.PlayScheduled(start);
            flight.Play();
            runner.BoltFired += PlayBolt;
        }

        private void Update()
        {
            if (runner == null)
                return;

            bool fighting = runner.enabled && !runner.RoundFinished;
            beat.volume = Mathf.MoveTowards(beat.volume, fighting && runner.IsCombatEngaged ? .27f : 0f,
                Time.unscaledDeltaTime * .26f);
            float speed = fighting ? runner.CurrentState.Velocity.Length() : 0f;
            flight.volume = Mathf.MoveTowards(flight.volume, Mathf.InverseLerp(2f, 60f, speed) * .32f,
                Time.unscaledDeltaTime * .8f);
            UpdateCharge(playerCharge, fighting && runner.IsPlayerCharging, runner.ChargeProgress, .31f);
            for (int index = 0; index < enemyCharges.Length; index++)
                UpdateCharge(enemyCharges[index], fighting && runner.IsEnemyCharging(index),
                    runner.GetEnemyChargeProgress(index), .47f);

            if (fighting && runner.CurrentState.DashCount > dashCount)
                playerEffects.PlayOneShot(dash, .53f);
            dashCount = runner.CurrentState.DashCount;

            if (fighting && runner.InterruptCount > interruptCount)
                PlayPositional(interrupt, runner.LastInterruptPoint, .56f, 1f);
            interruptCount = runner.InterruptCount;
        }

        private void OnDestroy()
        {
            if (runner != null)
                runner.BoltFired -= PlayBolt;
        }

        private void PlayBolt(Vector3 position, bool isEnemy)
        {
            if (isEnemy)
                PlayPositional(fire, position, .56f, .9f);
            else
                playerEffects.PlayOneShot(fire, .52f);
        }

        private void PlayPositional(AudioClip clip, Vector3 position, float volume, float pitch)
        {
            AudioSource voice = positionalEffects[nextVoice];
            nextVoice = (nextVoice + 1) % positionalEffects.Length;
            voice.Stop();
            voice.transform.position = position;
            voice.clip = clip;
            voice.pitch = pitch;
            voice.volume = volume;
            voice.Play();
        }

        private static void UpdateCharge(AudioSource source, bool charging, float progress, float volume)
        {
            if (!charging)
            {
                if (source.isPlaying)
                    source.Stop();
                return;
            }

            source.volume = volume * Mathf.Lerp(.55f, 1f, progress);
            if (!source.isPlaying)
                source.Play();
        }

        private static AudioSource CreateSource(Transform parent, string label, AudioClip clip, bool loop, bool positional)
        {
            var child = new GameObject(label);
            child.transform.SetParent(parent, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.loop = loop;
            source.spatialBlend = positional ? 1f : 0f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 12f;
            source.maxDistance = 100f;
            return source;
        }

        private static AudioClip Load(string name) => Resources.Load<AudioClip>("StormRingAudio/" + name);
    }
}
