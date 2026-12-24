using UnityEngine;
using static HallKit;
using static ConcoursePlan;

public sealed partial class Longxiangqiao
{
    readonly HallKit kit;
    static readonly int[] Both={-1,1};
    const string Tile="B8B8B5", Ink="152433", Copper="C4A87E", Slate="6E7F89";
    public Longxiangqiao(HallKit model)
    {
        kit=model;
        Shell();
        foreach(float z in Columns)Column(z);
        foreach(var b in Banks)Gates(b);
        foreach(int s in Both){
            Unpaid(s);
            Platforms(s);
            Desk(s);
        }
        Lift();
        kit.Bake();
    }

    void Slab(float x,float z,float w,float depth)
    {
        kit.Box(Tile,x,-.09f,z,w,.18f,depth,Stone,Floor);
    }
    void Shell()
    {
        // Openings at both stairwells, not painted rectangles.
        Slab(0,0,24,14.4f);
        foreach(int s in Both){
            Slab(0,s*26.65f,24,22.7f);
            foreach(int a in Both)Slab(a*7.36f,s*11.25f,9.28f,8.1f);
            kit.Box(Ivory,s*12.12f,2,0,.24f,4,76,Wall);
            kit.Box(Edge,s*11.975f,.123f,0,.05f,.246f,76,Metal);
            kit.Box(Red,s*11.976f,2.86f,0,.05f,.105f,76,Glow);
            kit.Box(Steel,s*11.96f,3.52f,0,.08f,.95f,76,Metal);
            kit.Box(Ivory,0,2,s*38.05f,24,4,.1f,Wall);
            // Media ribbon facing the paid concourse.
            foreach(int part in Both) {
                float z=part*12.1f;
                kit.Box(Charcoal,s*11.938f,1.62f,z,.1f,2.18f,11.4f,Metal);
                kit.Panel(kit.lake,s*11.877f,1.62f,z,11.22f,2.02f,s*90);
                kit.Text("西 湖    /    HANGZHOU",s*11.84f,2.19f,z,.26f,s*90,Ink);
                kit.Box("BA2936",s*11.76f,.86f,part*5,.44f,1.72f,1.3f,Metal);
                kit.Box("851E2E",s*11.52f,.86f,part*5,.02f,1.42f,1.07f);
                kit.Text("消火栓",s*11.493f,1.1f,part*5,.17f,s*90);
                kit.Text("HYDRANT",s*11.493f,.83f,part*5,.1f,s*90);
                kit.Box(Black,s*11.95f,1.88f,part*24.3f,.09f,.85f,3);
                kit.Text("龙翔桥",s*11.88f,2,part*24.3f,.32f,s*90);
                kit.Text("Longxiangqiao",s*11.88f,1.67f,part*24.3f,.145f,s*90);
            }
            kit.Box("626C76",s*11.65f,.002f,0,.46f,.004f,76);
            kit.Box("826C50",s*10.98f,.002f,0,.06f,.005f,76);
            foreach(int a in Both){
                kit.Box("737A7D",0,.002f,s*(21+a*1.06f),24,.004f,.14f);
                kit.Box("988370",0,.002f,s*(21+a*1.21f),24,.004f,.035f);
            }
        }
        // Long strips, recessed air slots and ceiling baffles remain above the sightline.
        kit.Box("C9C7C2",0,4.04f,0,24,.14f,76,Roof,Overhead);
        for(int k=-5;k<=5;k++){
            float x=k*2.17f;
            kit.Box(Edge,x,3.946f,0,.32f,.076f,76,Metal,Overhead);
            kit.Box("FFF8E5",x,3.897f,0,.205f,.027f,76,Glow,Overhead);
            if(k%2!=0){
                for(int i=0;i<3;i++)kit.Box(Ink,x+.58f+i*.075f,3.94f,0,.045f,.076f,76,0,Overhead);
            }
            for(int z=-36;z<=36;z+=3)kit.Box("666766",x,3.872f,z,.3f,.027f,.04f,Metal,Overhead);
        }
        for(int z=-37;z<38;z+=6){
            kit.Box("CEC2B0",0,3.842f,z,24,.11f,.16f,Metal,Overhead);
            foreach(int s in Both){
                kit.Rod("E8ECEB",s*3.24f,3.78f,z,.3f,.095f,0,Overhead);
                kit.Rod(Charcoal,s*3.24f,3.72f,z,.17f,.08f,0,Overhead);
            }
        }
    }

