#if UNITY_EDITOR && SATURA_SPACE
using System.Collections;
using SaturaSpace;
using UnityEngine;

namespace Fort
{
    public static class FortHandles
    {
        static Game G => Game.I;

        [SaturaHandle("Starts the run from the title screen")]
        public static string StartGame() { G.StartGame(); return State(); }

        [SaturaHandle("Turns the autopilot (auto build and merge) on or off")]
        public static string Bot(bool on) { G.bot = on; return State(); }

        [SaturaHandle("Buys a cannon on a free tile")]
        public static string BuyAny() { G.BuyAny(); return State(); }

        [SaturaHandle("Merges/moves the cannon on tile 'from' onto tile 'to'")]
        public static string Merge(int from, int to) { G.TestMerge(from, to); return State(); }

        [SaturaHandle("Gives scrap")]
        public static string Give(int n) { G.Give(n); return State(); }

        [SaturaHandle("Jumps the distance (for testing later waves)")]
        public static string Jump(float d) { G.Jump(d); return State(); }

        [SaturaHandle("Sets the deck from a 12-char string of levels, '.' = empty, tile 0 = back left")]
        public static string Deck(string levels) { G.SetDeck(levels); return State(); }

        [SaturaHandle("Spawns an enemy: 0 buggy, 1 brute, 2 bike")]
        public static string Spawn(int kind) { G.SpawnEnemy(kind); return State(); }

        [SaturaHandle("Sets the simulation speed multiplier (testing only)")]
        public static string Speed(float k) { Game.simSpeed = k; return State(); }

        [SaturaHandle("Sets the bot think delay in seconds (0.45 = sharp, 2+ = casual player)")]
        public static string BotDelay(float s) { G.botDelay = s; return State(); }

        [SaturaHandle("Continues from the last town checkpoint")]
        public static string Continue() { G.ContinueFromCheckpoint(); return State(); }

        [SaturaHandle("Jumps to town t (0-based) and wave w (3 = ogre chief)")]
        public static string SetWave(int t, int w) { G.SetWave(t, w); return State(); }

        [SaturaHandle("Sets hull")]
        public static string Hull(float h) { G.hull = h; return State(); }

        [SaturaHandle("Waits game seconds or until the state matches (Title, Play, Over or any)")]
        public static IEnumerator Wait(float seconds, string until)
        {
            float end = Game.clock + seconds;
            while (Game.clock < end)
            {
                if (until != "any" && G.state.ToString() == until) break;
                yield return null;
            }
            yield return State();
        }

        [SaturaHandle("Starts filming the game camera with UI to numbered JPGs in dir at fps, size w x h")]
        public static string RecStart(string dir, int fps, int w, int h) { FrameRecorder.Begin(dir, fps, w, h); return "recording " + dir; }

        [SaturaHandle("Stops filming, returns the frame count")]
        public static int RecStop() => FrameRecorder.End();

        [SaturaHandle("Saves one frame of the game camera with UI as a JPG")]
        public static string Snap(string path)
        {
            var cam = G.cam; var canvas = Object.FindFirstObjectByType<Canvas>();
            var rt = new RenderTexture(540, 960, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 0.6f;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RenderTexture.active = rt;
            var tex = new Texture2D(540, 960, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 540, 960), 0, 0); tex.Apply(); RenderTexture.active = null;
            System.IO.File.WriteAllBytes(path, tex.EncodeToJPG(90));
            rt.Release();
            return path;
        }

        [SaturaHandle("Game state summary")]
        public static string State() => G.StateLine();
    }
}
#endif
