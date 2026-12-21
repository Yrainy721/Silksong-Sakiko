using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        public float HoldingDice {get{return skill.dice;}}

        void Resting(ref Style q,Input u,float sit,float page){
            // Use the measured seated spine and feet, including their
            // foreshortening. A desk and a bench do not share a world pivot.
            Bench(ref q,u,Math.Min(.09f,u.dt),!started||before.clip.kind!=activity);
            q.seat=sit;q.page=page;q.song=0;q.mend=0;
            q.shift.y=6*Pulse(sit);q.open=1-.66f*sit;
            q.lean=13*Pulse(sit)+4*page+2*sit;
            q.look=4*Pulse(sit)+9*page+1.3f*M.Wave(clock*.75f);
            q.armTop=M.Mix(118,q.armTop-9*page,sit);
            q.armLow=M.Mix(116,q.armLow-36*page,sit);
            q.flare=5*Pulse(sit)+3*sit;q.wind=2*Pulse(sit);
        }
        void AtHome(ref Style q,Input u,float t,float wave){
            string n=u.clip.name;
            bool bar=n.Contains("Bar"),desk=n.Contains("Desk"),bed=n.Contains("Lay")||n=="Hornet Sit Up";
            bool stand=n.EndsWith("Stand",StringComparison.Ordinal);
            bool chart=n.Contains("Map");
            float page=chart?n.EndsWith("Close",StringComparison.Ordinal)?1-M.Smooth(t):M.Smooth(t):0;
            if(bed){
                float lie=chart?1:n=="Hornet Sit Up"?1-M.Smooth((t-.11f)/.74f):M.Smooth((t-.16f)/.71f);
                Bunk(ref q,u,lie,page);return;
            }
            float sit=desk?stand?1-M.Smooth(t):M.Smooth(t):1;
            Resting(ref q,u,sit,page);
            if(desk){
                float reach=sit*(.72f+.28f*M.Smooth(sit));
                q.lean+=8*reach;q.look+=5*reach;q.skew=-6*reach;
                Arm(ref q,M.Mix(118,54,reach),M.Mix(115,-11,reach),12);
                Palm(21,-13,40,-8,19,reach);
                skill.offset.y=4*reach;
            }else if(bar){
                float turn=chart?1:n.Contains("Back")?1-M.Smooth(t):M.Smooth(t);
                q.glance=turn*.65f;q.skew=5*Pulse(turn);q.wind=3*Pulse(turn);
                TurnWidth=1-.16f*Pulse(turn);q.lean+=2*Pulse(turn);
                skill.offset.y=-2;
            }
        }
        void Bunk(ref Style q,Input u,float lie,float page){
            Resting(ref q,u,1-lie,page);
            q.shut=lie*(1-page);q.look=12*lie+5*page;
            q.lean=9*lie+11*Pulse(lie);
            q.lt=18*lie;q.rt=9*lie;
            q.left=V.Mix(q.left,new V(-10,18),lie);
            q.right=V.Mix(q.right,new V(12,23),lie);
            q.shift.y=-2*lie;q.flare=4*lie;
            q.armTop=M.Mix(q.armTop,75-22*page,lie);
            q.armLow=M.Mix(q.armLow,5-34*page,lie);
            // Map and hands stay attached while she reclines.
            skill.roll=-78*lie;skill.contact=lie;skill.restHeight=61;
            if(page<.01f)Palm(13,-6,12,-15,-63,lie);
        }
        void WakeOnShip(ref Style q,Input u,float t,float wave){
            string n=u.clip.name;
            if(n=="Hornet Interrupted"){
                float hit=Pulse((u.frame+.34f)/3),settle=1-M.Smooth(u.frame/3);
                AtKnee(ref q,.58f+.27f*hit,18-28*hit,7-15*hit);
                q.shut=.8f*hit;q.look-=8*(1-settle);
                q.shift.y+=1.6f*wave;q.wind=10*hit+3*wave;q.flare+=10*hit;
                Palm(20,-11,30,-29+9*hit,-38,.82f);return;
            }
            float lie=n=="Hornet Sleep"?1:1-M.Smooth((t-.04f)/.66f);
            Bunk(ref q,u,lie,0);
            if(n!="Hornet Sleep"){
                float rise=M.Smooth((t-.62f)/.38f);
                q.seat*=1-rise;q.lean+=12*Pulse(rise);q.shut=lie;q.wind+=5*rise;
                q.armTop=M.Mix(q.armTop,118,rise);q.armLow=M.Mix(q.armLow,116,rise);
            }
        }
        void DiceThrow(ref Style q,Input u,float t,float wave){
            bool stool=u.clip.stage=="Tavern Dice Game Anim";
            string n=u.clip.name;
            bool enter=n.EndsWith("Start",StringComparison.Ordinal);
            bool leave=n=="Hornet Kneel End"||stool&&n=="Hornet Game End";
            bool fling=n=="Hornet Throw",roll=n.Contains("Roll"),special=n.Contains("Special");
            bool pick=n=="Hornet Pickup"||n=="Hornet Take Dice";
            float low=enter?M.Smooth(t):leave?1-M.Smooth(t):1;
            float grab=pick?Pulse(t):0;
            float shake=roll?wave*(special?1.42f:1):0;
            float snap=fling?Pulse((u.frame+.05f)/4.3f):0;
            float recover=fling?Lead(u):0;
            if(stool){
                Resting(ref q,u,low,0);
                skill.offset.y=-18*low;
            }else{
                AtKnee(ref q,low,13,6);
                skill.offset.y=40*low;
            }
            q.lean+=13*grab+9*snap+2*shake;
            q.look+=3*grab-4*snap-1.6f*shake;
            q.shift.x+=4*grab+4*snap;q.skew+=8*snap-6*shake;
            q.flare+=6*snap;q.wind+=5*snap;skill.snap=fling;
            float upper=74+8*shake-7*grab-54*snap+7*recover;
            float lower=-24+16*shake+67*grab+28*snap+46*recover;
            Arm(ref q,M.Mix(117,upper,low),M.Mix(115,lower,low),13);
            Palm(21,-7,32,7+3*grab,39,low*.81f);
            // The scene supplies the thrown dice after release.
            skill.dice=pick?M.Smooth((t-.4f)*4):roll||n=="Hornet Dice Idle"?1:
                       fling?1-M.Smooth((u.frame-1.38f)/.72f):0;
        }
        void BellSeat(ref Style q,Input u){
            // Both hands rest on the lap. Nothing to reach for in this seat.
            Resting(ref q,u,1,0);
        }
        void Peak(ref Style q,Input u){
            float f=u.frame;
            float low=M.Smooth(f/2),gaze=M.Smooth((f-6)/2);
            AtKnee(ref q,low,23-14*gaze,13-34*gaze);
            q.wind=14+4*M.Wave(clock*1.25f);
            q.lift=6+5*gaze;q.eye=1-1.87f*gaze;
            Arm(ref q,110-14*low,109-63*low-14*gaze,11);
            Palm(18,-6,27,8-6*gaze,47,low);
        }
    }
}
