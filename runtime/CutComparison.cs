namespace Sakiko.Live {
    internal enum CutVersion { Current, Original230, Full231 }

    internal sealed partial class Clip {
        internal CutVersion take;
        Clip originalCut,fullCut;
        internal bool Classic {get{return take==CutVersion.Original230;}}
        internal bool Earlier {get{return take!=CutVersion.Current;}}
        internal bool Comparable {get{
            return kind==Act.Attack&&(route==1||route==2)&&
                (crest==Crest.Wanderer||crest==Crest.Hunter||crest==Crest.Reaper||Feral);
        }}

        // The bank stays immutable. The two alternate views share the
        // atlas, clock, rig and all unchanged projection data. Cache them so
        // the identity checks in the animator see just one clip per slash.
        internal Clip Compare(CutVersion version){
            if(version==CutVersion.Current||Earlier||!Comparable)return this;
            bool first=route==1;
            if(version==CutVersion.Full231&&fullCut!=null)return fullCut;
            if(version==CutVersion.Original230&&originalCut!=null)return originalCut;
            Clip copy=(Clip)MemberwiseClone();
            copy.take=version;
            copy.originalCut=copy.fullCut=null;
            if(copy.Classic&&dagger){
                copy.keys=(Mark[])keys.Clone();
                copy.keys[3].goal=first?new V(131,35):new V(119,-2);
                if(!first)copy.keys[4].goal=new V(132,8);
            }else if(copy.Classic&&crest==Crest.Hunter){
                copy.curve=new CrestCurve(curve,first?OriginalKnots.HunterFirst:OriginalKnots.HunterSecond);
            }else if(Feral){
                // Beast and Rage shared their respective strikes in both builds.
                Clip other=originalCut??fullCut;
                copy.curve=other!=null?other.curve:new CrestCurve(curve,crest==Crest.Rage?
                    (first?OriginalKnots.RageFirst:OriginalKnots.RageSecond):
                    (first?OriginalKnots.BeastFirst:OriginalKnots.BeastSecond));
            }
            if(copy.Classic)originalCut=copy;else fullCut=copy;
            return copy;
        }
    }

    internal sealed partial class Motion {
        // v2.3.1 coupled the head, feet and chest to the leading edge.
        // Keep this function separate from the current planted stance.
        void PairBody(ref Style q,Input u){
            Clip c=u.clip;
            bool quick=c.dagger,wide=c.crest==Crest.Reaper,alt=c.route==2;
            float t=quick?u.frame:edge.tick;
            float reach=wide?(alt?4.9f:4.88f):quick?(alt?.83f:.76f):alt?.76f:.78f;
            float finish=wide?5:quick?(alt?2.81f:2.22f):alt?2.39f:2.26f;
            float end=wide?8.35f:quick?(alt?4.94f:3.96f):4.95f;
            float lift=1-Ramp(t,0,reach),sign=alt?-1:1;
            float force=wide?Accent(t,1.95f,4.32f,6.59f):Accent(t,0,reach,finish);
            float cross=wide?Accent(t,3.63f,5,7.48f):Accent(t,reach,finish,end);
            relax=Ramp(t,finish,end);
            // Move through the narrow projection first, then lengthen the
            // forearm at the new angle. Blending two opposite unit vectors
            // at full length would swing through the head on the back cut.
            foldArm=wide?relax:Ramp(t,finish+(end-finish)*.39f,end);
            if(!wide){
                q.lean-=sign*(quick?10:14)*lift;
                q.shift.x-=(quick?6:9)*lift;
                q.shift.y+=sign*(-3*lift+2*cross);
                q.skew+=sign*(-11*lift+5*force);
                q.look+=sign*5*lift;
                q.eye-=sign*.53f*lift;
                if(!quick){
                    sleevePitch=M.Turn(sleevePitch,alt?106:-53,lift);
                    reachTwist-=10*lift;
                }
            }else{
                // Preserve the original scythe's visible path, including
                // the full wind-up behind the shoulder on its first stroke.
                q.shift.x+=3*force;q.shift.y+=sign*3*cross;
                q.skew+=sign*5*force;q.lean+=3*cross;
            }
            q.flare+=(wide?8:4)*force+3*cross;
            q.wind+=sign*(7*force-5*cross);
            clothBeat=sign*((wide?1.35f:quick?.86f:1.08f)*force-.63f*cross-.37f*lift);
            clothLoad=(wide?.90f:.54f)*cross+.39f*force;
            if(jump.active)relaxed=jump.pose;
            else{
                relaxed=new Style{left=new V(NearSole,0),right=new V(FarSole,0),open=1,
                    grip=new V(12,30)};
                Carry(ref relaxed,0,0,0);
            }
            AirBlend(ref q,ref relaxed,relax);
            q.open=relaxed.open*relax;
            q.angle=M.Turn(q.angle,relaxed.angle,foldArm);
            q.grip=V.Mix(q.grip,relaxed.grip,foldArm);
            jump.twist*=1-relax;
            turnChest*=1-relax;thrust*=1-relax;
        }
    }
}
