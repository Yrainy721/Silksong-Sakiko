using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        struct DownPose {
            public float roll,offset,opacity,release,kneel,lying,angle;
            public V elbow,palm;
        }
        DownPose down;
        bool InRecovery {get{return activity==Act.Collapse||activity==Act.Revive;}}
        float PalmSupport {get{return M.Smooth(((activity==Act.Revive?down.kneel:skill.brace)-.69f)/.28f);}}
        public float BodyOpacity {get{return activity==Act.Collapse?down.opacity:1;}}
        float soleOffset;
        public float BodyOffset {get{return (InRecovery?down.offset:0)+soleOffset;}}
        void SupportWeight(){
            // The glove extends about 21 px beyond the wrist in this pose.
            // Keep its contact in floor space and let breathing flex the elbow.
            float k=PalmSupport;
            if(k<=0)return;
            V planted=new V(7.3f,Floor-20.65f);
            V joint=Hinge(shoulder,planted,20.62f,19.02f,1);
            wrist=V.Mix(wrist,planted,k);elbow=V.Mix(elbow,joint,k);
            upperBend=(elbow-shoulder).Bearing;
            foreBend=M.Turn((wrist-elbow).Bearing,76,k);
        }

        void Collapse(ref Style q,Input u){
            string n=u.clip.name;
            float f=u.frame;
            bool final=n=="Death Final",normal=n=="Death";
            bool spike=n=="Spike Death"||n=="Spike Death Antic";
            bool acid=n=="Acid Death",prepare=n=="Spike Death Antic";
            bool shock=n=="Wound Zap",twice=n=="Wound Double Strike";
            // Only the opening cells describe the impact. The rest of the
            // clip is a suspended pose which may repeat for an arbitrary time.
            float start=normal?5:spike?4:shock?2:3;
            float tuck=final?1:prepare?0:M.Smooth((f+.15f)/start);
            float hit=final?0:1-M.Smooth(f/(start*.75f));
            float flinch=final||prepare?0:Pulse((f+.1f)/start);
            float finish=final?M.Sat((f+.08f)/u.clip.Count):0;
            float recoil=shock?Pulse(f/2):twice?Pulse((f-1)/2):0;
            float hollow=M.Wave(clock*.75f-.14f)*tuck;
            float arc=spike?-68:acid?-47:normal||final?-53:-39;
            down=new DownPose();
            down.opacity=final?1-M.Smooth((finish-.15f)/.85f):1;
            down.release=1;
            // The spike prefab's parent supplies the direction. Angles here
            // are local: a short arch, folded knees and a loose hanging arm.
            down.roll=arc*tuck-11*flinch-9*recoil+1.5f*hollow-9*finish;
            down.offset=spike?15*tuck-14*flinch:acid?12*tuck-17*flinch:
                        normal?13*tuck-6*flinch:final?13-8*finish:8*tuck;
            q.shift=new V(-7*hit-3*tuck,2*hit+2*flinch);
            q.lean=-20*hit-10*flinch+14*tuck+7*finish-6*recoil;
            q.look=-12*hit+10*tuck+5*finish+1.4f*hollow;
            q.shut=1;q.eye=.5f*tuck;q.skew=12*hit-7*tuck;
            q.wind=-19*hit+13*flinch+6*tuck;
            q.flare=5*hit+15*flinch+4*tuck+6*finish;
            q.lift=9*flinch+5*tuck+4*hollow;
            q.left=new V(-21+15*hit-9*flinch,12+17*tuck+8*flinch+9*finish);
            q.right=new V(19+11*hit+6*flinch,8+34*tuck+7*finish);
            q.lt=19+25*tuck+8*flinch;q.rt=-8*hit+20*tuck;
            q.carry=1;q.angle=19;
            q.armTop=93+39*hit+23*tuck+11*finish;
            q.armLow=30+74*hit-35*tuck-11*finish;
            down.elbow=V.Mix(new V(23,-17),new V(15,-10),tuck);
            down.palm=V.Mix(new V(41,-20),new V(14,-23),tuck);
            down.angle=8-60*tuck-9*flinch;
            if(acid){
                // The contact kicks both feet clear. Hair and sleeve ends
                // catch up as the original acid splash falls away.
                q.left.y+=9*flinch;q.rt+=27*flinch;
                q.skew+=7*flinch;q.lift+=7*flinch;
                down.palm.x+=12*flinch;down.angle-=29*flinch;
            }else if(spike){
                q.lean-=8*hit;q.right.x+=7*flinch;
                q.armLow+=28*flinch;down.palm.y-=9*flinch;
            }
        }

        void Recover(ref Style q,Input u){
            float f=u.frame;
            bool wake=u.clip.name=="Wake Up Ground",shortRise=u.clip.name=="GetUpToIdle";
            bool bare=u.clip.cloakless;
            // Hazard Respawn holds ground_pickup0005 for twelve cells.
            // GetUpToIdle begins on the same drawing but has no long hold.
            // A ground wake lies down for twenty cells before reaching it.
            float start=wake?(bare?26.3f:26.65f):shortRise?.04f:11.58f;
            float rise=M.Smooth((f-start)/(wake&&bare?2.98f:3.37f));
            float lie=wake?1-M.Smooth((f-19.52f)/4.38f):0;
            float push=Pulse((f-start+.12f)/3.9f);
            float low=1-rise,brace=low*(1-lie);
            float breath=M.Wave(clock*.75f)*low;
            float look=M.Smooth((f-start+1.14f)/1.74f);
            down=new DownPose();
            down.kneel=brace;down.lying=lie;down.opacity=1;
            down.roll=84*lie;
            down.release=1-M.Smooth((rise-.29f)/.71f);
            Poise(ref q);
            q.shift=new V(-6.5f*brace-4.5f*lie+4.1f*push,
                46.5f*brace+2.4f*lie+.93f*breath-2.3f*push);
            q.lean=43*brace+9*lie-5*push+1.2f*breath;
            q.look=-9*brace+12*lie-13*push+5*(1-look)*low;
            q.shut=1-look;q.eye=.73f*brace-.53f*push;
            q.skew=-4.2f*brace+4*push;q.bend=brace;
            q.open=rise;q.wind=2.8f*low+8*push;q.flare=4.4f*low+4*push;
            q.lift=-4.2f*push;
            q.left=V.Mix(q.left,new V(-37,0),brace);
            q.right=V.Mix(q.right,new V(22,0),brace);
            q.left=V.Mix(q.left,new V(-15,15),lie);
            q.right=V.Mix(q.right,new V(8,26),lie);
            q.lt=25*brace+20*lie;q.rt=15*lie;
            // The near palm supports her weight. The other arm stays folded
            // close to the chest until both feet are back under the waist.
            q.armTop=M.Mix(q.armTop,105+11*lie,low);
            q.armLow=M.Mix(q.armLow,76-67*lie,low);
            down.elbow=new V(26-11*lie,-8);
            down.palm=new V(26-6*lie,8-21*lie);
            down.angle=21-56*lie;
        }
        // The first room is scripted. While control is locked the controller can
        // still report "air" on a planted body cell. Keep true falls and grabs free.
        static bool WoundedOnFloor(Clip c){
            switch(c.kind){
                case Act.Struggle:return c.name!="Weak Fall"&&c.name!="Grab Escape"&&c.name!="Idle Slap";
                case Act.Stagger:return c.name=="Weakened Stun"||c.name=="Idle Hurt"||
                    c.name.StartsWith("Hurt Look ",StringComparison.Ordinal);
                case Act.Talk:
                case Act.Listen:return c.name.StartsWith("Idle Hurt",StringComparison.Ordinal)||
                    c.name.StartsWith("Hurt ",StringComparison.Ordinal);
                case Act.Kneel:return c.name=="DropToWounded";
                case Act.Recovery:return c.name=="Hurt To Idle";
                default:return false;
            }
        }
        // Floor is the outer boot quad. Opaque soles end a little above that
        // edge, and the standing box ends at 99.37 px. Seat only grounded art.
        const float SoleInset=3.6f;
        void FloorContact(Clip c){
            bool waking=activity==Act.Revive;
            bool planted=grounded&&(Moving(activity)||activity==Act.Rest||activity==Act.Turn||
                activity==Act.Brake||activity==Act.Crouch||activity==Act.Land||
                activity==Act.Hard||WoundedOnFloor(c)||waking&&c.name=="Wake Up Ground");
            // A one-frame Idle between two spellblade attacks must not
            // lift the entire body and sword relative to the fixed soles.
            soleOffset=planted?SoleInset*(1-SpellPlant):0;
            if(suspension.active)soleOffset=SoleInset*(1-suspension.lift)*
                (grounded?1:1-M.Smooth((suspension.exit-.23f)/.29f));
            float weight=waking?down.lying:skill.contact;
            if(weight<=0)return;
            float lowest=-200;
            foreach(Layer a in stack){
                if(a.isMask||a.id==116||a.id==18||a.id==21)continue;
                V[] p=a.xy;
                for(int i=0;i<p.Length;i++)lowest=Math.Max(lowest,p[i].y);
            }
            if(!waking){
                skill.offset.y+=M.Clamp((skill.restHeight>0?skill.restHeight:Floor)-lowest,-75,74)*M.Smooth(weight/.34f);
                return;
            }
            // Lie on the cheek and shoulder, not the hanging trim. Transfer
            // support back to palm/knee as the head leaves the ground.
            float side=M.Smooth((weight-.55f)/.39f);
            float support=-200;
            foreach(Layer a in stack){
                if(a.id!=78&&a.id!=55&&a.id!=60&&a.id!=44)continue;
                foreach(V p in a.xy)support=Math.Max(support,p.y);
            }
            float sink=support>-200?M.Clamp(lowest-support+1.8f,0,19)*side:0;
            down.offset=M.Clamp(Floor-lowest+sink,-38,88)*M.Smooth(weight/.34f);
            if(side<=0)return;
            float seam=Floor-down.offset+.8f;
            foreach(Layer a in stack){
                int id=a.id;
                if(!(id>=12&&id<=33||id==52||id==53||id==54||id==86||id==90||id==92))continue;
                V[] p=a.xy;
                for(int i=0;i<p.Length;i++){
                    float y=p[i].y;
                    p[i].y=M.Mix(y,EaseLimit(y,seam,5),side);
                }
            }
        }
    }
}
