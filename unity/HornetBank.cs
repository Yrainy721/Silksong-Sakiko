using System;
using System.Collections.Generic;

namespace Sakiko.Voices {
    // Exact names only. The local asset index has no same-name SFX for these
    // 184 hero takes, the final shout and three spoken memory clips.
    // "HornetVoices" by itself is also a directory for Cogflies, Eva and NPCs.
    internal static class HornetBank {
        static readonly HashSet<string> clips=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
            "Abyss_cocoon_call_option_02","Garama_beast_01","Garama_beast_02","Garama_beast_03","Garama_beast_04",
            "Garama_beast_05","Garama_silk_with_backing","Garama_weak_02","Garama_weak_collapse","Garama_weak_follow_up",
            "Hornet_Bell_Beast_Call_long_01","Hornet_Bell_Beast_Call_long_02","Hornet_Bell_Beast_Call_soft_02","Hornet_Final_Boss_yell_02","Hornet_Talk_Loud1",
            "Hornet_Talk_Loud2","Hornet_Talk_Loud3","Hornet_Talk_Stern1","Hornet_attack_large_01","Hornet_attack_large_02",
            "Hornet_attack_large_03","Hornet_attack_large_04","Hornet_attack_large_05","Hornet_attack_large_06","Hornet_attack_large_07",
            "Hornet_attack_large_08","Hornet_attack_large_09","Hornet_attack_large_10","Hornet_doctor_door_call_01","Hornet_doctor_door_call_02",
            "Hornet_poshanka_01","Hornet_poshanka_02","Hornet_poshanka_03","Hornet_poshanka_04","Hornet_race_antic_01",
            "Hornet_race_antic_02","Hornet_race_antic_03","Hornet_roar_lock_grunt_01","Hornet_roar_lock_grunt_02","Hornet_roar_lock_grunt_03",
            "Hornet_roar_lock_grunt_04","Hornet_roar_lock_grunt_05","Hornet_silk_heart_get_yell_01","Hornet_silk_heart_get_yell_02","Hornet_small_wake_sharp_01",
            "Hornet_small_wake_sharp_02","Hornet_small_wake_sharp_03","Hornet_small_wake_sharp_04","Hornet_small_wake_sharp_05","Hornet_small_wake_sharp_06",
            "Hornet_talk_memory_01","Hornet_talk_memory_02","Hornet_talk_memory_03","Lace_Battle_Vienta_louder","Saa1",
            "Saa2","Saa3","Saa4","a1","a10",
            "a11","a12","a13","a14","a15",
            "a16","a17","a18","a19","a2",
            "a20","a21","a22","a23","a24",
            "a3","a4","a5","a6","a7",
            "a8","a9","bind1","bind2","bind3",
            "bind4","d1","d2","d3","d4",
            "g1","g10","g11","g12","g13",
            "g14","g15","g16","g17","g18",
            "g19","g2","g20","g21","g22",
            "g23","g24","g25","g26","g27",
            "g28","g29","g3","g30","g4",
            "g5","g6","g7","g8","g9",
            "hornet_ability_bind","hornet_crest_claim_loop","hornet_small_wake_01","hornet_small_wake_02","hornet_small_wake_03",
            "hornet_small_wake_04","hornet_small_wake_05","hornet_small_wake_06","sa1","sa2",
            "sl1","sl2","sl3","st1","st2",
            "st3","t1","t2","t3","t4",
            "talk1","talk10","talk11","talk12","talk14",
            "talk2","talk3","talk4","talk5","talk6",
            "talk7","talk8","talk9","w1","w2",
            "w3","w4","w5","w6","w7",
            "w_big_01","w_big_02","w_big_03","w_big_04","w_big_05",
            "w_big_06","w_big_07","w_big_08","w_big_09","warrior_rage_attack_01",
            "warrior_rage_attack_02","warrior_rage_attack_03","warrior_rage_attack_04","warrior_rage_attack_05","warrior_rage_attack_06",
            "warrior_rage_attack_07","warrior_rage_attack_08","warrior_rage_attack_09","warrior_rage_attack_10","weak_hornet_exert_short_01",
            "weak_hornet_exert_short_02","weak_hornet_exert_short_03","weak_hornet_exert_standard_01","weak_hornet_exert_standard_02","weak_hornet_exert_standard_03",
            "weak_hornet_exert_standard_04","weak_hornet_exert_standard_05","weak_hornet_loop",
        };
        static readonly HashSet<string> tables=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
            "Skill C Hornet Voice","Grunt Hornet Voice","Hazard Damage Hornet Voice",
            "Hornet_Bell_Beast_Call","Attack Heavy Hornet Voice","Skill A Hornet Voice",
            "Attack Normal Hornet Voice","Hornet_attack_large","hornet_weak_exert_standard",
            "Retort Hornet Voice","Taunt Hornet Voice","Skill L Hornet Voice",
            "Talk Hornet Voice","Wound Hornet Voice","Skill H Hornet Voice",
            "Doctor Call Voice","Hornet Voice Action Grunt","Ability Bind Voice",
            "hornet_weak_exert_short","Taunt Seriously Hornet Voice","Skill T Hornet Voice",
            "Death Hornet Voice","Bind Hornet Voice","Small Wake Hornet Voice",
            "hornet_abyss_cocoon_call","Hornet_Bell_Beast_Call_soft","Quick Wound Hornet Voice",
            "Hornet Challenge Grandmother","Caged Attack Hornet Voice","Hornet Snap Slabfly Attack",
            "Hornet Slabfly Drop","Hornet_small_wake_sharp","Hornet_roar_lock_grunt",
            "warrior_rage_attack","Power Up Hornet Voice","Attack Needle Art Hornet Voice",
            "hornet_taunt_beast","hornet_wound_heavy","Hornet_poshanka",
            "Wallrun Grunt Hornet Voice","WakeFromDream Hornet Voice","Frost Damage Hornet Voice",
            "Hornet_silk_heart_get_yell_exterior","Hornet_silk_heart_get_yell_interior","hornet_silk_heart_get_start",
            "hornet_silk_heart_get_impact","Hornet_race_antic","Talk Hornet Voice Stern Pirate Intro",
            "Talk Hornet Voice Loud","Talk Hornet Voice Serious",
        };
        internal static bool Contains(string id){
            if(string.IsNullOrEmpty(id))return false;
            if(clips.Contains(id))return true;
            if(id.EndsWith("(Clone)",StringComparison.Ordinal))
                return clips.Contains(id.Substring(0,id.Length-7).TrimEnd());
            return false;
        }
        internal static bool VocalTable(string table){
            return table!=null&&(tables.Contains(table)||table.EndsWith("Hornet Voice",StringComparison.Ordinal));
        }
    }
}
