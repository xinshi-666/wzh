using UnityEngine;
using static HallKit;

public sealed partial class Longxiangqiao
{
    void Unpaid(int s)
    {
        kit.Box(Ivory,0,2,s*36.3f,8.1f,4,3.4f,Wall);
        kit.Box(Edge,0,.12f,s*34.57f,8.1f,.24f,.11f,Metal);
        int face=s>0?0:180;
        kit.Box("D7D8D5",0,1.78f,s*34.54f,7.3f,2.65f,.11f,Wall);
        kit.Box(Red,0,2.76f,s*34.467f,7.3f,.18f,.04f,Glow);
        kit.Text("龙 翔 桥",0,2.04f,s*34.432f,.57f,face,Ink);
        kit.Text("Longxiangqiao",0,1.46f,s*34.432f,.285f,face,Ink);
        kit.Text("凤起路                      定安路",0,1.03f,s*34.432f,.213f,face,Ink);
        foreach(int a in Both){
            float x=a*6.67f;
            string letter=s>0?(a>0?"A":"B"):(a>0?"D":"C");
            kit.Box(Ivory,a*10.65f,2,s*36.3f,2.7f,4,3.4f,Wall);
            kit.Box(Edge,a*10.65f,.1f,s*34.58f,2.7f,.2f,.1f,Metal);
            kit.Box("97A4AC",x,1.77f,s*37.9f,5.25f,3.54f,.16f,Wall);
            // A/D have a level approach in the simulation. Keep the west exit steps.
            if(a>0){
                foreach(int edge in Both){
                    float xx=6.16f+edge*.59f;
                    foreach(float zz in new[]{35.57f,36.59f,37.58f}){
                        kit.Rod(Steel,xx,.443f,s*zz,.047f,.886f);
                        kit.Rod(Edge,xx,.029f,s*zz,.225f,.058f);
                    }
                    kit.Box("275375",xx,.802f,s*36.58f,.023f,.066f,2.03f);
                }
                for(int j=0;j<3;j++)kit.Box("E1BD68",6.16f,.008f,s*(35.91f+j*.83f),.76f,.009f,.054f);
                kit.Box(Ink,6.16f,2.68f,s*36.15f,1.88f,.37f,.072f);
                kit.Text("安检排队   Queue",6.16f,2.68f,s*36.195f,.138f,s>0?180:0);
            }else for(int k=0;k<9;k++){
                float h=.15f*(k+1);
                kit.Box("BDBDB9",x,h/2,s*(35.4f+k*.29f),5.07f,h,.29f);
                kit.Box("F7D477",x,h+.007f,s*(35.28f+k*.29f),5.07f,.015f,.042f);
            }
            Hanger(x,s*34.58f,-s,4.46f,"出口   "+letter+"   ↑",a<0?"Exit    West Lake":"Exit    Yan'an Road",false);
            kit.Text("进站   /   Entrance",x,3.035f,s*34.677f,.26f,s>0?180:0);
            if(s==1 || a==1)Security(s,a);
            // An explicit exit direction sign at each grille.
            kit.Box("147C62",x,2.51f,s*37.76f,1.7f,.35f,.06f,Glow);
            kit.Text("↑  安全出口  EXIT",x,2.51f,s*37.705f,.152f,face);
        }
        TicketMachines(s);
        // Route information and passenger enquiry point along the opposite wall.
        kit.Box(Edge,-11.73f,1.57f,s*27,.46f,2.57f,3.3f,Metal);
        kit.Box(White,-11.46f,1.54f,s*27,.11f,2.39f,3.15f,Glow);
        kit.Box(Ink,-11.38f,2.47f,s*27,.07f,.47f,3.15f);
        kit.Text("乘客信息   Information",-11.33f,2.47f,s*27,.217f,-90);
        kit.Text("1  号  线       LINE  1",-11.35f,2.0f,s*27,.181f,-90,Red);
        kit.Box(Red,-11.38f,1.55f,s*27,.1f,.06f,2.71f,Glow);
        for(int k=-2;k<=2;k++) {
            kit.Box(k==0?Red:Ink,-11.31f,1.55f,s*27+k*.57f,.06f,.145f,.145f,Glow);
            kit.Text(new[]{"武林广场","凤起路","龙翔桥","定安路","城站"}[k+2],-11.255f,1.26f,s*27+k*.57f,.093f,-90,Ink);
        }
        kit.Text("线路节选   /   示意",-11.33f,.72f,s*27,.129f,-90,Edge);
        kit.Box(Steel,-11.68f,.47f,s*27,.63f,.92f,3.36f,Metal);
        kit.Box(Black,-11.67f,.943f,s*27,.68f,.056f,3.4f);
        // Raised, interrupted pattern distinguishes tactile paths and decision pads.
        foreach(int a in Both){
            float lane=a*2.182f;
            Tactile(lane,s*26.6f,9.8f,false);
            Tactile(a*5.39f,s*31.5f,6.42f,true);
            Tactile(a*8.6f,s*33.32f,3.64f,false);
            Warning(lane,s*31.5f);
            Warning(a*8.6f,s*31.5f);
            Warning(a*8.6f,s*35.14f);
            Warning(lane,s*22.16f);
        }
        // Restore the service branch between the main guiding strip and the accessible counter.
        Tactile(1.18f,s*23.19f,2.02f,true);
        Warning(2.18f,s*23.19f);
        Warning(.2f,s*23.19f);
    }