    void Column(float z)
    {
        kit.Box("EBE5D8",0,2,z,1.08f,4,1.08f,Wall);
        kit.Box(Steel,0,.16f,z,1.16f,.32f,1.16f,Metal);
        kit.Box(Black,0,1.65f,z,1.13f,2.56f,1.13f);
        kit.Box(Copper,0,3.02f,z,1.16f,.08f,1.16f,Metal);
        kit.Box("DEDBD4",0,3.8f,z,1.38f,.3f,1.38f,Metal,Overhead);
        foreach(int face in new[]{0,90,180,270}){
            Vector3 axis=Quaternion.Euler(0,face,0)*Vector3.back;
            kit.Panel(kit.lake,.572f*axis.x,1.65f,z+.572f*axis.z,1.045f,2.43f,face);
            kit.Text("龙翔桥",.585f*axis.x,2.48f,z+.585f*axis.z,.217f,face,Ink);
            kit.Text("Longxiangqiao",.585f*axis.x,2.23f,z+.585f*axis.z,.111f,face,Ink);
        }
        kit.Contact(0,z,2.75f,2.75f);
    }

    // A double-sided hanging sign. Its dark housing is legible against both the
    // bright ceiling and media wall. Text and panels disappear in cutaway mode.
    void Hanger(float x,float z,int front,float width,string cn,string en,bool entry)
    {
        int yaw=front==1?180:0;
        foreach(int s in Both)
            kit.Rod(Edge,x+width*.39f*s,3.67f,z,.038f,.52f,Metal,Overhead);
        kit.Box(Black,x,3.015f,z,width,.82f,.14f,0,Overhead);
        kit.Box(Steel,x,3.434f,z,width,.035f,.165f,Metal,Overhead);
        kit.Box(Steel,x,2.596f,z,width,.035f,.165f,Metal,Overhead);
        float badge=x+front*(width*.5f-.49f);
        kit.Box(entry?Red:Yellow,badge,3.015f,z+.077f*front,.68f,.67f,.012f,Glow,Overhead);
        kit.Text(entry?"1":"↑",badge,3.035f,z+.096f*front,.47f,yaw,entry?White:Black);
        kit.Text(cn,x-front*.38f,3.137f,z+.098f*front,.305f,yaw,entry?White:Yellow);
        kit.Text(en,x-front*.38f,2.83f,z+.098f*front,.15f,yaw);
    }

