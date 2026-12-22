using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // A pose can span several very short native clips. Track only the
        // attack we actually saw, never infer a hit from the sign of vy.
        struct Impact {
            public Crest crest;
            public bool stab,confirmed,playing;
            public float window,age,pitch,side;
            public Clip downArc;
            public Reach downReach;
            public float downFrame;
        }
        Impact strikeImpact;
        bool ClosingDown {get{
            return strikeImpact.playing&&strikeImpact.downArc!=null&&strikeImpact.downFrame<6.78f;
        }}
        internal bool WatchingStab {get{return strikeImpact.stab&&strikeImpact.window>0&&!strikeImpact.playing;}}
        static bool FirstThree(Crest c){return c==Crest.Wanderer||c==Crest.Hunter||c==Crest.Reaper;}
        internal static bool RunningStroke(Clip c){
            return c!=null&&c.kind==Act.Attack&&FirstThree(c.Family)&&
                (c.route==7||c.route==8||c.crest==Crest.Reaper&&c.route==17);
        }
        static bool Plunge(Clip c){
            return c!=null&&c.kind==Act.Attack&&c.DownCut&&FirstThree(c.Family);
        }
        static bool Basic(Clip c){
            return c!=null&&c.kind==Act.Attack&&(c.route==1||c.route==2)&&FirstThree(c.Family);
        }
        static bool WindDive(Clip c){
            return c.kind==Act.LungePrep&&FirstThree(c.Family)&&
                (c.name=="DownSpike Antic"||c.name=="DownSpike Antic Old"||c.name=="v3 Down Slash Antic");
        }
        void ReadImpact(Input u,float dt,ref bool leap){
            Clip c=u.clip;
            Act a=c.kind;
            bool run=RunningStroke(c),low=Plunge(c);
            // Do not inherit an uncleared bounce bit from a previous pogo.
            bool newDown=u.downKick&&(!started||!before.downKick);
            bool newStab=u.dashKick&&(!started||!before.dashKick);
            bool realRecoil=c.name=="Wanderer DashRecoil"||c.name=="Sprint Recoil";
            bool pogo=a==Act.Bounce&&(c.name=="Recoil Twirl"||
                c.name.StartsWith("DownSpikeBounce",StringComparison.Ordinal));
            bool free=a==Act.Air&&(c.name=="Airborne"||c.name=="Hop"||c.name=="Fall")||a==Act.Turn&&leap;
            bool recover=a==Act.Recovery&&(c.name=="Dash Attack Recover"||
                c.name=="Dash Upper Recovery"||c.name=="Downspike Recovery");
            Crest group=c.crest==Crest.None?u.equipped:c.Family;
            if(u.circlet>0||RidingWind(u)||Special||(!run&&!low&&!free&&!recover&&!pogo&&!realRecoil)||
               (group!=Crest.None&&group!=strikeImpact.crest)){
                strikeImpact=new Impact();
                if(u.circlet>0||Special||RidingWind(u))return;
            }
            if(run||low){
                bool newHit=!started||c!=before.clip||strikeImpact.crest==Crest.None;
                if(newHit)strikeImpact=new Impact{crest=c.Family,stab=run,side=c.route==5||c.route==8?-1:1};
                strikeImpact.window=.123f;
                if(c.DaggerDown){
                    // Native Bounce cancels the slash when cell 3 starts.
                    // Save only the visual stroke, never its colliders.
                    strikeImpact.downArc=u.frame<4?c:null;
                    strikeImpact.downFrame=u.frame;
                    strikeImpact.downReach=u.gear;
                }
                // The signal can be cleared by the native jump before its
                // very first Airborne sprite. Remember it through hitstop.
                strikeImpact.confirmed|=run&&newStab||newDown;
                return;
            }
            if(strikeImpact.crest==Crest.None)return;
            if(strikeImpact.downArc!=null){
                if(u.face*before.face<0)strikeImpact.downArc=null;
                else strikeImpact.downFrame+=dt*strikeImpact.downArc.fps;
            }
            if(!strikeImpact.playing){
                strikeImpact.window-=dt;
                bool named=pogo||strikeImpact.stab&&c.name=="Wanderer DashRecoil";
                if(strikeImpact.window<0&&!named){strikeImpact=new Impact();return;}
                strikeImpact.confirmed|=named||newDown||strikeImpact.stab&&newStab;
                if(!strikeImpact.confirmed||!leap)return;
                if(strikeImpact.downArc!=null)strikeImpact.downFrame=Math.Max(2.32f,strikeImpact.downFrame);
                strikeImpact.playing=true;
                strikeImpact.pitch=pitch;
                strikeImpact.age=0;
            }else strikeImpact.age+=dt;
            if(!leap||strikeImpact.age>=ReboundLength){
                strikeImpact=new Impact();return;
            }
            leap=true;
        }
        float ReboundLength {get{
            return (strikeImpact.crest==Crest.Reaper?.292f:strikeImpact.crest==Crest.Hunter?.245f:.205f)
                *(strikeImpact.stab?1:.91f);
        }}
        // Compression, knee lift, then hand over to the current live jump.
        // The chest opens first. The boot and hem keep travelling after it.
        void AfterHit(ref Style q,Input u){
            bool heavy=strikeImpact.crest==Crest.Reaper,quick=strikeImpact.crest==Crest.Wanderer;
            float t=strikeImpact.age/ReboundLength;
            float absorb=1-Ramp(t,.02f,.29f),open=Accent(t,.04f,.38f,.89f);
            float knee=Accent(t,.10f,.49f,.98f),unfold=Ramp(t,.50f,1);
            float direction=strikeImpact.side;
            Style next=jump.active?jump.pose:q;
            if(strikeImpact.stab){
                q.shift=new V(8*absorb-(quick?3:7)*open,5*absorb-6*open);
                q.lean=(heavy?21:15)*absorb-(quick?9:heavy?13:19)*open;
                q.look=-.66f*q.lean+5.5f*open;
                q.skew=direction*((heavy?21:11)*absorb-(heavy?23:14)*open);
                q.left=new V(-44+15*knee-(heavy?9:0),19+(heavy?27:15)*open);
                q.right=new V(26-(quick?21:12)*knee,12+(quick?40:31)*knee);
                q.lt=34+13*open;q.rt=7-27*knee;
                q.angle=(heavy?17:6)*absorb+(heavy?-39:quick?-17:28)*open+6*knee;
                q.grip=new V(30*absorb+(quick?24:16)*open+8,12+(heavy?-23:quick?-8:10)*open);
                q.flare=10+(heavy?20:12)*knee;q.lift=9*absorb-7*open;
                q.wind=20*absorb-9*open;
            }else{
                // Recover in the body plane. Leave the point near the hit
                // while the shoulder gives, then spring up from the hips.
                pitch=strikeImpact.pitch*(1-Ramp(t,.035f,quick?.64f:.79f));
                q.shift=new V(2-6*open,2*absorb-4*open);
                q.lean=7*absorb-12*open;
                q.look=-.64f*q.lean+9*open-18*M.Sat((pitch-78)/52);
                q.skew=direction*(11*absorb-15*open);
                q.left=new V(-20-14*open,11+24*open+6*direction*knee);
                q.right=new V(9+16*knee,20+23*knee-6*direction*knee);
                q.lt=18+21*open;q.rt=-6-13*knee;
                q.angle=M.Mix((strikeImpact.crest==Crest.Hunter?62:90)-pitch,
                    25+12*direction,Ramp(t,.07f,.74f));
                q.grip=V.Ray(q.angle,22+8*open);
                q.flare=11+16*knee;q.lift=13*absorb-5*open;
                q.wind=9*absorb-5*open;
            }
            q.free=-7-5*open;q.eye=.46f*open;
            q.carry=0;q.open=0;
            jump.twist=direction*(.74f*absorb-.97f*knee);
            clothBeat=direction*((heavy?1.28f:.97f)*absorb-.81f*open);
            clothLoad=.38f*absorb+(heavy?1.12f:.83f)*knee;
            AirBlend(ref q,ref next,unfold);
            q.angle=M.Turn(q.angle,next.angle,unfold);
            q.grip=V.Mix(q.grip,next.grip,unfold);
            q.carry=next.carry*unfold;
            q.armTop=next.armTop;q.armLow=next.armLow;
            hold=0;lastPath=0;
        }
    }
}
