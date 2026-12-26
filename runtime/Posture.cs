using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        int turnAxis,nose,laceEnd,irisNear,lightNear,irisFar,lightFar;
        int dressFront,dressBack;
        float gazeTarget,shoulderSpan;
        V gathered,restElbow;
        float pinchAngle;
        Spring lace;

        float Gait(float frame,int column){
            return Sample(data.steps,frame,column,Bank.StrideWidth);
        }
        // Use the projected width at the sleeves to drive the battle model's
        // chest control. Its units are intentionally large: most vertices
        // receive only a few thousandths of the control's displacement.
        void LookAhead(int eye,int light,V shift){
            source[eye].x+=shift.x;source[eye].y+=shift.y;
            source[light].x+=shift.x;source[light].y+=shift.y;
        }
        void WaistControl(int id,V waist,V rest,float strength){
            V t=(waist+rest-Point(id))*(strength/Scale);
            source[id].x+=t.x;source[id].y+=t.y;
        }
        void Posture(Clip clip,bool moving,float speed,bool sky,float dt,bool init){
            Style q=current;
            float travel=moving?M.Smooth((speed-.08f)/1.6f):0;
            float pace=travel*(.6f*(1-walkGain)+.4f*runGain);
            // The near shoe is at its front contact at frame 22 in Move.
            float frame=M.Wrap(step+.44f)*(data.gaitFrames-1);
            V w=Point(waistId),e=Point(farFore)-w,h=Point(skirtHand)-w;
            // The two opposing mesh controls in Relax open the overskirt
            // around the knees. Match its endpoints on the breathing cycle.
            if(q.open>0){
                float wave=.5f-.5f*M.Cos(clock*.5f);
                WaistControl(dressFront,w,new V(83.6f-72.6f*wave,18.7f+8.3f*wave),q.open);
                WaistControl(dressBack,w,new V(34.9f+72.1f*wave,24f-8f*wave),q.open);
            }
            float angle=(Point(trimId)-Point(skirtHand)).Bearing;
            float drop=(Point(laceEnd)-Point(trimId)).Bearing;
            float spread=(Point(other)-Point(upper)).Mag;
            Mat axis=source[turnAxis];V rel=axis.Pos-source[headId].Pos;
            float baseTurn=Scale*(axis.a*rel.x+axis.b*rel.y);
            float yaw=328+.45f*(baseTurn-110)+(activity==Act.Rest?feeling.yaw:0);
            float span=17.2f+.45f*(spread-14.5f);
            if(travel>0){
                e=V.Mix(e,new V(Gait(frame,9),Gait(frame,10)),travel);
                h=V.Mix(h,new V(Gait(frame,11),Gait(frame,12)),travel);
                angle=M.Mix(angle,Gait(frame,13),travel);
                drop=M.Mix(drop,Gait(frame,14),travel);
                span=M.Mix(span,17.3f+.64f*(Gait(frame,15)-16),travel)-.95f*pace;
                yaw=M.Mix(yaw,Gait(frame,16)+157,travel)+238*pace;
            }
            // Hold the gaze over the blade. The yaw channels move the fringe,
            // ears and eye cuts as well as the face, independently of pitch.
            float rush=M.Smooth((q.wind-7)/25);
            if(!moving)yaw+=rush*302+(sky?93:0);
            // A shallow three-quarter twist keeps her looking down the lane.
            // The fabric, not a mirrored torso, completes the turning gesture.
            if(clip.kind==Act.Double){
                yaw=M.Clamp(yaw-215*q.twirl,255,718);
                span+=2.7f*q.twirl;
            }
            if(q.ring>0){
                // The shoulders foreshorten before the hips open. Use the
                // supplied face and chest controls, not a whole-mesh scale.
                yaw=M.Mix(yaw,M.Clamp(470+156*q.coil-148*q.twirl+68*q.fan,255,718),q.ring);
                span=M.Mix(span,15.8f-6*q.coil+4*q.fan,q.ring);
            }
            if(attacking){
                yaw=545+89*thrust+34*rush-59*turnChest;
                if(clip.route==3||clip.route==17||clip.route==20)yaw-=185*thrust;
                if(clip.crest==Crest.Reaper&&clip.route==3)yaw-=66*turnChest;
                span=15.6f-2.3f*thrust+2.2f*turnChest;
            }
            float poised=QuickPlant;
            if(poised>0){
                // Keep watching the opponent across an empty frame between
                // cuts. Shoulder foreshortening still follows the live stroke.
                if(attacking)yaw=M.Mix(548,yaw,.32f);
                else{
                    yaw=M.Mix(yaw,548,poised);
                    span=M.Mix(span,15.5f,poised);
                }
            }
            if(jump.active){
                // Look into the new direction before the skirt catches up.
                // Shoulder depth follows the turn with the original eye masks.
                yaw=M.Clamp(yaw+46*jump.turn+33*jump.top-32*airHip,258,718);
                span=M.Clamp(span-1.1f*Math.Abs(airHip),12.3f,18.4f);
            }
            if(q.seat>0){
                yaw=M.Mix(yaw,339+(q.glance<0?57:207)*q.glance,q.seat);
                span=M.Mix(span,18.4f,q.seat);
            }
            if(activity==Act.Chart)yaw=332+45*q.glance;
            if(activity==Act.Water){yaw=water.look;span=water.span;}
            if(InRecovery){
                yaw=M.Mix(yaw,activity==Act.Revive?420:348,down.release);
                span=M.Mix(span,16.4f,down.release);
            }
            if(activity==Act.Collect)yaw=343+180*q.bend+48*q.offer;
            if(activity==Act.Door){
                yaw=290+375*Math.Abs(depthTurn);span=18.2f-3.8f*Math.Abs(depthTurn);
            }else if(activity==Act.Talk||ScenePose&&HeadTurn>0){
                yaw=396-231*Pulse(HeadTurn)+113*HeadTurn;
                span=17.5f-1.8f*HeadTurn;
            }
            float ease=init?1:M.Response(dt,q.ring>0?62:attacking?37:24);
            gazeTarget=M.Mix(gazeTarget,yaw,ease);
            shoulderSpan=M.Mix(shoulderSpan,span,ease);
            data.gaze.Apply(source,(gazeTarget-baseTurn)/Scale);
            // Let the pupils lead the face toward the path. Keep the lights
            // attached and the lids / clipping polygons on their own tracks.
            float focus=.72f+.81f*M.Smooth((gazeTarget-300)/370);
            focus+=1.75f*q.glance;
            float brow=feeling.intent;
            if((IsRend(clip)||rendHold||PounceLead(clip)||PounceCut(clip))&&q.shut<.48f){
                float tension=PounceLead(clip)?.74f:attacking?.74f+.26f*thrust:.74f*(1-Ramp(.20f-hold,.044f,.184f));
                brow=Math.Max(brow,tension);
                focus+=.42f*tension;
            }
            if(brow>.005f&&order==0){
                RendBrow(nearBrow,8,brow);RendBrow(farBrow,-8,brow);
            }
            if(feeling.gold>.01f&&order==0){
                FocusEyes(lightNear,feeling.gold);FocusEyes(lightFar,feeling.gold);
            }
            V glance=new V(axis.a,axis.b)*(focus/Scale)+new V(0,q.eye*.92f/Scale);
            LookAhead(irisNear,lightNear,glance);
            LookAhead(irisFar,lightFar,glance*.48f);
            // +.008 toward the near shoulder, -.005 toward the far shoulder.
            data.chestTurn.Apply(source,M.Clamp((spread-shoulderSpan)/(.013f*Scale),-610,610));

            // Keep the elbow close to the side. The glove carries the sword in
            // the foreground. The other hand lifts the lace above that guard.
            float tuck=attacking?1:poised;
            float lift=1.75f*travel+6.55f*pace+(sky?2:0)+.17f*Math.Max(0,-q.free);
            h.x+=.65f*travel+5.9f*pace-9f*tuck;
            h.y-=lift+1.2f*tuck;
            e.x+=5.6f*pace-7.1f*tuck;
            e.y-=.37f*lift;
            angle-=6*pace;
            angle+=9*tuck;
            // As the near arm rises, the far hand folds under it in the same
            // direction as the source Attack. As the blade points downward,
            // gather the edge above it. The far arm never crosses the spine.
            if(attacking){
                float low=clip.route==1||clip.route==7||clip.route==8||clip.route==9?1f:0f;
                float gather=low*(.48f+.52f*thrust)*(1-.8f*counter);
                h=V.Mix(h,new V(16.7f,5.7f),gather);
                e=V.Mix(e,new V(3.8f,-4.3f),gather);
                h.y-=5.5f*turnChest;e.x+=3.2f*turnChest;
                if(clip.route==3||clip.route==17||clip.route==20){h=new V(23,5);e=new V(6,-7);}
                if(clip.DownCut){
                    // Preserve the supplied elbow and wrist relationship
                    // instead of aiming the far arm through the back.
                    e=Point(farFore)-w+new V(1,-2*thrust);
                    h=Point(skirtHand)-w+new V(1+2*thrust,-3-4*thrust);
                    angle=(Point(trimId)-Point(skirtHand)).Bearing-6*thrust;
                }
                if(clip.wheel!=null){
                    h=new V(18.5f,1.4f);e=new V(5.6f,-6.5f);angle=14;
                }
                if(clip.crest==Crest.Shaman&&!clip.DownCut){
                    // A small lift opens a space for the guard to pass.
                    h+=new V(2.2f,-3.1f)*thrust;e+=new V(1,-1.4f)*thrust;
                }
                angle=M.Mix(angle,18,gather);
            }else if(!moving){
                float raised=sky?(1-M.Smooth((q.angle-5)/21))*(1-q.carry):0;
                float downward=sky?1-raised:0;
                float landing=clip.kind==Act.Land||clip.kind==Act.Hard?M.Sat(q.lean/18):0;
                h.x+=2.1f*downward+4*landing;
                h.y-=6*downward+8*landing;
                e.x+=1.5f*downward+3*landing;
                e.y-=downward+2.5f*landing;
                h=V.Mix(h,new V(31.8f,4.5f),raised);
                e=V.Mix(e,new V(14.7f,-5.8f),raised);
                angle=M.Mix(angle,16,raised);
            }
            if(jump.active){
                // Move the wrist and its own elbow together. The seam
                // remains pinned to this palm even on an aerial reversal.
                float carry=attacking?.56f:1;
                V gatherAir=new V(2.1f*airHip-1.8f*jump.turn,-1.8f*jump.rise-2.5f*jump.top+1.3f*airHip);
                h+=gatherAir*carry;e+=gatherAir*(.58f*carry);
                angle+=3.8f*airHip*carry;
            }
            if(Painted!=null){
                // Keep the fingers AND the gathered hem at the belt, clear
                // of the openwork in the gold basket. Do not release the pin.
                h=new V(16.8f,4.1f);e=new V(4.1f,-5.2f);angle=17;
                if(!init)ease=M.Response(dt,60);
            }
            if(q.seat>0)SeatedLace(ref e,ref h,ref angle,ref drop);
            if(clip.kind==Act.Double){
                h+=new V(4.3f*q.twirl,-6.5f*q.twirl);
                e+=new V(2.9f*q.twirl,-2.3f*q.twirl);
                angle-=8*q.twirl;
            }
            if(q.song>0)SupportLyre(ref e,ref h);
            if(q.glide>0||q.brace>0)BalanceArm(ref e,ref h,ref angle);
            if(q.ring>0&&q.glide>0){
                float send=M.Sat(q.ring*q.glide);
                e=V.Mix(e,new V(21,-17-6*q.fan),send);
                h=V.Mix(h,new V(40,-22-10*q.fan),send);
                angle=M.Turn(angle,-11-12*q.fan,send);
            }
            if(q.gather>0)GatherSilk(ref e,ref h,ref angle);
            if(InRecovery){
                e=V.Mix(e,down.elbow,down.release);
                h=V.Mix(h,down.palm,down.release);
                angle=M.Turn(angle,down.angle,down.release);
                if(!init)ease=M.Response(dt,48);
            }else if(activity==Act.Water){
                e=water.elbow;h=water.palm;angle=water.handAngle;
                if(!init)ease=M.Response(dt,32);
            }else if(HandsBusy){
                // Keep both wrists at reading height even while the feet
                // switch contact. Move the reel slightly on each pull.
                bool page=activity==Act.Chart;
                float stroke=q.gesture;
                V corner=page?new V(31,-9+stroke*1.3f):new V(25.5f+2*stroke,-12-2.1f*stroke);
                e=V.Mix(e,new V(page?20:16,-10+stroke),.98f);
                h=V.Mix(h,corner,.98f);
                angle=page?19-3*stroke:16-6*stroke;
                if(!init)ease=M.Response(dt,54);
            }else if(activity==Act.Collect){
                // Lift the held side clear while the gloved hand reaches
                // past the bent knee. It must stay attached to the seam.
                e=V.Mix(e,new V(28,-4),q.bend);
                h=V.Mix(h,new V(42,-15),q.bend);
                angle=M.Turn(angle,-19,q.bend);
            }else if(activity==Act.ThrowHigh){
                e=V.Mix(e,new V(30,-32),throwPhase);
                h=V.Mix(h,new V(37,-49),throwPhase);
                angle=M.Turn(angle,-83,throwPhase);
                if(!init)ease=M.Response(dt,135);
            }
            if(skill.release>0){
                e=V.Mix(e,skill.elbow,skill.release);
                h=V.Mix(h,skill.palm,skill.release);
                angle=M.Turn(angle,skill.angle,skill.release);
                if(!init)ease=M.Response(dt,skill.snap?110:56);
                if(activity==Act.Hang&&(init||before.clip.kind!=Act.Hang))ease=1;
            }
            if(poised>0){
                // Keep the pinch and elbow together under the guard. Leave
                // the free lace on its existing spring, including on release.
                e=V.Mix(e,new V(5.4f,-4),.54f*poised);
                h=V.Mix(h,new V(18.5f,4.8f),.54f*poised);
                angle=M.Turn(angle,17,.48f*poised);
            }
            if(q.pounce>0&&(PounceLead(clip)||PounceCut(clip))){
                // The free shoulder is travelling over the belt. Keep the
                // grasp under it, tucked away from the jaw and near guard.
                e=V.Mix(e,new V(11.5f,1.6f),q.pounce);
                h=V.Mix(h,new V(6,18.8f),q.pounce);
                angle=M.Turn(angle,26,q.pounce);
                drop+=16*q.pounce;
            }
            restElbow=V.Mix(restElbow,e,ease);
            gathered=V.Mix(gathered,h,ease);
            pinchAngle=M.Turn(pinchAngle,angle,ease);
            // The grip follows the wrist exactly. Only the lace below the grip
            // trails behind the stride and continues to settle after braking.
            lace.Follow(drop+4*tuck,6.8f,dt,init);
        }

        // Hide only the curled fingers behind the glove. Use the solved
        // glove centre, so breath, bob and the casting tremor move together.
        void FoldBehindGlove(V top,V c,float upperLength,float lowerLength,
                             ref V joint,ref V held,ref float roll){
            float t=skill.foldPalms;
            if(t<=0)return;
            Layer glove=data.layers[68],bare=data.layers[18];
            V goal=apply[(int)Part.Grip].XY((Corner(glove,0)+Corner(glove,2))*.5f);
            V palm=(Corner(bare,0)+Corner(bare,2))*.5f-c;
            const float aim=-143;
            V wristGoal=goal-V.Ray(aim,palm.Mag)+new V(.65f,.45f);
            // The far forearm comes toward the viewer, so it projects
            // shorter than a straight side reach. Keep the elbow outside.
            V bend=wristGoal+V.Ray(61,lowerLength*.73f);
            V elbowGoal=ProjectArm(top,bend,upperLength);
            V reach=wristGoal-elbowGoal;
            float length=Math.Max(.01f,reach.Mag);
            wristGoal=elbowGoal+reach*(M.Clamp(length,lowerLength*.53f,lowerLength*1.045f)/length);
            joint=V.Mix(joint,elbowGoal,t);
            held=V.Mix(held,wristGoal,t);
            roll=M.Turn(roll,M.Delta(palm.Bearing,aim),t);
        }

        void LiftLace(Mat body,V center,Input u,float dt,bool init){
            V a=Point(other),b=Point(farFore),c=Point(skirtHand),pin=Point(trimId);
            V top=body.XY(a),joint=center+restElbow,held=center+gathered;
            joint=ProjectArm(top,joint,(b-a).Mag);
            held=ProjectArm(joint,held,(c-b).Mag);
            float roll=M.Delta((pin-c).Bearing,pinchAngle);
            if(FoldedHands)FoldBehindGlove(top,c,(b-a).Mag,(c-b).Mag,ref joint,ref held,ref roll);
            if(HasLyre){
                // Offset the solved wrist along the actual upright. The same
                // shift in the prop's socket cancels out at every note.
                V down=GripDrop;
                held+=down;
                joint=ProjectArm(top,joint+down*.55f,(b-a).Mag);
                Mat basis=source[skirtHand];
                roll=M.Delta(new V(basis.a,basis.b).Bearing,GripAngle);
            }
            Mat palm=Mat.Map(c,held,roll,1);
            if(HasLyre){
                // Roll the entire hand around the existing contact. The wrist
                // moves with the cuff and remains the forearm's endpoint.
                V socket=source[skirtHand].Then(Neutral).Then(palm).XY(data.gripLocal);
                palm=palm.Then(Mat.Rotate(socket,FingerCurl));
                held=palm.XY(c);
            }
            float sway=M.Delta((Point(laceEnd)-pin).Bearing,lace.x);
            apply[(int)Part.Free]=Mat.Link(a,b,top,joint);
            apply[(int)Part.FarElbow]=Mat.Link(b,c,joint,held);
            apply[(int)Part.FarHand]=palm;
            V edge=palm.XY(pin);
            float release=Released;
            if(release>0){
                // Addb is a child of the thumb in the supplied Spine rig.
                // Move the entire seam off the hand before it rises, folding
                // it back over the blue underskirt instead of erasing it.
                V parked=new V(23+current.seat*3,23-3*current.seat);
                if(FreeLace>0)parked=V.Mix(LooseSeam(),parked,SongRelease);
                if(water.release>0)parked=FloatingSeam();
                if(InRecovery)parked=new V(24,14-6*down.kneel);
                edge=V.Mix(edge,center+parked,release);
                float fall=50+4*current.seat+hem*.16f;
                fall=M.Mix(fall,80+3*current.brace-32*skirtAir-5*rimAir,FreeLace);
                if(water.release>0)fall=77-14*water.belt+10*water.side-2*water.swell;
                sway=M.Turn(sway,M.Delta((Point(laceEnd)-pin).Bearing,fall),release);
            }
            Mat root=palm;root.x+=edge.x-palm.XY(pin).x;root.y+=edge.y-palm.XY(pin).y;
            if(water.release>0||InRecovery||skill.release>0)root=Mat.Map(pin,edge,M.Turn(roll,sway,release),1);
            apply[(int)Part.LaceRoot]=root;
            apply[(int)Part.Trim]=Mat.Map(pin,edge,sway,1-SongRelease*(.11f+.10f*current.seat)-.09f*FreeLace);
            // The short return above the lifted lace spans the belt and the
            // fingertips. It must not inherit the free end's pendulum angle.
            apply[(int)Part.Gather]=Mat.Link(Point(waistId),pin,center,edge);
            DrapeLace(u,center,edge,dt,init);
        }
        static V ProjectArm(V from,V to,float rest){
            V axis=to-from;float size=axis.Mag;
            if(size<.001f)return from+new V(0,rest);
            return from+axis*(M.Clamp(size,rest*.75f,rest*1.045f)/size);
        }
    }
}