    void Tactile(float x,float z,float length,bool across)
    {
        kit.Box("C09542",x,.005f,z,across?length:.29f,.01f,across?.29f:length);
        for(int j=-2;j<=2;j++)
            kit.Box("EDC270",x+(across?0:j*.053f),.012f,z+(across?j*.053f:0),
                across?length:.026f,.008f,across?.026f:length);
    }
    void Warning(float x,float z)
    {
        kit.Box("D4A144",x,.015f,z,.49f,.012f,.49f);
        for(int j=-3;j<=3;j++)for(int k=-3;k<=3;k++)
            kit.Box("FFCD6C",x+.067f*j,.025f,z+.067f*k,.037f,.008f,.037f);
    }
    void TicketMachines(int s)
    {
        string side=s==1?"A":"D";
        kit.Box(Black,11.42f,2.54f,s*28,.96f,.57f,4.4f);
        kit.Text("自动售票     Tickets",10.918f,2.54f,s*28,.253f,90);
        kit.Box(Red,11.41f,2.215f,s*28,.98f,.07f,4.4f,Glow);
        for(int k=-1;k<=1;k++){
            float z=s*28+k*1.37f;
            bool fault=k==0 && s==-1;
                if(!fault){
                    kit.Box("CAAA6C",9.87f,.009f,z,.063f,.01f,.91f);
                    foreach(int sideMark in Both)
                        kit.Box("CAAA6C",10.01f,.009f,z+sideMark*.45f,.315f,.01f,.045f);
                }
            kit.Contact(11.27f,z,2.18f,2.36f);
            kit.Box(Steel,11.49f,1.05f,z,.89f,2.1f,1.31f,Metal);
            kit.Box(Edge,11.48f,.1f,z,.96f,.19f,1.33f,Metal);
            kit.Box(Ink,11.03f,1.391f,z,.07f,1.2f,1.225f);
            kit.Box("334759",10.985f,1.445f,z,.04f,.735f,1.12f);
            kit.Box(fault?"863F3E":"DDEAE7",10.96f,1.427f,z-.115f,.02f,.538f,.791f,Glow);
            kit.Text(fault?"暂停服务":"单程票",10.942f,1.51f,z-.115f,.111f,90,fault?White:Ink);
            if(!fault){
                for(int m=-1;m<=1;m++)kit.Box(m==0?Red:"159FAA",10.94f,1.316f,z-.115f+m*.213f,.015f,.108f,.173f,Glow);
            }
            kit.Text(side+"0"+(k+2),10.915f,1.899f,z,.127f,90);
            // Ticket kiosk details are illustrative; keep the front clear of the guide path.
            string status=fault?"FF7565":Green;
            kit.Box(status,10.946f,1.384f,z+.428f,.03f,.028f,.17f,Glow);
            kit.Box(Black,10.948f,1.574f,z+.426f,.036f,.177f,.178f);
            kit.Box("638297",10.927f,1.574f,z+.426f,.009f,.126f,.124f,Metal);
            kit.Text("扫码",10.912f,1.576f,z+.426f,.044f,90);
            kit.Box(Black,10.937f,1.322f,z+.428f,.032f,.048f,.17f);
            kit.Text("读卡区",10.916f,1.231f,z+.428f,.041f,90);
            kit.Box(status,10.98f,2.047f,z,.154f,.026f,.58f,Glow);
            kit.Box("132232",10.946f,1.664f,z-.115f,.01f,.063f,.792f);
            kit.Text("杭州地铁    /    METRO",10.932f,1.665f,z-.115f,.038f,90);
            if(!fault){
                kit.Text("Tickets",10.932f,1.426f,z-.115f,.05f,90,Ink);
                for(int m=-1;m<=1;m++)kit.Text((2-m).ToString(),10.924f,1.316f,z-.115f+m*.213f,.059f,90);
            }else kit.Text("Out of service",10.93f,1.37f,z-.115f,.056f,90);
            foreach(int edge in Both){
                kit.Box("697883",11.038f,.542f,z+edge*.531f,.038f,.637f,.016f,Metal);
                kit.Box(Edge,10.969f,1.4f,z+edge*.591f,.056f,1.13f,.023f,Metal);
            }
            kit.Box(Black,10.98f,1.895f,z+.441f,.057f,.073f,.154f);
            kit.Box(status,10.947f,1.898f,z+.44f,.019f,.016f,.112f,Glow);
            kit.Text("取票口     Collection",10.922f,.777f,z,.057f,90);
            for(int v=0;v<5;v++)kit.Box(Edge,11.036f,.255f+.032f*v,z,.026f,.014f,.65f);
            kit.Box(Black,11.0f,.61f,z,.11f,.237f,.76f);
            kit.Box(Steel,10.96f,.91f,z,.19f,.16f,1.19f,Metal);
            kit.Box("27877B",10.916f,.694f,z,.055f,.031f,.62f,Glow);
        }
    }

