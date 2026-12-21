namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Match the native guard, deflection, lunge and skid clocks. The
        // glint and the contact event belong to the game, not this solver.
        static void Parry(ref Style q,Input u,bool sky){
            string n=u.clip.name;
            float t=M.Sat(u.frame/u.clip.Count);
            float set=1,clash=0,pierce=0,skid=0,settle=0;
            if(n=="Parry Ready"){
                set=.8f+.2f*M.Smooth((u.frame+.18f)/1.7f);
            }else if(n=="Parry Stance"||n=="Parry Stance Ground"){
                set=.78f+.22f*M.Smooth((u.frame+.15f)/1.52f);
            }else if(n=="Parry Recover"||n=="Parry Recover Ground"){
                set=1-M.Smooth(t);settle=1-set;
            }else if(n=="Parry Clash"){
                clash=1-M.Smooth(t);pierce=.63f*M.Smooth((t-.51f)/.49f);
            }else if(n=="Parry Dash"){
                set=1-M.Smooth((t+.10f)/.40f);
                pierce=(.53f+.47f*M.Smooth((t+.06f)/.22f))*(1-.31f*M.Smooth((t-.68f)/.32f));
            }else if(n=="Parry Recovery Skid"){
                skid=1-M.Smooth(t);set=.24f*skid;settle=1-skid;
            }
            float brace=set+clash*.46f,slip=skid*.6f;
            float block=set*(1-pierce);
            float load=(n=="Parry Stance Ground"||n=="Parry Stance")?Pulse(u.frame/3.2f):0;
            q.lean=-3*set-9*clash+26*pierce-8*skid+2.8f*load;
            q.look=-.68f*q.lean-3*set+4*skid;
            q.eye=-.71f*set-.12f*clash-.62f*pierce;
            q.skew=-9*block+9*clash+14*pierce-8*skid;
            q.shift=new V(-2*set-4*clash+10*pierce-6*skid,
                          (sky?-3:9)*set+3*clash+(sky?0:9)*pierce+11*skid+2*load);
            q.flare=5*brace+12*pierce+10*skid;
            q.free=-5*set-6*clash-16*pierce-9*skid;
            q.lift=4*set+8*clash+6*pierce+7*skid;
            q.wind=4*set-13*clash+33*pierce+13*skid;
            // The painted clips use an explicit registration. The live
            // lunge takes the wrist from the last deflection cell.
            q.angle=M.Mix(20+21*set+3*skid,-4,pierce);
            q.grip=V.Mix(new V(29+7*set,13-6*set),new V(41,-2),pierce);
            if(sky){
                q.left+=new V(-16*pierce,8*set+10*pierce);
                q.right+=new V(-5*set+5*pierce,7*set-10*pierce);
                q.lt+=12*pierce;q.rt-=11*set;
            }else{
                q.left=new V(NearSole-16*brace-39*pierce-34*slip,0);
                q.right=new V(FarSole+16*brace+25*pierce+31*slip,0);
                q.lt=6*brace+11*pierce;q.rt=-6*clash-5*skid;q.open=settle;
            }
        }
    }
}
