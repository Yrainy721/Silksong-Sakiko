using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        void HighLeap(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;
            bool aim=n=="Super Jump Antic",cast=n=="Super Jump Throw",wait=n=="Super Jump Throw Wait";
            bool coil=n=="Super Jump Jump Antic",rise=n=="Super Jump Loop",roof=n.Contains("Hit Roof");
            bool airborneCancel=n=="Super Jump Loop Cancel",cancel=n.Contains("Cancel");
            // The game draws the tether. Track the hand on the way out
            // and let the legs follow only after the movement begins.
            float pull=aim?Lead(u):cast||wait?1:coil?1-M.Smooth(t):0;
            float reach=cast?M.Smooth((u.frame+.15f)/2.55f):wait||coil||rise?1:
                n=="Super Jump Catch Cancel"||airborneCancel?1-M.Smooth(t):0;
            float brace=coil?Pulse(t):0,shock=roof?Pulse(.12f+.88f*t):0;
            float loose=n=="Super Jump Fall"?1:airborneCancel?M.Smooth(t):roof?M.Smooth(t):0;
            float fast=rise?1:coil?M.Smooth((t-.64f)/.36f):airborneCancel?1-M.Smooth(t):0;
            if(cancel&&!airborneCancel)pull=1-M.Smooth(t);
            skill.stow=true;skill.snap=cast||coil||roof||cancel;
            q.shift=new V(-2*pull,9*pull+14*brace-6*fast+9*shock);
            q.lean=5*pull-11*reach+14*shock+9*loose;
            q.look=-17*pull-11*reach+15*shock+6*loose;q.shut=shock;
            q.lift=3-15*fast+17*shock+12*loose;q.wind=5+4*wave*fast+9*loose;
            q.flare=4+7*pull-3*fast+18*shock+9*loose;q.skew=6*pull-4*reach+6*shock;
            Arm(ref q,111-61*pull-119*reach+42*pull*reach-18*fast-33*shock,
                108-137*pull-195*reach+122*pull*reach-13*fast-132*shock,14);
            Palm(18,-14-9*reach,33-14*shock,-12-25*reach-12*shock,-19-32*reach,
                Math.Max(reach,Math.Max(shock,loose)));
            if(sky){
                q.left=new V(-17-8*loose-6*shock,14-8*fast+24*shock+9*loose);
                q.right=new V(15+12*shock,19-6*fast+19*shock+5*loose);
                q.lt=29+14*fast;q.rt=9+18*fast-12*shock;
            }else Plant(ref q,10*pull+6*brace,9*pull,9*pull+14*brace);
        }
        void HangFromRing(ref Style q,Input u,float t,float wave){
            string n=u.clip.name;bool rail=n=="Ring Grab Rail",turn=n=="Ring Turn",eject=n=="Ring Eject";
            bool catchRing=rail||n=="Ring Grab Hornet",drop=n=="Ring Drop Impact";
            float f=u.frame;
            float impact=catchRing?Pulse(f/(rail?11:10)):drop?Pulse(f/4):0;
            float turnOver=turn?Pulse(f/4):0;
            float release=eject?M.Smooth((t-.15f)/.85f):0;
            float sight=n.Contains("Look")?(n.Contains("Up")?-1:1)*(n.Contains("End")?1-M.Smooth(f):M.Smooth(f)):0;
            float sway=wave*4.3f+impact*(rail?20:13)-turnOver*11+M.Clamp(u.vx*u.face,-16,16)*.43f;
            skill.stow=true;skill.snap=true;skill.hang=release<=.01f?1:1-release;
            TurnWidth=1-.21f*turnOver;
            q.lean=-4-sway*.54f+7*release;q.look=13*sight-5- .48f*q.lean;
            q.skew=sway;q.shift=new V(0,4*impact);q.wind=8+sway*.65f;
            q.flare=5+8*impact+12*release;q.lift=3+6*impact+7*release;
            q.left=new V(-20-sway,13+10*impact+7*release);
            q.right=new V(11-sway,18+8*turnOver+12*impact+12*release);
            q.lt=24+4*wave;q.rt=15-5*wave;
            // The near (sword) glove balances low on the outer side.
            // The bare hand takes the load and completely releases the hem.
            Arm(ref q,128-.52f*sway-13*release,106+7*impact-20*release,19);
            q.look-=5*(1-release);
            q.lean-=4*(1-release);
            Palm(32+1.7f*wave,-37+2*impact,42,-57+4*impact+30*release,-72+40*release,1);
            skill.palmOpen=release>.01f;
        }
        public bool OnRing {get{return activity==Act.Hang&&!skill.palmOpen;}}
        public V RingGrip {get{return FreeHand+new V(4.8f,-9.2f);}}
        public float RingTilt {get{return skill.rimSlope;}}
        void SeatOnRing(Input u){
            // Align the visible finger curl, not the wrist or ring centre.
            // Offsets are applied in character space before the turn squeeze.
            V rim=u.ringBound?u.rim:new V(22,28);
            skill.rimSlope=u.ringBound?u.rimSlope:-32;
            V h=RingGrip;
            skill.offset=(new V(rim.x/TurnWidth-WallShift,rim.y-Dip-BodyOffset)-h)*skill.hang;
        }
        void Evade(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;
            if(OnWall(u.clip)){
                WallContact(ref q,u,wave);q.look-=6;q.lift-=4;return;
            }
            bool jump=n=="Scuttle Jump"||n=="Scuttle Vault",launch=n=="Shuttlecock";
            bool start=n=="Scuttle Start"||n=="Shuttlecock Antic",turn=n=="Scuttle TurnToLoop";
            bool fall=n=="Scuttle Fall",stop=n=="Scuttle End";
            float enter=start?M.Smooth(t):stop?1-M.Smooth(t):1;
            float tuck=jump?1-.45f*Lead(u):launch?.17f+.09f*wave:fall?.44f:0;
            float pivot=turn?Pulse(u.frame/4):0;
            skill.snap=true;
            if(sky){
                q.left=new V(-42+12*tuck,18+10*tuck-7*wave);
                q.right=new V(14-15*(launch?1:0),24+14*tuck+7*wave);
                q.lt=37+7*wave;q.rt=-2+15*tuck;
            }else{
                float stepWave=wave*enter;
                q.left=new V(NearSole-11*enter-12*stepWave,10*Math.Max(0,stepWave));
                q.right=new V(FarSole+12*enter+12*stepWave,10*Math.Max(0,-stepWave));
                q.shift.y=(16-2*wave)*enter+6*pivot;q.open=1-enter;
            }
            q.lean=(launch?23:fall?7:17)*enter-8*pivot;q.look=-q.lean*.57f-6*tuck;
            q.wind=17*enter+4*wave;q.lift=(fall?12:launch?-8:5)*enter;q.flare=9*enter+4*tuck;
            q.skew=9*wave*enter;q.free=-13*enter;TurnWidth=1-.19f*pivot;
            Arm(ref q,118-25*enter,118-54*enter,23-17*enter-8*tuck);
        }
        void Boarding(ref Style q,Input u,float wave){
            // Two travel entrances and the beastling descent. The world path
            // belongs to the game. Only gather the legs and tip the chest.
            bool land=u.clip.name=="Somersault Pin Drop";
            bool hop=u.clip.name=="Hop To Somersault";
            float rise=land?1:Lead(u);
            float fall=land?Lead(u):0;
            float tuck=land?0:Pulse(rise);
            float effort=hop?.83f:1;
            float floatBeat=wave*rise;
            skill.stow=true;
            q.shift=new V(2*tuck,2*(1-rise)-3*tuck);
            q.lean=4+6*tuck+2*rise+3*fall;
            q.look=-5-6*tuck+2*rise+10*fall;
            q.eye=-.7f+.9f*fall;
            q.skew=-4*tuck+3*rise-3*fall;
            q.left=new V(-17-9*rise-6*tuck+5*fall,6+13*rise+11*tuck-8*fall+1.4f*floatBeat);
            q.right=new V(8+10*rise-3*tuck,6+23*rise+12*tuck-13*fall-1.2f*floatBeat);
            q.lt=9+18*rise+8*tuck-10*fall;q.rt=3+8*rise-7*tuck+2*fall;
            q.wind=4+7*rise+5*tuck+1.2f*floatBeat;
            q.lift=-8*tuck-3*rise+16*fall;q.flare=4+8*rise+6*tuck+2*fall;
            Arm(ref q,115-13*rise-9*tuck*effort,101-31*rise-19*tuck*effort+12*fall,17);
            // Keep the far fingers on the lace throughout the lift and drop.
            q.free=-17*rise-16*tuck+11*fall;
        }
    }
}
