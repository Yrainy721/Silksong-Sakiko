using System;
namespace Sakiko.Live {
    // Reskin only known HUD Cln cells. Never infer health from PlayerData:
    // broken, blue and recovered slots can change at different frames.
    internal static class Keys {
        static int Frame(string name,string prefix){
            if(name.Length!=prefix.Length+4||!name.StartsWith(prefix,StringComparison.Ordinal))return -1;
            int n=0;
            for(int i=prefix.Length;i<name.Length;i++){
                int c=name[i]-'0';if(c<0||c>9)return -1;n=n*10+c;
            }
            return n;
        }
        static int Blink(int f){return f==1||f==3?1:f==2?2:0;}
        static int Hive(int n){
            if(n<=4)return Blink(n);
            if(n==5)return 4;
            if(n==6)return 5;
            if(n<13)return 3;
            return n<18?6:n<23?7:0;
        }
        // health_display disables the parent renderer while a full mask is
        // idle. The parent still owns the empty, refill and breaking frames.
        // Don't pick up matching sprites on the barbs, notice or particle FX.
        static bool Holder(string node){
            if(string.IsNullOrEmpty(node))return false;
            return node=="Health"||node=="Health(Clone)"||
                node.StartsWith("Health ",StringComparison.Ordinal);
        }
        internal static bool MaskLayer(string node,string parent){
            if(Holder(node))return true;
            return (node=="Idle"||node=="Idle Hive")&&Holder(parent);
        }
        internal static bool Backboard(string name){
            return name=="health_backboard"||name=="health_backboard_blue"||
                   name=="HUD_yellow_health_backboard";
        }
        internal static int Heart(string name){
            if(string.IsNullOrEmpty(name))return -1;
            if(name=="health_backboard")return 3;
            if(name=="health_backboard_blue")return 27;
            if(name=="HUD_yellow_health_backboard")return 19;
            int n=Frame(name,"idle_v02");
            if(n>=0&&n<5)return Blink(n);
            n=Frame(name,"break_backboard");
            if(n>=0&&n<6)return n==0?4:n<4?5:3;
            n=Frame(name,"refill");
            if(n>=0&&n<6)return n==0?3:n<3?6:n<5?7:0;
            n=Frame(name,"appear_v02");
            if(n>=0&&n<5)return n<2?6:n<4?7:0;
            n=Frame(name,"add_health_appear");
            if(n>=0&&n<14)return n<6?6:n<13?7:0;
            n=Frame(name,"idle");
            if(n>=0&&n<27)return 8+(n==10||n==12?1:n==11?2:0);
            n=Frame(name,"blue_hive_health_unstable");
            if(n>=0&&n<=10)return 8+(n%2==0?7:0);
            n=Frame(name,"appear");
            if(n>=0&&n<9)return n<4?14:n<8?15:8;
            n=Frame(name,"break");
            if(n>=0&&n<4)return n==0?12:13;
            n=Frame(name,"HUD_yellow_health");
            if(n>=0&&n<=23)return 16+Hive(n);
            n=Frame(name,"blue_hive_health");
            if(n>=0&&n<=23)return 24+Hive(n);
            return -1;
        }
        internal static int Thread(string name,int key){
            if(string.IsNullOrEmpty(name))return -1;
            switch(name){
                case "Hornet_Spool_0000_cap":return 49;
                case "Hornet_Spool_0001_bind_notch":return 50;
                case "Hornet_Spool_0002_rod":return 48;
            }
            int f=Frame(name,"Silk_chunk_01");
            if(f<0)f=Frame(name,"Silk_chunk_02");
            if(f<0)f=Frame(name,"Silk_chunk_03");
            if(f<0){
                int exit=Frame(name,"Silk_chunk_expend_new");
                if(exit<0||exit>3)return -1; // final clear cell stays transparent
                f=exit<2?6:7;
            }else if(f>5)return -1;
            int degree=(key%7+7)%7;
            return (degree==2||degree==6?40:32)+f;
        }
    }
}
