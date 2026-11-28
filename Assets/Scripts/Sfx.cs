using UnityEngine;

namespace Fort
{
    /// Every sound effect is synthesised at start: no audio files except the music track.
    public class Sfx : MonoBehaviour
    {
        const int Rate = 44100;
        AudioClip cannon, cannonBig, boom, scrap, merge, buy, hit, town, fail, start, tick, denied, lift;
        AudioSource[] pool;
        AudioSource musicSrc;
        int next;
        float lastCannon, lastScrap, lastBoom;

        public void Init(AudioClip music)
        {
            cannon = Make("cannon", 0.35f, Cannon);
            cannonBig = Make("cannonBig", 0.6f, CannonBig);
            boom = Make("boom", 1.0f, Boom);
            scrap = Make("scrap", 0.16f, Scrap);
            merge = Make("merge", 0.7f, Merge);
            buy = Make("buy", 0.35f, Buy);
            hit = Make("hit", 0.5f, Hit);
            town = Make("town", 1.2f, Town);
            fail = Make("fail", 1.0f, Fail);
            start = Make("start", 0.5f, StartJ);
            tick = Make("tick", 0.03f, t => (Hash(t) - 0.5f) * Env(t, 0.001f, 0.008f) * 0.6f);
            denied = Make("denied", 0.25f, t => Sq(2 * Mathf.PI * 140f * t) * Env(t, 0.002f, 0.08f) * 0.18f);
            lift = Make("lift", 0.15f, t => Mathf.Sin(2 * Mathf.PI * (420f * t + 900f * t * t)) * Env(t, 0.002f, 0.05f) * 0.35f);
            pool = new AudioSource[20];
            for (int i = 0; i < pool.Length; i++) { pool[i] = gameObject.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
            musicSrc = gameObject.AddComponent<AudioSource>();
            musicSrc.clip = music; musicSrc.loop = true; musicSrc.volume = 0.4f; musicSrc.playOnAwake = false;
        }

        public void Music(bool on)
        {
            if (musicSrc == null || musicSrc.clip == null) return;
            if (on && !musicSrc.isPlaying) musicSrc.Play(); else if (!on) musicSrc.Stop();
        }

        void Play(AudioClip c, float vol, float pitch)
        {
            var s = pool[next]; next = (next + 1) % pool.Length;
            s.clip = c; s.volume = vol; s.pitch = pitch; s.Play();
        }

        public void Cannon(int level)
        {
            if (Game.clock - lastCannon < 0.045f) return;
            lastCannon = Game.clock;
            if (level >= 4) Play(cannonBig, 0.42f, Random.Range(0.9f, 1.05f) - level * 0.02f);
            else Play(cannon, 0.32f, Random.Range(1.0f, 1.2f) - level * 0.05f);
        }
        public void Boom(bool big)
        {
            if (Game.clock - lastBoom < 0.05f) return;
            lastBoom = Game.clock;
            Play(boom, big ? 0.85f : 0.5f, big ? 0.8f : Random.Range(1.0f, 1.3f));
        }
        public void Scrap(int n)
        {
            if (Game.clock - lastScrap < 0.05f) return;
            lastScrap = Game.clock;
            Play(scrap, 0.22f, 1f + Mathf.Min(n, 12) * 0.03f);
        }
        public void Merge(int level) => Play(merge, 0.6f, 0.9f + level * 0.08f);
        public void Buy() => Play(buy, 0.6f, 1f);
        public void Hit() => Play(hit, 0.75f, Random.Range(0.9f, 1.05f));
        public void Town() => Play(town, 0.7f, 1f);
        public void Fail() => Play(fail, 0.65f, 1f);
        public void StartJingle() => Play(start, 0.6f, 1f);
        public void Tick() => Play(tick, 0.25f, Random.Range(0.9f, 1.2f));
        public void Denied() => Play(denied, 0.5f, 1f);
        public void Lift() => Play(lift, 0.35f, 1f);

        delegate float Wave(float t);
        static AudioClip Make(string name, float seconds, Wave w)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var d = new float[n];
            lp = 0f;
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(w(i / (float)Rate), -1f, 1f);
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        static float Env(float t, float a, float r) => t < a ? t / a : Mathf.Exp(-(t - a) / r * 3f);
        static float Sq(float ph) => Mathf.Sin(ph) > 0 ? 1f : -1f;
        static float Tri(float ph) { float x = ph / (2 * Mathf.PI); x -= Mathf.Floor(x); return 4f * Mathf.Abs(x - 0.5f) - 1f; }
        static float Hash(float t) { float x = Mathf.Sin(t * 12345.678f) * 43758.5453f; return x - Mathf.Floor(x); }
        static float lp;
        static float LpNoise(float t, float k) { lp += ((Hash(t) - 0.5f) * 2f - lp) * k; return lp; }

        static float Cannon(float t)
        {
            float f = 120f * (1f + 2.5f * Mathf.Exp(-t * 30f));
            float body = Mathf.Sin(2 * Mathf.PI * f * t) * Env(t, 0.001f, 0.08f) * 0.8f;
            float n = LpNoise(t, 0.4f * Mathf.Exp(-t * 6f) + 0.1f) * Env(t, 0.001f, 0.12f) * 1.4f;
            return body + n;
        }

        static float CannonBig(float t)
        {
            float f = 70f * (1f + 2f * Mathf.Exp(-t * 18f));
            float body = Mathf.Sin(2 * Mathf.PI * f * t) * Env(t, 0.002f, 0.2f) * 0.9f;
            float n = LpNoise(t, 0.3f * Mathf.Exp(-t * 5f) + 0.08f) * Env(t, 0.001f, 0.25f) * 1.6f;
            return body + n;
        }

        static float Boom(float t)
        {
            float f = 55f * (1f + 2f * Mathf.Exp(-t * 12f));
            float body = Mathf.Sin(2 * Mathf.PI * f * t) * Env(t, 0.003f, 0.35f) * 0.9f;
            float n = LpNoise(t, 0.15f + 0.5f * Mathf.Exp(-t * 8f)) * Env(t, 0.002f, 0.45f) * 1.7f;
            float crackle = (Hash(t * 7f) > 0.97f ? 0.6f : 0f) * Env(t, 0.01f, 0.3f);
            return body + n + crackle;
        }

        static float Scrap(float t)
        {
            // metallic clink
            float s = Mathf.Sin(2 * Mathf.PI * 2350f * t) * 0.4f + Mathf.Sin(2 * Mathf.PI * 3720f * t) * 0.25f + Mathf.Sin(2 * Mathf.PI * 1610f * t) * 0.2f;
            return s * Env(t, 0.0008f, 0.05f) * 0.6f;
        }

        static float Merge(float t)
        {
            float[] n = { 523.25f, 783.99f, 1046.5f, 1568f };
            float s = 0;
            for (int i = 0; i < n.Length; i++) { float st = i * 0.06f; if (t < st) continue; float u = t - st; float ph = 2 * Mathf.PI * n[i] * u; s += (Tri(ph) * 0.3f + Mathf.Sin(ph * 2f) * 0.1f) * Env(u, 0.003f, 0.25f); }
            float whoosh = LpNoise(t, 0.2f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.25f)) * 0.5f;
            return s * 0.7f + whoosh;
        }

