using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        const float Scale=.512f;
        internal const float Floor=98.8f;
        static readonly Mat Neutral=new Mat{a=Scale,d=Scale,x=-11.23f*Scale,y=98.25f};
        enum Part {Root,Chest,Face,Hair,Curl,Fringe,Side,Neck,Cloth,Back,Tail,Grip,Weapon,Upper,Sleeve,Free,Trim,Gather,
                   ThighL,ShinL,FootL,ThighR,ShinR,FootR,Cuff,FarElbow,FarHand,LaceRoot}
        struct Node {public Part part;public float level,side;}
        Node[] nodes;
        int[] awake;
        int waistId,headId,upper,fore,hand,sword,other,skirtHand,farFore,trimId,hipL,hipR,ankleL,ankleR,shinL,shinR;
        Mat[] apply=new Mat[(int)Part.LaceRoot+1];
        int I(string n){return data.Id(n);}
        void BuildMap(){
            waistId=I("F_Waist");headId=I("F_Head");upper=I("F_L_Arm");fore=I("F_L_Forearm");hand=I("F_L_Hand");sword=I("C_Weapon_A");other=I("F_R_Arm");skirtHand=I("F_R_Hand");farFore=I("F_R_Forearm");trimId=I("F_R_Dress_Addb");
            turnAxis=I("F_Head_LR_A");nose=I("F_Nose_CT");laceEnd=I("F_R_Dress_Addb6");
            IndexLace();
            dressFront=I("F_Waist_CT_A");dressBack=I("F_Waist_CT_B");
            nearBrow=I("F_L_Brow");farBrow=I("F_R_Brow");
            irisNear=I("F_L_Eyeball");lightNear=I("F_L_Eyelight");
            irisFar=I("F_R_Eyeball");lightFar=I("F_R_Eyelight");
            hipL=I("F_L_Leg");shinL=I("F_L_Calf");ankleL=I("F_L_Shoe");
            hipR=I("F_R_Leg");shinR=I("F_R_Calf");ankleR=I("F_R_Shoe");
            int chest=I("F_Chest"),back=I("F_Hair"),backB=I("F_Hair5"),tailId=I("F_Tail"),free=I("F_R_Sheeves");
            int curlL=I("F_L_Tail"),curlR=I("F_R_Tail"),fringeL=I("F_L_Hair"),fringeR=I("F_R_Hair");
            var eyeBones=new System.Collections.Generic.List<int>();
            for(int i=0;i<pose.Length;i++){
                string word=data.names[i];
                if(word.Contains("Eyelid")||word.Contains("Eyeball")||word.Contains("Eyelight")||word.Contains("_Brow"))
                    eyeBones.Add(i);
            }
            awake=eyeBones.ToArray();
            lids=eyeBones.FindAll(k=>data.names[k].Contains("Eyelid_U")).ToArray();
            nodes=new Node[pose.Length];
            followMap=new Mat[pose.Length];
            for(int i=0;i<nodes.Length;i++){
                string s=data.names[i];Part k=Part.Root;
                var m=data.idle[0][i];float level=0;
                if(i==upper||s=="F_L_Sheeves")k=Part.Upper;
                else if(i==fore)k=Part.Sleeve;
                else if(s=="F_L_Hand_Deco")k=Part.Cuff;
                else if(i==sword)k=Part.Weapon;
                else if(data.Under(i,hand))k=Part.Grip;
                else if(s.StartsWith("F_R_Dress_Adda",StringComparison.Ordinal))k=Part.Gather;
                else if(i==trimId)k=Part.LaceRoot;
                else if(data.Under(i,trimId))k=Part.Trim;
                else if(data.Under(i,skirtHand))k=Part.FarHand;
                else if(i==farFore)k=Part.FarElbow;
                else if(data.Under(i,free))k=Part.Free;
                else if(data.Under(i,hipL))k=i==hipL?Part.ThighL:i==shinL?Part.ShinL:Part.FootL;
                else if(data.Under(i,hipR))k=i==hipR?Part.ThighR:i==shinR?Part.ShinR:Part.FootR;
                else if(data.Under(i,tailId)){
                    k=Part.Tail;level=M.Sat((i-tailId)/8f);
                }else if(data.Under(i,back)||data.Under(i,backB)){
                    // The back panel has two separately rooted chains.
                    k=Part.Hair;level=M.Sat((m.y+305)/147f);
                }else if(data.Under(i,curlL)||data.Under(i,curlR)){
                    k=s.Contains("HairBand")?Part.Side:Part.Curl;
                    level=M.Sat((m.y+295)/102f);
                }else if(data.Under(i,fringeL)||data.Under(i,fringeR)){
                    k=Part.Fringe;level=M.Sat((m.y+308)/99f);
                }else if(data.Under(i,headId)){
                    bool strand=s.StartsWith("F_R_Hair",StringComparison.Ordinal)||s.StartsWith("F_L_Hair",StringComparison.Ordinal)
                      ||s.StartsWith("F_L_Tail",StringComparison.Ordinal)||s.StartsWith("F_R_Tail",StringComparison.Ordinal)
                      ||s.Contains("Earring")||s.StartsWith("F_L_Bow_Deco",StringComparison.Ordinal);
                    k=strand?Part.Side:Part.Face;
                    level=M.Sat((m.y+299)/116);
                }else if(s.StartsWith("F_Necklack",StringComparison.Ordinal)||s.StartsWith("F_Waist_Bow",StringComparison.Ordinal)){
                    k=Part.Neck;level=M.Sat((m.y+206)/104);
                }else if(s.Contains("Dress")||s.Contains("Bow_Back")){
                    k=(s.Contains("Back")||s.Contains("Rain")||s.Contains("Blue")||s.Contains("Black"))?Part.Back:Part.Cloth;
                    level=M.Sat((m.y+169)/112);
                }else if(data.Under(i,chest)||s=="F_Chest3")k=Part.Chest;
                nodes[i]=new Node{part=k,level=level,side=M.Clamp((m.x-11)/63,-1,1)};
            }
            IndexLocks();
            M.Check(nodes[sword].part==Part.Weapon&&nodes[hand].part==Part.Grip&&
                data.layers[68].name=="F_L_Hand"&&data.layers[69].name=="F_L_Hand_Deco","weapon parenting");
        }
        V Point(int bone){return Neutral.XY(source[bone].Pos);}
        static V Hinge(V start,V goal,float first,float second,float bend){
            V d=goal-start;float distance=Math.Max(.01f,d.Mag);
            float along=M.Clamp((first*first-second*second+distance*distance)/(2*distance),distance*.05f,distance*.95f);
            // A soft reach limit prevents the knee snapping straight at full extension.
            float q=first*first-along*along;
            float side=(float)Math.Sqrt(.5f*(q+(float)Math.Sqrt(q*q+8100)))*bend;
            side*=.56f+.44f*M.Smooth((distance-14)/37f);
            return start+new V((d.x*along-d.y*side)/distance,(d.y*along+d.x*side)/distance);
        }
        V Corner(Layer part,int corner){
            Vertex t=part.points[corner];Bind b=part.binds[t.start];
            return Neutral.XY(source[b.bone].XY(b.x,b.y));
        }
        float turnSettle,turnDelta;
        bool mirrorKnees;
        void Leg(bool near,V foot,float degrees,Mat pelvis,bool wall){
            int hip=near?hipL:hipR,knee=near?shinL:shinR,ankle=near?ankleL:ankleR;
            V h=Point(hip),k=Point(knee),a=Point(ankle),u=pelvis.XY(h);
            // The R boot is tilted ~28 degrees in the bind pose. Both lower
            // seams are measured on the actual mesh, not on the ankle axes.
            var shoes=data.layers[near?40:35];
            V heel=Corner(shoes,0),toe=Corner(shoes,3),seam=toe-heel;
            V sole=(toe+heel)*.5f;
            float roll=M.Delta(seam.Bearing,degrees);
            V slope=V.Ray(degrees,seam.Mag*.5f);
            float offset=seam.Mag*.5f-slope.x;
            V target=new V(foot.x+(slope.y>=0?offset:-offset),Floor-foot.y-Math.Abs(slope.y));
            // The run pose gets SoleInset at the root. During attacks the
            // root must stay at the authored attack height, so only the
            // boots inherit that ground line. Release it when braking.
            if(SpellPlant>0)target.y+=SoleInset*SpellPlant;
            else if(steppingCut&&attacking)target.y+=SoleInset;
            else if(collecting&&attacking&&grounded)
                target.y+=SoleInset*(1-M.Smooth(stoppingTime/.091f));
            if(wall){
                // Pivot each boot around its toe as its pitch changes. Ease
                // in from the airborne pose even if the toe starts down.
                float pitch=near?NearWallPitch:FarWallPitch;
                float toeX=foot.x+V.Ray(pitch,seam.Mag).x-.5f*seam.Mag;
                target.x=M.Mix(target.x,toeX-slope.x,M.Smooth(current.brace));
            }
            Mat boot=Mat.Map(sole,target,roll,1);
            V w=boot.XY(a);
            float l=(k-h).Mag,z=(a-k).Mag;
            // Do not solve two near-straight legs as a pair of forward
            // hinges. Relax has distinct hip and knee tracks on the image
            // plane. Release each toward its walking hinge as that boot lifts.
            float open=current.open*(1-M.Smooth(foot.y/14f));
            V waist=pelvis.XY(Point(waistId));
            V socket=near?new V(-5.74f,.53f):new V(5.91f,.10f);
            u=V.Mix(u,pelvis.XY(Point(waistId)+socket),.56f*(1-open));
            u=V.Mix(u,waist+socket,open);
            V mid=Hinge(u,w,l,z,-1);
            float offsetX=foot.x-(near?NearSole:FarSole);
            V relaxed=new V(waist.x+(near?-6.03f:7.37f)+.45f*offsetX,M.Mix(u.y,w.y,.495f));
            mid=V.Mix(mid,relaxed,open);
            V hinged=mid;
            mid=ProjectKnee(mid,u,w,waist);
            if(current.guardPlant>0){
                // The near leg trails with the heel raised. On the far side
                // take the knee over the ankle instead of stretching the shin
                // sideways out of the skirt. Boot and hip sockets stay fixed.
                float planted=current.guardPlant*(1-M.Smooth(foot.y/6));
                float x=near?M.Mix(u.x,w.x,.39f)+3.5f:Math.Min(w.x+1.3f,waist.x+24.5f);
                float y=M.Mix(u.y,w.y,near?.49f:.455f);
                V bent=ProjectKnee(new V(x,y),u,w,waist);
                mid=V.Mix(mid,bent,planted);
            }
            if(near&&current.pounce>0){
                // A horizontal trailing shin is outside the standing skirt
                // constraint. Preserve the two-link bend, not a forced kink
                // below the belt. The folded front knee stays under the hem.
                float extended=M.Smooth((waist.x-w.x-34)/28);
                mid=V.Mix(mid,hinged,current.pounce*extended);
            }
            if(turnSettle>0) {
                // A facing flip changes the projection of the knee before
                // the swing foot has passed the supporting foot. Sweep the
                // knee through the frontal silhouette while keeping the boot planted.
                V last=pose[knee].Pos;
                if(mirrorKnees)last.x=-last.x;
                float maxSpeed=near?1180:1210;
                V damped=Limited(last,mid,turnDelta*maxSpeed);
                V candidate=V.Mix(mid,damped,M.Smooth(turnSettle/.036f));
                // Constrain the projected shin along its current axis. A
                // switch to the other IK solution would snap the knee through
                // the body if a turn arrives while the heel is raised.
                V shin=candidate-w;
                float span=shin.Mag;
                if(span>.001f){
                    float normal=EaseLimit(span,42.5f,4);
                    normal=-EaseLimit(-normal,-18,4);
                    mid=w+shin*(normal/span);
                }
            }
            if(current.seat>0)SeatedLeg(near,waist,a,seam.Bearing,ref u,ref mid,ref w,ref boot);
            if(current.bend>0){
                // The near leg folds back under the dress. Project the far
                // knee ahead of the ankle, leaving both soles on the floor.
                V crouch=waist+(near?new V(-11,21):new V(22,4));
                if(activity==Act.Revive)crouch=waist+(near?new V(-2,23):new V(22,5));
                mid=V.Mix(mid,crouch,current.bend);
            }
            Part top=near?Part.ThighL:Part.ThighR;
            apply[(int)top]=Mat.Link(h,k,u,mid);
            apply[(int)top+1]=Mat.Link(k,a,mid,w);
            apply[(int)top+2]=boot;
            if(near){shoeL=w;kneeL=mid;}else{shoeR=w;kneeR=mid;}
        }
        float lengthMemory,upperBend,foreBend,twist;
        static float SignedClamp(float from,float to,float lo,float hi) {
            return M.Clamp(M.Delta(from,to),lo,hi);
        }
        // Rotate around the visible hand centre. The battle glove and cuff
        // have different bind angles. In Relax their visible axes coincide,
        // 44.14 degrees inside the elbow-to-wrist line. Keep those axes
        // independent of the artist's sword attachment when carrying it low.
        Mat GripPose(V oldHand,float tilt,float amount,Mat cuff){
            Layer glove=data.layers[68],trim=data.layers[69];
            V p=Corner(glove,0),centre=(p+Corner(glove,2))*.5f;
            float baseAngle=(p-Corner(glove,1)).Bearing;
            float flex=M.Clamp(M.Delta(foreBend,baseAngle+tilt),-21f,19f);
            float down=foreBend+M.Mix(flex,-44.14f,amount);
            // Close the fingers around the combat hilt during the draw.
            // At lock the hand and rapier share the very same rigid map.
            float locked=Math.Max(Ramp(current.harvestDraw,0,.76f),current.raisedGrip);
            down=M.Turn(down,baseAngle+tilt,locked);
            amount*=1-locked;
            Mat palm=Mat.Map(oldHand,wrist,M.Delta(baseAngle,down),1);
            apply[(int)Part.Grip]=palm;
            V a=Corner(trim,0),c=(a+Corner(trim,2))*.5f;
            float axis=(a-Corner(trim,1)).Bearing;
            float turn=M.Turn((cuff.XY(a)-cuff.XY(Corner(trim,1))).Bearing,down,amount);
            V knot=V.Mix(cuff.XY(c),wrist+V.Ray(down-126.3f,4.48f),amount);
            apply[(int)Part.Cuff]=Mat.Map(c,knot,M.Delta(axis,turn),1);
            // The white rapier passes through the bottom half of the glove.
            // The pommel, basket and steel use one rigid transform here.
            V pivot=palm.XY(centre)+V.Ray(blade+92f,4.74f*amount);
            V end=Neutral.XY(source[sword].XY(data.tipPoint));
            float cant=M.Turn(tilt,M.Delta((end-centre).Bearing,blade),amount);
            return Mat.Map(centre,pivot,cant,1);
        }
        void DriveHand(Input u,bool init,float dt,Mat upperBody){
            V oldShoulder=Point(upper),oldElbow=Point(fore),oldHand=Point(hand);
            V t0=Neutral.XY(source[sword].XY(data.tipPoint)),natural=t0-oldHand;
            float original=natural.Mag;
            float la=(oldElbow-oldShoulder).Mag,lb=(oldHand-oldElbow).Mag;
            float low=CarryWeight,length=original;
            bool uncoil=cutExit!=0;
            int path=u.clip.route;
            float twistGoal=attacking?(path==6?0:6+4*thrust-3*turnChest):0;
            if(attacking&&(u.clip.curve!=null||u.clip.wheel!=null))twistGoal=reachTwist;
            if(attacking&&u.clip.Directed)
                twistGoal=path==3?12+15*directed.reach-17*directed.follow:6+7*directed.reach-9*directed.follow;
            if(attacking&&u.clip.Paired)
                twistGoal=5+6*cut.drive-7*cut.turn+(path==2?4:1)*cut.returning;
            float orbit=current.ring;
            if(relax>0)twistGoal*=1-relax;
            if(orbit>0)twistGoal=orbit*(4+9*current.ringSide);
            if(u.clip.kind==Act.Guard)twistGoal=4;
            if(current.harvestDraw>0)twistGoal=-6*current.harvestDraw;
            twist=M.Mix(twist,twistGoal,init?1:M.Response(dt,attacking?(path==3?160:70):hold>0?25:36));
            shoulder=upperBody.XY(oldShoulder)+new V(twist,twist*.16f);
            if(attacking||ClosingDown){
                if(ClosingDown){
                    // Finish the cancelled crescent with the original
                    // reach while the body is already in its new jump.
                    Input follow=u;
                    follow.clip=strikeImpact.downArc;
                    follow.gear=strikeImpact.downReach;
                    follow.frame=strikeImpact.downFrame;
                    low=0;
                    DiveArm(follow,init,dt,la,lb);
                }else if(Plunge(u.clip)||pitch!=0)DiveArm(u,init,dt,la,lb);
                else FenceArm(u,init,dt,la,lb);
                if(foldArm>0){RelaxArm(original);low=foldArm;}
            }else if(Binding||Interaction(u.clip.kind)||u.clip.kind==Act.Water||((Special||InRecovery)&&Stowed)){
                // The rapier is stowed. Resolve the sleeve and glove without
                // forcing their joint angles into the sword's guard limits.
                blade=current.angle;low=1;lengthMemory=original;
                shoulder+=new V(3.2f,10.2f)*current.bend;
                upperBend=current.armTop;foreBend=current.armLow;
                elbow=shoulder+V.Ray(upperBend,20.62f);
                wrist=elbow+V.Ray(foreBend,19.02f);
                if(current.bend>0)wrist.y=EaseLimit(wrist.y,Floor-17,2);
                if(activity==Act.Revive||skill.brace>0)SupportWeight();
            }else{
                blade=current.angle;
                V wish=current.grip;
                shoulder.y+=low*.85f;
                la=M.Mix(la,20.62f,low);
                lb=M.Mix(lb,19.02f,low);
                // The wanted wrist offset sets flexion. A soft lower bound on
                // projection avoids the second IK branch on a folded elbow.
                V axis=V.Ray(blade,1);
                float axial=axis.x*wish.x+axis.y*wish.y;
                float normal=V.Cross(axis,wish);
                float soft=Math.Max(3f,axial-lb);
                float elbowOffset=new V(soft,normal).Bearing;
                float limit=blade<0?104:90;
                if(axial<lb&&normal>4)elbowOffset+=Math.Min(limit-elbowOffset,(lb-axial)*1.7f);
                float top=blade+M.Clamp(elbowOffset,-26f,limit);
                // The thrust and skid have an ordinary aligned forearm.
                top=M.Turn(top,current.armTop,low);
                if(uncoil)ReleaseCut(dt,original,ref top,ref la,ref lb);
                else if(!init){
                    // Keep the previous bend as the starting pose when leaving
                    // an attack. Bound the elbow independently from the blade.
                    top=M.Turn(upperBend,top,M.Response(dt,38));
                    top=blade+SignedClamp(blade,top,-42,123);
                }
                // The elbow follows the shoulder across the waist. At
                // mid-sweep the forearm points into the camera, so shorten
                // both links in projection without scaling the hand.
                if(orbit>0){
                    float side=current.ringSide;
                    float into=orbit*(1-side*side);
                    top=M.Turn(top,88-63*side,orbit);
                    la*=1-.24f*into;lb*=1-.39f*into;
                }
                upperBend=top;
                elbow=shoulder+V.Ray(top,la);
                V along=wish-(elbow-shoulder);
                float flex=SignedClamp(blade,along.Bearing,-10,14);
                float foreGoal=M.Turn(blade+flex,current.armLow,low);
                if(!init)foreGoal=M.Turn(foreBend,foreGoal,M.Response(dt,35));
                if(orbit>0)foreGoal=M.Turn(foreGoal,blade+6*current.ringSide,orbit);
                foreBend=blade+SignedClamp(blade,foreGoal,-13,19+96*low);
                wrist=elbow+V.Ray(foreBend,lb);
                if(init||lengthMemory<1)lengthMemory=original;
                if(!uncoil)lengthMemory=M.Mix(lengthMemory,original,M.Response(dt,30));
                if(orbit>0){
                    // Project the rapier on a shallow ellipse. Keep a
                    // visible basket even when the point is end-on.
                    V facing=V.Ray(blade,1);
                    float depth=facing.x*facing.x/(147*147)+facing.y*facing.y/(43*43);
                    float cover=u.circlet>0?orbit:M.Sat(orbit+M.Smooth((Math.Abs(facing.y)-.31f)/.57f));
                    lengthMemory=M.Mix(original,1f/(float)Math.Sqrt(depth),cover);
                }
                length=M.Clamp(lengthMemory,uncoil||orbit>0?24:original*.8f,original*1.29f);
            }
            lastWristOffset=wrist-shoulder;
            apply[(int)Part.Upper]=Mat.Link(oldShoulder,oldElbow,shoulder,elbow);
            apply[(int)Part.Sleeve]=Mat.Link(oldElbow,oldHand,elbow,wrist);
            float tilt=M.Delta(natural.Bearing,blade);
            float cuffAngle=M.Delta((oldHand-oldElbow).Bearing,(wrist-elbow).Bearing);
            Mat cuff=Mat.Map(oldHand,wrist,cuffAngle,1f),weapon;
            if(low>0&&current.harvestDraw<.76f&&current.raisedGrip<.999f)weapon=GripPose(oldHand,tilt,low,cuff);
            else{
                weapon=Mat.Map(oldHand,wrist,tilt,1);
                apply[(int)Part.Grip]=weapon;
                apply[(int)Part.Cuff]=cuff;
            }
            bool compressed=(attacking&&(u.clip.Projects||u.clip.DaggerDown)||ClosingDown||uncoil||orbit>0)&&lengthMemory<102;
            if(compressed){
                // Compress the basket along the steel, about the point inside
                // the glove. Never reflect the hand or scale its wrist seam.
                V pivot=weapon.XY(Neutral.XY(source[sword].XY(7.51735f,-1.91579f)));
                V axis=V.Ray(blade,1);
                float depth=.42f+.58f*M.Smooth((lengthMemory-23)/79);
                weapon=weapon.Then(Mat.Link(pivot,pivot+axis,pivot,pivot+axis*depth));
            }
            apply[(int)Part.Weapon]=weapon;
            guard=weapon.XY(Neutral.XY(source[sword].XY(data.guardEnd)));
            V end=weapon.XY(t0);
            if(!attacking&&!ClosingDown){
                V axis=V.Ray(blade,1);
                float projection=length-(compressed?(end-wrist).Mag:original);
                if(grounded&&!Interaction(u.clip.kind)&&axis.y>0)
                    projection=Math.Min(projection,(Floor-5-end.y)/axis.y);
                actualGoal=end+axis*projection;
            }
            if(foldArm>0){
                actualGoal=V.Mix(actualGoal,end,foldArm);
                if(grounded)actualGoal.y=Math.Min(Floor-4,actualGoal.y);
            }
            deltaBlade=actualGoal-end;
            linked=(apply[(int)Part.Grip].XY(oldHand)-wrist).Mag;
        }
        void Solve(Input u,bool init,float dt){
            Style q=current;
            V w=Point(waistId),center;
            Mat pelvis,body;
            Trunk(w,out pelvis,out body,out center);
            Mat baseBody=body;
            FollowGroundCut(u,dt,init);
            float chestTurn=stroke.chest+recoilCloth.ribs;
            if(chestTurn!=0)body=body.Then(Mat.Rotate(center,chestTurn));
            body.y+=recoilCloth.drop;
            V neck=Point(headId);
            Mat face=Mat.Map(neck,body.XY(neck),q.lean+q.look+stroke.Chin+recoilCloth.chin,1);
            apply[(int)Part.Root]=pelvis;
            apply[(int)Part.Chest]=body;
            apply[(int)Part.Face]=face;
            bool wall=OnWall(u.clip);
            Leg(true,q.left,q.lt,pelvis,wall);Leg(false,q.right,q.rt,pelvis,wall);
            DressContact(center,dt,init);
            if(Painted!=null)PlaceGuard(body);
            else{
                DriveHand(u,init,dt,baseBody);
                if(chestTurn!=0||stroke.shoulder!=0||recoilCloth.drop!=0)FollowCutShoulder(baseBody,body);
            }
            LiftLace(body,center,u,dt,init);
            V collar=body.XY(w+new V(0,-20));
            head=face.XY(neck+new V(0,-24));
            Mat roll=Mat.Rotate(new V(0,0),spin+pitch);
            for(int i=0;i<source.Length;i++){
                Node node=nodes[i];float l=node.level;
                Mat a=apply[(int)node.part];
                switch(node.part){
                    case Part.Hair:case Part.Curl:case Part.Fringe:case Part.Side:
                        a=LockHair(i,node,face);
                        break;
                    case Part.Neck:
                        a=body.Then(Mat.Rotate(collar,l*(ear*.60f+q.skew*.72f)));
                        break;
                    case Part.Cloth:case Part.Back:case Part.Tail:
                        a=SkirtBone(i,node,pelvis,center);
                        break;
                    case Part.Trim:
                        a=HingeAt(i,a,LaceBend(i));
                        break;
                    case Part.Gather:
                        if(i==pleatId)a=a.Then(pleatShift);
                        break;
                }
                followMap[i]=a;
                Mat solved=source[i].Then(Neutral).Then(a);
                pose[i]=Pitched?solved.Then(roll):solved;
            }
            if(Painted!=null){
                Mat fixedSword=Painted.weapon;
                fixedSword.x+=shoulder.x;fixedSword.y+=shoulder.y;
                pose[sword]=fixedSword;
            }
            MatchLocks(u,roll.XY(center),dt,init);
            if(Pitched){
                deltaBlade=roll.XY(deltaBlade)-roll.Pos;actualGoal=roll.XY(actualGoal);
                wrist=roll.XY(wrist);guard=roll.XY(guard);head=roll.XY(head);
            }
            if(HasLyre)MusicGrip();
            if(Mouth>.08f){
                // Keep the lip's own bone, including the face controller's
                // translation, and let only its opening change in height.
                Layer lip=data.layers[120];
                lip.Skin(pose,new V());
                V mid=(lip.xy[0]+lip.xy[2])*.5f;
                V axis=lip.xy[1]-lip.xy[2];
                axis=axis*(1/Math.Max(.001f,axis.Mag));
                for(int i=0;i<lip.xy.Length;i++){
                    V d=lip.xy[i]-mid;
                    lip.xy[i]=mid+d*.84f-axis*((d.x*axis.x+d.y*axis.y)*(.66f-.47f*Mouth));
                }
            }
            if(OpenThrow)OpenHandMesh(true);
            if(Wading||StormHands){
                OpenHandMesh(true);OpenHandMesh(false);
            }else if(SpreadPalm){
                data.layers[0].Skin(pose,new V());
                for(int k=7;k<=11;k++)data.layers[k].Skin(pose,new V());
            }
            for(int j=0;j<stack.Length;j++)stack[j].Skin(pose,deltaBlade);
            OverKnees(center,roll);
            SettlePanels(u,roll.XY(center),dt,init);
            if(HeadTurn>0){
                // Backward dialogue turns only the head around the neck.
                // Mirror both eye masks with their pupils and keep the
                // clothing, held seam and feet on the original facing.
                float axis=Collar.x+3.8f;
                float span=(1-.15f*Pulse(HeadTurn))*(HeadTurn<.5f?1:-1);
                foreach(var layer in stack)
                    if(layer.id==12||layer.id==23||layer.id>=74&&layer.id<=113)
                        TurnHeadLayer(layer,axis,span);
                if(Mouth>.08f)TurnHeadLayer(data.layers[120],axis,span);
            }
            tip=data.ActualTip();
        }
        static void TurnHeadLayer(Layer layer,float axis,float scale){
            V[] p=layer.xy;
            for(int k=0;k<p.Length;k++)p[k].x=axis+(p[k].x-axis)*scale;
        }
    }
}