    void Security(int s,int a)
    {
        int face=s==1?180:0;
        float x=a*5.66f,z=s*34;
        kit.Box("D7E1E6",x,.915f,z,1.37f,1.83f,1.42f,Metal);
        kit.Box("233D5C",x,.57f,z,1.4f,1.1f,1.46f,Metal);
        kit.Box(Black,x,.73f,z,1.13f,.14f,2.59f);
        for(int k=-11;k<=11;k++)kit.Box(Steel,x,.81f,z+.109f*k,1.08f,.032f,.051f,Metal);
        foreach(int t in Both){
            kit.Box(Black,x,1.219f,z+t*.747f,1.08f,.818f,.069f);
            for(int k=-5;k<=5;k++)kit.Box("28333D",x+k*.092f,1.248f,z+t*.788f,.073f,.744f,.017f);
            kit.Box(Yellow,x,.69f,z+t*1.278f,1.12f,.075f,.032f,Glow);
                for(int r=-4;r<=4;r++)kit.Box(Black,x+r*.119f,.69f,z+t*1.296f,.053f,.076f,.009f);
                kit.Box(Edge,x+t*.522f,.367f,z-s*1.15f,.066f,.634f,.075f,Metal);
                kit.Box(Edge,x+t*.522f,.367f,z+s*1.15f,.066f,.634f,.075f,Metal);
                kit.Box(Black,x+t*.522f,.04f,z+s*1.15f,.111f,.08f,.129f);
                kit.Box(Black,x+t*.522f,.04f,z-s*1.15f,.111f,.08f,.129f);
                kit.Box(Edge,x+t*.577f,.79f,z,.047f,.118f,2.56f,Metal);
                kit.Box("3C4852",x+t*.608f,1.28f,z-s*.738f,.082f,.49f,.058f);
                kit.Box(Yellow,x+t*.608f,1.421f,z-s*.773f,.058f,.058f,.016f,Glow);
                kit.Box(Red,x+t*.608f,1.421f,z-s*.786f,.034f,.034f,.014f,Glow);
        }
        kit.Box("405464",x,1.983f,z,1.19f,.31f,.5f,Metal);
        kit.Text(s>0 && a>0?"08:16  |  待更新":"安全检查",x,1.98f,z-s*.269f,.119f,face==0?180:0,s>0 && a>0?Yellow:White);
        float arch=a*7.34f;
        foreach(int t in Both){
            kit.Box(Steel,arch+t*.655f,1.153f,z,.129f,2.306f,.59f,Metal);
            kit.Box(Green,arch+t*.655f,1.86f,z-s*.31f,.049f,.53f,.02f,Glow);
        }
        kit.Box(Charcoal,arch,2.33f,z,1.44f,.246f,.65f);
        kit.Text("安 检    Security",arch,2.338f,z+s*.342f,.132f,face);
    }

