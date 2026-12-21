using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Buoyancy acts on the immersed ends. Reflect the stored horizontal
        // velocity on a turn, never the vertical support from displaced water.
        void WaterMaterials(Input u,float dt,bool init,bool turn){
            bool wet=u.clip.kind==Act.Water;
            // Close the gap between the floating fold and the fingertips
            // over the first part of the exit. A tool, wall, performance or
            // attack takes sole ownership of that seam on its own first cell.
            if(wet){
                if(init||before.clip.kind!=Act.Water&&FreeBeforeWater(before.clip.kind))
                    water.release=1;
                else water.release=Math.Min(1,water.release+dt/.079f);
            }else if(water.release>0){
                bool returning=activity==Act.Air||activity==Act.Double||activity==Act.Rest||
                    activity==Act.Land||activity==Act.Hard||activity==Act.Brake||activity==Act.Turn||Moving(activity);
                water.release=returning?Math.Max(0,water.release-dt/.147f):0;
            }
            if(!wet){
                if(init){water=new WaterState();return;}
                water.depth=u.clip.kind==Act.Air?water.depth*(1-M.Response(dt,42)):0;
                if(water.depth<.025f)water.depth=0;
                if(water.release==0&&water.hair==0&&water.ends==0&&water.belt==0&&water.lace==0&&
                   water.side==0&&water.wake==0&&water.swell==0)return;
            }
            if(turn){
                water.drag.Reflect(0,1.05f);water.trail.Reflect(0,1.17f);
            }
            float speed=M.Clamp(u.vx*u.face/12f,-1,1);
            float current=wet?M.Clamp(.41f*speed+.68f*water.pace+.28f*water.eddy-
                .31f*water.bank,-1,1.12f):0;
            float surge=wet?water.entry+.53f*water.eddy+.11f*water.brace:0;
            float buoyancy=wet?(water.spa?.79f:1f):0;
            float wash=wet?M.Sat(-u.vy/25f)*M.Sat(water.entry+water.eddy):0;
            // The heavy wet fringe lags the anchored parting. The lining
            // catches water early and pulls the lighter scallops after it.
            water.swell=water.surge.Follow(surge+.36f*wash,wet?4.2f:3.2f,.81f,dt,init);
            water.side=water.drag.Follow(current,wet?2.72f:3.7f,.84f,dt,init);
            water.wake=water.trail.Follow(.74f*water.side+.26f*current,wet?2.23f:3.25f,.76f,dt,init);
            float hairLoad=buoyancy+.22f*water.swell;
            water.hair=water.roots.Follow(hairLoad,wet?3.82f:3.20f,.87f,dt,init);
            water.ends=water.tips.Follow(.76f*water.hair+.24f*hairLoad,wet?2.78f:2.72f,.79f,dt,init);
            float clothLoad=buoyancy+.32f*water.swell;
            water.belt=water.crown.Follow(clothLoad,wet?4.6f:4.1f,.87f,dt,init);
            water.lace=water.rim.Follow(.82f*water.belt+.18f*clothLoad,wet?2.93f:3.24f,.74f,dt,init);
            if(!wet&&water.release==0&&Math.Abs(water.hair)+Math.Abs(water.ends)+Math.Abs(water.belt)+
                Math.Abs(water.lace)+Math.Abs(water.side)+Math.Abs(water.wake)+Math.Abs(water.swell)<.001f){
                water=new WaterState();
            }
        }
        static bool FreeBeforeWater(Act a){
            return a==Act.Glide||a==Act.Wall||a==Act.WallRun||a==Act.ThrowWall||
                   a==Act.Music||a==Act.Bind||a==Act.Chart||a==Act.Craft;
        }
        float WaterLock(float level,float side,bool curl){
            float load=M.Mix(water.hair,water.ends,level);
            float drift=M.Mix(water.side,water.wake,level);
            float amount=M.Smooth((level-.05f)/.93f);
            float ripple=3.9f*M.Wave(clock*.5f-.41f*level+.14f*side)
                        +1.4f*M.Wave(clock*1.25f-.31f*level-.1f*side);
            float spread=load*(1-.54f*M.Sat(Math.Abs(drift)));
            float lift=-side*(spread*(8+21*amount)+5*water.swell*amount);
            // Reduce drag as a lock nears horizontal, so the ends still hang
            // past the knot. Short curls receive less than the two long tails.
            return (curl?.75f:1)*(.12f+.88f*amount)*
                (lift+drift*(13+10*level)+load*ripple);
        }
        void FloatPanel(ref Mat result,float depth,float side){
            float wave=M.Wave(.75f*clock-.30f*depth+.18f*side);
            float load=M.Mix(water.belt,water.lace,depth);
            float drift=M.Mix(water.side,water.wake,depth);
            float edge=Math.Abs(side);
            float spread=load*(1-.47f*M.Sat(Math.Abs(drift)));
            result.x+=depth*(side*spread*10.5f-11*drift+1.48f*wave*load);
            result.y-=depth*((4.2f+6*edge)*load+4.4f*water.swell+
                             2.1f*wave*load-2.2f*drift*side);
        }
        V FloatingSeam(){
            // The top of the former pinched panel follows the hip, not the
            // moving fingers. Its lace hangs from this seam, free to trail.
            return new V(25+4*water.belt-4*water.side,
                         14-5.1f*water.belt+1.2f*water.lace*M.Wave(clock*.75f-.17f));
        }
    }
}
