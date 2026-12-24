using UnityEngine;
using static HallKit;
using static ConcoursePlan;

// Scripted teaching scenarios, outside the regular passenger paths.
public sealed partial class PassengerFlow
{
    Person falling;
    public Transform CreateFall(){
        falling=Make(16);
        var t=falling.root;
        t.localScale=Vector3.one;
        t.localRotation=Quaternion.Euler(0,90,0);
        t.Find("Contact").localScale=new Vector3(1.19f,2.33f,1);
        return t;
    }
    public void FallPose(float age){
        var p=falling;
        float t=Mathf.Clamp01((age-.36f)/1.08f);
        float tilt=90*Mathf.SmoothStep(0,1,t*t);
        float swing=Mathf.Sin(t*Mathf.PI);
        float rest=Mathf.SmoothStep(0,1,(t-.67f)*3);
        float rad=tilt*Mathf.Deg2Rad;
        p.torso.localPosition=new Vector3(0,.88f*Mathf.Cos(rad)+.149f*Mathf.Sin(rad)-.082f*swing,-.16f*swing);
        p.torso.localRotation=Quaternion.Euler(-tilt,0,0);
        p.chest.localRotation=Quaternion.Euler(15*swing,0,0);
        p.head.localRotation=Quaternion.Euler(8*swing+2*rest,-35*rest,0);
        for(int m=0;m<2;m++){
            int side=m==0?-1:1;
            float bend=22*swing+(m==0?38:6)*rest;
            p.thighs[m].localRotation=Quaternion.Euler(-bend+3*rest,0,side*9*rest);
            p.legs[m].localRotation=Quaternion.Euler(2*bend,0,0);
            p.feet[m].localRotation=Quaternion.Euler(-bend,0,0);
            p.arms[m].localRotation=Quaternion.Euler(-45*swing+5*rest,0,side*(6+56*swing+(m==0?32:61)*rest));
            p.elbows[m].localRotation=Quaternion.Euler(-9-20*swing-12*rest,0,0);
        }
    }
}

public sealed class HallEvent
{
    readonly Transform[] models=new Transform[3];
    readonly PassengerFlow people;
    readonly ConcoursePlan plan;
    readonly Block[] cases={
        new Block(4.68f,26.35f,1.96f,1.54f,"疑似乘客倒地"),
        new Block(-2.35f,-26.3f,.63f,.47f,"疑似遗留行李"),
        new Block(-5.31f,11.7f,2.63f,1.04f,"通道堆物堵塞")
    };
    static readonly string[] observations={
        "模拟乘客由站立变为倒地，持续低位，需人工确认。",
        "发现静置拉杆箱，周边暂未检测到同行乘客，归属待核。",
        "推车和堆箱占用楼梯旁通道，通行空间缩小。"
    };
    public int Index {get;private set;}=-1;
    public bool Active=>Index>=0;
    public Block Target=>cases[Index];
    public string Notes=>observations[Index];
    public Vector2 Center=>Target.area.center;
    public Vector3 Focus=>Station.World(Center)+Vector3.up*(Index==0?.18f:Index==1?.49f:.56f);
    public float FrameSize=>Index==0?1.12f:Index==1?.79f:1.67f;
    public float Dwell=>Index==1?1.65f:.55f;
    public float Age {get;private set;}
    public bool Ready=>Active && (Index!=0 || Age>=1.45f);
    public HallEvent(HallKit k,PassengerFlow crowd,ConcoursePlan layout){
        people=crowd;plan=layout;
        models[0]=crowd.CreateFall();
        models[1]=Node(k.root,"站厅演练 · 拉杆箱");
        models[2]=Node(k.root,"站厅演练 · 通道堆物");
        for(int i=0;i<3;i++){
            models[i].position=Station.World(cases[i].area.center);
            models[i].gameObject.SetActive(false);
        }
        Suitcase(k,models[1]);
        Cart(k,models[2]);
    }
    public void Select(int index){
        if(Active)models[Index].gameObject.SetActive(false);
        Age=0;Index=index;
        if(Active){
            models[index].gameObject.SetActive(true);
            if(index==0)people.FallPose(0);
        }
        plan.SetEvent(Active?Target:(Block?)null);
    }
    public void Tick(float dt){
        if(Index==0 && Age<1.45f)people.FallPose(Age+dt);
        Age+=dt;
    }
    static void Suitcase(HallKit k,Transform root){
        k.Shadow(root,1.04f,.81f);
        k.Part(root,"硬壳","BD4A28",0,.416f,0,.495f,.66f,.299f);
        k.Part(root,"包边","792E21",0,.418f,0,.51f,.679f,.032f);
        for(int i=-3;i<=3;i++)
            k.Part(root,"箱面筋条","E16A35",i*.064f,.424f,0,.03f,.525f,.32f);
        foreach(int s in new[]{-1,1}){
            k.Part(root,"伸缩杆",Steel,s*.095f,.905f,.097f,.022f,.34f,.023f,PrimitiveType.Cube,Metal);
            foreach(int d in new[]{-1,1}){
                k.Part(root,"包角",Charcoal,.212f*s,.417f+d*.304f,0,.085f,.074f,.311f);
                k.Part(root,"轮",Black,.195f*s,.055f,.105f*d,.081f,.11f,.081f,PrimitiveType.Sphere);
            }
        }
        k.Part(root,"拉手",Black,0,1.074f,.097f,.249f,.04f,.045f);
        k.Part(root,"行李签",Yellow,.13f,.693f,-.17f,.091f,.172f,.016f).localRotation=Quaternion.Euler(0,0,-15);
        k.Part(root,"绑带","204753",0,.401f,0,.507f,.068f,.33f);
    }
    static void Cart(HallKit k,Transform root){
        k.Shadow(root,3.51f,1.6f);
        k.Part(root,"平板车","246387",-.37f,.207f,0,1.79f,.115f,.82f);
        foreach(int s in new[]{-1,1}){
            k.Part(root,"推杆",Steel,-1.204f,.633f,s*.34f,.045f,.949f,.045f,PrimitiveType.Cylinder,Metal);
            foreach(int d in new[]{-1,1})
                k.Part(root,"车轮",Charcoal,-.37f+.71f*d,.086f,.346f*s,.179f,.091f,.179f,PrimitiveType.Cylinder)
                    .localRotation=Quaternion.Euler(90,0,0);
        }
        k.Part(root,"把手",Black,-1.204f,1.106f,0,.063f,.063f,.762f);
        void Box(float x,float floor,float z,float yaw,string color){
            var box=Node(root,"周转纸箱",x,floor+.223f,z);
            box.localRotation=Quaternion.Euler(0,yaw,0);
            k.Part(box,"箱体",color,0,0,0,.682f,.446f,.613f);
            k.Part(box,"封箱带","94663D",0,.018f,0,.085f,.416f,.622f);
            k.Part(box,"标签",Ivory,-.18f,.06f,0,.187f,.117f,.621f);
            for(int i=0;i<6;i++)k.Part(box,"条码",Black,-.239f+i*.023f,.06f,0,i%2==0?.008f:.014f,.073f,.625f);
        }
        Box(-.775f,.265f,0,0,"B88956");Box(-.06f,.265f,0,0,"C59B69");
        Box(-.685f,.711f,.015f,-7,"D5AF79");Box(.876f,0,.05f,15,"CFA170");
    }
}
