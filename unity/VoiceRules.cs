using System;
using System.IO;

namespace Sakiko.Voices {
    // All previous IDs keep their indices. Append new recordings only. Group masks include appended variants.
    internal enum Part { Light, Heavy, Move, Hurt, Bind, Summon, Encore, Silk, Harvest, Context, Tool, Fatal, Idle, Bench, World, Welcome, Story, Other }
    internal enum Stress { Normal, Effort, Rage, Air, Major, Recovery, Hazard, Acute, Low, LowMajor }
    internal static class Slots {
        internal const int Greeting=88;
        internal static readonly string[] Id={
            "A1","A2","A3","A4","A5","H1","H2","H3","M1","M2","M3","M4","M5","M6",
            "W1","W2","W3","W4","B1","B2","S1","S2","R1","R2",
            "K1","K2","K3","K4","K5","K6","F1","F2","F3","F4","D1","D2","D3","D4","D5","D6",
            "J1","J2","J3","J4","J5","J6","G1","G2","G3","G4","A6","A7","H4","H5","W5","W6",
            "T1","T2","T3","T4","T5","T6","T7","T8",
            "P1","P2","P3","P4","P5","P6","P7","P8",
            "I1","I2","I3","I4","I5","I6","L1","L2",
            "C1","C2","C3","E1","E2","E3","E4","E5","D7","Q1","Q2","Q3","Q4","Q5","Q6","Q7","Q8","N1","N2","N3","N4","N5","N6","N7","N8","N9","O1","O2","O3","O4","O5","O6","X1","X2","X3","X4","X5","X6","X7","X8"};
        internal static readonly int[] Begin={0,5,8,14,18,20,22,24,30,34,40};
        internal static readonly float[] Gain={.72f,.86f,.57f,.87f,.74f,.79f,.74f,.79f,.82f,.69f,.77f,.81f,.75f,.76f,.73f,.80f,.82f};
        internal static readonly float[] Limit={.85f,1.15f,.8f,1.15f,1.55f,3.5f,3.5f,2.4f,2.2f,1.8f,1.3f,2.25f,2.5f,2.5f,2.1f,3.5f,15f};
        static readonly CueMask[] masks=BuildMasks();
        static CueMask[] BuildMasks(){
            var result=new CueMask[(int)Part.Other];
            for(int n=0;n<Id.Length;n++)result[(int)Group(n)]|=CueMask.Bit(n);
            return result;
        }
        internal static Part Group(int index){
            if(index<0||index>=Id.Length)return Part.Other;
            if(index>=112)return Part.Context;
            if(index>=97)return Part.Story;
            if(index>=95)return Part.Context;
            if(index>=92)return Part.Summon;
            if(index==91)return Part.Tool;
            if(index>=89)return Part.Welcome;
            if(index==Greeting)return Part.Welcome;
            if(index>=83)return Part.World;
            if(index>=80)return Part.Summon;
            if(index>=78)return Part.Bench;
            if(index>=72)return Part.Idle;
            if(index>=69)return Part.Fatal;
            if(index>=64)return Part.Hurt;
            if(index>=56)return Part.Tool;
            if(index>=40){
                if(index<46)return Part.Silk;
                if(index<50)return Part.Harvest;
                return index<52?Part.Light:index<54?Part.Heavy:Part.Hurt;
            }
            for(int n=0;n<Begin.Length-1;n++)if(index>=Begin[n]&&index<Begin[n+1])return (Part)n;
            return Part.Other;
        }
        internal static CueMask Block(Part part){
            int i=(int)part;
            return i<0||i>=masks.Length?0:masks[i];
        }
        internal static int FileIndex(string file){
            string ext=Path.GetExtension(file).ToLowerInvariant();
            if(ext!=".wav"&&ext!=".ogg"&&ext!=".mp3")return -1;
            string s=Path.GetFileNameWithoutExtension(file);
            if(s.Length<2||s.Length>2&&s[2]!='-'&&s[2]!='_'&&s[2]!=' ')return -1;
            for(int i=0;i<Id.Length;i++)if(s.StartsWith(Id[i],StringComparison.OrdinalIgnoreCase))return i;
            return -1;
        }
        internal static int Mix(Part p){
            switch(p){
                case Part.Light:case Part.Heavy:return 1;
                case Part.Move:return 2;
                case Part.Hurt:return 3;
                case Part.Bind:return 4;
                case Part.Summon:case Part.Encore:return 5;
                case Part.Silk:return 6;
                case Part.Harvest:return 7;
                case Part.Context:case Part.Story:case Part.Welcome:return 8;
                case Part.Tool:return 9;
                case Part.Fatal:return 10;
                case Part.Idle:case Part.Bench:return 11;
                case Part.World:return 12;
                default:return 0;
            }
        }
        internal static float Trim(int id){
            // The two excited takes and the complete phrase should sit just
            // below the dry short accents, including in F10.
            switch(id){
                case 4:case 7:case 17:case 51:case 53:case 55:return .90f;
                case 1:case 2:case 15:return .94f;
                default:return 1f;
            }
        }
        internal static bool Pair(int id){return id>=20&&id<24||id>=80&&id<=82||id>=92&&id<=94;}
        static int ClipNumber(string s,string prefix){
            int k=prefix.Length;
            if(s==null||s.Length<=k||s.Length>k+2||!s.StartsWith(prefix,StringComparison.Ordinal)||s[k]=='0')return -1;
            int v=0;
            for(;k<s.Length;k++){
                int d=s[k]-'0';
                if(d<0||d>9)return -1;
                v=10*v+d;
            }
            return v;
        }
        // Native sets overlap. A clip's name alone must never select a voice.
        internal static Part Match(string table,string clip){
            int n;
            switch(table){
            case "Attack Normal Hornet Voice":
            case "Attack Heavy Hornet Voice":
            case "Attack Needle Art Hornet Voice":
                n=ClipNumber(clip,"a");
                if(n<1||n>24)break;
                bool heavy=n==14||n==15||n==16||n==18||n==21||n==22||n==24;
                if(heavy==(table!="Attack Normal Hornet Voice"))return heavy?Part.Heavy:Part.Light;
                break;
            case "warrior_rage_attack":
                if(clip=="warrior_rage_attack_10")return Part.Heavy;
                n=ClipNumber(clip,"warrior_rage_attack_0");
                if(n>=1&&n<=9)return Part.Heavy;break;
            case "hornet_wound_heavy":
                n=ClipNumber(clip,"w_big_0");
                if(n>=1&&n<=9)return Part.Hurt;break;
            case "Grunt Hornet Voice":
                n=ClipNumber(clip,"g");if(n>=1&&n<=30)return Part.Move;break;
            case "Wound Hornet Voice":
                n=ClipNumber(clip,"w");if(n>=1&&n<=7)return Part.Hurt;break;
            case "Bind Hornet Voice":
                n=ClipNumber(clip,"bind");if(n>=1&&n<=4)return Part.Bind;break;
            }
            return Part.Other;
        }
    }