        static float Buy(float t)
        {
            float f = 180f * (1f + 1.5f * Mathf.Exp(-t * 30f));
            float thunk = Mathf.Sin(2 * Mathf.PI * f * t) * Env(t, 0.002f, 0.09f) * 0.8f;
            float clank = (Mathf.Sin(2 * Mathf.PI * 1250f * t) * 0.3f + Mathf.Sin(2 * Mathf.PI * 1990f * t) * 0.2f) * Env(t, 0.001f, 0.06f);
            return thunk + clank;
        }

        static float Hit(float t)
        {
            float f = 80f * (1f + 1.2f * Mathf.Exp(-t * 20f));
            float body = Mathf.Sin(2 * Mathf.PI * f * t) * Env(t, 0.002f, 0.18f) * 0.9f;
            float crunch = (Hash(t * 3f) - 0.5f) * Env(t, 0.001f, 0.12f) * 1.2f;
            return body + crunch;
        }

        static float Town(float t)
        {
            float[] n = { 392f, 523.25f, 659.25f, 783.99f, 659.25f, 783.99f };
            float[] st = { 0f, 0.12f, 0.24f, 0.36f, 0.56f, 0.68f };
            float s = 0;
            for (int i = 0; i < n.Length; i++)
            {
                if (t < st[i]) continue; float u = t - st[i];
                float ph = 2 * Mathf.PI * n[i] * u;
                s += (Sq(ph) * 0.12f + Tri(ph) * 0.3f) * Env(u, 0.004f, i == n.Length - 1 ? 0.5f : 0.14f);
            }
            return s * 0.6f;
        }

        static float Fail(float t)
        {
            float[] n = { 392f, 349.2f, 311.1f, 233.1f };
            float s = 0;
            for (int i = 0; i < 4; i++) { float st = i * 0.16f; if (t < st) continue; float u = t - st; s += Tri(2 * Mathf.PI * n[i] * u) * Env(u, 0.004f, i == 3 ? 0.45f : 0.13f) * 0.35f; }
            return s;
        }

        static float StartJ(float t)
        {
            float[] n = { 392f, 587.3f, 784f };
            float s = 0;
            for (int i = 0; i < 3; i++) { float st = i * 0.1f; if (t < st) continue; float u = t - st; s += Tri(2 * Mathf.PI * n[i] * u) * Env(u, 0.004f, 0.2f) * 0.35f; }
            return s;
        }
    }
}
