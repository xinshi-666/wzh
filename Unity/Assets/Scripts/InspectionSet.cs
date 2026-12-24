using System;
using UnityEngine;
using static ConcoursePlan;
using static HallKit;

// The station geometry and travel targets stay fixed. Only device evidence changes.
public sealed class InspectionSet
{
    public const int Practice=114; // A security, south service, D02, rail
    public readonly int mask,alternate;
    public int State(int i)=>StateAt(i,mask,alternate);
    internal static int StateAt(int i,int bits,int variants)=> (bits&(1<<i))==0?0:(variants&(1<<i))==0?1:2;
    readonly Item[][] items=new Item[3][];
    public Item At(int zone,int i)=>items[zone][i];
    public PatrolSession Session(int zone)=>new PatrolSession(Array.ConvertAll(items[zone],x=>x.flag));
    public string Code=>alternate==0?mask.ToString("X3"):$"{mask:X3}-{alternate:X3}";
    static readonly string[] brief={
        "台账显示中间一台为 A02，正常售票。核对编号、屏幕和状态灯。",
        "模拟采集时间为 08:20。请核对安检机上方显示的更新时间。",
        "蓝色宽通道应可进站。检查入口有无封闭标志，两侧箭头是否一致。",
        "站内图标注 C 口通往西湖。查看吊牌能否辨认出口编号和方向。",
        "客服中心应提供在线问询。请核对服务窗旁的乘客信息屏。",
        "台账显示 D02 正常售票。检查中间一台的屏幕、状态灯和取票口。",
        "检查近侧上层扶手，确认是否被遮挡或有异物悬挂。",
        "中央立柱面向镜头的一侧应显示西湖图案。请检查图像是否完整。",
        "模拟台账显示垂梯正常服务。请查看门楣的运行信息。"
    };
    static readonly string[] normal={
        "A02 显示购票界面，绿灯亮，与台账一致。",
        "显示时间为 08:20，与采集时间一致。",
        "两侧均为绿色箭头，未见临时封闭标志。",
        "吊牌上的 C 口与西湖方向均可辨认。",
        "屏幕显示在线问询，与服务记录一致。",
        "D02 显示购票界面，取票口未见遮挡。",
        "该段扶手连续可见，未见悬挂物。",
        "立柱画面连续，未见大面积缺失。",
        "显示屏指示正常服务，与台账一致。"
    };
    static readonly string[] issue={
        "A02 显示暂停服务，与运行台账不符。",
        "屏幕停在 08:16，比采集时间早四分钟。",
        "入口挂有暂停通行标志，与可用记录冲突。",
        "吊牌被遮挡，无法核实出口编号和方向。",
        "问询屏显示离线，需复核服务状态。",
        "D02 暂停服务，台账仍显示运行。",
        "遮挡物盖住部分扶手，缺少连续观察依据。",
        "立柱局部黑屏，西湖图案显示不完整。",
        "垂梯显示暂停服务，与运行记录冲突。"
    };
    static readonly string[] secondIssue={
        "中间一台标为 A12，与台账的 A02 不符。",
        "更新时间显示为短横线，无法确认画面时效。",
        "左侧为红叉，右侧为绿箭头，通行指示冲突。",
        "吊牌写着 D 口，和此处的 C 口记录不符。",
        "屏幕仅显示测试色条，无法核实在线问询状态。",
        "购票界面仍亮，取票口却被黄黑封条挡住。",
        "上层扶手挂有一圈线缆，需复核现场情况。",
        "纵向彩色条纹遮住部分西湖图案。",
        "门楣屏无显示，无法确认垂梯运行状态。"
    };
    public InspectionSet(int bits,int variants=0){
        if((bits&~511)!=0 || (variants&~bits)!=0)throw new ArgumentOutOfRangeException();
        mask=bits;
        alternate=variants;
        for(int z=0;z<3;z++){
            items[z]=new Item[3];
            for(int j=0;j<3;j++){
                var t=Zones[z].items[j];
                int i=3*z+j;
                int state=State(i);
                string reason=state==0?normal[i]:state==1?issue[i]:secondIssue[i];
                items[z][j]=new Item(t.title,t.stop.x,t.stop.y,t.look.x,t.look.y,state!=0,brief[i],reason);
            }
        }
    }
    public static InspectionSet Draw(int previous){
        // Ensure that both kinds of answer occur and that consecutive sets differ.
        int bits;
        do{
            bits=0;
            int count=UnityEngine.Random.Range(3,6);
            while(count>0){
                int bit=1<<UnityEngine.Random.Range(0,9);
                if((bits&bit)==0){bits|=bit;count--;}
            }
        }while(bits==previous || bits==Practice);
        // Include both fault families, without changing how many points are abnormal.
        int variants;
        do{variants=bits & UnityEngine.Random.Range(0,512);}
        while(variants==0 || variants==bits);
        return new InspectionSet(bits,variants);
    }
}

