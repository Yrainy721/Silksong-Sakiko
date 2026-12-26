using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Depth is a displacement of the entire drawing. Keeping it separate
        // from hip compression preserves limb lengths during submersion.
        struct WaterState {
            public bool spa,rolling,struck;
            public float line,depth,pace,bank,entry,eddy,brace,release;
            public float handAngle,look,span,arm,lag;
            public V elbow,palm;
            public Swing roots,tips,crown,rim,drag,trail,surge;
            public float hair,ends,belt,lace,side,wake,swell;
        }
        WaterState water;
        public bool Wading {get{return activity==Act.Water;}}
        public bool Spa {get{return Wading&&water.spa;}}
        public float SurfaceLimit {get{return water.line;}}
        public float Dip {get{return water.depth;}}

        void Wade(ref Style q,Input u,float dt,bool init){
            Clip c=u.clip;
            string n=c.name;
            bool spa=n.StartsWith("Spa ",StringComparison.Ordinal);
            bool plunge=n=="Surface In"||n=="Spa Surface In";
            bool rise=n=="Surface InToIdle"||n=="Spa Surface InToIdle";
            bool turn=n=="Surface TurnToSwim"||n=="Spa Surface TurnToSwim"||n=="Swim Dash Turn";
            bool forward=n=="Surface IdleToSwim"||n=="Spa Surface IdleToSwim";
            bool bonk=n=="Swim Dash Bonk",dash=n=="Swim Dash"||n=="Swim Dash Turn";
            bool recover=n=="Surface Current In Recover",roar=n=="Surface Roar Lock";
            bool tumble=n=="Surface Current In Tumble"||n=="Surface Current In Tumble Loop";
            float f=u.frame;
            V bounds=c.WaterBounds(f);
            water.spa=spa;water.rolling=tumble;water.struck=bonk||roar;
            water.line=spa?bounds.y+1:0;

            // The lead-in to a swimming cycle occurs only once. In particular
            // the regular step loops from cell 3, the turn from cell 2.
            float phase=c.repeat==255?0:Math.Max(0,f-c.repeat)/(c.Count-c.repeat);
            float go=forward||dash||turn?M.Smooth((f+.42f)/(c.repeat+.3f)):0;
            float bank=turn?Pulse((f+.16f)/2.16f):0;
            float sprint=dash?go:0;
            float quiet=spa?.66f:1;
            float push=go*quiet;
            float fold=tumble?M.Smooth((f+.25f)/2.1f):recover?1-M.Smooth((f+.18f)/4.7f):0;
            float shock=bonk?1:roar?.82f+.18f*(1-M.Smooth(f)):0;
            float enter=plunge?M.Smooth((f+.12f)/2.14f)*(1-M.Smooth((f-2.8f)/(c.Count-2.9f))):0;
            float breakSurface=rise?1-M.Smooth((f+.06f)/2.83f):0;
            float w=spa?M.Wave(clock*.5f):M.Wave(clock*.75f);
            float drift=M.Wave(clock*.5f-.14f);
            float tread=rise?(7+f)*.1f:recover?(2+f)*.1f:phase;
            float bob=spa?1.85f*w:2.2f*M.Wave(tread-.09f);
            float drive=M.Cos(phase-.06f),sweep=M.Wave(phase-.06f);
            // Base Y follows the original body, including the deep dip on
            // entry and the recovery cells shared with Surface Idle.
            float depth=plunge?M.Clamp(96+bounds.x,0,68):
                tumble?M.Clamp(.5f*(bounds.x+bounds.y),24,98):
                recover?Math.Max(0,.52f*(bounds.x+bounds.y)):0;
            if(dash&&!turn&&f<3)depth=23*Pulse((f+.03f)/2.93f);
            if(init)water.depth=depth;
            else water.depth=M.Mix(water.depth,depth,M.Response(dt,tumble?26:34));
            water.entry=enter;water.eddy=fold;water.bank=bank;water.brace=shock;
            water.pace=push*(.62f+.38f*sprint);
            water.look=spa?319+54*go:377+84*go+29*sprint;
            water.look+=39*bank-53*fold-45*shock;
            water.span=18.1f-2.1f*go+1.8f*bank+1.1f*sweep*push;

            // The hero wades upright. Keep both feet below the hips, with
            // a short alternating step and a small weight shift. The active
            // surface clip still owns the entry, current and impact timings.
            float travel=push*(1-.29f*sprint);
            float tuck=M.Sat(fold+.76f*enter+.62f*shock);
            float pace=travel*(1-.72f*bank);
            float stride=drive*pace;
            float liftL=Math.Max(0,sweep)*pace,liftR=Math.Max(0,-sweep)*pace;
            float drag=M.Clamp(.52f*push+.27f*sprint+.21f*water.side,0,1);
            float sway=quiet*drift*(1-.5f*drag);
            q.shift=new V(-1.3f*drag+.95f*sway-2.6f*shock,
                (spa?5:2)+.58f*bob*(1-.74f*shock)+3*enter-3*breakSurface-.9f*(liftL+liftR));
            q.lean=(spa?-1.4f:1.2f)+3.3f*push+4.8f*sprint+1.1f*stride
                +6*enter-4*breakSurface-4*bank-14*shock+13*fold;
            q.look=-.78f*q.lean+(spa?-2.8f:1)+w+6*enter-4*breakSurface-4*shock+8*fold;
            q.eye=-.36f*go+.33f*enter-.64f*shock;
            q.glance=.12f*go-.47f*bank-.32f*shock;
            q.skew=1.9f*stride+1.4f*push+1.8f*sprint-5*bank-6*shock+5*fold;
            q.shut=M.Sat(enter*1.32f+fold+.9f*(bonk?1:0));
            if(spa&&!turn&&!forward&&!plunge&&!rise)
                q.shut=M.Smooth((M.Cos(clock*.25f-.46f)-.71f)/.22f);
            q.wind=1.4f+5.4f*push+3.4f*sprint+3*fold;
            q.lift=1.5f+3*enter+1.4f*w;q.flare=4+3.6f*enter+1.9f*w;
            q.open=.93f-.33f*pace;
            q.left=new V(NearSole+5*pace+12*stride-3*drag,1+9*liftL+3*sprint);
            q.right=new V(FarSole-4*pace-12*stride-3*drag,1+9*liftR+3*sprint);
            q.left=V.Mix(q.left,new V(-29,41),tuck);
            q.right=V.Mix(q.right,new V(18,35),tuck);
            q.lt=1+9*liftL+2*drag+24*tuck;q.rt=1+9*liftR+2*drag+19*tuck;

            // Shoulders swing opposite the stepping leg. Filter the same
            // contact cycle twice so the wrist trails the elbow without
            // resetting an oscillator on a turn, stop or loop boundary.
            float alternate=pace*(drive*.985f+sweep*.17f)*(1-.47f*sprint)*(1-tuck);
            if(init||before.clip.kind!=Act.Water||tumble||bonk||roar){
                water.arm=water.lag=0;
            }
            water.arm=M.Mix(water.arm,alternate,M.Response(dt,turn?27:38));
            water.lag=M.Mix(water.lag,water.arm,M.Response(dt,24));
            float shoulderBeat=water.arm*(1-tuck),wristBeat=water.lag*(1-tuck);
            q.carry=1;q.angle=19;
            q.armTop=111+3*sway+8*drag+3*bank+7.1f*shoulderBeat;
            q.armLow=87+2.7f*quiet*w+10*drag+6.7f*wristBeat+2*bank;
            q.armTop=M.Mix(q.armTop,116+19*shock,tuck);
            q.armLow=M.Mix(q.armLow,6-16*shock,tuck);
            water.elbow=new V(22.5f-2.4f*drag-.7f*sway+2.05f*shoulderBeat,
                -9.5f+.7f*w-.8f*bank-.5f*shoulderBeat);
            water.palm=new V(29.5f-4.8f*drag-1.1f*sway+1.95f*shoulderBeat+2.25f*wristBeat,
                10.6f+.65f*w-1.2f*bank-.85f*wristBeat);
            water.handAngle=62+2.7f*sway+7*drag-3.1f*wristBeat;
            water.elbow=V.Mix(water.elbow,new V(20,-11),tuck);
            water.palm=V.Mix(water.palm,new V(22,-23-3*shock),tuck);
            water.handAngle=M.Turn(water.handAngle,-46,tuck);
        }

        // The supplied relaxed glove and bare hand have independent palm
        // shapes and thumb sides. Their vertices are bound to their own
        // wrist in the bank. Aim each palm down the solved forearm, with a
        // little flexion under gravity and only a slight curl at the tips.
        void OpenHandMesh(bool near){
            V root=pose[near?hand:skirtHand].Pos;
            V joint=pose[near?fore:farFore].Pos;
            float along=(root-joint).Bearing;
            if(!near){
                // Slide the broad lace cuff onto the sleeve, away from
                // the exposed fingertips. Never move the wrist itself.
                V back=V.Ray(along,-2.65f);
                pose[data.cuffBone].x+=back.x;pose[data.cuffBone].y+=back.y;
            }
            float roll,curl;
            if(near&&OpenThrow){
                roll=along-3;curl=.11f;
            }else if(StormHands){
                // Thumb sides are authored separately. Keep the fingers
                // aligned with the forearm, independent of water and gravity.
                roll=along+(near?-5:5);
                curl=near?.12f:.10f;
            }else{
                float relax=1-M.Sat(water.eddy+water.entry+water.brace);
                float hang=90+spin+(near?5:-4)+3*water.side;
                roll=M.Turn(along,hang,.56f*relax)+1.35f*relax*M.Wave(clock*.75f+(near?.38f:.23f));
                curl=.22f+.055f*water.pace+.07f*(1-relax);
            }
            V axis=V.Ray(roll,Scale),across=new V(-axis.y,axis.x)*(near?-1:1);
            // In the burst the bare palm turns out. Reverse the thumb side
            // around the wrist-to-fingers axis, leaving the cuff and reach fixed.
            // Facing is applied later by Stage, never mirror here a second time.
            if(!near&&StormHands)across=across*(-1f);
            for(int j=0;j<6;j++){
                int id=near?62+j:j==0?0:6+j;
                Layer part=data.layers[id];
                bool thumb=near?j==0:j==5;
                for(int i=0;i<part.xy.Length;i++){
                    Bind local=part.binds[part.points[i].start];
                    float beyond=Math.Max(0,local.x-17);
                    float bend=M.Smooth(beyond/26);
                    float x=local.x*.91f-beyond*curl*(.5f+.5f*bend);
                    float y=local.y*(.84f-.16f*bend)+(thumb?-.9f:1.3f*bend);
                    part.xy[i]=root+axis*x+across*y;
                }
            }
        }
    }
}
