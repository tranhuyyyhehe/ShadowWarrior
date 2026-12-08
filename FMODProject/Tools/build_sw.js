// Dá»±ng láº¡i toÃ n bá»™ project FMOD cá»§a Shadow Warrior tá»« cÃ¡c file trong FMODProject/Assets (cháº¡y báº±ng dÃ²ng lá»‡nh):
//   fmodstudiocl.exe -script Tools/build_sw.js ShadowWarrior.fspro
// XoÃ¡ háº¿t event / asset / bus / bank cÅ© rá»“i táº¡o láº¡i: má»—i tiáº¿ng cá»§a game lÃ  1 event cÃ¹ng tÃªn (event:/<NhÃ³m>/<tÃªn>),
// tiáº¿ng va cháº¡m / bÆ°á»›c chÃ¢n / giao diá»‡n Ä‘Æ°á»£c trá»™n thÃªm lá»›p tiáº¿ng Kenney (CC0), nháº¡c tráº­n / boss / menu thay báº±ng nháº¡c CC0 táº£i vá»,
// thÃªm nhÃ³m Voice (cÃ¢u hÃ´ "Fight!", "You win"...). NhÃ³m Ã¢m: Music, Ambience, SFX, Spells, UI, Voice (+ Reverb dÃ¹ng chung).
var P = studio.project;
var root = P.filePath.replace(/[\\\/][^\\\/]*$/, "") + "/Assets/";
function log(s) { studio.system.print(s); }
function tryDo(what, f) { try { return f(); } catch (e) { log("WARN " + what + ": " + e); return null; } }

// ---------------------------------------------------------------- dá»n sáº¡ch
// KHÃ”NG xoÃ¡ AudioFile: FMOD xoÃ¡ luÃ´n file trÃªn Ä‘Ä©a. Asset Ä‘Ã£ cÃ³ thÃ¬ dÃ¹ng láº¡i (A() tÃ¬m theo Ä‘Æ°á»ng dáº«n).
// KhÃ´ng Ä‘áº·t script nÃ y trong FMODProject/Scripts: FMOD Studio tá»± cháº¡y má»i file á»Ÿ Ä‘Ã³ má»—i láº§n má»Ÿ project.
["Event", "EventFolder", "Snapshot", "GameParameter"].forEach(function (t) {
    P.model[t].findInstances().forEach(function (o) {
        if (o.isOfExactType && o.isOfExactType("MasterEventFolder")) return;
        if (o === P.workspace.masterEventFolder) return;
        tryDo("delete " + t, function () { P.deleteObject(o); });
    });
});
P.model.Bank.findInstances().forEach(function (b) { if (!b.isMasterBank) tryDo("delete bank", function () { P.deleteObject(b); }); });
P.model.MixerGroup.findInstances().forEach(function (b) { tryDo("delete bus", function () { P.deleteObject(b); }); });
P.model.MixerReturn.findInstances().forEach(function (b) { tryDo("delete return", function () { P.deleteObject(b); }); });

// ---------------------------------------------------------------- nhÃ³m Ã¢m
var mixer = P.workspace.mixer, master = mixer.masterBus;
function bus(name) { var b = P.create("MixerGroup"); b.name = name; b.output = master; return b; }
var B = { Music: bus("Music"), Ambience: bus("Ambience"), SFX: bus("SFX"), Spells: bus("Spells"), UI: bus("UI"), Voice: bus("Voice") };
var reverb = tryDo("reverb return", function () { var r = P.create("MixerReturn"); r.name = "Reverb"; r.output = master; r.effectChain.addEffect("SFXReverbEffect"); return r; });
if (reverb) {
    // tiáº¿ng Ä‘Ã¡nh / phÃ©p vang nháº¹ nhÆ° trong sÃ¢n Ä‘áº¥u ngoÃ i trá»i
    [["SFX", -14], ["Spells", -10], ["Voice", -16]].forEach(function (s) {
        tryDo("send " + s[0], function () {
            var fx = P.create("MixerSend"); fx.mixerReturn = reverb; fx.level = s[1];
            B[s[0]].effectChain.relationships.effects.add(fx);
        });
    });
}
tryDo("music compressor", function () { var c = B.Music.effectChain.addEffect("CompressorEffect"); c.threshold = -16; c.ratio = 2.5; });
tryDo("master limiter", function () { var l = master.effectChain.addEffect("LimiterEffect"); l.ceiling = -0.5; });
B.Music.volume = -2; B.Ambience.volume = -4; B.Voice.volume = 1;

