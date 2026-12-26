using System;
namespace Sakiko.Live {
    internal sealed partial class Motion {
        float relax,foldArm;
        bool directReturn,followPose;
        V entryPoint,entryArc;
        float entryFore,entryGrip,entryAngle,entryUpperSpan,entryLowerSpan;
        Style relaxed;
        bool clothMotion;
        V lastWristOffset;
        const float PairInterval=.115f;
        float pairGap=1,entryBend,carryOver;
        bool linkPair;
        int previousCut;
        Crest previousFamily;
        // A cancelled lash may end on the opposite side of the glove.
        // Lift the dark transition around the wrist instead of shrinking
        // the sword to zero and abruptly reversing its bearing.
        V JoinBend(Clip c,float mid){
            // Select the side once. Re-evaluating it on every display
            // tick could flip the bend halfway through a fast crossing.
            Stroke sample=new Stroke{tick=mid};
            if(c.PointCut)sample=c.curve.Sample(c,0,new Reach{timed=true,time=mid});
            else if(c.MoonCut)MoonArc.Guide(c,new Reach(),ref sample,!grounded);
            else BriarArc.Guide(c,new Reach(),ref sample);
            V line=sample.point-entryPoint;
            float span=line.Mag;
            if(span<56)return new V();
            V side=new V(-line.y,line.x)*(1/span);
            V from=entryPoint-wrist;
            float offset=from.x*side.x+from.y*side.y;
            float dist=from.x*line.x+from.y*line.y;
            if(dist>=0||dist<=-span*span)return new V();
            float clearance=M.Smooth((54-Math.Abs(offset))/49)*M.Smooth((span-56)/75);
            float sign=Math.Abs(offset)<8?(c.route==1?1:-1):offset>0?1:-1;
            return side*(sign*64*clearance);
        }
        V ConnectTip(V next){
            V p=V.Mix(next,entryPoint,carryOver)+entryArc*(4*carryOver*(1-carryOver));
            if(grounded)p.y=Math.Min(p.y,Floor-4);
            return p;
        }
        // Reuse the last elbow across a short gap or a direct cancel.
        // The sword still reaches the effect's outer rim in its first cell.
        void LinkPair(Input u,float dt,bool init){
            Clip c=u.clip;
            if(c.Classic){linkPair=false;pairGap=1;carryOver=0;return;}
            bool rend=IsRend(c);
            bool pair=Basic(c)||rend||c.ChainCut;
            carryOver=0;
            if(!pair){
                bool open=c.kind==Act.Rest||c.kind==Act.Air||c.kind==Act.Recovery||
                    c.kind==Act.Brake||Moving(c.kind);
                pairGap=open?Math.Min(1,pairGap+dt):1;
                return;
            }
            // Rage can start between two cuts without changing the arm.
            Crest family=rend?Crest.Beast:c.Family;
            float tick=c.dagger?u.BladeFrame:edge.tick;
            float lead=c.PointCut?(c.crest==Crest.Seafarer?1.81f:c.route==1?.78f:1.41f):c.MoonCut?1.32f:c.BriarCut?1.4f:rend?.61f:c.crest==Crest.Reaper?1.34f:c.dagger?.76f:.78f;
            if(init||before.clip!=c||u.frame+.5f<before.frame){
                bool across=!init&&u.face*before.face>0&&previousFamily==family&&
                    pairGap<PairInterval&&(rend||c.ChainCut||previousCut!=c.route);
                linkPair=across;entryBend=upperBend;
                if(c.ChainCut&&across){
                    entryPoint=tip;entryArc=JoinBend(c,.5f*lead);entryFore=foreBend;entryAngle=blade;
                    entryUpperSpan=upperSpan;entryLowerSpan=lowerSpan;
                    entryGrip=before.clip.ChainCut?foldArm:CarryWeight;
                }
            }
            if(linkPair){
                carryOver=(c.ChainCut?1:rend?.84f:c.crest==Crest.Reaper?.72f:.56f)*(1-Ramp(tick,0,lead));
                if(c.ChainCut&&carryOver>0){
                    // Connect directly from the last displayed point, even
                    // if the other swing was cancelled during its follow.
                    edge.plain=ConnectTip(edge.plain);
                    edge.point=ConnectTip(edge.point);
                    coverSteel=edge.plain.y< -29&&edge.plain.x<83;
                }
            }
            pairGap=0;previousCut=c.route;previousFamily=family;
        }
        // Only the weapon and its own arm follow the revised entry and
        // release. The actor's stance is already complete in Fight/ShapeJump.
        void PairArm(Input u){
            Clip c=u.clip;
            bool quick=c.dagger,wide=c.crest==Crest.Reaper,alt=c.route==2;
            float t=quick?u.BladeFrame:edge.tick;
            float finish=wide?5:quick?(alt?2.81f:2.22f):alt?2.39f:2.26f;
            float end=wide?8.35f:quick?(alt?4.94f:3.96f):4.95f;
            relax=Ramp(t,finish,end);
            foldArm=wide?relax:Ramp(t,finish+(end-finish)*.39f,end);
            if(c.crest==Crest.Hunter){
                float lift=1-Ramp(t,0,alt?.76f:.78f);
                sleevePitch=M.Turn(sleevePitch,alt?106:-53,lift);
                reachTwist-=10*lift;
            }
            if(jump.active)relaxed=jump.pose;
            else{
                relaxed=new Style();
                Carry(ref relaxed,0,0,0);
            }
        }
        void RelaxArm(float original){
            upperBend=M.Turn(upperBend,relaxed.armTop,foldArm);
            foreBend=M.Turn(foreBend,relaxed.armLow,foldArm);
            upperSpan=M.Mix(upperSpan,20.62f,foldArm);
            lowerSpan=M.Mix(lowerSpan,19.02f,foldArm);
            elbow=shoulder+V.Ray(upperBend,upperSpan);
            wrist=elbow+V.Ray(foreBend,lowerSpan);
            V line=actualGoal-wrist;
            blade=M.Turn(line.Bearing,relaxed.angle,foldArm);
            lengthMemory=M.Mix(line.Mag,original,foldArm);
            actualGoal=wrist+V.Ray(blade,lengthMemory);
        }
        void BladeFlow(ref Style q,Input u,bool leap,float dt,bool init){
            Clip c=u.clip;
            bool dive=Plunge(c)||WindDive(c),drill=DrillAction(c);
            bool stab=RunningStroke(c);
            bool pair=Basic(c);
            bool full=pair&&c.take==CutVersion.Full231;
            clothMotion=dive||full||stab||strikeImpact.playing;
            LinkPair(u,dt,init);
            relax=foldArm=0;
            if(dive)DirectDive(ref q,u,dt,init);
            else if(drill){
                if(jump.active&&c.name=="DownSpike Recovery"){
                    relaxed=jump.pose;
                    relax=foldArm=Ramp(airRelease,.58f,1);
                }
            }else if(!strikeImpact.playing||strikeImpact.stab){
                // A missed dive unwinds without a somersault. A fresh
                // damaging action can interrupt it on the current tick.
                if(!leap||!(jump.free||c.kind==Act.Recovery||FirstThree(c.Family)&&
                    c.kind==Act.Attack&&c.route!=6)||u.circlet>0)pitch=0;
                else pitch*=1-M.Response(dt,c.kind==Act.Attack?43:24);
                if(pitch<.5f)pitch=0;
                if(pitch>0&&c.kind!=Act.Attack){
                    q.angle=M.Delta(pitch,q.angle);
                    q.carry*=1-M.Smooth(pitch/60);
                }
            }
            if(strikeImpact.playing)AfterHit(ref q,u);
            else if(full)PairBody(ref q,u);
            else if(pair&&!c.Classic)PairArm(u);
            else if(c.ChainCut||PounceCut(c)){
                // Fold only after the launch rim / pounce contact. The low
                // slash comes home before the high return crosses the crown.
                float t=edge.tick;
                if(c.MoonCut){
                    relax=Ramp(t,4.87f,9.23f);
                    foldArm=Ramp(t,c.route==2?6.43f:4.95f,9.26f);
                    if(!linkPair)foldArm+=1-Ramp(t,0,c.route==2?.60f:.46f);
                }else if(c.PointCut){
                    bool sea=c.crest==Crest.Seafarer;
                    float release=sea?4.61f:c.route==1?4.58f:5.57f;
                    float end=sea?5.98f:7.06f;
                    relax=Ramp(t,release,end);
                    foldArm=Ramp(t,release+.31f,end);
                    if(!linkPair)foldArm+=1-Ramp(t,0,sea?.95f:c.route==1?.41f:.76f);
                }else if(c.BriarCut){
                    relax=Ramp(t,5.62f,7.86f);
                    foldArm=Ramp(t,6.55f,7.90f);
                    if(!linkPair)foldArm+=1-Ramp(t,0,1.03f);
                }else{
                    relax=Ramp(t,2.57f,4.58f);
                    foldArm=Ramp(t,3.04f,4.68f);
                }
                if(jump.active)relaxed=jump.pose;
                else{
                    relaxed=new Style();
                    Carry(ref relaxed,0,0,0);
                }
                if(c.ChainCut&&carryOver>0&&entryGrip>0){
                    // Carry the actual grip through the dark cells too. A rapid
                    // cancel can arrive while the wrist is only half relaxed.
                    relaxed.armTop=entryBend;relaxed.armLow=entryFore;
                    relaxed.angle=entryAngle;
                    foldArm=entryGrip*carryOver;
                }
            }
            else if(IsRend(c)&&jump.active){
                // Only the unlit release can fold into the live flight grip.
                // Never aim a falling hand at the ground guard on the way out.
                relaxed=jump.pose;
                relax=foldArm=Ramp(edge.tick,4.28f,6.22f);
            }
            else if(stab){
                float force=Accent(u.frame/u.clip.Count,-.03f,.34f,.96f);
                float strong=c.crest==Crest.Reaper?1.2f:c.dagger?.84f:1;
                clothBeat=strong*(.39f+.68f*force);
                clothLoad=strong*(.32f+.49f*force);
            }
            if(jump.active&&(c.DaggerDown||ClosingDown)){
                float f=ClosingDown?strikeImpact.downFrame:u.frame;
                // Draw the last rim in full, then meet the live airborne
                // wrist, even if the attack clip has already been replaced.
                relaxed=jump.pose;
                foldArm=Ramp(f,5.12f,6.65f);
                if(ClosingDown){
                    q.carry=foldArm;
                    q.armTop=relaxed.armTop;q.armLow=relaxed.armLow;
                    q.angle=M.Turn(q.angle,relaxed.angle,foldArm);
                    q.grip=V.Mix(q.grip,relaxed.grip,foldArm);
                }
            }
            // Cloth has a shorter lever at the grasp than at its loose
            // edge. Use angular lag, so a sustained dive settles naturally.
            if((!FirstThree(jump.crest)&&jump.crest!=Crest.Architect)||!leap){
                clothHeading=new Spring();lagAngle=0;
            }else{
                float follow=clothHeading.Follow(pitch,5.25f,dt,init);
                lagAngle=M.Clamp(follow-pitch,-61,58);
            }
        }
        // Only the distant part of a raised blade changes depth. The hilt,
        // cuff and fingers stay on their existing side of the player.
        internal bool BehindLocks {get{
            if(!started)return false;
            if(before.clip.DaggerDown||ClosingDown)
                return Math.Abs(tip.x-head.x)<71&&tip.y<head.y+24&&tip.y<guard.y-8;
            if(before.score.Cut(before.clip)||before.clip.Family==Crest.Seafarer||before.clip.Family==Crest.Architect)
                return tip.y<head.y+24&&tip.x<head.x+63&&tip.y<guard.y-9;
            if(IsRend(before.clip)||before.clip.BriarCut||before.clip.crest==Crest.Shaman&&MoonArc.Sweep(before.clip.route))
                return tip.y<head.y+27&&tip.x<head.x+64&&tip.y<guard.y-9;
            if(!Basic(before.clip)||before.clip.Classic||before.clip.crest==Crest.Reaper)return false;
            return tip.y<head.y+21&&tip.x<head.x+61&&tip.y<guard.y-12;
        }}
        internal float DrawBearing {get{return blade+pitch;}}
    }
}
