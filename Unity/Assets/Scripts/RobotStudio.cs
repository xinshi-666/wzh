using UnityEngine;
using static HallKit;

public partial class MetroDemo
{
    // An isolated copy lets the visitor inspect components without moving the patrol vehicle.
    sealed class Studio
    {
        public readonly PatrolRover sample;
        public int part;
        public float yaw,pitch,spread,desiredYaw,desiredPitch,zoom=1,clock;
        public bool split=true,animate=true;
        public Studio(HallKit kit){
            sample=new PatrolRover(kit);
            sample.body.position=Vector3.forward*155;
            Select(0);yaw=desiredYaw;pitch=desiredPitch;
            spread=1;
        }
        public void Select(int n){
            part=n;
            desiredYaw=n==3?61:n==1?18:32;
            desiredPitch=n==0?15:n==3?10:8;
            zoom=1;
        }
        public Vector3 Anchor(){
            switch(part){
                case 0:return sample.laser.position;
                case 1:return sample.Lens.position;
                case 2:return sample.FrontLamp.position+Vector3.forward*.016f;
                default:return sample.FrontWheel.position+Vector3.right*.1f;
            }
        }
        public void Pose(Camera cam,float dt){
            float ease=1-Mathf.Exp(-10*dt);
            yaw=Mathf.LerpAngle(yaw,desiredYaw,ease);
            pitch=Mathf.Lerp(pitch,desiredPitch,ease);
            spread=Mathf.MoveTowards(spread,split?1:0,dt*1.8f);
            float k=Mathf.SmoothStep(0,1,spread);
            sample.Explode(k);
            if(animate){
                clock+=dt;
                sample.Scan(dt);
                if(part==3)sample.Roll(0,dt*75);
            }
            sample.head.localRotation=Quaternion.Euler(0,part==1?Mathf.Sin(clock*1.6f)*24:0,0);
            cam.cullingMask=1<<PatrolRover.RoverLayer;
            cam.orthographic=true;
            float units=(2.24f+.81f*k)/zoom;
            float pixels=Mathf.Min(Screen.width/1440f,Screen.height/810f);
            cam.orthographicSize=units*.5f*Screen.height/(810*pixels);
            var t=cam.transform;
            t.rotation=Quaternion.Euler(pitch,180+yaw,0);
            var focus=sample.body.position+Vector3.up*(.68f+.33f*k);
            focus=Vector3.Lerp(focus,Anchor(),Mathf.Clamp01((zoom-1)*.88f));
            t.position=focus-t.forward*5-t.right*(units*210/810)-t.up*(units*18/810);
        }
    }
    Studio lab;
    bool inStudio,fromLibrary;
    static readonly string[,] Parts={
        {"旋转测距头","RANGE SCANNER","顶部绿色窗口绕竖轴旋转，示意从不同方向采集距离。","巡检时按 L 切换测距图。模拟射线采样站厅轮廓和乘客位置，让行由移动碰撞逻辑控制。"},
        {"双镜头云台","CAMERA HEAD","两枚镜头随云台水平摆动，车体保持原来的朝向。","切到正面，再放大镜头。回到巡检后按 V 切到车载视角，比较近处遮挡。"},
        {"机身与指示灯","BODY & STATUS","前后面板、侧灯带和顶部按钮用于展示设备布局。","观察面板位置与前后反光条。灯色和按钮仅作外观示意，不代表真实设备的操作规则。"},
        {"差速轮组","WHEEL DRIVE","原地转向时，左右两侧车轮朝相反方向滚动。","观察轮毂螺栓的运动方向，再拖到另一侧对照。回到巡检后按 A 或 D 试转。"}
    };

    void OpenStudio(){
        fromLibrary=library;library=false;
        lab??=new Studio(hall.kit);
        lab.sample.body.gameObject.SetActive(true);
        inStudio=true;
    }
    void CloseStudio(){
        lab.sample.body.gameObject.SetActive(false);
        inStudio=false;library=fromLibrary;
    }
    void StudioInput(){
        if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.B)){CloseStudio();return;}
        for(int i=0;i<4;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i))lab.Select(i);
        if(Input.GetKeyDown(KeyCode.X))lab.split=!lab.split;
        if(Input.GetKeyDown(KeyCode.Space))lab.animate=!lab.animate;
        if(Input.GetKeyDown(KeyCode.R))lab.Select(lab.part);
        if(Input.GetKey(KeyCode.LeftArrow))lab.desiredYaw-=Time.deltaTime*80;
        if(Input.GetKey(KeyCode.RightArrow))lab.desiredYaw+=Time.deltaTime*80;
        if(Input.GetMouseButton(0) && Input.mousePosition.x>xInset+480*screenScale){
            lab.desiredYaw-=Input.GetAxisRaw("Mouse X")*4;
            lab.desiredPitch=Mathf.Clamp(lab.desiredPitch-Input.GetAxisRaw("Mouse Y")*3,-12,59);
        }
        lab.zoom=Mathf.Clamp(lab.zoom+Input.mouseScrollDelta.y*.12f,.88f,2.1f);
    }
    void StudioUI(){
        int i=lab.part;
        Plate(40,39,428,730);
        Label(76,66,360,"机器人结构",33,Paper,55,true);
        Label(77,123,365,"轮式巡检平台    /    教学示意模型",17,Soft);
        for(int n=0;n<4;n++){
            float y=182+n*59;
            if(Button(76,y,356,$"0{n+1}      {Parts[n,0]}",i==n,49))lab.Select(n);
        }
        Box(76,437,354,1,RGB("405768"));
        Label(76,454,355,Parts[i,1],16,Accent);
        Label(76,492,355,Parts[i,2],22,Paper,90,true);
        Label(76,601,355,"观察练习",17,Warning);
        Label(76,642,355,Parts[i,3],18,Soft,96);
        Label(514,44,460,lab.split?"分解视图     /     模拟装配关系":"整机视图     /     模拟装配关系",19,Accent);
        Label(514,84,450,"拖动旋转     滚轮缩放     1–4 选择部件",16,Soft);
        if(!guiding && Button(1230,43,164,"返回   Esc")){CloseStudio();return;}
        var anchor=ToCanvas(lab.Anchor());
        float yLabel=Mathf.Clamp(anchor.y-58,161,644);
        var end=new Vector2(1210,yLabel);
        if(anchor.x<1180){
            Line(anchor,end,1.5f,Accent);
            Line(end,end+new Vector2(169,0),1.5f,Accent);
        }
        Box(anchor.x-7,anchor.y-7,14,14,Night);
        Box(anchor.x-4,anchor.y-4,8,8,Accent);
        Center(1208,yLabel-39,174,38,Parts[i,0],18,Paper,true);
        if(guiding)return;
        if(Button(544,712,222,lab.split?"合拢组件    X":"分解组件    X",true))lab.split=!lab.split;
        if(Button(782,712,222,lab.animate?"暂停动作    空格":"播放动作    空格"))lab.animate=!lab.animate;
        if(Button(1020,712,222,"重置视角    R"))lab.Select(i);
        Center(1252,712,132,48,$"{lab.zoom:F1} ×",18,Soft);
    }
}
