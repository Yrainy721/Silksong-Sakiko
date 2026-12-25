namespace Sakiko.Live {
    // Witch's two lashes are not reflections. Each one contains a broad
    // rear loop, a narrow forward hook and a much shorter departing ribbon.
    // Coordinates are in the hero plane, with the native emitter offset and
    // normal scale already included. Time is measured in the light's cells.
    internal static class BriarArc {
        // Column order: tick, tip X, tip Y, derivative X/Y per cell.
        // Keep the vertical velocity at each X extremum. Independently
        // stopping both axes there makes a fast slash read as a jab.
        static readonly float[] rising={
            0,89,69,0,0,       .67f,103,8,-5,-114, 1.37f,51,-70,-125,-65,
            2.12f,-51,-81,-116,32,   2.72f,-89,-35,-55,68,
            // SlashEffectAlt, 3: hook behind the skirt, then cross below.
            2.98f,-109,-20,-145,33,  3.18f,-154,22,0,293,
            3.37f,-115,56,368,103,   3.62f,-16,70,484,0,
            3.90f,112,59,408,-68,    4,151,51,355,-94,
            // 4: trace the bulging tip, then the upper seam towards her.
            4.23f,225,30,271,-124,   4.40f,258,-3,0,-277,
            4.57f,217,-39,-400,-131, 4.77f,136,-53,-405,0,
            // 5: the visible tail has already retracted behind the face.
            5,45,-44,-333,42,        5.23f,-22,-35,-267,24,
            5.48f,-75,-34,-99,-11,   5.72f,-85,-43,0,-49,
            6.15f,-47,-66,124,-36,   6.48f,1,-74,149,0,
            6.94f,66,-49,117,94,     7.45f,96,21,0,133,
            7.9f,89,69,0,0
        };
        static readonly float[] falling={
            0,89,69,0,0,      .75f,64,77,-55,11,    1.49f,5,81,-97,0,
            2.21f,-62,63,-80,-48,    2.79f,-82,17,-30,-73,
            // SlashEffect, 3: the second cut starts behind the head.
            2.98f,-94,3,-119,-84,    3.16f,-124,-36,0,-343,
            3.35f,-93,-79,299,-143,  3.64f,-7,-101,347,0,
            3.93f,95,-74,343,140,    4,119,-64,329,130,
            // 4: lower, rounder tip than the first stroke.
            4.26f,216,-10,358,208,   4.42f,260,32,0,289,
            4.58f,209,55,-391,76,    4.81f,122,66,-387,0,
            // 5: let the low return clear the hem before easing the arm.
            5,51,61,-349,-53,        5.26f,-39,39,-322,-95,
            5.53f,-108,18,-114,-30,  5.70f,-115,19,0,38,
            6.16f,-75,54,132,72,     6.61f,-8,76,140,22,
            7.14f,53,78,85,-8,       7.9f,89,69,0,0
        };
        static V Trace(float[] curve,float tick){
            int i=0;
            while(i+10<curve.Length&&tick>curve[i+5])i+=5;
            float dt=curve[i+5]-curve[i],t=M.Sat((tick-curve[i])/dt),u=1-t;
            V a=new V(curve[i+1],curve[i+2]),b=new V(curve[i+6],curve[i+7]);
            V v=new V(curve[i+3],curve[i+4]),w=new V(curve[i+8],curve[i+9]);
            return V.Mix(a,b,t*t*(3-2*t))+(v*u-w*t)*(dt*t*u);
        }
        internal static void Guide(Clip c,Reach gear,ref Stroke edge){
            if(c.crest!=Crest.Witch||(c.route!=1&&c.route!=2))return;
            float t=edge.tick;
            V tip=Trace(c.route==1?rising:falling,t);
            // The live emitter, including Longneedle, stretches around its
            // own pivot. Retire that stretch before the grip folds at rest.
            float scale=M.Smooth((t-1.8f)/1.13f)*(1-M.Smooth((t-5.55f)/1.0f));
            V offset=tip+c.position*64;
            edge.plain=tip;
            edge.point=tip+(new V(offset.x*gear.axes.x,offset.y*gear.axes.y)+gear.shift)*scale;
            edge.pressure=M.Smooth((t-2.28f)/1.22f)*(1-M.Smooth((t-4.56f)/1.36f));
        }
    }
}
