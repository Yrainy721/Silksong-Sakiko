using System;
using System.IO;

namespace Sakiko.Voices {
    // IDs stay in the same order as the audition sheet and the F10 pages.
    internal enum Part { Light, Heavy, Move, Hurt, Bind, Summon, Encore, Other }
    internal static class Slots {
        internal static readonly string[] Id={
            "A1","A2","A3","A4","A5","H1","H2","H3","M1","M2","M3","M4","M5","M6",
            "W1","W2","W3","W4","B1","B2","S1","S2","R1","R2"};
        internal static readonly int[] Begin={0,5,8,14,18,20,22,24};
        internal static readonly float[] Gain={.72f,.86f,.57f,.87f,.74f,.79f,.74f};
        internal static readonly float[] Limit={.85f,1.15f,.8f,1.15f,1.55f,3.5f,3.5f};
        internal static Part Group(int index){
            for(int n=0;n<7;n++)if(index>=Begin[n]&&index<Begin[n+1])return (Part)n;
            return Part.Other;
        }
        internal static int Block(Part part){
            int i=(int)part;
            return i<0||i>=7?0:((1<<Begin[i+1])-(1<<Begin[i]));
        }
        internal static int FileIndex(string file){
            string ext=Path.GetExtension(file).ToLowerInvariant();
            if(ext!=".wav"&&ext!=".ogg"&&ext!=".mp3")return -1;
            string s=Path.GetFileNameWithoutExtension(file);
            if(s.Length<2||s.Length>2&&s[2]!='-'&&s[2]!='_'&&s[2]!=' ')return -1;
            for(int i=0;i<Id.Length;i++)if(s.StartsWith(Id[i],StringComparison.OrdinalIgnoreCase))return i;
            return -1;
        }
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
                n=ClipNumber(clip,"a");
                if(n<1||n>24)break;
                bool heavy=n==14||n==15||n==16||n==18||n==21||n==22||n==24;
                if(heavy==(table=="Attack Heavy Hornet Voice"))return heavy?Part.Heavy:Part.Light;
                break;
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
    internal sealed class Breath {
        internal const int Absent=-1,Quiet=-2;
        readonly Random rng;
        readonly int[] last={-1,-1,-1,-1,-1};
        readonly double[] next=new double[5],lightTimes=new double[3];
        int cursor;
        double shared,clear,duetAt;
        bool called;
        internal Breath(int seed){rng=new Random(seed);Reset();}
        internal void Reset(){
            shared=clear=duetAt=0;called=false;cursor=0;
            for(int i=0;i<next.Length;i++){next[i]=0;last[i]=-1;}
            for(int i=0;i<lightTimes.Length;i++)lightTimes[i]=-100;
        }
        static int Weight(int i){
            // Airier attacks and quiet wounds dominate over sharp inhalations.
            switch(i){
            case 0:case 1:case 2:case 14:return 5;
            case 5:return 7;
            case 4:case 7:case 16:case 17:return 1;
            default:return 3;
            }
        }
        internal int Take(Part p,int available,double now){
            int i=(int)p,mask=Slots.Block(p)&available;
            if(i<0||i>=5||mask==0)return Absent;
            bool soft=p==Part.Light||p==Part.Move;
            if(now<next[i]||(soft&&(now<shared||now<clear||now-lightTimes[cursor]<10)))return Quiet;
            if(p==Part.Heavy&&now<clear)return Quiet;
            int count=0,total=0;
            for(int j=Slots.Begin[i];j<Slots.Begin[i+1];j++)if((mask&(1<<j))!=0){
                count++;
                if(j!=last[i])total+=Weight(j);
            }
            int roll=total==0?0:rng.Next(total);
            int picked=-1;
            for(int j=Slots.Begin[i];j<Slots.Begin[i+1];j++){
                if((mask&(1<<j))==0||(j==last[i]&&count>1))continue;
                roll-=Weight(j);
                if(roll<0){picked=j;break;}
            }
            if(picked<0)return Absent;
            last[i]=picked;
            double cooldown=p==Part.Light?2.35:p==Part.Move?4.2:p==Part.Heavy?2.6:p==Part.Hurt?1.15:2.4;
            if(soft){
                lightTimes[cursor]=now;cursor=(cursor+1)%3;
                cooldown+=rng.NextDouble()*.48+(count==1?1.25:0);
            }
            next[i]=now+cooldown;
            shared=now+(soft?1.9:1.55);
            clear=now+(soft?.30:p==Part.Hurt?.82:.72);
            return picked;
        }
        internal bool DuetAllowed(Part p,int available,double now){
            if(p!=Part.Summon&&p!=Part.Encore)return false;
            return !(p==Part.Summon&&called)&&now>=duetAt&&now>=clear&&
                (available&(1<<Slots.Begin[(int)p]))!=0;
        }
        internal void StartedDuet(Part p,double now){
            if(p==Part.Summon)called=true;
            duetAt=now+90;
            shared=Math.Max(shared,now+2.1);
        }
    }
}