// bản 3.19s: bus Impacts (tiếng trúng / đỡ / K.O.) nằm trong SFX, có Sidechain: mỗi cú đánh nén nhạc + tiếng nền xuống vài dB
// rồi nhả ra sau ~0.25 s, để tiếng đánh luôn nổi lên trên nhạc (cách Mortal Kombat 1, Jedi Survivor làm "ducking").
var IMP = P.create("MixerGroup"); IMP.name = "Impacts"; IMP.output = B.SFX;
var side = tryDo("sidechain", function () { var s = P.create("Sidechain"); IMP.effectChain.relationships.effects.add(s); return s; });
if (side) {
    // ngưỡng / tỉ lệ vừa phải: cú đánh thường nén ~4-6 dB, không "bơm" nhạc lên xuống quá lộ
    [["Music", -20, 2.5], ["Ambience", -22, 2.5]].forEach(function (d) {
        tryDo("duck " + d[0], function () {
            var c = B[d[0]].effectChain.addEffect("CompressorEffect");
            c.threshold = d[1]; c.ratio = d[2]; c.attackTime = 4; c.releaseTime = 260;
            c.relationships.sidechains.add(side);
            log("duck " + d[0] + ": sidechains=" + c.sidechains.length);
        });
    });
}

// ---------------------------------------------------------------- bank
var bank = P.create("Bank"); bank.name = "SW"; bank.folder = P.workspace.masterBankFolder;

// ---------------------------------------------------------------- asset
var assets = {};
P.model.AudioFile.findInstances().forEach(function (a) { assets[a.assetPath] = a; });
function A(rel) {
    if (assets[rel]) return assets[rel];
    var a = tryDo("import " + rel, function () { return P.importAudioFile(root + rel); });
    assets[rel] = a;
    return a;
}

var folders = {};
function folder(name) {
    if (folders[name]) return folders[name];
    var f = P.create("EventFolder"); f.name = name; f.folder = P.workspace.masterEventFolder;
    folders[name] = f; return f;
}

function groupOf(n) {
    if (n.indexOf("ui_") == 0) return "UI";      // phải khớp Sfx.GroupNameOf (đường dẫn event:/<Nhóm>/<tên>)
    if (n.indexOf("vo_") == 0) return "Voice";
    if (n.indexOf("sp_") == 0 || n.indexOf("spell_") == 0 || n.indexOf("water_") == 0 || n == "ult_cast" || n == "heal" || n == "buff" || n == "shield") return "Spells";
    if (n.indexOf("music_") == 0) return "Music";
    if (n.indexOf("amb_") == 0) return "Ambience";
    return "SFX";
}

