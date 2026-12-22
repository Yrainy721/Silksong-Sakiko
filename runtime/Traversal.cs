using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Work in character space. Only the native clip sets the phase of an
        // action. Material motion uses elapsed game time and carries over cuts.
        float FreeLace {get{
            if(InRecovery)return down.release;
            if(skill.release>0)return skill.release;
            if(activity==Act.Water||water.release>0)return M.Smooth(water.release);
            float tools=HandsBusy?1:ReadingMap?current.page:activity==Act.ThrowHigh?throwPhase:0;
            return M.Smooth((Math.Max(tools,Math.Max(current.gather,Math.Max(current.glide,current.brace)))-.035f)/.43f);
        }}
        public bool SpreadPalm {get{return skill.palmOpen||(InRecovery&&down.release>.52f)||activity==Act.Water||activity==Act.ThrowWall||throwPhase>.27f||
            !Stowed&&!attacking&&Math.Max(current.glide,current.brace)>.265f;}}
        // Display only, in the mesh's 64 px/unit plane. Keep the face clear
        // of foreground trim. The palm and boot tips reach past its edge.
        const float WallBodyOffset=-42.5f;
        const float NearWallPitch=-20f,FarWallPitch=-32f;
        public float WallShift {get;private set;}
        float wallExit,wallOrigin;
        bool OnWall(Clip c){
            return (c.Extended&&c.route==6)||c.kind==Act.Wall||c.kind==Act.WallRun||c.kind==Act.ThrowWall||
                   c.name=="Walljump Antic"||c.name=="Wall Scramble End"||c.name=="Scuttle Climb"||
                   c.name=="Scuttle Climb End"||c.name=="WebShot Antic W"||(webWall&&c.kind==Act.Web)||
                   (c.kind==Act.Uncloaked&&c.name=="Wall Slash");
        }
        void PlaceAtWall(Input u,float dt,bool init){
            if(OnWall(u.clip)){
                WallShift=WallBodyOffset;
                wallOrigin=WallShift*u.face;
                wallExit=0;
            }else if(init||Special||InRecovery||u.clip.kind==Act.Water||Interaction(u.clip.kind)||u.clip.route!=0||u.clip.kind==Act.Cast||u.clip.kind==Act.LineEnd||
                     u.clip.kind==Act.Music||u.clip.kind==Act.Seat||u.clip.kind==Act.Bind){
                wallOrigin=WallShift=0;wallExit=1;
            }else{
                // Unwind in world space when the game flips on a wall jump.
                wallExit=Math.Min(1,wallExit+dt/.10f);
                WallShift=wallOrigin*u.face*(1-M.Smooth(wallExit));
            }
        }
        float impact,stepDown,landRoll;
        static bool FlightDash(string n){
            return n=="Air Dash"||n=="Sprint Air"||n=="Sprint Air Loop"||n=="Sprint Air Short";
        }
        void GlidePose(ref Style q,Input u,float vertical,float vx){
            string n=u.clip.name;
            float f=u.frame;
            bool prep=n=="Umbrella Inflate Antic",start=n=="Umbrella Inflate";
            bool end=n=="Umbrella Deflate",turn=n=="Umbrella Turn";
            // Three opening cells, two closing cells, four banking cells
            // followed by the same eleven cells as Umbrella Float.
            float load=prep?M.Smooth((f+.33f)/1.9f):start?1-M.Smooth((f+.26f)/1.68f):0;
            float spread=prep?.19f*load:start?.19f+.81f*M.Smooth((f+.35f)/2.5f):
                         end?1-M.Smooth((f+.12f)/1.84f):1;
            float catchAir=start?Pulse((f-.15f)/2.82f):0;
            float bank=turn?Pulse((f+.10f)/4.05f):0;
            float steer=M.Clamp(vx/10f,-1,1),speed=Math.Abs(steer);
            float breathe=M.Wave(clock*.75f),drift=M.Wave(clock*.75f-.16f);
            float sink=M.Sat(-vertical);
            q.glide=spread;q.bank=bank;
            q.shift=V.Mix(q.shift,new V(1.5f*steer-3*bank,-4+1.35f*breathe-3.4f*catchAir+2*bank),spread);
            q.shift.y+=3.2f*load;
            q.lean=M.Mix(q.lean,-7.2f+6.4f*steer-9*bank+1.6f*drift,spread)+7*load;
            q.look=M.Mix(q.look,8-3.2f*steer+3*bank-1.2f*drift,spread)-4*load;
            q.eye=spread*(.44f+.32f*sink-.55f*bank);
            q.skew=spread*(2.4f*steer+11.5f*bank-4*catchAir+1.5f*drift);
            q.wind=M.Mix(q.wind,4.2f+12.5f*speed+3*bank,spread);
            q.lift=M.Mix(q.lift,11.2f+7.1f*sink+9*catchAir,spread);
            q.flare=M.Mix(q.flare,15.5f+3.5f*sink+4*catchAir-3*bank,spread);
            q.free=-9-15*spread;
            // Legs hang below the bell. The rear knee folds across the
            // direction change while the other foot keeps pointing down.
            q.left=V.Mix(q.left,new V(-19-12*steer+6*bank,13+4*speed+10*bank+1.6f*drift),spread);
            q.right=V.Mix(q.right,new V(10-5*steer-4*bank,6-1.4f*drift+4*catchAir),spread);
            q.lt=M.Mix(q.lt,32+6*speed+6*bank,spread);
            q.rt=M.Mix(q.rt,23+3*breathe,spread);
            q.carry=1;
            q.angle=M.Mix(16+3*vertical,151+5*speed-12*bank+2.2f*drift,spread);
            q.armTop=M.Mix(115,159-9*bank-3*drift,spread);
            q.armLow=M.Mix(106,149+6*speed-9*bank+2*drift,spread);
        }
        void AirStride(ref Style q,Input u,float vertical,float speed){
            bool dash=u.clip.name=="Air Dash",loop=u.clip.name=="Sprint Air Loop";
            float f=u.frame/u.clip.Count;
            float rush=M.Sat(speed/16);
            float snap=loop?0:1-M.Smooth((f-.12f)/.82f);
            float thrust=dash?.68f+.32f*snap:.36f+.31f*rush+.23f*snap;
            float kick=M.Wave(clock*1.5f)*(.95f-.6f*snap);
            q.shift=new V(6.2f*thrust,-2+3*thrust-2*vertical);
            q.lean=13+24*thrust-4*vertical;q.look=-.69f*q.lean-4*vertical;
            q.skew=5*thrust+1.7f*kick;
            q.left=new V(-39-17*thrust,25+13*thrust+4*kick);
            q.right=new V(7+17*snap-12*thrust,10+7*thrust-3*kick+4*vertical);
            q.lt=27+12*thrust;q.rt=7+9*thrust;
            q.wind=18+18*thrust;q.lift=6+6*thrust-4*vertical;
            q.flare=10+6*thrust;q.free=-16;
            q.carry=1;q.angle=12-10*thrust+2*vertical;
            q.armTop=114-14*thrust;q.armLow=102-28*thrust;
        }
        void WallContact(ref Style q,Input u,float stride){
            string n=u.clip.name;
            bool reach=n=="Mantle Cling"||n=="Wall Scramble Mantle";
            bool run=(u.clip.kind==Act.WallRun&&!n.EndsWith("Antic",StringComparison.Ordinal)&&!reach)||n=="Scuttle Climb";
            float climb=run?stride:0,slide=n=="Wall Slide"?M.Sat(-u.vy/14f):0;
            float pull=reach?M.Smooth((u.frame+.25f)/u.clip.Count):0;
            q.brace=1;q.bank=climb;
            q.shift=new V(-5+4*pull,3+1.9f*climb-6*pull);
            q.lean=7+5*pull-2*slide;q.look=-12-7*pull+8*slide;
            q.eye=-.6f+.8f*slide;q.skew=4*climb;
            q.wind=5+3*slide;q.lift=4+11*slide-(run?8:0);q.flare=4;
            // Step up along the wall, keeping the horizontal contact even
            // when the torso pulls toward a ledge.
            q.right=new V(43,34+13*climb-4*pull);
            q.left=new V(40,run?27-13*climb:13+9*pull);
            q.rt=FarWallPitch-7*climb;q.lt=NearWallPitch+6*climb;q.free=-19;
            q.carry=1;q.angle=126+9*slide+5*pull;
            q.armTop=139+5*climb;q.armLow=131+7*slide;
        }
        void PushOff(ref Style q,Input u,float v,float speed){
            if(u.clip.name=="Walljump Antic"||u.clip.name=="Wall Scramble End"){
                WallContact(ref q,u,0);
                float gather=M.Smooth((u.frame+.4f)/u.clip.Count);
                q.lean+=7*gather;q.shift.x+=4*gather;
                q.left.y+=10*gather;q.right.y+=6*gather;
                return;
            }
            float t=u.frame/u.clip.fps,push=1-M.Smooth((t-.025f)/.23f);
            float open=Pulse((t+.005f)/.28f),rush=M.Sat(speed/15);
            q.brace=.63f*push;q.lean+=10*push-5*open;
            q.shift.x+=3*push;q.look-=7*push;q.skew=11*open;
            q.left+=new V(-13*push,-7*push+14*open);
            q.right+=new V(8*open,16*push);q.lt+=16*open;q.rt-=7*push;
            q.wind+=10*open;q.flare+=7*open;
            q.carry=1;q.angle=16+3*v-4*rush+42*push;
            q.armTop=116+5*v-6*rush+20*push;q.armLow=107+9*v-8*rush+9*push;
        }
        void TouchDown(ref Style q,Input u,float seconds,bool init,bool swap){
            bool hard=u.clip.kind==Act.Hard;
            if(swap){
                impact=init?.4f:M.Sat(-Math.Min(airY,before.vy)/25);
                // Carry the actual difference in foot height over the seam.
                // Keep the leading sole planted while the other one settles.
                bool landing=!init&&drape.flying&&!hard&&
                    (u.clip.name=="Land"||u.clip.name=="Land Q"||u.clip.name=="Hop Land");
                stepDown=landing?M.Clamp((current.left.y-current.right.y)/22,-1,1):0;
                landRoll=landing?airHip:0;
            }
            float slow=hard?.31f:.16f;
            float press=(.70f+.30f*M.Smooth(seconds/(hard?.075f:.036f)))*(1-M.Smooth((seconds-.016f)/slow));
            float spring=Pulse((seconds-slow*.68f)/(slow*.76f));
            float weight=press*(.78f+.22f*impact);
            q.shift=new V((hard?5:2.6f)*weight,(hard?26:12)*weight-(hard?2.1f:1.25f)*spring);
            q.lean=(hard?25:13)*weight-2*spring;q.look=-7*weight+1.2f*spring;
            q.left.x-=(hard?22:12)*weight;q.right.x+=(hard?15:9)*weight;
            q.rt=-6*weight;q.open=1-weight;
            q.wind=8*weight;q.flare=(hard?12:8)*weight;q.free=-4*weight;
            q.lift=(hard?8:4)*weight-4*spring;
            if(stepDown!=0||landRoll!=0){
                float contact=1-Ramp(seconds,.009f,.089f);
                float load=stepDown*contact;
                if(load>0){q.left.y=8*load;q.lt+=14*load;}
                else{q.right.y=-8*load;q.rt-=12*load;}
                q.shift.y+=Math.Abs(stepDown)*impact*3.3f*Pulse(seconds/.127f);
                q.skew+=6.2f*landRoll*contact;
                q.free-=3.5f*Math.Abs(load);
            }
            if(hold>0)Guard(ref q,.14f);
            else Carry(ref q,0,0,weight*(hard?28:14));
        }
        void BalanceArm(ref V e,ref V h,ref float angle){
            float g=current.glide,w=current.brace,bank=current.bank;
            float floatArm=M.Wave(clock*.75f-.10f);
            e=V.Mix(e,new V(20,-18+2*floatArm+2*bank),g);
            h=V.Mix(h,new V(37,-16+3*floatArm-5*bank),g);
            angle=M.Turn(angle,11+5*floatArm-13*bank,g);
            e=V.Mix(e,new V(22,-17-4*bank),w);
            h=V.Mix(h,new V(40,-23-6*bank),w);
            // Align the open fingertips with the wall instead of presenting
            // the side of the little finger. Keep the push-off arc free.
            float contact=M.Smooth((w-.64f)/.34f);
            angle=M.Turn(angle,-53+3*bank+20*contact,w);
        }
        V LooseSeam(){
            return new V(26+10*skirtAir-1.6f*bankDrift,12-6*skirtAir-2*rimAir+1.2f*edgeRipple);
        }
    }
}
