using System;
namespace Sakiko.Live {
    // Normalised local foreground registration (pixels, Y down). The same
    // composite cell is reused by look-return and cancelled charges.
    internal struct CarryCell {
        public int plate,x,y;
        CarryCell(int p,int dx,int dy){plate=p;x=dx;y=dy;}
        public static bool IsRescue(Clip c){
            return c.kind==Act.Abyss&&c.name!="Hornet Catch"&&c.name!="Hornet Entry Fall";
        }
        public static bool Resolve(Clip c,int i,out CarryCell cell){
            cell=new CarryCell();
            if(!IsRescue(c)||i<0||i>=c.Count)return false;
            string key=c.names[i];
            if(key=="ll_superjump_start0009"){cell=new CarryCell(10,0,0);return true;}
            if(key.StartsWith("LL_hornet_look_back",StringComparison.Ordinal)){
                cell=new CarryCell(0,-5,-9);return true;
            }
            const string prefix="LL_superjump00";
            if(!key.StartsWith(prefix,StringComparison.Ordinal)||key.Length!=prefix.Length+2)return false;
            int j=(key[prefix.Length]-'0')*10+key[prefix.Length+1]-'0';
            if(j<0||j>31)return false;
            if(j<5){
                switch(j){
                    case 0:cell=new CarryCell(10,0,0);break;
                    case 1:cell=new CarryCell(10,0,-1);break;
                    case 2:cell=new CarryCell(10,-3,-3);break;
                    case 3:cell=new CarryCell(10,-4,-11);break;
                    case 4:cell=new CarryCell(0,5,3);break;
                }
            }else if(j<11)cell=new CarryCell(0,-5,-9);
            else if(j<21)cell=new CarryCell(j-11,0,0);
            else if(j<26)cell=new CarryCell(9,1,5);
            else if(j<29)cell=new CarryCell(9,3,j==26?10:j==27?14:20);
            else cell=new CarryCell(6,-2,21);
            return true;
        }
    }
}