function range(prefix, from, to, digits, ext) {
    var r = [];
    for (var i = from; i <= to; i++) { var s = "" + i; while (s.length < digits) s = "0" + s; r.push(prefix + s + ext); }
    return r;
}
var K = "Kenney/";
// lá»›p trá»™n thÃªm: [danh sÃ¡ch file (chá»n ngáº«u nhiÃªn má»—i láº§n phÃ¡t), dB]
// bản 3.19s: mỗi tiếng đánh là nhiều lớp chồng lên nhau (cách làm của Mortal Kombat 1, Saints Row IV...):
//   tiếng gốc của game + lớp "thân" (va thịt / gỗ / kim loại) + lớp "đặc trưng vũ khí" (xoẹt lưỡi, xuyên, leng keng xích)
//   + lớp trầm "thịch" (Synth/sub_*, tự tổng hợp bằng Tools/make_sub.ps1) cho đòn nặng / chí mạng.
// Mỗi lớp: [danh sách file (chọn ngẫu nhiên, không lặp file vừa phát), dB, độ lệch cao độ ngẫu nhiên (bán cung), độ lệch âm lượng (dB)]
// -> hai cú đánh liền nhau không bao giờ nghe y hệt. Tiếng cảnh báo (windup) và đỡ hoàn hảo giữ cố định để người chơi nghe là nhận ra.
var CLOTH = [K + "cloth1.ogg", K + "cloth2.ogg", K + "cloth3.ogg", K + "cloth4.ogg"];
var SLICE = [K + "knifeSlice.ogg", K + "knifeSlice2.ogg", K + "chop.ogg", K + "drawKnife1.ogg", K + "drawKnife2.ogg", K + "drawKnife3.ogg"];
var SUB_L = range("Synth/sub_light_", 0, 2, 3, ".wav"), SUB_H = range("Synth/sub_heavy_", 0, 2, 3, ".wav");
var PUNCH_M = range(K + "impactPunch_medium_", 0, 4, 3, ".ogg"), PUNCH_H = range(K + "impactPunch_heavy_", 0, 4, 3, ".ogg");
var SOFT_M = range(K + "impactSoft_medium_", 0, 4, 3, ".ogg"), SOFT_H = range(K + "impactSoft_heavy_", 0, 4, 3, ".ogg");
var LAYERS = {
    hit: [[PUNCH_M, -7, 2, 1.5]],
    hit2: [[PUNCH_M, -7, 2, 1.5]],
    hit3: [[PUNCH_M, -7, 2, 1.5]],
    // chém (kiếm, đại đao, liềm xích): thân + xoẹt lưỡi + trầm nhẹ
    hit_slash: [[PUNCH_M, -8, 2, 1.5], [SLICE, -9, 3, 2], [SUB_L, -11, 1, 1]],
    // đâm (giáo, dao găm): thân mềm + tiếng xuyên kim loại mảnh + xoẹt ngắn
    hit_pierce: [[SOFT_M, -7, 2, 1.5], [range(K + "impactMetal_light_", 0, 4, 3, ".ogg"), -17, 3, 2], [SLICE, -12, 4, 2]],
    // tù (găng, gậy): thịt nặng + gỗ + trầm
    hit_blunt: [[SOFT_H, -4, 2, 1.5], [range(K + "impactWood_medium_", 0, 4, 3, ".ogg"), -13, 2, 2], [SUB_L, -8, 1, 1]],
    // đòn nặng / kết / phá thủ: đấm nặng + trầm dày + giáp rung
    hit_heavy: [[PUNCH_H, -3, 1.5, 1], [SUB_H, -5, 1, 1], [range(K + "impactPlate_light_", 0, 4, 3, ".ogg"), -18, 3, 2]],
    // chí mạng: tiếng kim loại sáng + kính vỡ mảnh + trầm dày (đè lên tiếng trúng thường)
    hit_crit: [[range(K + "impactMetal_light_", 0, 4, 3, ".ogg"), -9, 2, 1], [range(K + "impactGlass_light_", 0, 4, 3, ".ogg"), -15, 2, 1.5], [SUB_H, -8, 1, 1]],
    // người chơi bị trúng: thịt + đấm + trầm nhẹ (nghe "đau" hơn)
    hit_taken: [[SOFT_M, -6, 2, 1.5], [PUNCH_M, -11, 2, 2], [SUB_L, -9, 1, 1]],
    hurt: [[SOFT_M, -8, 2, 1.5]],
    // đỡ: kim loại + tấm giáp, lệch cao độ rất ít để luôn nhận ra là "đỡ được"
    block: [[range(K + "impactMetal_medium_", 0, 4, 3, ".ogg"), -4, 0.7, 1], [range(K + "impactPlate_medium_", 0, 4, 3, ".ogg"), -13, 0.7, 1]],
    perfect: [[[K + "impactBell_heavy_000.ogg", K + "impactBell_heavy_001.ogg"], -8, 0, 0], [range(K + "impactMetal_heavy_", 0, 4, 3, ".ogg"), -13, 0.5, 0]],
    ko: [[SUB_H, -3, 0.5, 0], [range(K + "impactWood_heavy_", 0, 4, 3, ".ogg"), -9, 1, 1]],
    land: [[range(K + "footstep_concrete_", 0, 4, 3, ".ogg"), -6, 2, 2]],
    step_heavy: [[range(K + "impactWood_heavy_", 0, 4, 3, ".ogg"), -6, 2, 2], [SUB_L, -12, 1, 1]],
    boss_slam: [[range(K + "impactWood_heavy_", 0, 4, 3, ".ogg"), -4, 1.5, 1], [SUB_H, -3, 1, 1]],
    boss_meteor: [[SUB_H, -6, 1, 1]],
    swing_blade: [[CLOTH, -12, 3, 2]],
    swing_blade2: [[CLOTH, -12, 3, 2]],
    swing_blade3: [[CLOTH, -12, 3, 2]],
    swing_light: [[CLOTH, -14, 4, 2]],
    swing_heavy: [[CLOTH, -10, 2, 2]],
    swing_fist: [[CLOTH, -10, 3, 2]],
    swing_staff: [[CLOTH, -12, 3, 2]],
    swing_enemy: [[CLOTH, -12, 3, 2]],
    swing_chain: [[[K + "metalClick.ogg", K + "metalLatch.ogg"], -12, 3, 2]],
    ui_levelup: [[[K + "confirmation_004.ogg"], -6, 0, 0]],
    ui_equip: [[[K + "beltHandle1.ogg", K + "beltHandle2.ogg"], -3, 1, 0]]
};
// tiếng đi qua bus Impacts (nén nhạc theo cú đánh)
var IMPACT = { hit: 1, hit2: 1, hit3: 1, hit_slash: 1, hit_pierce: 1, hit_blunt: 1, hit_heavy: 1, hit_crit: 1, hit_taken: 1, block: 1, perfect: 1, ko: 1, boss_slam: 1 };
// giới hạn số tiếng cùng lúc mỗi event (đòn nhiều nhát / nhiều đối thủ không chồng thành mớ ồn): [số tối đa, thời gian chờ ms]
function voiceLimit(n) {
    if (IMPACT[n] || n.indexOf("swing_") == 0) return [5, 20];
    if (n.indexOf("step") == 0 || n == "land") return [3, 40];
    return null;
}
// thay háº³n tiáº¿ng gá»‘c
var REPLACE = {
    step1: [K + "footstep00.ogg", K + "footstep01.ogg", K + "footstep02.ogg"],
    step2: [K + "footstep03.ogg", K + "footstep04.ogg", K + "footstep05.ogg", K + "footstep06.ogg"],
    step3: [K + "footstep07.ogg", K + "footstep08.ogg", K + "footstep09.ogg"],
    ui_click: [K + "click_002.ogg"],
    ui_open: [K + "open_001.ogg"],
    ui_close: [K + "close_001.ogg"],
    ui_error: [K + "error_004.ogg"],
    ui_tab: [K + "switch_002.ogg"],
    ui_buy: [K + "handleCoins.ogg", K + "handleCoins2.ogg"],
    tick: [K + "tick_002.ogg"],
    music_battle: ["Music/oga_battleThemeA.mp3"],
    music_boss: ["Music/oga_EpicBossBattle.wav"],
    music_menu: ["Music/oga_Oriental.wav"]
};
// tiáº¿ng nÃ o phÃ¡t trong tráº­n (lá»‡ch trÃ¡i / pháº£i theo vá»‹ trÃ­) -> event 3D, code chá»‰nh khoáº£ng cÃ¡ch Ä‘á»ƒ chá»‰ lá»‡ch kÃªnh, khÃ´ng nhá» Ä‘i
function is3D(n) { var g = groupOf(n); return g == "SFX" || g == "Spells"; }

