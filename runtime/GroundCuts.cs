namespace Sakiko.Live {
    internal sealed partial class Motion {
        // A planted stance belongs to the whole string, including a brief
        // Idle between strokes. Do not couple it to the weapon's FX clock.
        Crest plantedCrest;
        float plantedWeight;
        float QuickPlant {get{return plantedCrest==Crest.Reaper?0:plantedWeight;}}
        float SpellPlant {get{return plantedCrest==Crest.Shaman||plantedCrest==Crest.Witch||plantedCrest==Crest.Architect||plantedCrest==Crest.Seafarer?plantedWeight:0;}}

        // Angles above the belt are independent of the pelvis and of the
        // shoulder frame used to solve the rapier. Positive Y points down.
        struct UpperStroke {
            public float chest,shoulder,follow;
            public float Chin {get{return .29f*follow;}}
            public float HairLag {get{return M.Clamp(chest-follow,-4,4);}}
        }
        UpperStroke stroke;
        void FollowGroundCut(Input u,float dt,bool init){
            if(plantedWeight<=0||Painted!=null){
                stroke=new UpperStroke();
                return;
            }
            bool wide=plantedCrest==Crest.Reaper,quick=plantedCrest==Crest.Wanderer;
            float press=0,drop=0;
            if(attacking){
                bool first=u.clip.route==1;
                float t=quick?u.BladeFrame:edge.tick;
                if(u.clip.PointCut){
                    bool sea=u.clip.crest==Crest.Seafarer;
                    float strike=sea?3.38f:first?1.43f:2.48f;
                    float reach=Accent(t,strike-(sea?1.68f:1.1f),strike,sea?5.47f:strike+3);
                    float recoil=Accent(t,strike+.42f,sea?5.04f:strike+2.37f,sea?6:7.12f);
                    press=(sea?5.2f:4.6f)*reach-1.45f*recoil;
                    drop=(first?1:-1)*(2.6f*reach-1.8f*recoil);
                }else if(u.clip.SpellPair){
                    // The moving wave and both lashes have different clocks.
                    // Load the sword shoulder once, carry the chest through
                    // the rim, then let it unwind across a short combo gap.
                    bool cast=u.clip.MoonCut;
                    float side=cast==first?1:-1;
                    float reach=cast?Accent(t,1.44f,3.78f,6.28f):Accent(t,2.37f,4.39f,6.40f);
                    float tail=cast?Accent(t,3.88f,5.24f,7.7f):Accent(t,4.45f,5.46f,7.17f);
                    press=(cast?3.8f:4.6f)*reach+side*(cast?2.3f:3.1f)*tail;
                    drop=side*(cast?2.7f:3.2f)*(tail-.55f*reach);
                }else if(wide){
                    // The hips already drive this cut. Let the shoulder
                    // finish just past the broad outer edge, then unwind.
                    float pass=Accent(t,2.35f,first?4.66f:4.94f,7.52f);
                    press=(first?3.8f:-2.9f)*pass;
                    drop=(first?2.7f:-2.5f)*pass;
                }else{
                    // Start both strokes by sending the shoulder forward.
                    // Sweep down on SlashAlt and open back up on Slash.
                    float rim=quick?(first?.76f:.83f):(first?.78f:.76f);
                    float across=quick?(first?2.22f:2.81f):(first?2.26f:2.39f);
                    float end=quick?(first?3.96f:4.94f):4.95f;
                    float reach=Ramp(t,-.33f,rim)*(1-Ramp(t,rim,across+.32f));
                    float sweep=Accent(t,rim*.48f,across-.22f,end-.18f);
                    float push=quick?5.4f:7.4f;
                    press=push*reach+(first?.75f:-.74f)*push*sweep;
                    drop=(first?1:-1)*(quick?3.3f:4.1f)*(sweep-.38f*reach);
                }
            }
            // Never restart these filters between the two attacks. In a
            // short idle the chest relaxes before the support feet narrow.
            float catchUp=init?1:M.Response(dt,SpellPlant>0?34:wide?31:quick?48:43);
            stroke.chest=M.Mix(stroke.chest,press,catchUp);
            stroke.shoulder=M.Mix(stroke.shoulder,drop,catchUp);
            stroke.follow=M.Mix(stroke.follow,stroke.chest,init?1:M.Response(dt,24));
        }

        // Preserve the solved elbow, cuff, grip and tip. Move only the
        // shoulder end of the upper sleeve, limiting its projected stretch
        // when the forearm crosses the camera axis.
        void FollowCutShoulder(Mat baseBody,Mat chest){
            V root=Point(upper);
            V offset=chest.XY(root)-baseBody.XY(root)+new V(0,stroke.shoulder);
            V span=elbow-shoulder;
            float length=span.Mag;
            if(length<.01f)return;
            V axis=span*(1/length);
            float along=axis.x*offset.x+axis.y*offset.y;
            offset+=axis*(M.Clamp(along,-.14f*length,.17f*length)-along);
            shoulder+=Limited(new V(),offset,.28f*length);
            apply[(int)Part.Upper]=Mat.Link(root,Point(fore),shoulder,elbow);
        }

        void PlantCuts(ref Style q,Input u,bool turn){
            Clip c=u.clip;
            bool cut=grounded&&!c.Earlier&&(Basic(c)||c.ChainCut);
            if(cut){
                // FlipFeet has already reflected the local X coordinates.
                // Swap the supporting roles on a direct reverse cut so the
                // two boots do not pass through one another.
                if(turn&&plantedCrest==c.Family&&plantedWeight>0){
                    V foot=current.left;current.left=current.right;current.right=foot;
                    float roll=current.lt;current.lt=current.rt;current.rt=roll;
                }
                plantedCrest=c.Family;
                plantedWeight=1;
            }else if(grounded&&!turn&&plantedCrest!=Crest.None&&directReturn&&hold>0&&
                     c.kind==Act.Rest&&(c.name=="Idle"||c.name=="Idle Windy")&&
                     (u.equipped==Crest.None||u.equipped==plantedCrest)){
                // The hand may already be coming home. Leave both heels
                // down until the existing link interval has actually passed.
                plantedWeight=1-Ramp(.20f-hold,PairInterval,.20f);
            }else{
                plantedCrest=Crest.None;
                plantedWeight=0;
                return;
            }
            if(SpellPlant>0){
                SpellStance(ref q,cut,plantedCrest==Crest.Shaman,plantedWeight);
                return;
            }
            bool wide=plantedCrest==Crest.Reaper,quick=plantedCrest==Crest.Wanderer;
            float weight=plantedWeight;
            // Keep the same sole centres through both halves, even when
            // the second clip is cancelled or the same stroke repeats.
            q.left=new V(NearSole-(wide?15.5f:quick?3.5f:6)*weight,0);
            q.right=new V(FarSole+(wide?26:quick?10:14)*weight,0);
            q.lt=q.rt=0;
            q.open=1-(wide?1:quick?.67f:.79f)*weight;
            if(wide)return; // Keep the Reaper's full shoulder and hip sweep.

            // Compress the travel about one guard, not about a different
            // origin for each cut. Keep the neck stable in world space.
            float x=quick?1.4f:2.7f,y=quick?3.6f:4.4f,lean=quick?4:6;
            if(cut){
                float pitch=q.lean+q.look;
                q.shift.x=x+(q.shift.x-3)*(quick?.30f:.46f);
                q.shift.y=y+(q.shift.y-(quick?9:5))*.30f;
                q.lean=lean+(q.lean-5)*(quick?.40f:.50f);
                q.look=-q.lean+.29f*pitch;
                q.eye*=.42f;
                q.skew*=quick?.42f:.55f;
                q.wind=5+.43f*(q.wind-9);
                q.lift=3+.46f*(q.lift-5);
                q.flare=6+.45f*(q.flare-8);
                q.free=-8+.38f*(q.free+8);
            }else{
                // FinishStroke has already dealt with the wrist. Return
                // only the support and cloth to the live idle pose here.
                q.shift=new V(x*weight,y*weight);
                q.lean=lean*weight;
                q.look=-q.lean;
                q.wind=M.Mix(q.wind,5,weight);
                q.lift=3*weight;q.flare=6*weight;q.free=-8*weight;
            }
        }

        // Both cuts share a pelvis and support width. A moving attacker
        // replaces just these foot targets with GroundFeet in Motion.Step.
        // Keep the arm solver and its time untouched even at maximum reach.
        void SpellStance(ref Style q,bool cut,bool cast,float weight){
            q.left=new V(NearSole-(cast?4:6.8f)*weight,0);
            q.right=new V(FarSole+(cast?10:13)*weight,0);
            q.lt=q.rt=0;
            q.open=1-(cast?.5f:.73f)*weight;
            float lean=cast?2.4f:4.2f;
            float x=cast?1.2f:2.1f;
            if(!cut){
                q.shift=new V(x,SoleInset)*weight;
                q.lean=lean*weight;q.look=-q.lean;
                q.wind=M.Mix(q.wind,5,weight);
                q.lift=3*weight;q.flare=6*weight;q.free=-6*weight;
                return;
            }
            float gaze=q.look+q.lean;
            q.shift.x=x+M.Clamp((q.shift.x-x)*(cast?.33f:.21f),-2.6f,2.6f);
            q.shift.y=SoleInset+M.Clamp((q.shift.y-(cast?0:4))*.22f,-1.5f,1.5f);
            q.lean=lean+M.Clamp((q.lean-lean)*(cast?.37f:.24f),-3.5f,3.8f);
            q.look=-q.lean+M.Clamp(gaze*.33f,-2.5f,2.5f);
            q.eye*=.49f;q.skew*=.36f;
            q.wind=5+.56f*(q.wind-7);q.lift=3+.52f*(q.lift-5);
            q.flare=6+.46f*(q.flare-9);q.free=-6+.43f*(q.free+6);
            clothBeat*=.69f;clothLoad*=.78f;
        }

        // Aim the face in screen space after the torso and airborne lean.
        // Use clip time so a lingering projectile cannot pull the head back.
        static void SpellGaze(ref Style q,Input u){
            Clip c=u.clip;
            bool witch=c.Family==Crest.Witch;
            float v=M.Sat(u.frame/c.Count),chin,eyes,angle;
            if(c.route==3){
                float peak=witch?.37f:.27f,hold=witch?.70f:.61f;
                chin=Ramp(v,-.04f,peak)*(1-Ramp(v,hold,.98f));
                eyes=Ramp(v,-.10f,peak-.12f)*(1-Ramp(v,hold-.05f,.91f));
                angle=witch?-32:-30;
            }else if(witch&&c.name=="DownSpike Antic"){
                chin=Ramp(v,-.10f,.89f);eyes=Ramp(v,-.24f,.54f);angle=17;
            }else if(c.name=="DownSpike Recovery"||c.name=="Downspike Recovery"||c.name=="Downspike Followup"){
                // Let the normal pose blend release the chin on an early bounce.
                return;
            }else if(c.DownCut){
                float release=1-Ramp(v,witch?.64f:.55f,1);
                chin=(witch?.52f+.48f*Ramp(v,0,.31f):Ramp(v,-.10f,.22f))*release;
                eyes=(witch?1:Ramp(v,-.15f,.10f))*(1-Ramp(v,.55f,.94f));
                angle=witch?33:31;
            }else return;
            q.eye=M.Mix(q.eye,angle<0?-1.45f:1.42f,eyes);
            q.look=M.Mix(q.look,M.Clamp(angle-q.lean,-34,33),chin);
        }

        // Use the same time base as the upward cut. The pupils lead the
        // chin. A blade returning behind the head never drags the eyes back.
        void LookUpCut(ref Style q,Input u){
            Clip c=u.clip;
            if(c.Family==Crest.Seafarer||c.Family==Crest.Architect){
                // The drill already rotates the entire rig, including the neck.
                if(DrillAction(c))return;
                bool up=c.route==3||c.route==20;
                if(!up&&c.route!=4&&c.route!=21&&c.name!="Downstab Antic")return;
                float v=M.Sat(u.frame/c.Count);
                bool held=c.Hooked||c.Tension||c.name=="Downstab Antic";
                float load=c.Hooked||c.Rip||c.route==4?1:Ramp(v,-.04f,.33f);
                float close=held?1:1-Ramp(v,c.Rip?.28f:.70f,.99f);
                q.eye=M.Mix(q.eye,up?-1.52f:1.38f,M.Sat(load*1.55f)*close);
                float aim=up?(c.Family==Crest.Architect?-32:-35):34;
                q.look=M.Mix(q.look,M.Clamp(aim-q.lean,-36,35),load*close);
                return;
            }
            if(c.Feral&&c.kind==Act.Attack&&c.route==3){
                // Spot the target during the crouch, then lift with the upswing.
                float f=edge.tick;
                float focus=Ramp(f,-.28f,1.62f)*(1-Ramp(f,4.06f,5.96f));
                float lift=Ramp(f,.24f,3.08f)*(1-Ramp(f,4.22f,6.32f));
                q.eye=M.Mix(q.eye,-1.55f,focus);
                q.look=M.Mix(q.look,M.Clamp(-34-q.lean,-36,0),lift);
                return;
            }
            if(c.Family==Crest.Witch||c.Family==Crest.Shaman){
                SpellGaze(ref q,u);
                return;
            }
            if(c.kind!=Act.Attack||c.route!=3||!FirstThree(c.Family))return;
            bool wide=c.Family==Crest.Reaper,quick=c.Family==Crest.Wanderer;
            float t=quick?u.frame:edge.tick;
            float start=wide?1.52f:-.28f,top=wide?4.30f:quick?1.53f:1.71f;
            float release=wide?5.28f:quick?2.90f:2.44f;
            float end=wide?7.75f:quick?4.79f:5.27f;
            float eyes=Ramp(t,start-.64f,top-.74f)*(1-Ramp(t,release-.28f,end-.45f));
            float chin=Ramp(t,start,top)*(1-Ramp(t,release,end));
            q.eye-=.66f*eyes;
            // AirFencing has already added the airborne lean. Limit the
            // extra tilt so the chin stays clear of the collar in either pose.
            float room=M.Clamp(36+q.lean+q.look,0,quick?16:wide?12:13);
            q.look-=room*chin;
        }
    }
}
