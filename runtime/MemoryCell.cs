using System;

namespace Sakiko.Live {
    // The source numbering is sparse. The palace skips 0005 and the ritual
    // has separately named hazed drawings that repeat earlier frame numbers.
    internal struct MemoryCell {
        public int number;
        public float scale,face,flash;
        public bool followHead,haze;
        public V anchor;
        public static MemoryCell Read(Picture p,string id){
            bool haze=id.EndsWith("_hazed",StringComparison.Ordinal);
            int pos=id.Length-(haze?10:4),i=0;
            for(int j=0;j<4;j++){
                int digit=id[pos+j]-'0';
                M.Check(digit>=0&&digit<10,"story numbering");
                i=10*i+digit;
            }
            var m=new MemoryCell{number=i,scale=1,face=1,anchor=p.pin,haze=haze};
            string n=p.clip.name;
            switch(p.clip.kind){
                case Act.RedFall:
                    m.followHead=true;m.scale=1.04f;break;
                case Act.Ritual:
                    m.followHead=true;m.scale=.87f;m.flash=haze?.20f:0;
                    break;
                case Act.BeastMemory:
                    if(n=="Hornet_red_memory_beast_watch"){
                        m.scale=.49f+.012f*i;m.anchor=new V(86,173);
                    }else{
                        m.scale=i==0?.56f:i==1?.59f:i==2?.66f:i==3?.76f:i==8?.94f:.86f;
                        m.flash=i<4?1:0;
                        m.anchor=new V(171,i==8?268:244);
                    }
                    break;
                case Act.Palace:
                    float kneel=1-M.Smooth((i-8)/5f);
                    m.face=i<13?1:-1;
                    m.scale=.94f;
                    m.anchor=new V(133+9*kneel,238);
                    break;
                case Act.Roots:
                    m.face=-1;m.scale=.94f;m.anchor=new V(137,246);
                    m.flash=i<5?1:0;break;
                case Act.Sewing:
                    if(n=="weaver_hornet_sew_ending"){
                        m.scale=i==0?.51f:i==1?.65f:i==2?.76f:i>=8?.90f:.86f;
                        m.flash=i<3?1:0;m.anchor=new V(194,i>=8?249:253);
                    }else{
                        m.scale=.51f;m.anchor=new V(198,222);
                    }
                    break;
                case Act.Hive:
                    m.followHead=n=="death_cutscene_hornet";
                    m.scale=.89f;
                    if(!m.followHead)m.anchor=new V(191,222);
                    break;
            }
            M.Check(m.scale>0&&m.scale<1.1f&&m.anchor.x>0&&m.anchor.x<p.width&&
                    m.anchor.y>0&&m.anchor.y<p.height,"memory registration");
            return m;
        }
        // Grounded pictures use a shoe baseline. A motion already in a
        // turning or floating state registers by its solved face instead.
        public V Origin(Motion state){
            return followHead ? state.head+new V(state.WallShift+state.SkillOffset.x,
                   state.Dip+state.BodyOffset+state.SkillOffset.y) : new V(0,Motion.Floor);
        }
    }
}
