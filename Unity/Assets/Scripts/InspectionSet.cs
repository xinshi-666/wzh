using System;
using UnityEngine;
using static ConcoursePlan;
using static HallKit;

// The station geometry and travel targets stay fixed. Only device evidence changes.
public sealed class InspectionSet
{
    public const int Practice=114; // A security, south service, D02, rail
    public readonly int mask;
    readonly Item[][] items=new Item[3][];
    public Item At(int zone,int i)=>items[zone][i];
    public PatrolSession Session(int zone)=>new PatrolSession(Array.ConvertAll(items[zone],x=>x.flag));
    public string Code=>mask.ToString("X3");
    static readonly string[] brief={
        "台账显示 A02 正常售票。请检查中间一台的屏幕和状态灯。",
        "模拟采集时间为 08:20。请核对安检机上方显示的更新时间。",
        "台账显示蓝色宽通道可用。查看两侧闸机之间是否有临时封闭标志。",
        "站内图标注 C 口通往西湖。查看吊牌能否辨认出口编号和方向。",
        "客服中心应提供在线问询。请核对服务窗旁的乘客信息屏。",
        "台账显示 D02 正常售票。检查中间一台的屏幕和状态灯。",
        "检查靠近镜头的上层扶手，确认这一段是否全程可见。",
        "中央立柱面向镜头的一侧应显示西湖图案。请检查图像是否完整。",
        "模拟台账显示垂梯正常服务。请查看门楣的运行信息。"
    };
    static readonly string[] normal={
        "A02 显示购票界面，绿灯亮，与台账一致。",
        "显示时间为 08:20，与采集时间一致。",
        "宽通道入口可见，未见临时封闭标志。",
        "吊牌上的 C 口与西湖方向均可辨认。",
        "屏幕显示在线问询，与服务记录一致。",
        "D02 可购票，设备状态与台账一致。",
        "该段上层扶手可见，未见遮挡。",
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
    public InspectionSet(int bits){
        mask=bits;
        for(int z=0;z<3;z++){
            items[z]=new Item[3];
            for(int j=0;j<3;j++){
                var t=Zones[z].items[j];
                int i=3*z+j;
                bool flag=(bits&(1<<i))!=0;
                items[z][j]=new Item(t.title,t.stop.x,t.stop.y,t.look.x,t.look.y,flag,brief[i],flag?issue[i]:normal[i]);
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
        return new InspectionSet(bits);
    }
}

public sealed class StationEvidence
{
    readonly Transform[] trouble=new Transform[9];
    readonly Transform[] normal=new Transform[9];
    readonly HallKit kit;
    public StationEvidence(HallKit k){
        kit=k;
        for(int i=0;i<9;i++){
            trouble[i]=Node(k.root,"需复核 "+i);
            normal[i]=Node(k.root,"常规 "+i);
        }
        Kiosk(0,28);Kiosk(5,-28);
        Text(trouble[1],"08:16  |  待更新",5.66f,1.98f,33.731f,.119f,0,Yellow);
        Text(normal[1],"08:20  |  已更新",5.66f,1.98f,33.731f,.119f,0,Green);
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
    public void Show(int bits){
        for(int i=0;i<9;i++){
            bool issue=(bits&(1<<i))!=0;
            trouble[i].gameObject.SetActive(issue);
            normal[i].gameObject.SetActive(!issue);
        }
    }
    public bool IsFault(int i)=>trouble[i].gameObject.activeSelf;
}
