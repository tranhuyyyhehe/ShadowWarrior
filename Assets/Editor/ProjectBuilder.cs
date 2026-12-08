using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShadowWarrior.EditorTools
{
    /// <summary>Tự dựng toàn bộ project (config, animation, prefab, scene) khi mở lần đầu. Menu: Shadow Warrior > Rebuild Project.</summary>
    public static class ProjectBuilder
    {
        const int ConfigVersion = 5;   // tăng khi đổi giá trị mặc định của GameConfig
        const string SessionKey = "SW_AutoBuildTried";
        const string HomePath = "Assets/Scenes/Home.unity";
        const string GameplayPath = "Assets/Scenes/MainGameplay.unity";
        const string ConfigPath = "Assets/Resources/Config/GameConfig.asset";
        const string ControllerPath = "Assets/Animations/Player/Player.controller";
        const string SquarePath = "Assets/Sprites/Placeholders/Square.png";
        const string HomeBgPath = "Assets/Sprites/Backgrounds/HomeNight.png";
        const string GameBgPath = "Assets/Sprites/Backgrounds/BambooNight.png";
        const string AvatarPath = "Assets/Sprites/UI/AvatarFrame.png";
        const string SettingsIconPath = "Assets/Sprites/UI/SettingsIcon.png";
        const string ShaderPath = "Assets/Shaders/SpriteFlash.shader";
        const string MaterialPath = "Assets/Materials/SpriteFlash.mat";
        const int PlayerMargin = 4;   // px chừa dưới chân trên canvas frame

        [InitializeOnLoadMethod]
        static void AutoRun()
        {
            if (SessionState.GetBool(SessionKey, false)) return;
            EditorApplication.update += WaitThenBuild;
        }

        static void WaitThenBuild()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= WaitThenBuild;
            SessionState.SetBool(SessionKey, true);
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            bool upToDate = cfg != null && cfg.configVersion >= ConfigVersion;
            if (upToDate && File.Exists(HomePath) && File.Exists(GameplayPath) && File.Exists(ControllerPath) &&
                File.Exists("Assets/Animations/Enemies/Melee.controller")) return;
            SafeBuild();
        }

        [MenuItem("Shadow Warrior/Rebuild Project")]
        static void Rebuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SafeBuild();
        }

        static void SafeBuild()
        {
            try { Build(); }
            catch (Exception e) { Debug.LogError("[ShadowWarrior] Dựng project thất bại: " + e); }
        }

        static void Build()
        {
            EnsureLayersAndTags();
            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Prefabs");
            EnsureFolder("Assets/Materials");
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/Config");
            EnsureFolder("Assets/Animations");
            EnsureFolder("Assets/Animations/Player");
            EnsureFolder("Assets/Animations/Enemies");

            ImportAll();
            Sprite square = LoadSprite(SquarePath);
            Sprite homeBg = LoadSprite(HomeBgPath);
            Sprite gameBg = LoadSprite(GameBgPath);
            Sprite avatar = LoadSprite(AvatarPath);
            Sprite settingsIcon = LoadSprite(SettingsIconPath);

            GameConfig cfg = LoadOrCreate<GameConfig>(ConfigPath);
            if (cfg.configVersion < ConfigVersion)
            {
                // Nâng cấp giá trị mặc định (số liệu cân bằng mới). Muốn giữ chỉnh tay thì tăng configVersion thủ công sau khi sửa.
                var fresh = ScriptableObject.CreateInstance<GameConfig>();
                EditorUtility.CopySerialized(fresh, cfg);
                cfg.configVersion = ConfigVersion;
                EditorUtility.SetDirty(cfg);
            }

            // Level (50) và trang bị (40) được sinh từ code lúc chạy (LevelDatabase.Build / ItemCatalog.Build), không cần asset.
            AssetDatabase.SaveAssets();

            Material flashMat = BuildFlashMaterial();

            AnimatorController playerController = BuildPlayerAnimator(cfg);
            GameObject playerPrefab = BuildPlayerPrefab(cfg, playerController, flashMat);
            GameObject meleePrefab = BuildEnemyPrefab("Melee", EnemyType.Melee, cfg, flashMat, 4);
            GameObject archerPrefab = BuildEnemyPrefab("Archer", EnemyType.Archer, cfg, flashMat, 5);
            GameObject bossPrefab = BuildEnemyPrefab("Boss", EnemyType.Boss, cfg, flashMat, 4);
            GameObject arrowPrefab = BuildArrowPrefab(square);

            BuildHomeScene(cfg, homeBg, avatar, settingsIcon, playerController, flashMat);
            BuildGameplayScene(cfg, gameBg, avatar, playerPrefab, meleePrefab, archerPrefab, bossPrefab, arrowPrefab);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(HomePath, true),
                new EditorBuildSettingsScene(GameplayPath, true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(HomePath);
            Debug.Log("[ShadowWarrior] Dựng xong. Mở scene Home và bấm Play.");
        }

        // ---------- Import ----------
        static void ImportAll()
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites" }))
                    AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(ShaderPath, ImportAssetOptions.ForceUpdate);
            }
            finally { AssetDatabase.StopAssetEditing(); }
            // FindAssets có thể chưa thấy file mới khi mở lần đầu: import trực tiếp các ảnh quan trọng.
            foreach (string p in new[] { SquarePath, HomeBgPath, GameBgPath, AvatarPath, SettingsIconPath })
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
            foreach (string f in Directory.GetFiles("Assets/Sprites", "*.png", SearchOption.AllDirectories))
                AssetDatabase.ImportAsset(f.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
        }

        static Sprite LoadSprite(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) throw new Exception("Không load được sprite " + path);
            return s;
        }

        static Material BuildFlashMaterial()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null) shader = Shader.Find("ShadowWarrior/SpriteFlash");
            if (shader == null)
            {
                Debug.LogWarning("[ShadowWarrior] Không tìm thấy shader SpriteFlash, hiệu ứng nháy màu sẽ tắt.");
                return null;
            }
            if (File.Exists(MaterialPath)) AssetDatabase.DeleteAsset(MaterialPath);
            var mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, MaterialPath);
            return mat;
        }

        // ---------- Layers / Tags ----------
        static void EnsureLayersAndTags()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogWarning("[ShadowWarrior] Không đọc được TagManager. Hãy tạo thủ công layer: 8 Player, 9 Ground, 10 Enemy.");
                return;
            }
            var tm = new SerializedObject(assets[0]);
            SerializedProperty layers = tm.FindProperty("layers");
            SetLayer(layers, Layers.Player, Layers.PlayerName);
            SetLayer(layers, Layers.Ground, Layers.GroundName);
            SetLayer(layers, Layers.Enemy, Layers.EnemyName);
            tm.ApplyModifiedProperties();
            try { UnityEditorInternal.InternalEditorUtility.AddTag("Enemy"); } catch (Exception) { }
        }

        static void SetLayer(SerializedProperty layers, int index, string layerName)
        {
            SerializedProperty p = layers.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(p.stringValue) || p.stringValue == layerName) p.stringValue = layerName;
            else Debug.LogError("[ShadowWarrior] Layer " + index + " đã được dùng bởi '" + p.stringValue + "'. Cần layer '" + layerName + "' ở vị trí này.");
        }

        static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string parent = Path.GetDirectoryName(path).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
            }
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var so = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(so, path);
            return so;
        }

        // ---------- Animation ----------
        static Sprite[] LoadFrames(string folder, string anim)
        {
            string dir = "Assets/Sprites/" + folder + "/" + anim;
            if (!Directory.Exists(dir)) return null;
            string[] files = Directory.GetFiles(dir, anim + "_*.png");
            Array.Sort(files, StringComparer.Ordinal);
            var sprites = new Sprite[files.Length];
            for (int i = 0; i < files.Length; i++)
            {
                sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(files[i].Replace('\\', '/'));
                if (sprites[i] == null) throw new Exception("Không load được sprite " + files[i]);
            }
            return sprites;
        }

        static Sprite[] Repeat(Sprite s, int n)
        {
            var arr = new Sprite[n];
            for (int i = 0; i < n; i++) arr[i] = s;
            return arr;
        }

        static AnimationClip MakeClip(string clipPath, Sprite[] sprites, float fps, bool loop, int hitFrame)
        {
            var clip = new AnimationClip();
            clip.frameRate = fps;
            int n = sprites.Length;
            var keys = new ObjectReferenceKeyframe[n + 1];
            for (int i = 0; i < n; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };
            keys[n] = new ObjectReferenceKeyframe { time = n / fps, value = loop ? sprites[0] : sprites[n - 1] };
            var binding = new EditorCurveBinding { type = typeof(SpriteRenderer), path = "Visual", propertyName = "m_Sprite" };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            AnimationClipSettings st = AnimationUtility.GetAnimationClipSettings(clip);
            st.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, st);
            if (hitFrame >= 0)
                AnimationUtility.SetAnimationEvents(clip, new[] { new AnimationEvent { time = hitFrame / fps, functionName = "OnAttackHit" } });
            if (File.Exists(clipPath)) AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }

        // Player ---------------------------------------------------------
        static readonly string[] PlayerAnims = { "Idle", "Run", "Jump", "Attack1", "Attack2", "Block", "Hit", "Death", "Cast" };
        // Cast mượn 4 frame đầu (tư thế giơ kiếm) của Attack2, không cần ảnh riêng.
        // Clip cắt không đạt chất lượng / chưa có ảnh => placeholder (giữ frame Idle_00). Xoá tên khỏi danh sách sau khi có ảnh tốt hơn.
        static readonly HashSet<string> PlayerPlaceholders = new HashSet<string>();
        const int PlayerAttackHitFrame = 4;   // frame vệt chém xuất hiện rõ nhất (Attack1 và Attack2)

        static bool IsLoop(string n) { return n == "Idle" || n == "Run" || n == "Jump" || n == "Block" || n == "Walk"; }

        static Sprite[] CastFrames(int n)
        {
            Sprite[] a = LoadFrames("Player", "Attack2");
            if (a == null || a.Length < 4) return null;
            var arr = new Sprite[n];
            for (int i = 0; i < n; i++) arr[i] = a[Math.Min(3, i * 4 / n)];
            return arr;
        }

        static AnimatorController BuildPlayerAnimator(GameConfig cfg)
        {
            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            float fps = cfg.animFps;
            Sprite[] idle = LoadFrames("Player", "Idle");
            if (idle == null || idle.Length == 0) throw new Exception("Thiếu frame Assets/Sprites/Player/Idle");

            foreach (string anim in PlayerAnims)
            {
                Sprite[] sprites = anim == "Cast" ? CastFrames(cfg.animFrames) : PlayerPlaceholders.Contains(anim) ? Repeat(idle[0], cfg.animFrames) : LoadFrames("Player", anim);
                if (sprites == null || sprites.Length == 0) throw new Exception("Thiếu frame Player/" + anim);
                int hit = (anim == "Attack1" || anim == "Attack2") ? PlayerAttackHitFrame : -1;
                AnimationClip clip = MakeClip("Assets/Animations/Player/Player_" + anim + ".anim", sprites, fps, IsLoop(anim), hit);
                AnimatorState state = sm.AddState(anim);
                state.motion = clip;
                if (anim == "Hit") state.speed = clip.length / cfg.hitStunSeconds;   // chạy hết clip trong thời gian khựng
                if (anim == "Idle") sm.defaultState = state;
            }
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        // Quái -----------------------------------------------------------
        static readonly string[] EnemyAnims = { "Idle", "Walk", "Attack", "Hit", "Death" };
        // Boss Attack cắt không đạt (bảng chồng hình) => placeholder.
        static readonly HashSet<string> EnemyPlaceholders = new HashSet<string> { "Boss/Attack" };

        static AnimatorController BuildEnemyAnimator(string typeName, GameConfig cfg, int attackHitFrame, out float attackSeconds, out float deathSeconds)
        {
            string path = "Assets/Animations/Enemies/" + typeName + ".controller";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            float fps = cfg.animFps;
            attackSeconds = cfg.animFrames / fps;
            deathSeconds = cfg.animFrames / fps;
            Sprite[] idle = LoadFrames("Enemies/" + typeName, "Idle");
            if (idle == null || idle.Length == 0) throw new Exception("Thiếu frame Enemies/" + typeName + "/Idle");

            foreach (string anim in EnemyAnims)
            {
                bool placeholder = EnemyPlaceholders.Contains(typeName + "/" + anim);
                Sprite[] sprites = placeholder ? Repeat(idle[0], cfg.animFrames) : LoadFrames("Enemies/" + typeName, anim);
                if (sprites == null || sprites.Length == 0) throw new Exception("Thiếu frame Enemies/" + typeName + "/" + anim);
                AnimationClip clip = MakeClip("Assets/Animations/Enemies/" + typeName + "_" + anim + ".anim", sprites, fps, IsLoop(anim), anim == "Attack" ? attackHitFrame : -1);
                AnimatorState state = sm.AddState(anim);
                state.motion = clip;
                if (anim == "Hit") state.speed = clip.length / cfg.hitStunSeconds;
                if (anim == "Attack") attackSeconds = clip.length;
                if (anim == "Death") deathSeconds = clip.length;
                if (anim == "Idle") sm.defaultState = state;
            }
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        // ---------- Prefabs ----------
        static GameObject SavePrefab(GameObject go, string name)
        {
            string path = "Assets/Prefabs/" + name + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject NewCharacter(string name, int layer, float width, float height, Sprite idle0, Material flashMat, bool isPlayer, out Transform visual)
        {
            var go = new GameObject(name);
            go.layer = layer;
            var vis = new GameObject("Visual");
            vis.layer = layer;
            vis.transform.SetParent(go.transform, false);
            vis.transform.localPosition = new Vector3(0f, -(float)PlayerMargin / SpriteImportPostprocessor.PlayerPpu, 0f);
            var sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = idle0;
            sr.sortingOrder = 10;

            // Lớp nháy màu: bản sao sprite vẽ phẳng bằng shader SpriteFlash, alpha 0 khi không bị đánh.
            var fl = new GameObject("Flash");
            fl.layer = layer;
            fl.transform.SetParent(vis.transform, false);
            var fsr = fl.AddComponent<SpriteRenderer>();
            fsr.sprite = idle0;
            fsr.sortingOrder = 11;
            fsr.color = new Color(1f, 0.25f, 0.2f, 0f);
            if (flashMat != null) fsr.sharedMaterial = flashMat;
            var hf = go.AddComponent<HitFlash>();
            hf.main = sr;
            hf.flash = fsr;
            var vm = go.AddComponent<VisualMotion>();
            vm.visual = vis.transform;
            var rim = go.AddComponent<RimLight>();
            rim.isPlayer = isPlayer;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, height);
            col.offset = new Vector2(0f, height * 0.5f);
            visual = vis.transform;
            return go;
        }

        static GameObject BuildPlayerPrefab(GameConfig cfg, AnimatorController controller, Material flashMat)
        {
            Sprite idle0 = LoadFrames("Player", "Idle")[0];
            Transform vis;
            GameObject go = NewCharacter("Player", Layers.Player, cfg.playerWidth, cfg.playerHeight, idle0, flashMat, true, out vis);
            go.tag = "Player";
            go.AddComponent<Rigidbody2D>();
            go.AddComponent<Health>();
            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            var pc = go.AddComponent<PlayerController>();
            pc.visual = vis;
            return SavePrefab(go, "Player");
        }

        static GameObject BuildEnemyPrefab(string typeName, EnemyType type, GameConfig cfg, Material flashMat, int attackHitFrame)
        {
            float attackSeconds, deathSeconds;
            AnimatorController ctrl = BuildEnemyAnimator(typeName, cfg, attackHitFrame, out attackSeconds, out deathSeconds);
            EnemyTypeStats st = cfg.StatsFor(type);
            Sprite idle0 = LoadFrames("Enemies/" + typeName, "Idle")[0];
            Transform vis;
            GameObject go = NewCharacter(typeName + "Enemy", Layers.Enemy, st.width, st.height, idle0, flashMat, false, out vis);
            try { go.tag = "Enemy"; } catch (Exception) { }
            go.GetComponent<BoxCollider2D>().isTrigger = true;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<Health>();
            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            var ec = go.AddComponent<EnemyController>();
            ec.type = type;
            ec.visual = vis;
            ec.width = st.width;
            ec.height = st.height;
            ec.artFacesRight = true;
            ec.attackSeconds = attackSeconds;
            ec.deathSeconds = deathSeconds;
            ec.hitSeconds = attackHitFrame >= 0 ? attackHitFrame / (float)cfg.animFps : attackSeconds * 0.5f;
            return SavePrefab(go, typeName + "Enemy");
        }

        static GameObject BuildArrowPrefab(Sprite square)
        {
            var go = new GameObject("Arrow");
            go.transform.localScale = new Vector3(0.6f, 0.12f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color32(0xF0, 0xC0, 0x60, 0xFF);
            sr.sortingOrder = 20;
            go.AddComponent<ArrowProjectile>();
            return SavePrefab(go, "Arrow");
        }

        // ---------- Scenes ----------
        static Camera NewCamera(float orthoSize, Color bg)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bg;
            go.AddComponent<AudioListener>();
            return cam;
        }

        static void BuildHomeScene(GameConfig cfg, Sprite homeBg, Sprite avatar, Sprite settingsIcon, RuntimeAnimatorController playerController, Material flashMat)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera cam = NewCamera(cfg.cameraOrthoSize, Color.black);
            cam.gameObject.AddComponent<CameraAspectLock>();

            var bg = new GameObject("Background");
            var bsr = bg.AddComponent<SpriteRenderer>();
            bsr.sprite = homeBg;
            bsr.sortingOrder = -100;
            bg.AddComponent<BackgroundFit>();

            // Nhân vật đứng trên sàn gỗ (vị trí đo từ ảnh mẫu), chạy clip IDLE qua Animator (clip trỏ vào con "Visual").
            var ch = new GameObject("Character");
            ch.transform.position = new Vector3(-3.2f, -3.5f, 0f);
            var vis = new GameObject("Visual");
            vis.transform.SetParent(ch.transform, false);
            var csr = vis.AddComponent<SpriteRenderer>();
            csr.sprite = LoadFrames("Player", "Idle")[0];
            csr.sortingOrder = 10;
            var anim = ch.AddComponent<Animator>();
            anim.runtimeAnimatorController = playerController;
            var cvm = ch.AddComponent<VisualMotion>();
            cvm.visual = vis.transform;
            ch.AddComponent<HomeCharacter>();
            var crim = ch.AddComponent<RimLight>();
            crim.isPlayer = true;
            crim.mainRenderer = csr;
            crim.rimMaterial = flashMat;
            crim.thickness = 0.05f;

            var petals = new GameObject("PetalRain");
            petals.AddComponent<PetalRain>();

            var go = new GameObject("HomeScreen");
            var hs = go.AddComponent<HomeScreen>();
            hs.avatarFrame = avatar;
            hs.settingsIcon = settingsIcon;
            EditorSceneManager.SaveScene(scene, HomePath);
        }

        static void BuildGameplayScene(GameConfig cfg, Sprite gameBg, Sprite avatar, GameObject playerPrefab, GameObject melee,
                                       GameObject archer, GameObject boss, GameObject arrow)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera cam = NewCamera(cfg.cameraOrthoSize, Color.black);
            cam.gameObject.AddComponent<CameraAspectLock>();
            cam.gameObject.AddComponent<CameraShake>();

            var bg = new GameObject("Background");
            var bsr = bg.AddComponent<SpriteRenderer>();
            bsr.sprite = gameBg;
            bsr.sortingOrder = -100;
            bg.AddComponent<BackgroundFit>();

            float groundY = ArenaBounds.GroundY(cfg);
            var ground = new GameObject("Ground");
            ground.layer = Layers.Ground;
            ground.transform.position = new Vector3(0f, groundY - 1f, 0f);
            var gc = ground.AddComponent<BoxCollider2D>();
            gc.size = new Vector2(200f, 2f);

            new GameObject("PetalRain").AddComponent<PetalRain>();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = new Vector3(-6.4f, groundY, 0f);

            var wm = new GameObject("WaveManager").AddComponent<WaveManager>();
            wm.meleePrefab = melee.GetComponent<EnemyController>();
            wm.archerPrefab = archer.GetComponent<EnemyController>();
            wm.bossPrefab = boss.GetComponent<EnemyController>();
            wm.arrowPrefab = arrow.GetComponent<ArrowProjectile>();

            var gcn = new GameObject("GameplayController").AddComponent<GameplayController>();
            gcn.player = player.GetComponent<PlayerController>();
            gcn.waves = wm;
            gcn.spells = gcn.gameObject.AddComponent<SpellController>();
            gcn.avatarFrame = avatar;

            EditorSceneManager.SaveScene(scene, GameplayPath);
        }
    }
}
