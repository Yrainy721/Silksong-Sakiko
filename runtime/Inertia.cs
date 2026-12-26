using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Exact solution of a damped oscillation around a piecewise-constant
        // target. Frequencies and damping ratios differ by material and length.
        // No integration on paused frames, even when the character is held in air.
        struct Swing {
            public float x,v;
            public void Reflect(float trim,float limit){
                x=M.Clamp(-x-trim,-limit,limit);v=-v;
            }
            public float Follow(float goal,float hz,float ratio,float dt,bool init){
                if(init){x=goal;v=0;return x;}
                if(dt<=0)return x;
                float w=hz*6.2831853f,c=ratio*w,k=(float)Math.Sqrt(w*w-c*c);
                float e=(float)Math.Exp(-c*dt),cos=(float)Math.Cos(k*dt),sin=(float)Math.Sin(k*dt)/k;
                float d=x-goal;
                x=goal+e*(d*cos+(v+c*d)*sin);
                v=e*(v*cos-(c*v+w*w*d)*sin);
                return x;
            }
        }
        Swing tress,ends,locks,fringe,lining,border,floatHair,floatSkirt,cord;
        Swing bell,ruffle,veil,airTurn,ripple;
        float skirtAir,rimAir,hairAir,bankDrift,edgeRipple;
        void AirMaterials(Input u,float dt,bool init,bool turn,float localSpeed){
            // Pressure acts on the lining first. The scalloped border and
            // long hair respond to the accumulated load at different rates.
            // The vertical pressure survives a flip. Only lateral drag flips.
            if(turn)airTurn.Reflect(0,1.2f);
            float g=current.glide,fall=M.Sat(-airY/12);
            float speed=M.Clamp(localSpeed/12,-1,1);
            float load=g*(.82f+.18f*fall+.08f*Math.Abs(speed));
            skirtAir=M.Clamp(bell.Follow(load,4.8f,.79f,dt,init),0,1.14f);
            rimAir=M.Clamp(ruffle.Follow(.86f*skirtAir+.14f*load,3.55f,.62f,dt,init),0,1.18f);
            hairAir=M.Clamp(veil.Follow(g*(.67f+.33f*fall),3.15f,.69f,dt,init),0,1.12f);
            bankDrift=airTurn.Follow(g*(.76f*speed+.49f*current.bank),3.35f,.66f,dt,init);
            float pulse=.72f*M.Wave(clock*1.5f)+.28f*M.Wave(clock*2.25f-.12f);
            edgeRipple=ripple.Follow(rimAir*pulse,3.65f,.74f,dt,init);
        }
        // Additional drag for a free jump or a sword stroke. The lining
        // catches the change in velocity before the scallops and long hair.
        // These are signed local angles and a vertical load, not offsets to
        // the player, to the pinned waist or to either hand.
        struct JumpDrape {
            public Swing hair,border,pressure,outer;
            public float landing,fall,weight;
            public bool flying;
        }
        JumpDrape drape;
        void JumpMaterials(Input u,float dt,bool init,bool turn){
            if(init)drape=new JumpDrape();
            if(!jump.active&&!drape.flying&&drape.weight==0)return;
            if(turn){
                drape.hair.Reflect(0,1.2f);
                drape.border.Reflect(0,1.2f);
            }
            if(jump.active){
                drape.fall=jump.fall;
                drape.landing=0;
                drape.weight=1;
            }else{
                // The feet arrest the descent first. One damped drop in
                // the free ends survives a landing straight into a run.
                if(drape.flying&&grounded&&!Special&&!InRecovery&&activity!=Act.Water)
                    drape.landing=drape.fall;
                drape.landing*=1-M.Response(dt,19);
                drape.weight=Math.Max(0,drape.weight-dt*(grounded?3.7f:6.7f));
                if(drape.weight==0){drape=new JumpDrape();return;}
            }
            drape.flying=jump.active;
            float wind=0,rise=-.86f*drape.landing;
            if(jump.active){
                float turnIn=M.Clamp(jump.twist-airHip,-1.25f,1.25f);
                float sideways=M.Clamp(u.vx*u.face/15,-1,1);
                wind=.52f*turnIn+.44f*jump.twist+.21f*sideways;
                rise=.79f*jump.fall-.32f*jump.rise-.21f*jump.launch+
                     .12f*jump.speed+.18f*Math.Abs(turnIn);
            }
            float pressure=drape.pressure.Follow(rise,5.5f,.82f,dt,init);
            drape.outer.Follow(.67f*pressure+.33f*rise,3.96f,.74f,dt,init);
            drape.border.Follow(wind,4.87f,.73f,dt,init);
            drape.hair.Follow(.24f*drape.border.x+.76f*wind,3.59f,.78f,dt,init);
        }
        float BorderSwing {get{return drape.border.x*drape.weight;}}
        float EndSwing {get{return drape.hair.x*drape.weight;}}
        float OuterLift {get{return drape.outer.x*drape.weight;}}
        Mat[] followMap;
        int[] hanging;
        int rootA,rootB;
        float arcCorrection,arcTime;
        V lastTips;
        void IndexLocks(){
            rootA=I("F_Hair");rootB=I("F_Hair5");
            var groups=new System.Collections.Generic.List<int>();
            for(int i=0;i<nodes.Length;i++)
                if(nodes[i].part==Part.Hair||nodes[i].part==Part.Curl)groups.Add(i);
            hanging=groups.ToArray();
        }
        V TipAnchor(Vertex pin){
            V sample=new V();
            var weights=data.layers[12].binds;
            for(int j=pin.start;j<pin.start+pin.count;j++){
                Bind b=weights[j];
                sample+=pose[b.bone].XY(b.x,b.y)*b.w;
            }
            return sample;
        }
        V HairCentre(){
            var mat=data.layers[12].points;
            return (TipAnchor(mat[12])+TipAnchor(mat[29]))*.5f;
        }
        void MatchLocks(Input u,V waist,float dt,bool init){
            // Head pitch, sideways motion and the model's asymmetrical parting
            // change the world position of the ends even after momentum has
            // been reflected. Aim both chains at their previous world bearing
            // around the two pinned roots, easing out as the new step takes over.
            if(init||Pitched){
                arcTime=1;arcCorrection=0;
            }else if(before.face*u.face<0){
                V pivot=(pose[rootA].Pos+pose[rootB].Pos)*.5f;
                V wanted=waist+new V(-lastTips.x,lastTips.y);
                float error=M.Delta((HairCentre()-pivot).Bearing,(wanted-pivot).Bearing);
                float motion=M.Smooth(Math.Max(Math.Max(Math.Abs(before.vx),Math.Abs(u.vx)),Math.Abs(flow)*.36f)/5.5f);
                arcCorrection=M.Clamp(error,-21,21)*motion;arcTime=0;
            }else arcTime+=dt;
            if(arcTime<.13f){
                float degrees=arcCorrection*(1-M.Smooth(arcTime/.13f));
                for(int j=0;j<hanging.Length;j++){
                    int id=hanging[j],baseId=id;
                    Part group=nodes[id].part;
                    while(nodes[data.parent[baseId]].part==group)baseId=data.parent[baseId];
                    if(group==Part.Curl){
                        // Leave the tie, which is also skinned to the crown,
                        // at the authored angle. Start below the tie.
                        if(id==baseId)continue;
                        baseId=id;
                        while(nodes[data.parent[data.parent[baseId]]].part==group)baseId=data.parent[baseId];
                    }
                    pose[id]=pose[id].Then(Mat.Rotate(pose[baseId].Pos,degrees*(group==Part.Hair?1:.85f)));
                }
            }
            lastTips=HairCentre()-waist;
        }
        float oldSpeed,oldHeight,rootFlow,curlFlow,liningFlow,clothRise,tailFlow;
        // A slower response to a change of speed or pitch. Subtract the
        // carried load so this never adds another steady running lean.
        Swing tipDrag,skirtDrag,fallLoad,airHem,airEnds;
        float lastPitch,extraEnds,extraHem,extraLace,tipFloat,hemFloat;
        void FreeEdges(float dt,bool init,bool turn,float accel){
            if(turn){
                tipDrag.Reflect(0,1);
                skirtDrag.Reflect(0,1);
            }
            bool free=Moving(activity)||activity==Act.Rest||activity==Act.Turn||
                activity==Act.Brake||activity==Act.Land||activity==Act.Air||activity==Act.Double;
            float angle=current.look+current.lean;
            if(init||turn||!free)lastPitch=angle;
            float head=M.Clamp(M.Delta(lastPitch,angle)/13,-1,1);
            lastPitch=M.Turn(lastPitch,angle,M.Response(dt,12));
            float change=free?M.Clamp(accel/14,-1,1):0;
            float borderLag=skirtDrag.Follow(change,4.4f,.77f,dt,init);
            float hairLag=tipDrag.Follow(.72f*change+.28f*borderLag-.64f*head,3.1f,.73f,dt,init);
            // The skirt catches the updraft first, the tips float for
            // another beat at the apex and settle last on landing.
            float load=free&&!grounded&&jump.free?
                M.Smooth((8-airY)/16)*(.46f+.54f*M.Sat(-airY/13)):0;
            float pressure=fallLoad.Follow(load,5.1f,.91f,dt,init);
            hemFloat=airHem.Follow(pressure,4.6f,.79f,dt,init);
            tipFloat=airEnds.Follow(pressure,3.3f,.78f,dt,init);
            float breath=free&&activity==Act.Rest?1-M.Sat(Math.Abs(oldSpeed)/3):0;
            extraEnds=M.Clamp(4.1f*hairLag,-4.7f,4.7f)+breath*.69f*M.Wave(clock*.39f-.17f);
            extraHem=2.55f*borderLag+.48f*breath*M.Wave(clock*.39f-.07f);
            extraLace=.58f*extraHem-1.45f*hemFloat;
        }
        void Secondary(Input u,float dt,bool init,bool turn,bool sky,float rise,float speed,bool stride){
            // Momentum stays in world space when the native sprite flips. The
            // trim compensates for the pitched head and the asymmetry of the
            // two back locks. Vertical lift is independent of facing.
            if(turn){
                float pitch=M.Clamp(current.lean+current.look,-15,15);
                float offset=1.08f*pitch+(sky?14:9)*M.Sat(Math.Abs(ends.x)/15);
                tress.Reflect(offset,46);ends.Reflect(offset,51);
                locks.Reflect(offset*.74f,46);fringe.Reflect(.32f*pitch,15);
                lining.Reflect(0,26);border.Reflect(0,27);cord.Reflect(0,15);
            }
            float sx=M.Clamp(u.vx,-20,20);
            if(init){oldSpeed=sx;oldHeight=current.shift.y;pastLean=current.lean;}
            float accel=M.Clamp((sx-oldSpeed)*u.face,-18,18);
            float dy=M.Clamp(current.shift.y-oldHeight,-13,13);
            oldSpeed=M.Mix(oldSpeed,sx,M.Response(dt,13));
            oldHeight=M.Mix(oldHeight,current.shift.y,M.Response(dt,16));
            float torque=dt>0?M.Clamp((current.lean-pastLean)/dt*.025f,-8,8):0;
            pastLean=current.lean;
            float wind=current.wind;
            if((stride||sky)&&speed<0)wind*=1-2*M.Smooth(-speed/5.5f);
            float drive=M.Clamp(wind+.85f*accel+.54f*torque-10*current.twirl,-37,42);
            float vertical=sky?-rise:0;
            float lift=current.lift*.59f+vertical*10+dy*1.05f;
            // Damp the sharp pitch input of a direction change while the
            // skirt is carrying weight. The tips can continue past the turn.
            drive=M.Mix(drive,drive*.66f+6.4f*bankDrift,M.Sat(skirtAir));
            if(activity==Act.Water){
                // Keep a little shoulder acceleration, but do not treat water
                // resistance and the air wake as two full-strength impulses.
                drive*=.46f;lift*=.57f;
            }
            JumpMaterials(u,dt,init,turn);
            FreeEdges(dt,init,turn,accel);
            GestureMaterials(u,dt,init,turn);
            float pressure=drape.pressure.x*drape.weight;
            phaseLift=floatHair.Follow(lift+2.1f*pressure,4.05f,.68f,dt,init);
            clothRise=floatSkirt.Follow(lift*.78f+dy*.52f+3.2f*pressure,5.05f,.68f,dt,init);
            rootFlow=tress.Follow(drive*.84f,4.9f,.74f,dt,init);
            flow=ends.Follow(.80f*rootFlow+.20f*drive,4.5f,.64f,dt,init);
            curlFlow=locks.Follow(drive*.87f,4.18f,.70f,dt,init);
            ear=fringe.Follow(drive*.51f,6.6f,.78f,dt,init);
            liningFlow=lining.Follow(.55f*drive+.19f*current.skew,5.7f,.72f,dt,init);
            hem=border.Follow(.84f*liningFlow+.16f*drive,5.15f,.65f,dt,init);
            tailFlow=cord.Follow(.51f*drive+.48f*clothRise,3.9f,.73f,dt,init);
        }
        // Reconstruct the pivot from the *solved* parent, in skeleton order.
        // Each segment bends about its own joint so its root cannot drift,
        // even when the parent changes pitch or its attachment is mirrored.
        Mat HingeAt(int i,Mat basis,float angle){
            V point=Point(i),target=followMap[data.parent[i]].XY(point);
            return basis.Then(Mat.Map(basis.XY(point),target,angle,1));
        }
        Mat LockHair(int i,Node node,Mat face){
            float l=node.level,side=node.side;
            float wave=M.Wave(clock*.75f-.24f*l+.08f*side);
            float tilt;
            switch(node.part){
                case Part.Hair:
                    float lag=M.Mix(rootFlow,flow,l);
                    tilt=lag*(.61f+.84f*l)-side*phaseLift*(.47f+1.18f*l)+1.8f*l*wave;
                    float wake=M.Wave(clock*1.25f-.34f*l+.12f*side);
                    tilt+=l*(hairAir*(4.4f*wake-10.5f*side)+6.3f*bankDrift);
                    if(water.ends!=0||water.wake!=0)tilt+=WaterLock(l,side,false);
                    tilt+=l*l*(8.5f*EndSwing-3.1f*side*OuterLift);
                    // Angular lag builds towards the last two joints.
                    tilt+=l*l*(9.1f*HairWake-3.3f*side*PanelLoad-7.8f*WheelLoad);
                    tilt+=l*M.Mix(4.6f*recoilCloth.root,14.8f*recoilCloth.tips,l)-l*l*side*5*recoilCloth.lift;
                    tilt=M.Clamp(tilt,-59,57);
                    break;
                case Part.Curl:
                    tilt=(.59f+.62f*l)*M.Mix(curlFlow,flow,.53f*l)
                         -side*phaseLift*(.32f+.82f*l)+l*2.7f*wave;
                    tilt+=l*(hairAir*(4*M.Wave(clock*1.5f-.42f*l+.18f*side)-7.4f*side)+3.6f*bankDrift);
                    if(water.ends!=0||water.wake!=0)tilt+=WaterLock(l,side,true);
                    tilt+=l*l*(5.4f*EndSwing-2.2f*side*OuterLift);
                    tilt+=l*l*(5.6f*HairWake-1.9f*side*PanelLoad-4.6f*WheelLoad);
                    tilt+=l*M.Mix(3.1f*recoilCloth.root,9.5f*recoilCloth.tips,l)-l*l*side*3*recoilCloth.lift;
                    tilt=M.Clamp(tilt,-53,54);
                    // The uppermost knot also weights the crown of the head.
                    if(nodes[data.parent[i]].part!=Part.Curl)tilt=0;
                    break;
                case Part.Fringe:
                    // Keep the brow and eye cutouts anchored. Only the
                    // descending front strands are free to swing.
                    float drop=M.Smooth((l-.06f)/.83f);
                    tilt=drop*M.Clamp(ear*.77f-side*phaseLift*.43f+1.25f*wave+2.8f*recoilCloth.root,-10,13);
                    break;
                default:
                    tilt=M.Clamp(l*(ear*.46f+.6f*wave),-7,7);
                    break;
            }
            if(node.part==Part.Hair||node.part==Part.Curl&&nodes[data.parent[i]].part==Part.Curl){
                float swing=node.part==Part.Hair?.52f:.37f;
                // Only the free tips trail a ground cut. Holding a pose
                // lets the difference decay to zero without another impulse.
                float trail=(extraEnds-3.2f*tipFloat*side)*(node.part==Part.Hair?1:.56f);
                bool longLock=node.part==Part.Hair;
                float drag=(longLock?drift.hair:drift.curl)-side*drift.hairLift*(longLock?1:.62f);
                tilt*=1-.21f*l*l*drift.dampHair;
                tilt=M.Clamp(tilt+((lagAngle+stroke.HairLag)*swing+trail+drag)*l*l,-61,60);
            }
            return HingeAt(i,face,tilt);
        }
        Mat SkirtBone(int i,Node node,Mat pelvis,V waist){
            float l=node.level,s=node.side;
            if(node.part==Part.Tail){
                // The narrow train is rooted under the belt. Its terminal
                // ornament lags the heavy hem but cannot dip through the floor.
                float theta=M.Mix(liningFlow*.62f,tailFlow,l);
                float bend=theta*(.53f+.86f*l)+2.1f*l*M.Wave(clock*.5f-.36f*l);
                bend+=l*(8*rimAir+4.1f*edgeRipple+3*bankDrift);
                bend+=l*(10*water.lace+5*water.wake+2*water.swell);
                bend+=l*l*(4.3f*OuterLift+3.2f*BorderSwing);
                bend+=l*l*(4.6f*PanelLoad+3.8f*Flutter+5*WheelLoad);
                bend+=l*l*(8.9f*recoilCloth.train+3.6f*recoilCloth.hem);
                bend+=l*l*(1.7f*hemFloat+.74f*extraHem);
                bend+=l*l*(.56f*drift.rim+.73f*drift.skirtLift);
                return HingeAt(i,pelvis,M.Clamp(bend,-8f,34f+8*rimAir));
            }
            if(node.part==Part.Cloth){
                // The fitted panel and the two tapes share a short swing.
                // The looser outer layers below will trail it independently.
                float slide=M.Clamp(liningFlow*.17f+current.skew*.31f,-5,5);
                slide+=2.2f*water.side;
                return pelvis.Then(Mat.Rotate(waist,5.8f*current.open+l*slide));
            }
            float response=M.Mix(liningFlow,hem,l);
            // Lift both side panels from the belt. The middle panel stays
            // lower, and the two sides receive a staggered ripple rather
            // than scaling every vertex about the character origin.
            float depth=l*l;
            float pressure=M.Mix(skirtAir,rimAir,l);
            float wave=pressure*M.Wave(clock*1.5f-.38f*l+.15f*s);
            float puff=pressure*(.45f+.55f*Math.Abs(s));
            float billow=depth*(1.9f*wave+1.2f*edgeRipple);
            float a=7.7f*current.open+l*(response*.84f+current.skew*.36f-s*current.flare*.47f);
            a+=l*(-8.7f*s*pressure+2.3f*bankDrift)-s*billow;
            a+=l*(7.5f*water.side-s*water.belt*(6.6f-3.1f*M.Sat(Math.Abs(water.wake))));
            // Let the wider side go first. At the belt l is zero.
            float air=OuterLift,swing=BorderSwing;
            a+=depth*(5.1f*swing-3.2f*s*air);
            a+=depth*(extraHem-1.95f*s*hemFloat);
            a+=depth*(5.9f*Flutter-3.6f*s*PanelLoad-4.6f*WheelLoad+.26f*lagAngle);
            a+=l*M.Mix(2.2f*recoilCloth.lining,7.1f*recoilCloth.hem,l)-depth*s*4.1f*recoilCloth.lift;
            a=a*(1-.17f*depth*drift.dampSkirt)+depth*(drift.rim-s*drift.skirtLift);
            Mat result=pelvis.Then(Mat.Rotate(waist,a));
            result.y-=depth*drift.edgeLift*(.3f+.7f*Math.Abs(s));
            result.y-=depth*(.73f*clothRise+Math.Abs(s)*current.flare*.33f);
            result.x+=depth*(s*current.flare*.48f-response*.41f);
            result.x+=depth*(s*10.8f*pressure-4.3f*bankDrift)+s*billow*.5f;
            result.y-=depth*(5.1f*puff+2.1f*s*bankDrift)+billow;
            result.x+=depth*(3.2f*s*air-2.6f*swing);
            result.y-=depth*(2.1f*air+1.35f*s*swing);
            result.x+=depth*(s*(3.8f*PanelLoad+4.1f*WheelLoad)-3.3f*Flutter);
            result.y-=depth*(2.7f*PanelLoad+1.1f*s*Flutter);
            result.x-=depth*3.7f*recoilCloth.hem;
            result.y-=depth*(4.8f*recoilCloth.lift+1.8f*s*recoilCloth.hem);
            if(water.lace!=0||water.wake!=0)FloatPanel(ref result,depth,s);
            return result;
        }
    }
}