    // All clocks are supplied by the host. Nothing here advances Unity's RNG.
    internal sealed partial class Breath {
        internal const int Absent=-1,Quiet=-2;
        readonly Random rng;
        readonly int[] last={-1,-1,-1,-1,-1};
        const int LongLine=7, BigGasp=17;
        static readonly CueMask LightHurt=CueMask.Bit(14)|CueMask.Bit(15)|CueMask.Bit(54)|CueMask.Bit(64);
        static readonly CueMask HardHurt=CueMask.Bit(16)|CueMask.Bit(17)|CueMask.Bit(55)|CueMask.Bit(65);
        const long QuietLight=(1L<<0)|(1L<<1)|(1L<<2)|(1L<<50);
        double strokeAt,heavyTestAt,lastCombat;
        // A native yell and an animation edge compete for one breath. A quiet
        // opener skips the extra coin toss, never the per-group / global caps.
        internal bool Opening(double now){return now-lastCombat>=6;}
        internal bool Flurry {get;private set;}
        readonly double[] next=new double[5],small=new double[2],action=new double[3];
        int smallCursor,actionCursor;
        double shared,clear,duetAt,phraseAt,bigAt,woundAt,sharpAt,lightTestAt,moveTestAt;
        readonly double[] featured=new double[16];
        double wordAt,contextAt;
        internal Breath(int seed){rng=new Random(seed);Reset();}
        internal void Reset(){
            shared=clear=duetAt=phraseAt=bigAt=sharpAt=lightTestAt=moveTestAt=0;
            Array.Clear(featured,0,featured.Length);
            wordAt=contextAt=heavyTestAt=0;lastCombat=strokeAt=-100;Flurry=false;ResetPhrasing();ResetScenes();
            woundAt=-100;smallCursor=actionCursor=0;
            for(int i=0;i<next.Length;i++){next[i]=0;last[i]=-1;}
            for(int i=0;i<small.Length;i++)small[i]=-100;
            for(int i=0;i<action.Length;i++)action[i]=-100;
        }
        static int Weight(int i){
            switch(i){
            case 0:case 3:case 5:case 14:case 50:case 52:return 6;
            case 4:case 17:case 51:case 53:return 1;
            case 9:case 10:case 15:return 2;
            default:return 3;
            }
        }
        int Draw(int group,CueMask mask){
            // Exclude the previous take only inside the selected tier. A
            // recent light wound must never force a louder injury or phrase.
            int prev=last[group];
            if(prev>=0&&(mask&~CueMask.Bit(prev))!=0)mask&=~CueMask.Bit(prev);
            int total=0;
            for(int j=0;j<Slots.Id.Length;j++)
                if(mask.Has(j))total+=Weight(j);
            if(total==0)return Quiet;
            int roll=rng.Next(total);
            for(int j=0;j<Slots.Id.Length;j++)
                if(mask.Has(j)&&(roll-=Weight(j))<0)return j;
            return Quiet;
        }
        internal int Take(Part p,CueMask available,double now,Stress stress=Stress.Normal){
            int i=(int)p;
            CueMask mask=Slots.Block(p)&available;
            if(i<0||i>=5||mask==0)return Absent;
            Flurry=false;
            if(p==Part.Light||p==Part.Heavy){
                Flurry=now-strokeAt<.58;
                strokeAt=now;
            }
            bool soft=p==Part.Light||p==Part.Move;
            bool effort=soft||p==Part.Heavy;
            bool repeatedHeavy=p==Part.Heavy&&(Flurry||stress==Stress.Rage);
            bool common=soft||repeatedHeavy;
            bool serious=p==Part.Hurt&&(stress==Stress.Major||stress==Stress.LowMajor);
            if(now<next[i]&&!(serious&&now-woundAt>=.95&&now>=bigAt))return Quiet;
            if(effort&&(now<clear||now-action[actionCursor]<10))return Quiet;
            if(common&&(now<shared||now-small[smallCursor]<10))return Quiet;
            if(p==Part.Light){
                // A failed roll also has a gap. High attack speed is not an
                // invitation to reroll on every hit of the same flurry.
                if(now<lightTestAt)return Quiet;
                lightTestAt=now+(Flurry?1.55:1.2);
                if(!Opening(now)&&rng.Next(100)>=(Flurry?38:56))return Quiet;
                if(Flurry&&(mask&QuietLight)!=0)mask&=QuietLight;
                if(now<sharpAt&&(mask&~((1L<<4)|(1L<<51)))!=0)mask&=~((1L<<4)|(1L<<51));
            }else if(p==Part.Move){
                bool air=stress==Stress.Air;
                if(!air&&now<moveTestAt)return Quiet;
                moveTestAt=now+1.55;
                if(rng.Next(100)>=(air?46:19))return Quiet;
                long pool=air?((1L<<9)|(1L<<10)|(1L<<13)):((1L<<8)|(1L<<11)|(1L<<12));
                if((pool&mask)!=0)mask&=pool;
            }else if(p==Part.Heavy){
                if(repeatedHeavy){
                    if(now<heavyTestAt)return Quiet;
                    heavyTestAt=now+1.65;
                    if(!Opening(now)&&rng.Next(100)>=54)return Quiet;
                }
                // The full line has its own roll, outside the short-take shuffle.
                // Repeated rage slashes never say it, even with a partial bank.
                if((Flurry||stress==Stress.Rage||now<sharpAt)&&(mask&~((1L<<53)|(1L<<LongLine)))!=0)
                    mask&=~CueMask.Bit(53);
                if(!Flurry&&(mask&(1L<<LongLine))!=0&&stress!=Stress.Rage&&now>=phraseAt&&now>=wordAt&&rng.Next(100)<8)
                    mask=1L<<LongLine;
                else mask&=~CueMask.Bit(LongLine);
            }else if(p==Part.Hurt){
                bool large=serious&&now>=bigAt;
                CueMask tier=large?HardHurt:LightHurt;
                // Never substitute a spoken low-health line on a normal hit.
                if(stress==Stress.Hazard&&mask.Has(66))tier=CueMask.Bit(66);
                else if((stress==Stress.Low||stress==Stress.LowMajor)&&now>=wordAt&&now>=lastStandAt&&mask.Has(68))
                    tier=CueMask.Bit(68);
                else if(stress==Stress.Acute&&mask.Has(67)&&now>=sharpAt&&now>=wordAt)
                    tier=CueMask.Bit(67);
                else if(large&&(mask&tier)==0)tier=LightHurt;
                mask&=tier;
                if(mask==0)return Quiet;
                if(now<sharpAt&&(mask&(1L<<BigGasp))!=0){
                    mask&=~CueMask.Bit(BigGasp);
                    if(mask==0)mask=available&LightHurt;
                }
            }else if(p==Part.Bind&&stress==Stress.Recovery&&(mask&(1L<<18))!=0){
                mask=1L<<18;
            }
            int picked=Draw(i,mask);
            if(picked<0)return Quiet;
            if(picked==LongLine){phraseAt=now+45;wordAt=now+9;}
            if(picked==BigGasp||picked==4||picked==51||picked==53)sharpAt=now+16;
            if(p==Part.Hurt){
                woundAt=now;
                if(HardHurt.Has(picked)||picked==68)bigAt=now+6;
                if(picked==68){lastStandAt=now+48;wordAt=now+9;}
                if(picked==67){sharpAt=now+16;wordAt=now+6;}
            }
            double cooldown=p==Part.Light?3.6:p==Part.Move?6.2:p==Part.Heavy?3.35:p==Part.Hurt?1.8:3.0;
            if(effort){
                RecordAction(now,p!=Part.Move);
                if(common){small[smallCursor]=now;smallCursor=(smallCursor+1)%small.Length;}
                cooldown+=rng.NextDouble()*(p==Part.Move?1.45:.72);
                if(picked==last[i])cooldown+=1.1;
                if(Flurry)cooldown+=.55;
            }
            if(effort)lastEffort=picked;
            supportPause=false;
            last[i]=picked;
            next[i]=now+cooldown;
            // A hit can still interrupt a phrase. The reverse is suppressed.
            shared=now+(p==Part.Move?.85:common?2.7:2.25);
            clear=now+(p==Part.Hurt?1.35:p==Part.Bind?1.0:p==Part.Move?.8:p==Part.Light?1.1:1.55);
            return picked;
        }
        internal bool DuetAllowed(Part p,CueMask available,double now){
            if(p!=Part.Summon&&p!=Part.Encore)return false;
            if(p==Part.Summon)return now>=callAt&&now>=clear&&now>=wordAt&&now>=duetAt&&
                (available.Has(80)||available.Has(20));
            return now>=duetAt&&now>=clear&&now>=wordAt&&available.Has(22);
        }
        internal void StartedDuet(Part p,double now){
            if(p==Part.Summon)callAt=now+120;
            duetAt=now+90;wordAt=now+8;
            shared=Math.Max(shared,now+2.1);
        }
    }
}
