using System;
namespace Sakiko.Live {
    internal struct Input {
        public Clip clip;
        internal HarvestCue score;
        internal AttentionCue attention {get;set;}
        internal AmbientCue ambient {get;set;}
        internal float? castGap {get;set;}
        internal float? cannonHeight {get;set;}
        public Crest equipped {get;set;}
        public float frame,dt,vx,vy,face;
        public float BladeFrame {get{return clip.Paired&&gear.timed?gear.time:frame;}}
        public float circlet {get;set;}
        public bool air,ringBound,ringFromBack;
        public bool canIdle {get;set;}
        internal int rehearsal {get;set;}
        internal bool replayStart {get;set;}
        public bool dashKick {get;set;}
        public bool downKick {get;set;}
        public bool hitPush {get;set;}
        public V rim;
        public float rimSlope;
        public Reach gear;
    }
    internal struct Style {
        public V shift,grip,left,right;
        public float lean,look,angle,lt,rt,wind,lift,flare,skew,eye,free,open;
        public float carry,armTop,armLow,harvestDraw,guardPlant,raisedGrip;
        // Extension of the Beast running leap in the body plane.
        public float pounce;
        public float ring,coil,fan,ringSide;
        public float seat,glance,shut,page,song,mend,gesture,tone,twirl;
        public float glide,brace,bank;
        public float gather,unwind,bend,offer;
        public void Approach(Style a,float core,float feet,float arm) {
            shift=V.Mix(shift,a.shift,core);lean=M.Mix(lean,a.lean,core);look=M.Mix(look,a.look,core);
            grip=V.Mix(grip,a.grip,arm);angle=M.Turn(angle,a.angle,arm);
            left=V.Mix(left,a.left,feet);right=V.Mix(right,a.right,feet);
            lt=M.Mix(lt,a.lt,feet);rt=M.Mix(rt,a.rt,feet);
            wind=M.Mix(wind,a.wind,core);lift=M.Mix(lift,a.lift,core);
            flare=M.Mix(flare,a.flare,core);skew=M.Mix(skew,a.skew,core);
            eye=M.Mix(eye,a.eye,core);free=M.Mix(free,a.free,core);
            open=M.Mix(open,a.open,core);
            pounce=M.Mix(pounce,a.pounce,core);
            if(a.pounce==0&&pounce<.001f)pounce=0;
            seat=M.Mix(seat,a.seat,core);
            if(a.seat==0&&seat<.0001f)seat=0;
            if(a.seat==1&&seat>.9999f)seat=1;
            glance=M.Mix(glance,a.glance,core);
            shut=M.Mix(shut,a.shut,core);page=M.Mix(page,a.page,core);
            song=M.Mix(song,a.song,core);mend=M.Mix(mend,a.mend,core);
            gesture=M.Mix(gesture,a.gesture,core);
            tone=M.Mix(tone,a.tone,core);
            twirl=M.Mix(twirl,a.twirl,core);
            ring=M.Mix(ring,a.ring,core);coil=M.Mix(coil,a.coil,core);fan=M.Mix(fan,a.fan,core);
            ringSide=M.Mix(ringSide,a.ringSide,arm);
            if(a.ring==0&&ring<.002f)ring=coil=fan=ringSide=0;
            glide=M.Mix(glide,a.glide,core);brace=M.Mix(brace,a.brace,core);
            bank=M.Mix(bank,a.bank,core);
            gather=M.Mix(gather,a.gather,core);unwind=M.Mix(unwind,a.unwind,core);
            bend=M.Mix(bend,a.bend,core);offer=M.Mix(offer,a.offer,core);
            if(a.bend==0&&bend<.001f)bend=0;
            if(a.gather==0&&gather<.001f)gather=unwind=0;
            if(a.glide==0&&glide<.001f)glide=0;
            if(a.brace==0&&brace<.001f)brace=0;
            if(a.song==0&&song<.001f)song=0;
            // Carry stores the two limb angles independently from the blade.
            // Keep the last solution on release until the guard has taken over.
            if(a.carry>0){
                float k=carry<.005f?1:arm;
                armTop=M.Mix(armTop,a.armTop,k);
                armLow=M.Mix(armLow,a.armLow,k);
            }
            carry=M.Mix(carry,a.carry,arm);
            guardPlant=M.Mix(guardPlant,a.guardPlant,core);
            if(a.guardPlant==0&&guardPlant<.001f)guardPlant=0;
            harvestDraw=M.Mix(harvestDraw,a.harvestDraw,arm);
            if(a.harvestDraw==0&&harvestDraw<.001f)harvestDraw=0;
            raisedGrip=M.Mix(raisedGrip,a.raisedGrip,arm);
            if(a.raisedGrip==0&&raisedGrip<.001f)raisedGrip=0;
        }
    }
    internal struct Spring {
        public float x,speed;
        // Analytic damped response, invariant at zero time and stable on a long render frame.
        public float Follow(float target,float hz,float dt,bool init) {
            if(init){x=target;speed=0;return x;}
            float w=6.2831853f*hz,y=x-target,k=(speed+w*y)*dt,r=(float)Math.Exp(-w*dt);
            x=target+(y+k)*r;speed=(speed-w*k)*r;return x;
        }
    }
    internal sealed partial class Motion {
        public readonly Bank data;
        public Mat[] pose,source;
        public Layer[] stack;
        public V wrist,tip,guard,shoulder,elbow,actualGoal,shoeL,shoeR,head;
        public float blade,ear,hem;
        public float CarryWeight {get{return M.Smooth(current.carry);}}
        public bool attacking,grounded;
        public int revision;
        public float step,clock,linked;
        Style current;
        Input before;
        internal Input VisualInput {get{return before;}}
        internal float RingWeight {get{return current.ring;}}
        internal bool Charging {get;set;}
        bool started;
        float airY,hold,spin,pastLean;
        float phaseLift,flow;
        V deltaBlade;
        int order;
        public Motion(Bank rig){
            data=rig;source=new Mat[data.names.Length];pose=new Mat[data.names.Length];
            bowRoot=I("F_L_Bow_Back");
            BuildMap();
        }
        public void Reset(){
            feeling=new Feeling();
            EndRest();Charging=false;Painted=null;started=false;Stowed=false;clock=step=airY=hold=spin=phaseLift=flow=pastLean=linked=0;
            harvestWalk=walkBlend=guardPause=0;guardStepping=false;
            current=new Style();before=new Input();collecting=false;stoppingTime=0;lastPath=0;diveSide=diveExit=0;
            plantedCrest=Crest.None;plantedWeight=0;steppingCut=false;
            stroke=new UpperStroke();
            Binding=false;WallShift=wallOrigin=0;wallExit=1;
            cutExit=0;leavingCrest=coverSteel=false;edge=new Stroke();
            jump=new JumpArc();flightAge=reverseAge=1;airHip=0;
            wheelBias=wheelStart=airRelease=clothBeat=clothLoad=0;
            lastHold=new AirHold();fabric=new CrestFabric();
            strikeImpact=new Impact();pitch=heading=lagAngle=relax=foldArm=drillEntry=0;
            clothHeading=new Spring();clothMotion=linkPair=directReturn=followPose=rendHold=false;pairGap=1;carryOver=0;lastWristOffset=new V();
            BackVisible=HandsBusy=false;HeadTurn=Mouth=0;TurnWidth=1;activity=Act.Rest;
            wings=new WingRig();water=new WaterState();down=new DownPose();
            skill=new SkillPose();rushReturn=webWall=false;
        }
        float Sample(float[] curve,float f,int k,int n){
            int i=(int)f;float a=curve[i*n+k];
            return (i+1)*n+k>=curve.Length?a:M.Mix(a,curve[(i+1)*n+k],f-i);
        }
        static float Pulse(float t){return M.Wave(.5f*M.Sat(t));}
        static bool Moving(Act a){return a==Act.Run||a==Act.Walk||a==Act.Sprint;}
        static bool Sky(Act a){
            return a==Act.Air||a==Act.AirDash||a==Act.Double||a==Act.Glide||a==Act.WallJump||a==Act.Lift||a==Act.Bounce;
        }
        public bool Step(Input u){
            if(u.clip==null||!(u.frame>=0&&u.frame<=u.clip.Count)||!(u.dt>=0))return false;
            if(WoundedOnFloor(u.clip))u.air=false;
            u.clip=u.clip.DialoguePose();
            float dt=Math.Min(.09f,u.dt);
            bool init=!started,swap=init||u.clip!=before.clip,turn=!init&&u.face*before.face<0;
            Act a=u.clip.kind;
            bool hit=a==Act.Attack,wasStrike=started&&before.clip.kind==Act.Attack;
            if(!init&&!u.replayStart&&u.rehearsal==before.rehearsal&&!u.score.linked&&!before.score.linked&&!u.attention.contact&&!u.attention.hurt&&dt==0&&!swap&&!turn&&u.frame==before.frame&&u.air==before.air&&
                u.dashKick==before.dashKick&&u.downKick==before.downKick&&u.equipped==before.equipped&&u.canIdle==before.canIdle&&u.circlet==before.circlet&&u.ringFromBack==before.ringFromBack&&
                u.ringBound==before.ringBound&&u.rim.x==before.rim.x&&
                u.rim.y==before.rim.y&&u.rimSlope==before.rimSlope&&
                u.gear.timed==before.gear.timed&&u.gear.time==before.gear.time&&
                u.gear.axes.x==before.gear.axes.x&&u.gear.axes.y==before.gear.axes.y&&
                u.gear.shift.x==before.gear.shift.x&&u.gear.shift.y==before.gear.shift.y)return true;
            float vx=u.vx*u.face,abs=Math.Abs(vx);
            Painted=u.clip.art==null?null:u.clip.art[Math.Min(u.clip.Count-1,(int)u.frame)];
            BeginAction(u);
            clothBeat=clothLoad=airRelease=0;
            skill=new SkillPose();
            if(swap)rushReturn=a==Act.LineEnd&&!init&&before.clip.kind==Act.SilkRush;
            if(swap)webWall=u.clip.name=="WebShot Antic W"||
                (u.clip.name=="WebShot Fire"&&!init&&OnWall(before.clip));
            bool wet=a==Act.Water,ending=a==Act.Collapse||a==Act.Revive;
            bool interact=Interaction(a),readWalk=ReadingStep(u);
            bool leap=u.air||Sky(a)||a==Act.Cast&&(u.clip.name=="Harpoon Dash"||u.clip.name=="NeedleThrow AnticA");
            if(ending||wet||a==Act.Land||a==Act.Hard||a==Act.Wall||a==Act.WallRun||a==Act.Seat||a==Act.Music)leap=false;
            if(interact&&a!=Act.ThrowHigh)leap=a==Act.Craft&&u.clip.name=="Quick Craft Air";
            if(a==Act.WallJump&&u.clip.name=="Walljump Antic")leap=false;
            if(Special)leap=SkillAir(u);
            if(u.clip.Extended&&(u.clip.DownCut||u.clip.route==6||
                a==Act.LungePrep&&u.clip.name.IndexOf("Down",StringComparison.Ordinal)>=0))leap=true;
            if(u.clip.NewStyle){
                if(u.clip.InWheel||u.clip.name=="Dash Attack Leap"||u.clip.name=="BindCharge Air")leap=true;
                if(u.clip.name=="BindCharge Ground Land"||u.clip.name=="BindCharge Ground"||
                   u.clip.name.EndsWith(" Grounded",StringComparison.Ordinal))leap=false;
            }
            if(u.clip.Expansion){
                string action=u.clip.name;
                if(action=="Dash Attack Leap"||action=="DownSpike Charge"||action=="Downspike Followup"||
                   action.EndsWith(" Air Alt",StringComparison.Ordinal))leap=true;
                if(action.EndsWith(" Ground Alt",StringComparison.Ordinal))leap=false;
            }
            if(Plunge(u.clip)||WindDive(u.clip)||DrillPrep(u.clip))leap=true;
            ReadImpact(u,dt,ref leap);
            // Contact with a vertical wall must not plant a boot on the
            // imaginary floor or shorten the white blade in midair.
            grounded=!wet&&a!=Act.Collapse&&!leap&&a!=Act.Wall&&a!=Act.WallRun&&a!=Act.WallJump&&a!=Act.ThrowWall;
            clock=(clock+dt)%4f;
            float raw=M.Sat(u.frame/u.clip.Count),one=M.Smooth(raw),seconds=u.frame/u.clip.fps;
            if(init||swap&&leap&&!before.air&&u.vy>0)airY=u.vy;
            else airY=M.Mix(airY,u.vy,M.Response(dt,19));
            bool moving=Moving(a)||readWalk;
            bool turningStride=a==Act.Turn&&!leap&&abs>1.2f;
            bool groundStep=moving||turningStride;
            // A second attack can start from a short Idle without a Run
            // cell between them. Keep the same supporting boot in that gap.
            bool wasSteppingCut=steppingCut&&!init;
            bool groundCut=grounded&&StrideCut(u.clip);
            bool between=grounded&&wasSteppingCut&&hold>.13f&&a==Act.Rest&&
                (u.clip.name=="Idle"||u.clip.name=="Idle Windy");
            bool pauseStep=(groundCut||between)&&u.hitPush&&!turn;
            steppingCut=(groundCut||between)&&(pauseStep?wasSteppingCut||!init&&Moving(before.clip.kind):
                abs>(wasSteppingCut?.2f:.55f));
            // The release may clear nailCharging a frame before Commit. Only
            // borrow the last pose, never extend the gameplay timer.
            HarvestCue drawCue=u.score;
            bool canHold=grounded&&drawCue.linked&&!drawCue.Attack&&HarvestCue.Supports(a);
            if(canHold&&drawCue.load<=0&&!init&&before.score.full&&drawCue.available&&current.harvestDraw>.76f)
                drawCue=before.score;
            bool holding=canHold&&drawCue.load>0;
            bool wasGuardStep=!init&&guardStepping;
            bool braceWalk=holding&&abs>(wasGuardStep?.12f:.22f)&&!u.hitPush;
            guardStepping=braceWalk;
            bool toolStride=grounded&&WalkingTool(u);
            bool footStep=holding?braceWalk:groundStep||steppingCut||toolStride;
            GuardTravel(holding,braceWalk,init,dt);

            if(turn&&!leap&&!wet&&!ending){
                FlipFeet(ref current);
                if(collecting)FlipFeet(ref lastStride);
            }
            bool previousStep=!init&&(wasGuardStep||(!(before.score.load>0&&HarvestCue.Supports(before.clip.kind))&&
                (wasSteppingCut||WalkingTool(before)||Moving(before.clip.kind)||ReadingStep(before)||
                 before.clip.kind==Act.Turn&&!before.air&&Math.Abs(before.vx)>1.2f)));
            bool entering=footStep&&!previousStep;
            mirrorKnees=grounded&&turn&&previousStep&&(footStep||a==Act.Turn||a==Act.Brake);
            turnSettle=mirrorKnees?.086f:!grounded||hit&&!steppingCut||init?0:entering?.066f:Math.Max(0,turnSettle-dt);
            turnDelta=dt;
            if(footStep&&!pauseStep){
                Act style=readWalk||braceWalk&&a==Act.Walk?Act.Walk:(turningStride||steppingCut||braceWalk||toolStride)?(abs>11.8f?Act.Sprint:abs<5.5f?Act.Walk:Act.Run):a;
                Stride(style,abs,dt,entering,turn,vx);
            }else if(a==Act.WallRun){
                step=M.Wrap(step+dt*M.Clamp(Math.Abs(u.vy)/3.65f,1.5f,3.95f));
            }
            // Preserve the outgoing tangent if an impact interrupts either
            // downswing. Never infer a bounce from speed or a hitbox.
            bool sidestep=a==Act.Bounce&&u.clip.name=="Recoil Twirl";
            bool rebound=a==Act.Bounce&&(sidestep||u.clip.name.StartsWith("DownSpikeBounce",StringComparison.Ordinal));
            bool lower=a==Act.Recovery&&(u.clip.name=="Downspike Recovery"||u.clip.name=="Downspike Recovery Land");
            if((rebound||lower)&&swap){
                diveExit=init?69:M.Clamp(M.Delta(0,blade+pitch),9,142);
                if(diveSide==0)diveSide=u.clip.name=="DownSpikeBounce 2"?-1:1;
            }else if(!rebound&&!lower)diveSide=0;
            if(hit)hold=.20f;
            else {
                hold=Math.Max(0,hold-dt);
                if(hold<=0||!(a==Act.Air||a==Act.Land||a==Act.Turn||a==Act.Rest||a==Act.Brake||groundStep||a==Act.Recovery))lastPath=0;
            }
            if(a==Act.Guard||a==Act.LungePrep||a==Act.Recovery||a==Act.Charge)hold=Math.Max(hold,.1f);
            if(Special||ending||wet||interact||RidingWind(u)||a==Act.Double||a==Act.Bounce||a==Act.Cast||a==Act.LineEnd||a==Act.Seat||a==Act.Music||
               a==Act.Glide||a==Act.Wall||a==Act.WallRun||a==Act.WallJump||FlightDash(u.clip.name)||
               a==Act.Bind||a==Act.Stagger||u.clip.name=="Hurt To Idle")hold=0;
            if(wasStrike&&!hit&&Basic(before.clip)&&before.clip.take==CutVersion.Full231){
                hold=0;lastPath=0;
            }
            // The arm may already be returning while PlantCuts keeps
            // the support feet in place across a short idle interval.
            if(hit){
                followPose=u.clip.ChainCut||PounceCut(u.clip);
                directReturn=(Basic(u.clip)&&!u.clip.Earlier)||followPose;
                rendHold=IsRend(u.clip)&&!leap;
            }else{
                if(hold<=0||lastPath==0)directReturn=followPose=false;
                if(hold<=0||lastPath==0||a!=Act.Rest||leap||turn||
                   u.equipped!=Crest.Beast&&u.equipped!=Crest.Rage)rendHold=false;
            }
            ReadJump(u,leap,rebound,dt,init,turn);
            float v=M.Clamp(airY/18f,-1,1);
            float stride=M.Wave(step);
            Style q=new Style{grip=new V(12f,30f),angle=32,left=new V(-3.6f,0),right=new V(2,0)};
            if(!leap&&(a==Act.Rest||a==Act.Crouch||a==Act.Turn||a==Act.Brake||a==Act.Land||a==Act.Hard)){
                q.left.x=NearSole;q.right.x=FarSole;
                q.open=1;
                Carry(ref q,0,0,0);
            }
            if(leap)Air(ref q,v,abs);
            string n=u.clip.name;
            benchLids=benchFoot=0;
            roarTime=n=="Roar Lock"?(swap||u.replayStart?0:Math.Min(1,roarTime+dt)):0;
            if(Special)Perform(ref q,u,leap);
            else switch(a){
             case Act.Collapse:Collapse(ref q,u);break;
             case Act.Revive:Recover(ref q,u);break;
             case Act.Water:Wade(ref q,u,dt,init);break;
             case Act.Chart:ReadChart(ref q,u,readWalk,abs);break;
             case Act.Door:Doorway(ref q,u,dt,init);break;
             case Act.Talk:Converse(ref q,u);break;
             case Act.Collect:CollectItem(ref q,u);break;
             case Act.Craft:CraftTool(ref q,u,leap);break;
             case Act.ThrowHigh:case Act.ThrowWall:ThrowTool(ref q,u,leap);break;
             case Act.Seat:
                Bench(ref q,u,dt,init);
                break;
             case Act.Music:
                StandingMelody(ref q,u);
                break;
             case Act.Rest:
             case Act.Crouch:
                if(n.StartsWith("Look",StringComparison.Ordinal)){
                    float blend=n.Contains("End")||n.Contains("ToIdle")?1-one:M.Smooth(u.frame/2);
                    q.look=(a==Act.Crouch?15:-18)*blend;q.shift.y=(a==Act.Crouch?4:-1)*blend;
                    q.lean=(a==Act.Crouch?5:-3)*blend;q.eye=(a==Act.Crouch?1:-1)*blend;
                }
                if(n.Contains("Windy")||n=="Idle Updraft"||n=="Updraft Idle")
                    q.wind=11*(1-M.Smooth(Math.Abs(u.ambient.flow)/.52f));
                if(hold>0&&!leap&&lastPath==0)Guard(ref q,hold);
                break;
             case Act.Walk:case Act.Run:case Act.Sprint:
                Ground(ref q,step,abs);
                break;
             case Act.Turn:
                if(leap){q.grip=new V(14,21);q.angle=17;break;}
                if(abs>1.2f){Ground(ref q,step,abs);q.shift.y+=2*(1-one);}
                else {q.shift.y=4*Pulse(raw);q.lean=6*Pulse(raw);q.left.x-=8*Pulse(raw);q.right.x+=9*Pulse(raw);}
                break;
             case Act.Land:case Act.Hard:
                TouchDown(ref q,u,seconds,init,swap);
                break;
             case Act.Brake:case Act.Recovery:
                if(n=="Hurt To Idle"){Wounded(ref q,u,leap);break;}
                if(lower){FollowDown(ref q,u,leap);break;}
                if(leap){q.angle=23;break;}
                float k=1-M.Smooth(seconds/.16f);
                q.shift=new V((a==Act.Brake?-6:3)*k,8*k);
                q.lean=(a==Act.Brake?-9:19)*k;q.look=-4*k;
                q.left.x-=k*21;q.right.x+=k*16;q.rt=-9*k;
                q.open*=1-k;
                q.wind=9*k;q.flare=9*k;q.free=-4*k;q.lift=k*6;
                if(a==Act.Recovery||hold>0)Guard(ref q,.14f);
                else Carry(ref q,0,0,k*4);
                if(a==Act.Brake){
                    float coast=(1f-M.Smooth(seconds/.12f));
                    q.shift.y*=.53f;q.lean*=.5f;
                    q.left.x=NearSole-2f*coast;q.right.x=FarSole+2f*coast;
                    q.rt=0;
                }
                if(n=="Wanderer DashRecoil"){q.lean=-16*k;q.shift.x=-9*k;q.grip=new V(30,7);q.angle=15;}
                break;
             case Act.Dash:case Act.AirDash:
                if(FlightDash(n)){AirStride(ref q,u,v,abs);break;}
                bool down=n=="Dash Down";
                float power=down?1:n=="Dash"?1-.62f*M.Smooth((raw-.46f)*2):1;
                q.shift=new V(7*power,(leap?2:12)*power);q.lean=(down?14:38)*power;
                q.look=-q.lean*.66f;q.grip=new V(30,12);q.angle=down?57:11-6*power;
                q.left=new V(-54,leap?36:24);q.right=new V(31,leap?10:0);q.lt=31;q.rt=-5;
                q.lift=11;q.wind=35;q.flare=14;q.free=-14;
                if(down){q.left.x=-27;q.right.x=12;q.left.y=22;q.right.y=3;q.wind=8;q.lift=22;}
                break;
             case Act.Double:
                SecondJump(ref q,u,v,abs);
                break;
             case Act.Roll:
                if(!leap)Air(ref q,v,abs);
                float fold=Pulse(Math.Min(1,raw*1.34f));
                q.shift.y-=fold*7;q.lean-=10*fold;q.look-=7*fold;
                // Bring the boot under the lifted knee instead of shortening
                // the whole shin at the apex of the second jump.
                q.right=new V(26-17*fold,22+23*fold);q.left=new V(-36,19+16*fold);
                q.rt=8-17*fold;q.lt=24+14*fold;q.flare=10+11*fold;q.lift=6+9*fold;
                q.grip=new V(27,19-12*fold);q.angle=20-35*fold;q.free=-9*fold;
                break;
             case Act.Lift:case Act.Bounce:
                if(sidestep){TuckedRebound(ref q,u);break;}
                if(rebound){Rebound(ref q,u);break;}
                q.lean=-5;q.look=-9;q.angle=35;q.grip=new V(20,24);
                q.right.y+=9;q.left.y+=11;q.lift=-5;q.wind=5;
                break;
             case Act.WallJump:
                PushOff(ref q,u,v,abs);
                break;
             case Act.Wall:case Act.WallRun:
                WallContact(ref q,u,stride);
                break;
             case Act.Glide:
                GlidePose(ref q,u,v,vx);
                break;
             case Act.Cast:
                ThrowLine(ref q,u,leap);
                break;
             case Act.LineEnd:
                ReturnFromLine(ref q,u,leap,v,abs);
                break;
             case Act.Grapple:case Act.Toss:
                float reach=Pulse(raw);
                q.lean=9+12*reach;q.look=-7;q.wind=12;q.lift=3;
                q.grip=new V(26,24);q.angle=38-14*reach;q.free=-18*reach;
                if(n.Contains("Catch")){q.lean*=1-one;q.angle=28;q.grip.y=12;}
                if(!leap){q.left.x-=18;q.right.x+=16;q.shift.y=6;}
                break;
             case Act.Skid:
                q.lean=33;q.look=-22;q.shift.y=28;q.wind=20;q.lift=13;q.flare=17;
                q.left=new V(-47,5);q.right=new V(48,0);q.lt=24;q.angle=12;q.grip=new V(26,13);
                break;
             case Act.Stagger:
                React(ref q,u,leap);
                break;
             case Act.Guard:
                Parry(ref q,u,leap);
                break;
             case Act.Bind:
                if(u.clip.NewStyle||u.clip.Expansion)Channel(ref q,u,leap,init,swap);
                else MendSilk(ref q,u,leap);
                break;
             case Act.Charge:case Act.LungePrep:
                if(!leap){q.left.x-=20;q.right.x+=16;q.shift.y=7;}
                q.angle=a==Act.Charge?-26:9;
                q.grip=new V(28,14);
                q.lean=a==Act.LungePrep?21:5;q.look=1-q.lean*.42f;
                q.free=-9;q.wind=7;q.flare=6;
                break;
             case Act.Attack:
                Fight(ref q,u,raw,leap);
                break;
            }

            bool manual=u.rehearsal>0&&u.canIdle&&a==Act.Rest&&grounded&&!turn&&
                !holding&&!Charging&&!Stowed&&!collecting&&hold<=0&&abs<=.16f;
            if(u.replayStart||(!init&&before.rehearsal!=0&&u.rehearsal==0)){
                EndRest();current.shut=current.glance=current.eye=0;
            }
            if(manual)feeling=new Feeling();
            bool reserved=!manual&&ReadFeeling(ref q,u,turn,abs,dt,holding);
            if(reserved||u.rehearsal<0)EndRest();
            else if(quietTime>0||u.canIdle)RestPhrase(ref q,u,turn,abs,dt);
            if(!jump.free&&!hit&&leap&&a==Act.Air&&hold>0){q.grip.x+=4;q.grip.y-=6;}
            // The folded airborne elbow opens again as the feet descend.
            if(!jump.free&&(hold<=0||lastPath!=0)){
                if(a==Act.Air||leap&&a==Act.Turn){
                    float rush=M.Sat(abs/15);
                    q.carry=1;
                    q.angle=16+3*v-4*rush;
                    q.armTop=116+5*v-6*rush;
                    q.armLow=107+9*v-8*rush;
                }else if(a==Act.Dash&&n=="Dash"){
                    q.carry=1;q.angle=3;q.armTop=105;q.armLow=78;
                }
            }
            if(RidingWind(u))WindPose(ref q,u,v,vx);
            // Keep the blade in guard briefly during an attack chain.
            if(jump.free)ShapeJump(ref q,u);
            if(lower){lastPath=0;hold=0;}
            else if(rendHold&&!hit)RendRelease(ref q,.20f-hold);
            else if(hold>0&&!hit&&lastPath!=0)FinishStroke(ref q,a,leap,groundStep);
            else if(hold>0&&!jump.free)q.carry=0;
            if(!hit&&u.clip.Extended&&a!=Act.Bind)CrestLink(ref q,u,leap);
            if(jump.active&&!jump.free)ShapeJump(ref q,u);
            if(a==Act.Bind)RuneHands(ref q,M.Smooth((.93f-q.unwind)/.77f),0,0);
            float previousFold=foldArm;
            BladeFlow(ref q,u,leap,dt,init);
            PlantCuts(ref q,u,turn&&!previousStep&&!steppingCut&&!collecting);
            LookUpCut(ref q,u);
            if(toolStride)GroundFeet(ref q,step,abs);
            if(steppingCut){
                if(pauseStep){
                    q.left=current.left;q.right=current.right;
                    q.lt=current.lt;q.rt=current.rt;q.open=current.open;
                }else GroundFeet(ref q,step,abs);
            }
            if(!leap&&groundStep&&hold>0&&lastPath==0){
                q.angle=32f-3*walkGain-9.5f*(1-walkGain-runGain)-14*runGain;
                q.grip=new V(12f,28f);
            }
            // Give the actual toothed hit priority over the tail of the
            // preceding strike. Equipping the item never triggers this.
            if(u.circlet>0&&leap&&!RidingWind(u))SweepCirclet(ref q,u);
            else if(current.ring>0&&(a==Act.Air||a==Act.Double||a==Act.Glide)&&!RidingWind(u)){
                // Let the spent sword cross the waist in a short projection
                // before relaxing into the jump or trailing glide grip.
                float fold=M.Smooth((Math.Abs(blade-q.angle)-22)/71);
                q.carry*=1-fold;
                q.grip=V.Mix(q.grip,new V(5,21),fold);
            }
            FloatCast(ref q,u,init,dt);
            float core=init?1:M.Response(dt,hit?48:moving?38:a==Act.Land||a==Act.Hard?41:a==Act.Guard?45:a==Act.Double?36:27);
            if(!init&&(a==Act.Seat||a==Act.Music))core=M.Response(dt,33);
            // After the thrust the torso is far ahead of the running hips.
            // Unwind that reach over the first steps without slowing the feet.
            if(groundStep&&!init&&hold>.13f)core=M.Response(dt,24);
            float feet=init?1:M.Response(dt,moving||hit?56:38);
            float hand=init?1:M.Response(dt,hit?55:a==Act.Guard?57:a==Act.Double?41:a==Act.Cast?46:a==Act.LineEnd?32:22);
            if(!init&&(q.song>0||current.song>0))hand=M.Response(dt,43);
            if(!init&&(a==Act.Bind||a==Act.Stagger||before.clip.kind==Act.Bind)){
                hand=M.Response(dt,44);core=M.Response(dt,40);
            }
            if(!init&&interact){
                bool fast=a==Act.ThrowHigh||a==Act.ThrowWall;
                hand=M.Response(dt,fast?112:56);core=M.Response(dt,fast?85:43);
            }
            if(Special&&!init){
                hand=M.Response(dt,skill.snap?125:63);
                core=M.Response(dt,skill.snap?89:44);
                feet=M.Response(dt,skill.snap?83:47);
            }
            if(!init&&u.clip.Extended&&!hit){
                hand=M.Response(dt,a==Act.LungePrep?74:43);
                core=M.Response(dt,a==Act.LungePrep?57:40);
            }
            if(!init&&hit&&u.clip.DownCut){
                core=M.Response(dt,79);feet=M.Response(dt,72);
            }
            if(!init&&jump.free){
                hand=M.Response(dt,hold>0?36:31);
                feet=M.Response(dt,wasStrike?29:38);
                core=M.Response(dt,wasStrike?27:34);
            }
            if(q.ring>0&&!init){
                core=M.Response(dt,91);feet=M.Response(dt,74);hand=M.Response(dt,125);
            }
            if(wet&&!init){
                core=M.Response(dt,water.struck?50:28);
                feet=M.Response(dt,28);hand=M.Response(dt,37);
            }
            // The foot limiter and stop must see the final target exactly once.
            if(holding)HoldFinale(ref q,drawCue,braceWalk,abs);
            bool softStop=grounded&&(holding||a==Act.Brake||a==Act.Rest||a==Act.Turn||a==Act.Chart||groundCut)&&!footStep;
            bool settling=softStop&&(collecting||previousStep);
            if(!softStop)collecting=false;
            if(footStep){
                if(!init)MatchFootSpeed(ref q,abs,dt);
                feet=1;
            }else if(settling){
                CollectFeet(ref q,holding?dt*1.23f:dt,previousStep,holding||groundCut||plantedWeight>0);
                feet=1;
            }
            if(turn&&!leap&&!wet&&!ending){feet=Math.Max(feet,.74f);core=Math.Max(core,.62f);}
            if(ending&&!init){
                core=hand=feet=M.Response(dt,a==Act.Collapse?48:42);
                if(swap&&a!=before.clip.kind)core=hand=feet=1;
            }
            if(hit&&swap&&!init){
                core=M.Response(dt,wasStrike?44:40);
                if(!footStep&&!settling)feet=M.Response(dt,wasStrike?50:40);
            }
            if(!init&&strikeImpact.playing){
                core=M.Response(dt,50);hand=M.Response(dt,60);feet=M.Response(dt,48);
            }
            if(init||hit||!(groundStep||a==Act.Rest||a==Act.Brake||a==Act.Turn||a==Act.Air||
                    a==Act.Double||a==Act.Land||a==Act.Recovery||a==Act.Dash))cutExit=0;
            else if(wasStrike)cutExit=before.clip.Projects?before.clip.route:0;
            if(wasStrike&&!hit&&(Basic(before.clip)||IsRend(before.clip)||before.clip.ChainCut||PounceCut(before.clip))&&previousFold>.68f)cutExit=0;
            if(cutExit==0)leavingCrest=false;
            else if(wasStrike)leavingCrest=before.clip.Extended;
            if(cutExit!=0&&q.carry>0){
                // Recover the extension of a cut before folding into the
                // jump. Legs, lift and both wings still start on this tick.
                float fold=M.Smooth((cutAge+.45f*dt)/.084f);
                // Coming from behind the crown, the jump's relaxed sleeve
                // and the blade can still point in opposite directions.
                // Keep the fencing grip until the point passes vertical.
                if(cutExit==3)fold*=M.Smooth((blade+101)/84);
                q.carry*=fold;
                q.grip=V.Mix(new V(32,9),q.grip,fold);
            }
            if(wasStrike&&!hit){
                current.angle=blade;
                // This is the previous local solution, before the final
                // tilt of the character. It also covers the wheel.
                current.grip=lastWristOffset;
                if((Basic(before.clip)&&!before.clip.Classic)||(IsRend(before.clip)||before.clip.ChainCut||PounceCut(before.clip))&&previousFold>0){
                    current.carry=previousFold;
                    current.armTop=q.armTop+M.Delta(q.armTop,upperBend);
                    current.armLow=q.armLow+M.Delta(q.armLow,foreBend);
                }
            }
            float lastAngle=current.angle;
            if(Special&&skill.stow&&current.carry>0){
                // Choose the short arc when the wrist rises past the horn.
                current.armTop=q.armTop+M.Delta(q.armTop,current.armTop);
                current.armLow=q.armLow+M.Delta(q.armLow,current.armLow);
            }
            if(!init&&before.clip.kind>=Act.SilkRush&&(!Special||!skill.stow)){
                current.armTop=q.armTop+M.Delta(q.armTop,current.armTop);
                current.armLow=q.armLow+M.Delta(q.armLow,current.armLow);
            }
            // Keep the trailing foot in phase with the pelvis as it uncoils.
            // An interrupted launch can plant early on an actual landing.
            if(!init&&(PounceLead(u.clip)||PounceCut(u.clip))){
                if(leap)feet=core;
                else if(current.pounce>.1f)feet=M.Response(dt,83);
            }
            if(!init&&plantedWeight>0&&!turn){
                if(!footStep&&!settling)feet=M.Response(dt,plantedCrest==Crest.Reaper?29:33);
                if(QuickPlant>0)core=M.Response(dt,plantedCrest==Crest.Wanderer?27:31);
            }
            if(a==Act.Hang&&swap&&!init&&before.clip.kind!=Act.Hang)hand=1;
            if(a==Act.Guard&&!init)hand=M.Response(dt,86);
            if(!init&&suspension.active){
                core=M.Response(dt,suspension.inSpell?32:25);
                feet=M.Response(dt,grounded?38:30);
            }
            current.Approach(q,core,feet,hand);
            if(init)current=q;
            if(Special){
                if(!ScenePose){
                    current.page=current.mend=current.song=current.seat=current.gesture=0;
                }
                current.gather=current.unwind=current.glide=current.offer=0;
                current.brace=q.brace;current.bend=q.bend;
                if(!OnWall(u.clip))current.bank=0;
            }else if(wet||ending){
                current.page=current.mend=current.song=current.seat=current.gather=current.unwind=0;
                current.brace=current.bank=current.glide=current.offer=0;
                if(a!=Act.Revive)current.bend=0;
            }else if(interact){
                current.song=current.seat=current.gather=current.unwind=current.glide=0;
                if(a!=Act.ThrowWall)current.brace=current.bank=0;
                if(a!=Act.Chart)current.page=0;
                if(a!=Act.Craft)current.mend=0;
            }else if(!init&&Interaction(before.clip.kind)){
                // A dash, strike or bench cut can arrive without a close clip.
                // Do not carry a page, reel or crouch override into that pose.
                current.page=q.page;current.mend=q.mend;current.gesture=q.gesture;
                current.bend=current.offer=0;
            }
            if(!init&&before.clip.kind==Act.Revive&&a!=Act.Revive)current.bend=q.bend;
            if(!init&&!Special&&before.clip.kind>=Act.SilkRush){
                current.bend=q.bend;current.brace=q.brace;current.bank=q.bank;
            }
            if(hit||a==Act.Cast||a==Act.Guard||a==Act.Seat||a==Act.Music||a==Act.Bind||a==Act.Stagger){
                current.glide=current.brace=current.bank=0;
            }
            if(a!=Act.Bind&&(hit||a==Act.Cast||a==Act.Guard||a==Act.Seat||a==Act.Music||a==Act.Stagger||OnWall(u.clip)))
                current.gather=current.unwind=0;
            if(hit||a==Act.Cast||a==Act.LineEnd||a==Act.Guard||a==Act.Bind||a==Act.Stagger)current.song=0;
            if(ScenePose&&q.song<=0)current.song=0;
            if(ScenePose&&q.page<=0)current.page=0;
            if(ScenePose&&q.mend<=0)current.mend=0;
            if(!init&&before.clip.kind>=Act.Listen&&!ScenePose&&a!=Act.Seat&&a!=Act.Music){
                current.song=current.seat=current.page=current.mend=current.gesture=0;
            }
            if(hit||a==Act.Guard)current.carry=0;
            if(!u.score.linked||hit||leap||!HarvestCue.Supports(a))current.harvestDraw=0;
            if(a!=Act.Stagger&&a!=Act.Salute&&a!=Act.Rally&&a!=Act.Rest)current.raisedGrip=0;
            if(!holding&&!(u.score.waiting&&u.score.Cut(u.clip)))current.guardPlant=0;
            if((a!=Act.Air&&a!=Act.Double&&a!=Act.Glide)||RidingWind(u))current.ring=current.coil=current.fan=current.ringSide=0;
            if(!hit&&!init){
                // A wall hit can finish behind the torso. Pass low on the
                // return to guard so the blade does not cross the horns.
                float arc=q.angle-lastAngle;
                if(leavingCrest||jump.active||Math.Abs(arc)>270)arc=M.Delta(lastAngle,q.angle);
                // The cross-body orbit passes close to the camera axis.
                // Allow a fast angular change only on that projected stroke.
                float rate=q.ring>0?(u.circlet>.78f?1540:4800):a==Act.Guard?2520:Special&&skill.snap?1980:leap?1020:795;
                current.angle=lastAngle+M.Clamp(arc*hand,-rate*dt,rate*dt);
                // Returning through the rear quadrant can take the angle past
                // +/-180. ReleaseCut expects the signed, short representation.
                if(leavingCrest||jump.active||Math.Abs(current.angle)>320)current.angle=M.Delta(0,current.angle);
            }
            if(grounded&&!footStep&&!settling&&!hit&&a!=Act.Dash&&a!=Act.Wall&&a!=Act.Roll){
                if(current.right.y<current.left.y)current.right.y=0;else current.left.y=0;
            }
            attacking=hit;
            PlaceAtWall(u,dt,init);
            Holster(u);
            AirMaterials(u,dt,init,turn,vx);
            WaterMaterials(u,dt,init,turn);
            Secondary(u,dt,init,turn,leap,v,vx,footStep);
            EnvironmentMotion(u,dt,init);
            if(u.clip.InWheel){
                WheelPhase(u,init,swap);
            }else if(ending){
                spin=down.roll;
            }else if(Special){
                spin=skill.roll;
            }else if(wet&&water.rolling){
                // The first two cells enter the current. Cells 2..6 make
                // one complete rotation, even when that section repeats.
                spin=360*M.Sat((u.frame-2)/5);
            }else if(a==Act.Roll){
                spin=(n=="Sprint Backflip"?-360:360)*M.Smooth((raw-.04f)/.78f);
            }else if(Math.Abs(spin)>0.001f){
                spin=M.Turn(spin,0,M.Response(dt,hit?58:26));if(Math.Abs(M.Delta(spin,0))<.1f)spin=0;
            }
            if((hit&&u.clip.wheel==null)||Painted!=null||sidestep||pitch!=0)spin=0;
            ReadBrace(u);
            ReadBreath();
            // Let the hips finish the previous stroke after the shoulder
            // starts the next one. Airborne turns never restart a jump.
            airHip=M.Mix(airHip,jump.twist,init?1:M.Response(dt,jump.active?24:36));
            if(Math.Abs(airHip)<.001f&&jump.twist==0)airHip=0;
            Balance(footStep&&!leap,turn,dt,init);
            Posture(u.clip,holding?braceWalk:groundStep,abs,leap,dt,init);
            Solve(u,init,dt);
            FloorContact(u.clip);
            if(skill.hang>0)SeatOnRing(u);
            if(quietTime>=QuietWait)PlaceBeat();
            if(BackVisible)data.rear.Sample(clock,depthStep,depthWalk,depthTurn,doorLag.x);
            Fly(u,dt,init,turn);
            before=u;started=true;revision++;return true;
        }
        static void Guard(ref Style q,float hold){
            float t=M.Smooth(hold/.16f);
            float unfurl=M.Smooth((.10f-hold)/.10f);
            q.grip=V.Mix(new V(16+13*t,23-10*t),new V(12,30),unfurl);
            q.angle=M.Mix(25-16*t,32,unfurl);
            q.left.x-=9*t;q.right.x+=9*t;
        }
        static void Air(ref Style q,float v,float abs){
            float speed=M.Sat(abs/13);
            q.lean=3+9*speed-4*v;q.look=-q.lean*.55f-7*v;
            q.shift=new V(0,-2-4*v);q.wind=7+13*speed;q.lift=-7*v+4;
            q.angle=18-23*v;q.grip=new V(20+10*v,23-14*v);
            q.left=new V(-28-10*speed,23+5*v);q.right=new V(22,18+12*v);
            q.lt=21+7*speed;q.rt=8-12*v;q.free=-11;q.flare=8-v*4;
        }
        void ReadBreath(){
            float sample=clock*30f;int i=Math.Min(119,(int)sample);
            Mat[] l=data.idle[i],r=data.idle[i+1];
            for(int j=0;j<source.Length;j++)source[j]=Mat.Blend(l[j],r[j],sample-i);
            DrapeTrain();
            order=data.blink[i];
            bool sleep=current.shut>.48f||recoilCloth.blink;
            if(attacking||Math.Abs(current.eye)>.5f||sleep||feeling.intent>.22f||feeling.gold>.04f){
                // Opening the eyelid also requires its bones. Changing attachment
                // visibility alone leaves the pupils under a closed mask.
                order=sleep?1:0;
                int original=sleep?31:0;
                if(sleep||sample>24f&&sample<41f){
                    Mat normal=data.idle[original][nose],moving=source[nose];
                    Mat adjust=Mat.Link(normal.Pos,normal.XY(20,0),moving.Pos,moving.XY(20,0));
                    for(int j=0;j<awake.Length;j++){
                        int ix=awake[j];source[ix]=data.idle[original][ix].Then(adjust);
                    }
                }
            }
            float lidsWeight=Math.Max(feeling.lids,M.Smooth(benchLids/.49f));
            if(order==0&&lidsWeight>.005f)NarrowEyes(lidsWeight);
            stack=data.stacks[order];
        }
    }
}
