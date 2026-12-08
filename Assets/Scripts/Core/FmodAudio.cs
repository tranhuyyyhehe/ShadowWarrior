#if SW_FMOD
using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Phát tiếng qua FMOD (bank build từ FMODProject/ShadowWarrior.fspro, script dựng: FMODProject/Tools/build_sw.js).
    /// Mỗi tiếng của game là event:/<Nhóm>/<tên> (Nhóm = Music, Ambience, SFX, Spells, UI, Voice). Sfx.cs vẫn là cửa duy nhất:
    /// tiếng nào có event thì đi qua đây, không có thì Sfx phát bằng AudioSource như cũ.
    /// Tiếng trong trận là event 3D: đặt lệch trái / phải trước một listener cố định ở gốc toạ độ, khoảng cách tối thiểu lớn
    /// để chỉ lệch kênh chứ không nhỏ đi. Nhạc / tiếng nền đổi bài thì bài cũ nhỏ dần, bài mới to dần; Pause = lọc thấp trên bus Music + Ambience.
    /// </summary>
    public sealed class FmodAudio : Sfx.IBackend
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            try
            {
                var f = new FmodAudio();
                if (f.Init()) Sfx.Backend = f;
            }
            catch (System.Exception e) { Debug.LogWarning("[ShadowWarrior] FMOD không khởi động được, dùng âm thanh Unity: " + e.Message); }
        }

        FMOD.Studio.System sys;
        readonly Dictionary<string, FMOD.Studio.EventDescription> descs = new Dictionary<string, FMOD.Studio.EventDescription>();
        readonly Dictionary<string, bool> is3D = new Dictionary<string, bool>();
        readonly HashSet<string> missing = new HashSet<string>();

        bool Init()
        {
            FMODUnity.RuntimeManager.LoadBank("Master", true);
            FMODUnity.RuntimeManager.LoadBank("Master.strings", false);
            FMODUnity.RuntimeManager.LoadBank("SW", true);
            sys = FMODUnity.RuntimeManager.StudioSystem;
            if (!sys.isValid()) return false;
            // listener đứng yên ở gốc toạ độ, nhìn theo trục z
            var go = new GameObject("FmodListener");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<FMODUnity.StudioListener>();
            FMOD.Studio.EventDescription d;
            bool ok = sys.getEvent("event:/SFX/hit", out d) == FMOD.RESULT.OK;
            Debug.Log(ok ? "[ShadowWarrior] FMOD bật: bank SW đã nạp" : "[ShadowWarrior] FMOD: không thấy event:/SFX/hit, dùng âm thanh Unity");
            return ok;
        }

        int played;

        static string PathOf(string n)
        {
            string g;
            if (n.StartsWith("vo_")) g = "Voice";
            else g = Sfx.GroupNameOf(n);
            return "event:/" + g + "/" + n;
        }

        bool Desc(string n, out FMOD.Studio.EventDescription d)
        {
            if (descs.TryGetValue(n, out d)) return true;
            if (missing.Contains(n)) return false;
            if (sys.getEvent(PathOf(n), out d) != FMOD.RESULT.OK || !d.isValid()) { missing.Add(n); return false; }
            bool three; d.is3D(out three);
            descs[n] = d; is3D[n] = three;
            return true;
        }

        public bool Has(string name) { FMOD.Studio.EventDescription d; return !string.IsNullOrEmpty(name) && Desc(name, out d); }

        public bool Play(string name, float volume, float pitch, float pan)
        {
            FMOD.Studio.EventDescription d;
            if (!Desc(name, out d)) return false;
            FMOD.Studio.EventInstance e;
            if (d.createInstance(out e) != FMOD.RESULT.OK) return false;
            e.setVolume(volume);
            e.setPitch(pitch);
            if (is3D[name])
            {
                // pan -0.5..0.5 -> lệch tối đa ~45 độ; khoảng cách ~10-14 < min 60 nên không bị nhỏ đi
                e.set3DAttributes(FMODUnity.RuntimeUtils.To3DAttributes(new Vector3(pan * 20f, 0f, 10f)));
                e.setProperty(FMOD.Studio.EVENT_PROPERTY.MINIMUM_DISTANCE, 60f);
                e.setProperty(FMOD.Studio.EVENT_PROPERTY.MAXIMUM_DISTANCE, 120f);
            }
            e.start();
            e.release();
            if (++played == 1 || played % 200 == 0) Debug.Log("[ShadowWarrior] FMOD phát " + played + " tiếng (mới nhất: " + name + ")");
            return true;
        }

        // ---- nhạc / tiếng nền: 1 bài đang phát + 1 bài đang tắt dần
        sealed class Loop { public FMOD.Studio.EventInstance cur, old; public string name; public float fadeIn, fadeOut; }
        readonly Loop music = new Loop(), amb = new Loop();

        bool Switch(Loop l, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                if (l.cur.isValid()) { StopOld(l); l.old = l.cur; l.fadeOut = 1f; l.cur = default(FMOD.Studio.EventInstance); }
                l.name = null;
                return true;
            }
            if (l.name == name && l.cur.isValid()) return true;
            FMOD.Studio.EventDescription d;
            if (!Desc(name, out d)) return false;
            FMOD.Studio.EventInstance e;
            if (d.createInstance(out e) != FMOD.RESULT.OK) return false;
            if (l.cur.isValid()) { StopOld(l); l.old = l.cur; l.fadeOut = 1f; }
            l.cur = e; l.name = name; l.fadeIn = 0f;
            Debug.Log("[ShadowWarrior] FMOD vòng lặp: " + name);
            e.setVolume(0f);
            e.start();
            return true;
        }

        static void StopOld(Loop l)
        {
            if (!l.old.isValid()) return;
            l.old.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            l.old.release();
            l.old = default(FMOD.Studio.EventInstance);
        }

        public bool PlayMusic(string name) { return Switch(music, name); }
        public bool PlayAmbience(string name) { return Switch(amb, name); }

        void TickLoop(Loop l, float vol, float dt, float inTime, float outTime)
        {
            if (l.cur.isValid()) { l.fadeIn = Mathf.MoveTowards(l.fadeIn, 1f, dt / inTime); l.cur.setVolume(vol * l.fadeIn); }
            if (l.old.isValid())
            {
                l.fadeOut = Mathf.MoveTowards(l.fadeOut, 0f, dt / outTime);
                l.old.setVolume(vol * l.fadeOut);
                if (l.fadeOut <= 0f) StopOld(l);
            }
        }

        // ---- Pause: lọc thấp (EQ nhiều dải, dải A = lowpass 24dB) gắn vào bus Music + Ambience
        FMOD.DSP lpMusic, lpAmb;
        bool lpMusicOn, lpAmbOn, locked;

        void EnsureLowpass(string busPath, ref FMOD.DSP dsp, ref bool on)
        {
            if (on) return;
            FMOD.Studio.Bus b = FMODUnity.RuntimeManager.GetBus(busPath);
            if (!b.isValid()) return;
            FMOD.ChannelGroup cg;
            if (b.getChannelGroup(out cg) != FMOD.RESULT.OK) return;
            if (!dsp.hasHandle())
            {
                if (FMODUnity.RuntimeManager.CoreSystem.createDSPByType(FMOD.DSP_TYPE.MULTIBAND_EQ, out dsp) != FMOD.RESULT.OK) return;
                dsp.setParameterInt((int)FMOD.DSP_MULTIBAND_EQ.A_FILTER, (int)FMOD.DSP_MULTIBAND_EQ_FILTER_TYPE.LOWPASS_24DB);
                dsp.setParameterFloat((int)FMOD.DSP_MULTIBAND_EQ.A_FREQUENCY, 22000f);
            }
            if (cg.addDSP(FMOD.CHANNELCONTROL_DSP_INDEX.HEAD, dsp) == FMOD.RESULT.OK) on = true;
        }

        public void Tick(float musicVolume, float ambienceVolume, float muffle)
        {
            float dt = Time.unscaledDeltaTime;
            TickLoop(music, musicVolume, dt, 0.8f, 0.35f);
            TickLoop(amb, ambienceVolume, dt, 1.5f, 0.6f);
            if (!locked)
            {
                // bus chỉ có channel group khi được khoá (hoặc đang có tiếng): khoá sẵn để gắn bộ lọc
                FMODUnity.RuntimeManager.GetBus("bus:/Music").lockChannelGroup();
                FMODUnity.RuntimeManager.GetBus("bus:/Ambience").lockChannelGroup();
                locked = true;
            }
            EnsureLowpass("bus:/Music", ref lpMusic, ref lpMusicOn);
            EnsureLowpass("bus:/Ambience", ref lpAmb, ref lpAmbOn);
            float cut = Mathf.Lerp(22000f, 750f, Mathf.Pow(Mathf.Clamp01(muffle), 0.5f));
            if (lpMusicOn) lpMusic.setParameterFloat((int)FMOD.DSP_MULTIBAND_EQ.A_FREQUENCY, cut);
            if (lpAmbOn) lpAmb.setParameterFloat((int)FMOD.DSP_MULTIBAND_EQ.A_FREQUENCY, cut);
        }
    }
}
#endif