    void Platforms(int s)
    {
        // Stair opening with two flanking escalators. Geometry below B1 is scenic.
        kit.Box(Edge,0,-3.33f,s*11.25f,5.57f,.21f,8.37f);
        kit.Box("59656E",0,-1.55f,s*7.19f,5.4f,3.1f,.04f);
        foreach(int a in Both)kit.Box(Edge,a*2.706f,-1.55f,s*11.25f,.055f,3.1f,8.2f);
        for(int i=0;i<23;i++){
            float z=s*(15.125f-.35f*i), y=-.14f*i;
            kit.Box("939591",0,y-.081f,z,1.8f,.162f,.35f);
            kit.Box("D8BE78",0,y+.003f,z+s*.146f,1.79f,.012f,.049f,Glow);
            foreach(int a in Both){
                kit.Box(Edge,a*1.87f,y-.081f,z,1.37f,.162f,.35f,Metal);
                kit.Box("E4C036",a*1.87f,y+.004f,z+s*.126f,1.36f,.013f,.042f,Glow);
            }
        }
        foreach(int a in Both){
            foreach(float x in new[]{1.025f,2.657f}){
                kit.Box(Steel,x*a,-1.04f,s*11.25f,.173f,2.16f,8.14f,Metal);
                kit.Box(Charcoal,x*a,-.532f,s*11.25f,.12f,.086f,8.72f,0,0,0,-s*21.8f);
            }
            kit.Box(Steel,a*2.785f,.647f,s*11.18f,.072f,.082f,8.45f,Metal);
            kit.Box(Steel,a*2.785f,1.12f,s*11.18f,.092f,.078f,8.48f,Metal);
            kit.Box("63727B",a*2.785f,.232f,s*11.18f,.106f,.451f,8.48f,Metal);
            for(int i=0;i<=8;i++)kit.Rod(Steel,a*2.785f,.552f,s*(7+i*1.04f),.069f,1.11f);
            kit.Box(Steel,a*2.646f,.45f,s*15.364f,.215f,.9f,.298f,Metal);
            kit.Box(Black,a*2.646f,.728f,s*15.522f,.184f,.213f,.02f);
            kit.Text(a==1?"↑":"×",a*2.646f,.728f,s*15.538f,.148f,s>0?180:0,a==1?Green:Red);
        }
        for(int k=0;k<4;k++)kit.Box(Steel,0,.23f+k*.298f,s*7,5.59f,.052f,.052f,Metal);
        for(int k=-2;k<=2;k++)kit.Rod(Steel,k*1.32f,.55f,s*7,.06f,1.11f);
        Hanger(0,15.93f*s,s,5.6f,"乘车   站台   ↓","To platforms    B2",true);
        kit.Text("出口    Exit",0,3.018f,15.836f*s,.335f,s>0?0:180,Yellow);
        foreach(int a in Both){
            float x=3.52f*a;
            Tactile(x,s*12.99f,8.4f,false);
            Tactile(2.86f*a,s*18.22f,1.34f,true);
            Tactile(2.18f*a,s*18.98f,1.61f,false);
            Tactile(x,s*17.68f,.99f,false);
            Warning(x,s*18.22f);
            Warning(2.18f*a,s*18.22f);
        }
    }

    void Lift()
    {
        const float x=4.2f;
        kit.Box(Steel,x,1.89f,0,2.63f,3.78f,2.78f,Metal);
        kit.Box(Edge,x,1.257f,-1.396f,1.93f,2.513f,.051f,Metal);
        foreach(int s in Both)kit.Box("C3CAC9",x+s*.432f,1.205f,-1.435f,.843f,2.41f,.034f,Metal);
        kit.Box(Black,x,2.741f,-1.43f,1.02f,.327f,.067f);
        kit.Text("B1   ↓",x,2.745f,-1.479f,.186f,0,Green);
        kit.Box(Black,x,3.287f,-1.439f,2.58f,.55f,.09f);
        kit.Text("无障碍电梯    Lift",x,3.313f,-1.504f,.236f);
        kit.Box(Black,x+1.124f,1.056f,-1.43f,.213f,.495f,.088f);
        kit.Box("5AE5D2",x+1.124f,1.146f,-1.484f,.1f,.092f,.02f,Glow);
        // Approach the doors from the south and bypass the lift on the east.
        foreach(int s in Both){
            Tactile(3.52f,s*5.5f,6.68f,false);
            Tactile(5.01f,s*2.16f,2.98f,true);
            Warning(3.52f,s*2.16f);
            Warning(6.5f,s*2.16f);
        }
        Tactile(6.5f,0,4.32f,false);
        Tactile(-3.52f,0,17.7f,false);
        Warning(4.2f,-2.16f);
    }
}
