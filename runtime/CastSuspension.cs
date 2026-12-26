using System;
namespace Sakiko.Live {
    internal sealed partial class Motion {
        struct CastSuspension {
            internal bool active,inSpell,wasAir,touched;
            internal float lift,exit,airTime,landTime,trail,load,age;
            internal int room;
            internal Style finish;
        }
        CastSuspension suspension;
        internal bool FollowingCast {get{return suspension.active;}}

        // A single leg track spans wind-up, cast, recover, fall and contact.
        // Do not replay the wind-up when Charge changes animation cells.
        void FloatCast(ref Style q,Input u,bool init,float dt){
            Act a=u.clip.kind;
            bool rush=a==Act.SilkRush,spell=rush||a==Act.Volley;
            bool tail=a==Act.LineEnd||a==Act.Air||a==Act.Land||a==Act.Rest;
            if(init||(!spell&&!tail)||suspension.room!=u.attention.room||
               u.circlet>0||RidingWind(u))suspension=new CastSuspension();
            if(!spell&&!suspension.active)return;
            if(spell&&(!suspension.inSpell||before.clip.kind!=a)){
                bool airborne=!grounded&&(init||before.air);
                suspension=new CastSuspension{active=true,room=u.attention.room,
                    airTime=airborne?.15f:0,lift=airborne?1:0};
            }
            if(!spell){
                if(suspension.inSpell)suspension.finish=current;
                suspension.exit+=dt;
                if(suspension.exit>.60f||(grounded&&suspension.exit>.18f)||
                   (!grounded&&u.vy>3&&a==Act.Air&&suspension.touched)){
                    suspension=new CastSuspension();return;
                }
            }
            suspension.inSpell=spell;
            float t=M.Sat(u.frame/u.clip.Count);
            if(!grounded){
                suspension.airTime=Math.Min(.18f,suspension.airTime+dt);
                suspension.wasAir=true;suspension.touched=false;
                float gap=u.castGap??1.44f;
                // Unfold before the actual contact. The lower toe reaches
                // first, even if the cast ends on a separate Fall clip.
                float clearance=M.Smooth((gap-.012f)/.64f);
                float target=clearance*M.Smooth(suspension.airTime/.115f);
                suspension.lift=M.Mix(suspension.lift,target,M.Response(dt,target<suspension.lift?41:29));
                suspension.load=Math.Max(suspension.load,suspension.lift);
            }else{
                if(suspension.wasAir){
                    suspension.wasAir=false;suspension.touched=true;suspension.landTime=0;
                }
                suspension.airTime=0;suspension.lift=0;
                if(suspension.touched)suspension.landTime+=dt;
            }
            // Release the near-ground bias gradually in a sustained fall.
            float blendOut=M.Smooth((suspension.exit-.23f)/.29f);
            float h=M.Mix(suspension.lift,1,grounded?0:blendOut);
            float toe=h*h,heel=M.Smooth(h);
            if(spell){
                suspension.age+=dt;
                float press=Pulse(suspension.age/.125f)*(1-h);
                bool thrust=rush&&!u.clip.name.Contains("Antic");
                float stretch=thrust?(u.clip.name.Contains("Recover")?1-M.Smooth(t):1):0;
                suspension.trail=M.Mix(suspension.trail,stretch,M.Response(dt,thrust?24:16));
                float drive=suspension.trail;
                float gather=rush?1-drive:Pulse(t);
                V rear=rush?new V(-26-22*drive,14+8*drive):new V(-24-6*gather,15+4*gather);
                V front=rush?new V(16-23*drive,8+3*gather):new V(17-6*gather,9+4*gather);
                q.left=V.Mix(q.left,rear,heel);
                q.right=V.Mix(q.right,front,toe);
                q.lt=(12+17*drive)*heel;q.rt=(6+12*drive)*toe;
                q.open*=1-.82f*h;
                q.shift.y=M.Mix(q.shift.y,-1.4f+1.6f*drive,h)+3.4f*press;
                q.lean+=1.8f*press;
                q.wind+=3*drive*h;
                q.lift+=3*h;
            }else{
                // Do not replace the real air pose after an interrupt.
                // Let the last cast's leg spacing relax toward it first.
                float mix=M.Smooth(suspension.exit/.135f);
                Style finish=suspension.finish;
                if(!grounded){
                    q.left=V.Mix(finish.left,q.left,mix);
                    q.right=V.Mix(finish.right,q.right,mix);
                    q.left.y=M.Mix(Math.Min(q.left.y,26*heel),q.left.y,blendOut);
                    q.right.y=M.Mix(Math.Min(q.right.y,17*toe),q.right.y,blendOut);
                    q.lt=M.Mix(finish.lt,q.lt,mix)*heel;
                    q.rt=M.Mix(finish.rt,q.rt,mix)*toe;
                    q.shift.y=M.Mix(finish.shift.y,q.shift.y,mix);
                }else{
                    q.left.x=M.Mix(finish.left.x,q.left.x,mix);
                    q.right.x=M.Mix(finish.right.x,q.right.x,mix);
                }
                q.lean=M.Mix(finish.lean,q.lean,mix);
                q.look=M.Mix(finish.look,q.look,mix);
            }
            if(suspension.touched&&suspension.landTime<.18f){
                float age=suspension.landTime,load=suspension.load;
                float settle=load*Pulse(age/.18f);
                // Land already supplies compression. Avoid a second dip if
                // the controller goes through Land before returning to Idle.
                if(a!=Act.Land){
                    q.shift.y+=5*settle;q.lean+=3*settle;
                    q.lift+=2*settle;q.flare+=3*settle;
                }
                q.right.y=0;
                q.left.y=Math.Max(q.left.y,4*load*(1-M.Smooth(age/.078f)));
            }
        }
    }
}