function addSounds(ev, track, files, vol, loop, pitchRnd, volRnd) {
    var list = [];
    files.forEach(function (f) { var a = A(f); if (a) list.push(a); });
    if (list.length == 0) return;
    var len = 0; list.forEach(function (a) { len = Math.max(len, a.length); });
    var s;
    if (list.length == 1) {
        s = track.addSound(ev.timeline, "SingleSound", 0, len);
        s.audioFile = list[0];
    } else {
        s = track.addSound(ev.timeline, "MultiSound", 0, len);
        list.forEach(function (a) { var x = P.create("SingleSound"); x.audioFile = a; s.relationships.sounds.add(x); });
        s.playlistMode = 1;     // ngáº«u nhiÃªn, khÃ´ng láº·p láº¡i cÃ¡i vá»«a phÃ¡t
    }
    s.volume = vol;
    if (loop) tryDo("loop", function () { s.looping = true; });
    if (pitchRnd) tryDo("pitch rnd", function () { s.addModulator("RandomizerModulator", "pitch").amount = pitchRnd; });
    if (volRnd) tryDo("vol rnd", function () { s.addModulator("RandomizerModulator", "volume").amount = volRnd; });
}

function makeEvent(name, mainFiles, layer) {
    var g = groupOf(name);
    var ev = P.workspace.addEvent(name, is3D(name));
    ev.folder = folder(g);
    ev.mixerInput.output = IMPACT[name] ? IMP : B[g];
    ev.relationships.banks.add(bank);
    var loop = g == "Music" || g == "Ambience";
    var t1 = ev.addGroupTrack("Main");
    addSounds(ev, t1, mainFiles, 0, loop, layer ? 1 : 0, 0);
    if (layer) layer.forEach(function (L, i) {
        var t2 = ev.addGroupTrack("Layer" + (i + 1));
        addSounds(ev, t2, L[0], L[1], false, L[2], L[3]);
    });
    var v = voiceLimit(name);
    if (v) tryDo("voices " + name, function () {
        var ap = ev.automatableProperties;
        ap.maxVoices = v[0]; ap.voiceStealing = 0; ap.triggerCooldown = v[1];      // 0 = cắt tiếng cũ nhất
    });
    return ev;
}

