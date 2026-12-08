using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace ShadowWarrior
{
    /// <summary>
    /// Phát âm thanh từ Assets/Resources/Audio (không cần gán tay)
    /// Chọn kênh rảnh trước (không cắt tiếng đang ngân), chặn cùng một tiếng chồng nhau trong 35 ms,
    /// tiếng trong trận đặt trái / phải theo vị trí trên màn hình, nhạc tự nhỏ xuống khi có khoảnh khắc lớn (tối thượng, KO, thắng / thua),
    /// nhạc + tiếng nền bị "bịt" (lọc thấp) khi Pause.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        static Sfx instance;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        // ---- FMOD. Khi plugin FMOD for Unity có trong project (define SW_FMOD), FmodAudio tự đăng ký làm Backend:
        // tiếng nào có event trong bank FMOD (event:/<Nhóm>/<tên>) thì phát qua FMOD, không có thì phát bằng AudioSource như cũ.
        // Âm lượng Settings, nhạc nhỏ xuống, lọc tiếng khi Pause vẫn tính ở đây rồi truyền sang Backend mỗi khung hình.
        public interface IBackend
        {
            bool Has(string name);
            bool Play(string name, float volume, float pitch, float pan);
            bool PlayMusic(string name);
            bool PlayAmbience(string name);
            /// <summary>Mỗi khung hình: âm lượng nhạc / tiếng nền đã nhân Settings + duck, độ "bịt" khi Pause (0..1).</summary>
            void Tick(float musicVolume, float ambienceVolume, float muffle);
        }
        public static IBackend Backend;

        /// <summary>Câu hô của trọng tài (vo_...). delay: hô sau bao nhiêu giây (giờ thật).</summary>
        public static void Voice(string name, float delay = 0f)
        {
            if (delay <= 0f) { Play(name, 0.95f); return; }
            I.StartCoroutine(I.VoiceLater(name, delay));
        }

        System.Collections.IEnumerator VoiceLater(string name, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            Play(name, 0.95f);
        }

        const int Voices = 20;
        AudioSource[] pool;
        float[] started;
        AudioSource music, amb;
        AudioLowPassFilter musicLp, ambLp;
        float ambFade;
        string ambName;
        string musicName = "";

        static Sfx I
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("Sfx");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<Sfx>();
                    instance.Build();
                }
                return instance;
            }
        }

        void Build()
        {
            pool = new AudioSource[Voices];
            started = new float[Voices];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = gameObject.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                started[i] = -99f;
            }
            // nhạc và tiếng nền nằm trên object con riêng: bộ lọc thấp (Pause) chỉ tác động lên chúng, không lên tiếng hiệu ứng
            music = Child("Music", out musicLp);
            amb = Child("Ambience", out ambLp);
            music.outputAudioMixerGroup = Group("Music");
            amb.outputAudioMixerGroup = Group("Ambience");
        }

        // ---- Audio Mixer: nếu có Assets/Resources/Audio/GameMixer.mixer thì mỗi loại tiếng đi qua đúng nhóm cùng tên,
        // kéo thanh trượt trong cửa sổ Audio Mixer là chỉnh được to nhỏ ngay lúc đang chơi. Chưa có mixer / thiếu nhóm thì phát thẳng ra loa như cũ.
        // Âm lượng trong Settings, nhạc nhỏ xuống khi tung chiêu, lọc tiếng khi Pause vẫn do code này lo.
        public const string MixerPath = "Audio/GameMixer";
        public static readonly string[] MixerGroups = { "Music", "Ambience", "SFX", "Spells", "UI" };
        static AudioMixer mixer;
        static bool mixerTried;
        static readonly Dictionary<string, AudioMixerGroup> groups = new Dictionary<string, AudioMixerGroup>();

        public static AudioMixerGroup Group(string name)
        {
            if (!mixerTried) { mixerTried = true; mixer = Resources.Load<AudioMixer>(MixerPath); }
            if (mixer == null) return null;
            AudioMixerGroup g;
            if (groups.TryGetValue(name, out g)) return g;
            foreach (AudioMixerGroup x in mixer.FindMatchingGroups("")) if (x.name == name) g = x;
            groups[name] = g;
            return g;
        }

        /// <summary>Nhóm của một tiếng, suy từ tên file.</summary>
        public static string GroupNameOf(string clip)
        {
            if (clip.StartsWith("ui_")) return "UI";
            if (clip.StartsWith("sp_") || clip.StartsWith("imp_") || clip.StartsWith("spell_") || clip.StartsWith("water_") || clip == "ult_cast" || clip == "heal" || clip == "buff" || clip == "shield") return "Spells";
            if (clip.StartsWith("music_")) return "Music";
            if (clip.StartsWith("amb_")) return "Ambience";
            return "SFX";
        }

        // đọc lại tên nhóm mỗi lần phát sẽ tốn công ghép chuỗi vô ích -> nhớ theo tên tiếng
        static readonly Dictionary<string, AudioMixerGroup> clipGroup = new Dictionary<string, AudioMixerGroup>();
        static AudioMixerGroup GroupOfClip(string clip)
        {
            AudioMixerGroup g;
            if (!clipGroup.TryGetValue(clip, out g)) { g = Group(GroupNameOf(clip)); clipGroup[clip] = g; }
            return g;
        }

        AudioSource Child(string n, out AudioLowPassFilter lp)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>();
            a.loop = true;
            a.playOnAwake = false;
            lp = go.AddComponent<AudioLowPassFilter>();
            lp.cutoffFrequency = 22000f;
            lp.lowpassResonanceQ = 1f;
            return a;
        }

        // ---- nạp trước: clip để preloadAudioData = 0 nên lần phát ĐẦU của mỗi tiếng phải nạp + giải nén ngay lúc đó
        // (đo trong editor: 1-14 ms mỗi clip; tối thượng gọi 2-3 clip lớn cùng lúc -> khựng khung hình đúng khoảnh khắc đẹp nhất).
        // Warmup chạy ở màn Home: nạp header mọi clip rồi giải nén vài clip mỗi khung hình, nhạc (Streaming) bỏ qua.
        bool warmed;
        public static void Warmup()
        {
            Sfx s = I;
            if (s.warmed) return;
            s.warmed = true;
            s.StartCoroutine(s.WarmupRoutine());
        }

        System.Collections.IEnumerator WarmupRoutine()
        {
            AudioClip[] all = Resources.LoadAll<AudioClip>("Audio");
            yield return null;
            float budget = 0.004f;      // tối đa ~4 ms mỗi khung hình
            float t0 = Time.realtimeSinceStartup;
            for (int i = 0; i < all.Length; i++)
            {
                AudioClip c = all[i];
                if (c == null) continue;
                if (!cache.ContainsKey(c.name)) cache[c.name] = c;
                if (c.loadType == AudioClipLoadType.Streaming || c.loadState == AudioDataLoadState.Loaded) continue;
                c.LoadAudioData();
                if (Time.realtimeSinceStartup - t0 > budget) { yield return null; t0 = Time.realtimeSinceStartup; }
            }
        }

        static AudioClip Get(string name)
        {
            AudioClip c;
            if (cache.TryGetValue(name, out c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            cache[name] = c;
            return c;
        }

        // ---- chống chồng tiếng: cùng một clip bắt đầu 2 lần trong 35 ms thì lần sau nhỏ lại, lần thứ 3 bỏ qua
        // (đòn nhiều nhát, phép nhiều tia, 2 nguồn cùng gọi một tiếng trong 1 khung hình -> trước đây cộng dồn to vọt và lệch pha "xoẹt xoẹt")
        static readonly Dictionary<string, float> lastStart = new Dictionary<string, float>();
        static readonly Dictionary<string, int> burst = new Dictionary<string, int>();
        const float BurstWindow = 0.035f;

        public static void Play(string name, float volume = 1f, float pitch = 1f) { PlayPan(name, volume, pitch, 0f); }

        /// <summary>Phát tại vị trí trong trận: lệch trái / phải theo vị trí so với camera (tối đa 50%).</summary>
        public static void PlayAt(string name, Vector3 pos, float volume = 1f, float pitch = 1f) { PlayPan(name, volume, pitch, PanOf(pos)); }

        static float PanOf(Vector3 pos)
        {
            Camera cam = Camera.main;
            if (cam == null || !cam.orthographic) return 0f;
            float half = Mathf.Max(1f, cam.orthographicSize * cam.aspect);
            return Mathf.Clamp((pos.x - cam.transform.position.x) / half, -1f, 1f) * 0.5f;
        }

        static void PlayPan(string name, float volume, float pitch, float pan)
        {
            bool fmod = Backend != null && Backend.Has(name);
            AudioClip c = fmod ? null : Get(name);
            if (c == null && !fmod) return;
            Sfx s = I;
            float now = Time.unscaledTime, last;
            int n = 0;
            if (lastStart.TryGetValue(name, out last) && now - last < BurstWindow)
            {
                burst.TryGetValue(name, out n);
                if (n >= 2) return;
                volume *= 0.55f;
            }
            else n = 0;
            lastStart[name] = now; burst[name] = n + 1;

            float dd;
            if (fmod)
            {
                Backend.Play(name, Mathf.Clamp01(volume * GameSettings.Sound), pitch, pan);
                if (DuckTable.TryGetValue(name, out dd)) Duck(dd, 1.2f);
                return;
            }
            AudioSource a = s.pool[s.Voice()];
            a.pitch = pitch;
            a.panStereo = pan;
            a.volume = Mathf.Clamp01(volume * GameSettings.Sound);
            a.clip = c;
            a.outputAudioMixerGroup = GroupOfClip(name);
            a.Play();
            float d;
            if (DuckTable.TryGetValue(name, out d)) Duck(d, Mathf.Max(0.6f, c.length * 0.8f));
            // không có FMOD (không có sidechain): đòn nặng / chí mạng tự nén nhạc thật ngắn để tiếng đánh nổi lên
            else if (HitDuck.TryGetValue(name, out d)) Duck(d, 0.22f);
        }

        // mức nhạc còn lại khi trúng đòn lớn (chỉ dùng khi không có FMOD; FMOD đã nén nhạc bằng sidechain trên bus Impacts)
        static readonly Dictionary<string, float> HitDuck = new Dictionary<string, float>
        {
            { "hit_heavy", 0.72f }, { "hit_crit", 0.7f }, { "perfect", 0.65f }, { "hit_taken", 0.82f }, { "block", 0.88f },
        };

        /// <summary>Kênh rảnh đầu tiên; hết kênh thì lấy kênh đã phát lâu nhất (thay vì xoay vòng cắt cả tiếng tối thượng đang ngân).</summary>
        int Voice()
        {
            int oldest = 0;
            for (int i = 0; i < pool.Length; i++)
            {
                if (!pool[i].isPlaying) { started[i] = Time.unscaledTime; return i; }
                if (started[i] < started[oldest]) oldest = i;
            }
            started[oldest] = Time.unscaledTime;
            return oldest;
        }

        /// <summary>PlayVaried tại vị trí trong trận (lệch trái / phải).</summary>
        public static void PlayVariedAt(string name, Vector3 pos, float volume = 1f) { PlayPan(name, volume, Random.Range(0.93f, 1.07f), PanOf(pos)); }

        /// <summary>Biến thể ngẫu nhiên nhẹ về cao độ để tiếng đánh không bị lặp.</summary>
        public static void PlayVaried(string name, float volume = 1f)
        {
            Play(name, volume, Random.Range(0.93f, 1.07f));
        }

        // ---- nhạc nhỏ xuống nhường chỗ cho khoảnh khắc lớn (mức nhạc còn lại, 0..1)
        static readonly Dictionary<string, float> DuckTable = new Dictionary<string, float>
        {
            { "ult_cast", 0.45f }, { "ko", 0.35f }, { "boss_phase", 0.5f }, { "boss_roar", 0.65f },
            { "win", 0.3f }, { "lose", 0.3f }, { "ui_levelup", 0.6f }, { "water_wave", 0.65f }, { "gong", 0.75f },
        };
        float duck = 1f, duckTarget = 1f, duckUntil;

        public static void Duck(float level, float seconds)
        {
            Sfx s = I;
            float now = Time.unscaledTime;
            if (now >= s.duckUntil || level < s.duckTarget) s.duckTarget = level;
            s.duckUntil = Mathf.Max(s.duckUntil, now + seconds);
        }

        // ---- Pause: nhạc + tiếng nền lọc thấp (nghe như sau cánh cửa), nhỏ hơn chút
        bool muffled;
        float muffle;       // 0..1

        public static void SetMuffled(bool on)
        {
            if (instance == null && !on) return;
            I.muffled = on;
        }

        // ---- nhạc nền: đổi bài thì bài cũ nhỏ dần rồi bài mới to dần (không cắt cụt)
        float fade = 1f;
        AudioClip pending;
        bool hasPending;

        public static void PlayMusic(string name)
        {
            Sfx s = I;
            if (Backend != null && Backend.PlayMusic(name))
            {
                // FMOD lo nhạc: tắt dần nhạc AudioSource (nếu đang phát)
                s.muffled = false; s.musicName = name;
                if (s.music.isPlaying) { s.pending = null; s.hasPending = true; }
                return;
            }
            if (s.musicName == name && (s.music.isPlaying || s.hasPending)) return;
            s.muffled = false;
            AudioClip c = Get(name);
            s.musicName = name;
            if (!s.music.isPlaying)
            {
                s.hasPending = false;
                if (c == null) return;
                s.music.clip = c; s.fade = 0f; s.music.volume = 0f; s.music.Play();
                return;
            }
            s.pending = c; s.hasPending = true;
        }

        void Update()
        {
            if (music == null) return;
            float dt = Time.unscaledDeltaTime, now = Time.unscaledTime;
            if (hasPending)
            {
                fade = Mathf.MoveTowards(fade, 0f, dt / 0.35f);
                if (fade <= 0f)
                {
                    hasPending = false;
                    music.Stop();
                    if (pending != null) { music.clip = pending; music.Play(); }
                    pending = null;
                }
            }
            else if (music.isPlaying) fade = Mathf.MoveTowards(fade, 1f, dt / 0.8f);

            if (now >= duckUntil) duckTarget = 1f;
            duck = Mathf.MoveTowards(duck, duckTarget, dt / (duckTarget < duck ? 0.08f : 0.9f));      // xuống nhanh, lên chậm
            muffle = Mathf.MoveTowards(muffle, muffled ? 1f : 0f, dt / 0.25f);
            float cut = Mathf.Lerp(22000f, 750f, Mathf.Pow(muffle, 0.5f));
            musicLp.cutoffFrequency = cut; ambLp.cutoffFrequency = cut;

            music.volume = GameSettings.Music * 0.6f * fade * duck * (1f - 0.25f * muffle);
            if (amb != null)
            {
                bool want = !string.IsNullOrEmpty(ambName);
                ambFade = Mathf.MoveTowards(ambFade, want ? 1f : 0f, dt / (want ? 1.5f : 0.6f));
                if (!want && ambFade <= 0f && amb.isPlaying) amb.Stop();
                amb.volume = GameSettings.Sound * 0.32f * ambFade * (0.55f + 0.45f * duck) * (1f - 0.4f * muffle);
            }
            if (Backend != null)
                Backend.Tick(GameSettings.Music * 0.6f * duck * (1f - 0.25f * muffle), GameSettings.Sound * 0.32f * (0.55f + 0.45f * duck) * (1f - 0.4f * muffle), muffle);
        }

        /// <summary>Tiếng nền lặp của khung cảnh (gió, thác, mưa...). null = tắt dần.</summary>
        public static void PlayAmbience(string name)
        {
            if (instance == null && string.IsNullOrEmpty(name)) return;
            Sfx s = I;
            if (s.ambName == name) return;
            s.ambName = name;
            if (Backend != null && Backend.PlayAmbience(name)) { if (!string.IsNullOrEmpty(name)) s.ambName = null; return; }
            if (string.IsNullOrEmpty(name)) return;
            AudioClip c = Get(name);
            if (c == null) { s.ambName = null; return; }
            if (s.amb.clip != c) { s.amb.clip = c; s.ambFade = 0f; s.amb.volume = 0f; s.amb.Play(); }
            else if (!s.amb.isPlaying) s.amb.Play();
        }

        public static void RefreshVolume()
        {
            if (instance != null) instance.music.volume = GameSettings.Music * 0.6f * instance.fade * instance.duck;
        }

        // ---- bước chân
        static int lastStep = -1;
        static readonly string[] StepNames = { "step1", "step2", "step3" };      // không ghép chuỗi mỗi bước (bớt rác GC)
        /// <summary>Bước chân của người chơi / đối thủ (FighterRig gọi theo nhịp chạy). heavy: boss.</summary>
        public static void Step(Vector3 pos, bool heavy, float volume)
        {
            if (heavy) { PlayAt("step_heavy", pos, volume, Random.Range(0.9f, 1.05f)); return; }
            int i = Random.Range(0, 3);
            if (i == lastStep) i = (i + 1) % 3;
            lastStep = i;
            PlayAt(StepNames[i], pos, volume, Random.Range(0.92f, 1.08f));
        }

        // ---- âm theo loại vũ khí / loại phép
        /// <summary>Tiếng vung vũ khí của Player. heavy: đòn kết / vật (trầm hơn). at: vị trí (lệch trái / phải).</summary>
        public static void Swing(WeaponKind k, bool heavy = false, float volume = 0.5f, Vector3? at = null)
        {
            string n; float pitch = 1f;
            switch (k)
            {
                case WeaponKind.Dagger: n = "swing_light"; break;
                case WeaponKind.Gloves: n = "swing_fist"; break;
                case WeaponKind.Greatsword: n = "swing_heavy"; break;
                case WeaponKind.Staff: n = "swing_staff"; break;
                case WeaponKind.Kusarigama: n = "swing_chain"; break;
                case WeaponKind.Spear: n = Blade(); pitch = 1.15f; break;
                default: n = Blade(); break;
            }
            PlayPan(n, volume, pitch * (heavy ? 0.85f : 1f) * Random.Range(0.94f, 1.06f), at.HasValue ? PanOf(at.Value) : 0f);
        }

        static int lastBlade = -1, lastHit = -1;
        static readonly string[] Blades = { "swing_blade", "swing_blade2", "swing_blade3" };
        static readonly string[] Hits = { "hit", "hit2", "hit3" };
        static string Pick(string[] a, ref int last)
        {
            int i = Random.Range(0, a.Length);
            if (i == last) i = (i + 1) % a.Length;
            last = i;
            return a[i];
        }
        static string Blade() { return Pick(Blades, ref lastBlade); }

        /// <summary>Tiếng trúng đòn: lưỡi sắc, vật tù (găng / gậy) hoặc đòn nặng.</summary>
        public static void Hit(WeaponKind k, bool heavy, float volume = 0.9f)
        {
            Hit(k, heavy, false, volume);
        }

        /// <summary>crit: thêm tiếng chí mạng đè lên tiếng trúng thường. at: vị trí người bị trúng (lệch trái / phải).</summary>
        public static void Hit(WeaponKind k, bool heavy, bool crit, float volume = 0.9f, Vector3? at = null)
        {
            float pan = at.HasValue ? PanOf(at.Value) : 0f;
            bool blunt = k == WeaponKind.Gloves || k == WeaponKind.Staff;
            if (heavy)
            {
                PlayPan("hit_heavy", volume, Random.Range(0.93f, 1.07f), pan);
                // đòn nặng của vũ khí có lưỡi vẫn nghe thấy tiếng lưỡi (nhỏ) bên dưới tiếng va
                if (!blunt) { string kind = HitKind(k); if (Exists(kind)) PlayPan(kind, volume * 0.45f, Random.Range(0.9f, 1f), pan); }
            }
            else if (blunt) PlayPan("hit_blunt", volume, Random.Range(0.93f, 1.07f), pan);
            else
            {
                // tiếng trúng theo kiểu vũ khí (chém / đâm); bank cũ chưa có thì dùng 3 tiếng trúng chung như trước
                string kind = HitKind(k);
                PlayPan(Exists(kind) ? kind : Pick(Hits, ref lastHit), volume * 1.05f, Random.Range(0.93f, 1.07f), pan);
            }
            if (crit) PlayPan("hit_crit", volume * 0.85f, Random.Range(0.96f, 1.04f), pan);
        }

        /// <summary>Kiểu tiếng trúng của vũ khí có lưỡi: đâm (giáo, dao găm) hay chém (kiếm, đại đao, liềm xích).</summary>
        static string HitKind(WeaponKind k) { return k == WeaponKind.Spear || k == WeaponKind.Dagger ? "hit_pierce" : "hit_slash"; }

        static readonly Dictionary<string, bool> exists = new Dictionary<string, bool>();
        /// <summary>Có tiếng này không (event FMOD hoặc file Resources/Audio).</summary>
        static bool Exists(string name)
        {
            bool b;
            if (exists.TryGetValue(name, out b)) return b;
            b = (Backend != null && Backend.Has(name)) || Get(name) != null;
            exists[name] = b;
            return b;
        }

        /// <summary>Đối thủ / boss vung đòn (kể cả trượt). scale: đòn nặng / boss trầm và to hơn.</summary>
        public static void EnemySwing(float scale, Vector3? at = null) { EnemySwing(scale, at, RigWeapon.GruntSword); }

        /// <summary>
        /// Tiếng vung theo vũ khí đối thủ đang cầm (găng vù ngắn, đại đao / dao phay trầm nặng, xích leng keng...),
        /// </summary>
        public static void EnemySwing(float scale, Vector3? at, RigWeapon w)
        {
            string n; float pitch = 1f;
            switch (w)
            {
                case RigWeapon.Dagger: n = "swing_light"; break;
                case RigWeapon.Gloves: n = "swing_fist"; break;
                case RigWeapon.Greatsword: case RigWeapon.Cleaver: n = "swing_heavy"; break;
                case RigWeapon.Staff: case RigWeapon.CasterStaff: n = "swing_staff"; break;
                case RigWeapon.Kusarigama: n = "swing_chain"; break;
                case RigWeapon.Spear: n = "swing_blade"; pitch = 1.12f; break;
                case RigWeapon.Sword: case RigWeapon.ShieldSword: n = Blade(); break;
                default: n = "swing_enemy"; break;
            }
            if (!Exists(n)) n = "swing_enemy";
            float vol = Mathf.Clamp(0.32f + 0.2f * (scale - 1f), 0.25f, 0.5f);
            PlayPan(n, vol, pitch * Random.Range(0.94f, 1.06f) / Mathf.Max(0.8f, scale * 0.9f), at.HasValue ? PanOf(at.Value) : 0f);
        }

        /// <summary>
        /// Tiếng phép trúng người theo hệ (imp_fire, imp_ice, imp_lightning...): mỗi file ghép 3 dải - lớp trầm "thịch", thân tiếng của hệ, lớp rít cao -
        /// cộng đuôi vang ngắn. Lệch cao độ ngẫu nhiên mỗi lần để nhát liên tiếp không lặp y hệt. Thiếu file thì im (tiếng niệm vẫn có).
        /// </summary>
        public static void SpellImpact(string clip, Vector3 at, float volume)
        {
            if (!Exists(clip)) return;
            PlayPan(clip, volume, Random.Range(0.93f, 1.07f), PanOf(at) * 0.7f);
        }

        static readonly Dictionary<SpellId, string> spellClip = new Dictionary<SpellId, string>();

        /// <summary>Tiếng niệm phép theo hệ của phép.</summary>
        public static void Spell(SpellId id, Vector3? at = null)
        {
            float pan = at.HasValue ? PanOf(at.Value) * 0.6f : 0f;
            // mỗi phép có tiếng niệm riêng (Audio/sp_<tên phép>, AudioGen.MakeSfx3); thiếu file thì dùng tiếng theo hệ như cũ
            string own;
            if (!spellClip.TryGetValue(id, out own)) { own = "sp_" + id.ToString().ToLower(); spellClip[id] = own; }
            if ((Backend != null && Backend.Has(own)) || Get(own) != null) { PlayPan(own, 0.9f, Random.Range(0.97f, 1.03f), pan); return; }
            switch (id)
            {
                case SpellId.SlashWave: case SpellId.RepelPulse: Play("spell_wind", 0.9f); break;
                case SpellId.Quake: Play("spell_earth", 1f); break;
                case SpellId.ChainLightning: case SpellId.StunBolt: case SpellId.ThunderSnare: Play("spell_lightning", 0.9f); break;
                case SpellId.FlameNova: case SpellId.MeteorFall: case SpellId.Phoenix: Play("spell_fire", 1f); break;
                case SpellId.FrostZone: Play("spell_ice", 0.9f); break;
                case SpellId.ShadowRain: case SpellId.GravityWell: case SpellId.TimeRift: case SpellId.SoulLink:
                case SpellId.LifeSiphon: case SpellId.TwinShadow: case SpellId.BloodPact: Play("spell_dark", 0.9f); break;
                case SpellId.IronSkin: case SpellId.Barrier: case SpellId.CounterStance: case SpellId.Sanctuary: Play("shield", 0.9f); break;
                case SpellId.Heal: case SpellId.Regeneration: case SpellId.Purify: case SpellId.ManaBloom: Play("heal", 0.9f); break;
                case SpellId.SpearOfLight: case SpellId.RadiantBurst: Play("perfect", 0.9f, 0.9f); break;
                case SpellId.ShadowStep: Play("teleport", 0.9f); break;
                case SpellId.VenomKunai: Play("arrow", 0.9f); break;
                case SpellId.ThousandCuts: Play("swing_light", 0.9f); break;
                case SpellId.BindingChains: Play("swing_chain", 0.9f); break;
                case SpellId.Tempest: Play("spell_lightning", 1f, 0.8f); break;
                case SpellId.DragonFlame: Play("spell_fire", 1f, 0.75f); break;
                case SpellId.MirrorAegis: Play("shield", 1f, 1.2f); break;
                case SpellId.AsuraForm: Play("boss_roar", 0.7f, 1.3f); break;
                case SpellId.WarBanner: Play("buff", 1f, 0.8f); break;
                case SpellId.PhoenixRebirth: Play("spell_fire", 0.8f, 1.3f); Play("heal", 0.8f, 0.9f); break;
                case SpellId.SacredRain: Play("heal", 1f, 0.8f); break;
                case SpellId.AbsoluteZero: Play("spell_ice", 1f, 0.7f); break;
                case SpellId.PhantomBlades: Play("spell_dark", 0.9f, 1.2f); break;
                case SpellId.BlackHole: Play("spell_dark", 1f, 0.6f); break;
                case SpellId.AquaLance: Play("water_cast", 0.9f, 1.1f); break;
                case SpellId.MistVeil: Play("water_cast", 0.7f, 0.8f); Play("spell_wind", 0.4f, 0.6f); break;
                case SpellId.Flood: Play("water_cast", 0.7f, 0.85f); Play("water_flow", 0.9f); break;
                case SpellId.Tsunami: Play("water_cast", 0.9f, 0.7f); break;
                default: Play("buff", 0.9f); break;
            }
        }
    }
}