    void Gates(Bank b)
    {
        int s=b.side,e=b.east;
        float z=b.Z;
        for(int i=0;i<=b.Count;i++){
            float x=b.Post(i);
            kit.Box(Steel,x,.503f,z,Body,1.006f,1.54f,Metal);
            kit.Box(Edge,x,.083f,z,.186f,.166f,1.55f,Metal);
            kit.Box(Charcoal,x,1.025f,z,.182f,.071f,1.55f);
            kit.Box("CBD8DB",x,1.065f,z,.144f,.013f,1.42f,Metal);
            foreach(int a in Both){
                kit.Box(Black,x,1.083f,z+a*.53f,.156f,.031f,.33f);
                kit.Box("204650",x,1.102f,z+a*.53f,.125f,.009f,.195f);
                kit.Box("57DDE7",x,1.109f,z+a*.53f,.091f,.006f,.109f,Glow);
                kit.Box(Black,x,1.079f,z+a*.229f,.124f,.021f,.176f);
                kit.Box("719197",x,1.092f,z+a*.229f,.089f,.006f,.137f,Metal);
                kit.Box(Edge,x,.476f,z+a*.771f,.135f,.34f,.012f,Metal);
                for(int j=0;j<4;j++)
                    kit.Box(Charcoal,x,.362f+j*.034f,z+a*.779f,.098f,.011f,.007f);
                kit.Box(Black,x,.813f,z+a*.778f,.16f,.235f,.026f);
                bool green=a==s*e;
                kit.Text(green?"↑":"×",x,.816f,z+a*.796f,.169f,a==1?180:0,green?Green:"FE6457");
                kit.Box(green?Green:"FE5646",x,.975f,z+a*.774f,.155f,.034f,.025f,Glow);
            }
            kit.Box(Slate,x,1.225f,z,.165f,.27f,.14f,Metal);
            kit.Box("0F2539",x,1.248f,z,.16f,.185f,.147f);
            kit.Box(Green,x,1.363f,z,.17f,.025f,.15f,Glow);
            if(i==b.Count)continue;
            float lane=b.Lane(i);
            if(b.Wide(i)){
                kit.Box("1473AC",lane,.012f,z,b.Gap(i)-.095f,.015f,1.5f,Glow);
                kit.Box("186899",lane,2.31f,z,.82f,.42f,.085f,Glow,Overhead);
                kit.Text("宽通道",lane,2.32f,z+s*e*.058f,.185f,s*e>0?180:0);
                foreach(int a in Both)kit.Rod(Edge,lane+a*.31f,2.57f,z,.018f,.14f,Metal,Overhead);
            }
            // Only the simulated passenger lanes have powered leaves.
            if(PassengerFlow.ActiveLane(b,i)){
                kit.Box("E0B854",lane,.011f,z+s*e*1.44f,b.Gap(i)-.06f,.013f,.072f);
                continue;
            }
            foreach(int a in Both){
                kit.Box("72A0AC",lane+a*(b.Gap(i)/2-.03f),.57f,z,.024f,.67f,.51f,Metal);
                kit.Box(White,lane+a*(b.Gap(i)/2-.03f),.8f,z,.03f,.028f,.52f);
            }
        }
        float end=Mathf.Abs(b.Post(b.Count))+.09f;
        for(int j=0;j<3;j++)kit.Rod(Steel,e*Mathf.Lerp(end,11.9f,j/2f),.572f,z,.063f,1.14f);
        for(int k=0;k<4;k++)kit.Box(Steel,e*(end+12)/2,.24f+.28f*k,z,12-end,.044f,.055f,Metal);
        float mid=(b.Post(b.Count)+b.Post(0))/2;
        Hanger(mid,z,s*e,6.33f,e>0?"进站    1 号线    ↑":"出口    "+b.Letter+"    西湖",
            e>0?"Entrance     Line 1":"Exit    West Lake",e>0);
        kit.Text(e>0?"进站通道   /   Entry":"出站通道   /   Exit",mid,3.02f,z-s*e*.089f,.265f,s*e>0?0:180,White);
    }

    void Desk(int s)
    {
        float z=s*GateZ;
        kit.Box("D7DCE1",0,.56f,z,2.85f,1.12f,2.65f,Metal);
        kit.Box(Edge,0,.09f,z,2.92f,.18f,2.74f,Metal);
        kit.Box(Black,0,1.09f,z,2.92f,.093f,2.78f,Metal);
        kit.Box("486775",0,1.74f,z,2.67f,1.22f,2.38f,Metal);
        kit.Box(Ink,0,2.525f,z,2.9f,.44f,2.7f);
        kit.Box(Red,0,2.78f,z,2.91f,.09f,2.71f,Glow);
        foreach(int a in Both){
            foreach(int b in Both)kit.Rod(Steel,a*1.345f,1.72f,z+b*1.21f,.09f,1.25f);
            kit.Rod(Steel,0,1.719f,z+a*1.21f,.045f,1.26f);
            kit.Text("客服中心   Service",0,2.534f,z+a*1.375f,.232f,a==1?180:0);
            kit.Box(Black,.64f,1.535f,z+a*1.268f,.93f,.55f,.093f);
            bool fault=s<0 && a<0;
            kit.Box(fault?"623431":"1D4659",.64f,1.535f,z+a*1.318f,.864f,.495f,.005f,Glow);
            kit.Text(fault?"离线":"问询服务",.64f,1.55f,z+a*1.34f,.121f,a==1?180:0,fault?Yellow:White);
        }
    }
}