public sealed class StationEvidence
{
    readonly Transform[] alternate=new Transform[9];
    readonly Transform[] trouble=new Transform[9];
    readonly Transform[] normal=new Transform[9];
    readonly HallKit kit;
    public StationEvidence(HallKit k){
        kit=k;
        for(int i=0;i<9;i++){
            alternate[i]=Node(k.root,"异常对照 "+i);
            trouble[i]=Node(k.root,"需复核 "+i);
            normal[i]=Node(k.root,"常规 "+i);
        }
        Kiosk(0,28);Kiosk(5,-28);
        Text(trouble[1],"08:16  |  待更新",5.66f,2.034f,33.731f,.119f,0,Yellow);
        Text(normal[1],"08:20  |  已更新",5.66f,2.034f,33.731f,.119f,0,Green);
        Panel(trouble[2],Red,2.185f,.89f,21.75f,1.02f,.225f,.038f);
        Text(trouble[2],"暂停通行",2.185f,.89f,21.78f,.115f,180,White);
        Panel(trouble[3],"333B46",-6.02f,3.018f,-21.129f,3.94f,.565f,.04f);
        Panel(trouble[3],"505966",-6.02f,3.018f,-21.158f,.063f,.565f,.02f);
        foreach(bool offline in new[]{false,true}){
            Transform group=offline?trouble[4]:normal[4];
            Panel(group,offline?"623431":"1D4659",.64f,1.535f,-22.318f,.864f,.495f,.005f);
            Text(group,offline?"离线":"在线问询",.64f,1.55f,-22.34f,.121f,0,offline?Yellow:White);
        }
        Panel(trouble[6],"566E81",-2.785f,.854f,14.06f,.206f,.79f,1.22f);
        foreach(float z in new[]{13.57f,14.55f})
            Panel(trouble[6],"DFC17A",-2.785f,.853f,z,.213f,.8f,.062f);
        Panel(trouble[7],"090E14",-.607f,1.55f,0,.022f,.86f,1.044f);
        Text(trouble[8],"暂停服务",4.2f,2.745f,-1.479f,.163f,0,Yellow);
        Text(normal[8],"B1  正常服务",4.2f,2.745f,-1.479f,.136f,0,Green);
        BuildAlternates();
        Show(InspectionSet.Practice);
    }
    void Text(Transform group,string label,float x,float y,float z,float size,int yaw,string tint){
        kit.Text(label,x,y,z,size,yaw,tint).transform.SetParent(group,true);
    }
    void Panel(Transform group,string c,float x,float y,float z,float w,float h,float d){
        kit.Part(group,"Panel",c,x,y,z,w,h,d,PrimitiveType.Cube,Glow);
    }
    void Kiosk(int i,float z){
        var g=trouble[i];
        Panel(g,"863F3E",10.911f,1.405f,z-.115f,.014f,.478f,.791f);
        Text(g,"暂停服务",10.899f,1.482f,z-.115f,.111f,90,White);
        Text(g,"Out of service",10.899f,1.349f,z-.115f,.056f,90,White);
        Panel(g,"FF7565",10.927f,1.384f,z+.428f,.012f,.029f,.171f);
        Panel(g,"FF7565",10.897f,2.047f,z,.016f,.03f,.583f);
        Panel(g,"FF7565",10.934f,1.898f,z+.44f,.012f,.018f,.113f);
    }
    void BuildAlternates(){
        Panel(alternate[0],"152332",10.9f,1.899f,28,.012f,.178f,.516f);
        Text(alternate[0],"A12",10.888f,1.899f,28,.127f,90,White);
        Text(alternate[1],"--:--  |  时间缺失",5.66f,2.034f,33.731f,.119f,0,Yellow);

        var bank=Banks[0];
        float post=bank.Post(1);
        Panel(alternate[2],Black,post,.813f,bank.Z+.806f,.16f,.235f,.011f);
        Panel(alternate[2],"FF4737",post,.975f,bank.Z+.799f,.155f,.034f,.01f);
        Text(alternate[2],"×",post,.816f,bank.Z+.82f,.171f,180,"FF564A");

        Panel(alternate[3],"0C161F",-6.02f,3.018f,-21.129f,3.94f,.565f,.04f);
        Text(alternate[3],"D 口   西湖    West Lake",-6.02f,3.02f,-21.16f,.265f,0,White);
        string[] bars={White,"DBCC39","31B9B6","4AAC47","B044AF","C64042","31449B","15191D"};
        for(int i=0;i<8;i++)
            Panel(alternate[4],bars[i],.262f+i*.108f,1.535f,-22.32f,.108f,.495f,.008f);

        Panel(alternate[5],Black,10.867f,.619f,-28,.012f,.148f,.84f);
        for(int i=-4;i<=4;i++)
            kit.Part(alternate[5],"封条",Yellow,10.856f,.619f,-28+i*.086f,.006f,.142f,.045f)
                .localRotation=Quaternion.Euler(16,0,0);

        // The loop sits on the near side of the rail, inside its existing footprint.
        for(int i=0;i<20;i++){
            float angle=i*2*Mathf.PI/20;
            var segment=kit.Part(alternate[6],"线缆",i%5==0?Black:"F49332",-2.885f,
                .868f+.31f*Mathf.Cos(angle),14.28f+.31f*Mathf.Sin(angle),
                .039f,.122f,.039f,PrimitiveType.Capsule,Metal);
            segment.localRotation=Quaternion.Euler(90+i*18,0,0);
        }
        Panel(alternate[6],Black,-2.84f,1.147f,14.28f,.15f,.072f,.084f);
        Panel(alternate[7],"0D1D29",-.607f,1.65f,.089f,.022f,2.34f,.235f);
        for(int i=0;i<11;i++)
            Panel(alternate[7],bars[(i*3)%8],-.623f,1.65f,.19f-i*.02f,.006f,2.34f,i%3==0?.019f:.007f);
        // The lift's underlying black display intentionally has no text in this state.
    }
    public void Show(int bits)=>Show(bits,0);
    public void Show(InspectionSet set)=>Show(set.mask,set.alternate);
    void Show(int bits,int variants){
        for(int i=0;i<9;i++){
            int state=InspectionSet.StateAt(i,bits,variants);
            normal[i].gameObject.SetActive(state==0);
            trouble[i].gameObject.SetActive(state==1);
            alternate[i].gameObject.SetActive(state==2);
        }
    }
    public int VisibleState(int i)=>alternate[i].gameObject.activeSelf?2:trouble[i].gameObject.activeSelf?1:0;
    public bool IsFault(int i)=>VisibleState(i)!=0;
}
