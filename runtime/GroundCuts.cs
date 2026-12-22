namespace Sakiko.Live {
    internal sealed partial class Motion {
        // A planted stance belongs to the whole string, including a brief
        // Idle between strokes. Do not couple it to the weapon's FX clock.
        Crest plantedCrest;
        float plantedWeight;
        float QuickPlant {get{return plantedCrest==Crest.Reaper?0:plantedWeight;}}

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
                if(wide){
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
            float catchUp=init?1:M.Response(dt,wide?31:quick?48:43);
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
            bool cut=grounded&&!c.Earlier&&Basic(c);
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

        // Use the same time base as the upward cut. The pupils lead the
        // chin. A blade returning behind the head never drags the eyes back.
        void LookUpCut(ref Style q,Input u){
            Clip c=u.clip;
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