var names = ["amb_fire","amb_forest","amb_rain","amb_water","amb_wind","arrow","block","boss_meteor","boss_phase","boss_roar","boss_slam","buff","dodge","enemy_die","gong","heal","heartbeat","hit","hit2","hit3","hit_blunt","hit_crit","hit_heavy","hit_taken","hurt","jump","ko","land","lose","mana_empty","music_battle","music_battle2","music_boss","music_menu","perfect","shield","smoke","spell_dark","spell_earth","spell_fire","spell_ice","spell_lightning","spell_wind","sp_absolutezero","sp_aqualance","sp_asuraform","sp_atkbuff","sp_barrier","sp_battlecry","sp_bindingchains","sp_blackhole","sp_bloodpact","sp_chainlightning","sp_counterstance","sp_dragonflame","sp_flamenova","sp_flood","sp_frostzone","sp_gravitywell","sp_haste","sp_heal","sp_ironskin","sp_lifesiphon","sp_manasurge","sp_meteorfall","sp_mirroraegis","sp_mistveil","sp_phantomblades","sp_phoenixrebirth","sp_purify","sp_quake","sp_regeneration","sp_repelpulse","sp_sacredrain","sp_shadowstep","sp_slashwave","sp_soullink","sp_spearoflight","sp_stunbolt","sp_tempest","sp_thousandcuts","sp_tsunami","sp_twinshadow","sp_venomkunai","sp_warbanner","step1","step2","step3","step_heavy","swing_blade","swing_blade2","swing_blade3","swing_chain","swing_enemy","swing_fist","swing_heavy","swing_light","swing_staff","teleport","tick","ui_buy","ui_click","ui_close","ui_equip","ui_error","ui_levelup","ui_open","ui_tab","ult_cast","water_cast","water_flow","water_splash","water_wave","win","windup","windup_ranged"];
var voices = ["vo_1","vo_10","vo_2","vo_3","vo_4","vo_5","vo_6","vo_7","vo_8","vo_9","vo_arcade_mode","vo_battle_mode","vo_begin","vo_championship_mode","vo_choose_your_character","vo_combo","vo_combo_breaker","vo_deathmatch","vo_fight","vo_final_round","vo_flawless_victory","vo_game_over","vo_its_a_tie","vo_kill_her","vo_kill_him","vo_kill_it","vo_loser","vo_multi_kill","vo_player_1","vo_player_2","vo_prepare_yourself","vo_ready","vo_round_1","vo_round_2","vo_round_3","vo_round_4","vo_round_5","vo_story_mode","vo_sudden_death","vo_survival_mode","vo_tie","vo_tie_breaker","vo_time","vo_winner","vo_you_lose","vo_you_win"];
var made = 0;
// bản 3.19s: tiếng trúng theo kiểu vũ khí, tiếng gốc lấy ngẫu nhiên từ 3 tiếng trúng của game
REPLACE.hit_slash = ["Game/hit.wav", "Game/hit2.wav", "Game/hit3.wav"];
REPLACE.hit_pierce = ["Game/hit.wav", "Game/hit2.wav", "Game/hit3.wav"];
names.push("hit_slash", "hit_pierce");
names.forEach(function (n) {
    var main = REPLACE[n] ? REPLACE[n] : ["Game/" + n + ".wav"];
    if (makeEvent(n, main, LAYERS[n])) made++;
});
voices.forEach(function (v) { if (makeEvent(v, ["Voice/" + v + ".ogg"], null)) made++; });
log("events made: " + made);
P.save();
log("saved");
tryDo("build", function () { P.build(); });
log("built");
