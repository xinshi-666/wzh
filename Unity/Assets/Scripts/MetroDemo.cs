using UnityEngine;
using System;
using System.IO;
using Phase = PatrolSession.Phase;

public class MetroDemo : MonoBehaviour
{
    PatrolSession run = new PatrolSession(false,true,false);
    Station hall;
    Camera cam;
    AudioSource speaker;
    AudioClip chime;
    Font font;
    bool library;
    string search="",hint="";
    int view;
    float seconds;
    readonly string[] views={"跟随","车载","俯视"};
    readonly string[] locations={"入口导向牌","换乘指示灯","出口闸机区"};
    readonly string[] reports={"入口导向牌的方向与示意图一致。","换乘指示灯显示离线，画面停留在上一帧。","出口闸机区的模拟状态与标注一致。"};
    readonly string[,] notes={
        {"分类  /  轮式与足式","轮式平台依靠车轮移动，足式平台用关节改变落脚点。本场景展示轮式底盘。"},
        {"原理  /  镜头与视野","车载视角随车体转向。俯视镜头更适合确认相对位置，但无法替代近距离观察。"},
        {"案例  /  换乘指示灯","模拟状态离线时，停留的图像可能与当前状态不一致。本练习将其标为待复核。"},
        {"操作  /  点位记录","靠近金色圆环后按 E 阅读模拟记录。按 1 确认一致，按 2 标为待复核。"}};
    static readonly Color dark=new Color(.028f,.095f,.16f,.96f), mint=new Color(.21f,.94f,.81f), amber=new Color(1,.78f,.33f);
    Vector3 Target => hall.points[Mathf.Min(run.Completed,2)];
    float Distance => Vector3.Distance(hall.robot.position,Target);
    void Start()
    {
        Application.targetFrameRate=60;
        enabled=false;
        hall=new Station(transform);
        cam=new GameObject("Training camera").AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.72f,.84f,.91f);
        cam.nearClipPlane=.045f;
        cam.gameObject.AddComponent<AudioListener>();
        font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},22);
        speaker=gameObject.AddComponent<AudioSource>();
        var samples=new float[7200];
        for(int i=0;i<samples.Length;i++) samples[i]=.12f*(1-i/7200f)*Mathf.Sin(i*2*Mathf.PI*780/44100);
        chime=AudioClip.Create("Confirm",samples.Length,1,44100,false);
        chime.SetData(samples,0);
        ResetRobot();
        enabled=true;
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-patrolSmoke")>=0) StartCoroutine(Smoke());
    }
    void ResetRobot()
    {
        hall.robot.SetPositionAndRotation(new Vector3(0,0,-8),Quaternion.identity);
        view=0; seconds=0; hint=""; library=false;
    }
    void Begin(){ResetRobot();run.Begin();}
    void Observe()
    {
        if(run.Observe(run.Completed,Distance)){hint="";speaker.PlayOneShot(chime);}
        else hint="请再靠近金色圆环";
    }
    void Choose(bool flag)
    {
        if(run.Submit(flag)){hint="";speaker.PlayOneShot(chime);}
        else hint="请根据记录重新判断，留意离线或不一致的信息";
    }
    void Update()
    {
        bool esc=Input.GetKeyDown(KeyCode.Escape);
        if(library){ if(esc)library=false; return; }
        if(esc){Application.Quit();return;}
        if(Input.GetKeyDown(KeyCode.Tab)){library=true;return;}
        if(Input.GetKeyDown(KeyCode.R) || (Input.GetKeyDown(KeyCode.Return) &&
            (run.State==Phase.Ready || run.State==Phase.Finished))){Begin();return;}
        if(run.State==Phase.Review){
            if(Input.GetKeyDown(KeyCode.Alpha1)) Choose(false);
            else if(Input.GetKeyDown(KeyCode.Alpha2)) Choose(true);
            return;
        }
        if(run.State!=Phase.Driving) return;
        seconds+=Time.deltaTime;
        if(Input.GetKeyDown(KeyCode.V)) view=(view+1)%3;
        float steer=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
        float drive=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
        Move(drive,steer,Time.deltaTime);
        if(Input.GetKeyDown(KeyCode.E)) Observe();
    }
    void Move(float drive,float steer,float dt)
    {
        var bot=hall.robot;
        bot.Rotate(0,steer*90*dt,0);
        var p=bot.position+bot.forward*(drive*dt*2.6f);
        p.x=Mathf.Clamp(p.x,-.78f,.78f);
        p.z=Mathf.Clamp(p.z,-9,7);
        hall.Animate(Vector3.Dot(p-bot.position,bot.forward),run.Completed);
        bot.position=p;
        if(drive!=0)hint="";
    }
    void LateUpdate()
    {
        var b=hall.robot;
        Transform t=cam.transform;
        cam.orthographic=view==2 && run.State!=Phase.Ready;
        cam.orthographicSize=11f;
        if(run.State==Phase.Ready){
            t.position=new Vector3(2.7f,1.75f,-10.65f);
            t.LookAt(new Vector3(-1.22f,.88f,-8));
        }else if(view==0){
            t.position=b.TransformPoint(new Vector3(0,2.6f,-3.4f));
            var p=t.position;p.z=Mathf.Clamp(p.z,-11.6f,11.6f);t.position=p;
            t.LookAt(b.position+b.forward*1.9f+Vector3.up*.45f);
        }else if(view==1){
            t.position=b.TransformPoint(new Vector3(0,1.17f,.28f));
            t.rotation=b.rotation*Quaternion.Euler(12,0,0);
        }else t.SetPositionAndRotation(new Vector3(0,14,0),Quaternion.Euler(90,0,0));
    }

    void Box(float x,float y,float w,float h,Color color){
        GUI.color=color; GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture); GUI.color=Color.white;
    }
    void Label(float x,float y,float w,string s,int size=20,Color? color=null,float h=40){
        var style=new GUIStyle(GUI.skin.label){font=font,fontSize=size,alignment=TextAnchor.MiddleLeft,wordWrap=true};
        style.normal.textColor=color??Color.white;
        GUI.Label(new Rect(x,y,w,h),s,style);
    }
    bool Button(float x,float y,float w,string text){
        var rect=new Rect(x,y,w,47);
        Box(x,y,w,47,rect.Contains(Event.current.mousePosition)?Color.white:mint);
        Label(x+18,y+3,w-26,text,19,dark);
        return GUI.Button(rect,"",GUIStyle.none);
    }
    RenderTexture preview;
    string frameName;
    void OnGUI()
    {
        if(frameName==null || Event.current.type!=EventType.Repaint){DrawPanel();return;}
        var saved=RenderTexture.active;
        RenderTexture.active=preview;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
        DrawPanel();
        GL.PopMatrix();
        var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
        File.WriteAllBytes(Path.Combine(Application.temporaryCachePath,frameName+".png"),tex.EncodeToPNG());
        Debug.Log("Capture "+Application.temporaryCachePath);
        Destroy(tex);
        RenderTexture.active=saved;
        frameName=null;
    }
    void DrawPanel()
    {
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,Vector3.one*scale);
        Box(28,22,1224,60,dark);
        Label(50,32,590,"METRO   /   地铁机器人安全巡检     ·     虚拟仿真",21);
        Label(792,32,455,"教学原型    /    示意模型与模拟数据    /    非实站",18,amber);
        if(library){
            Box(200,99,880,575,dark);
            Label(237,117,500,"知识索引",30,mint);
            Label(237,174,100,"检索",18);
            var style=new GUIStyle(GUI.skin.textField){font=font,fontSize=20};
            search=GUI.TextField(new Rect(310,177,500,36),search,35,style);
            if(Button(852,169,185,"返回    ESC")) library=false;
            int n=0;
            for(int i=0;i<4;i++){
                if(!(notes[i,0]+notes[i,1]).Contains(search.Trim()))continue;
                float y=221+n++*107;
                Label(237,y,800,notes[i,0],20,mint);
                Label(237,y+34,670,notes[i,1],18,null,62);
                Diagram(923,y+15,i);
            }
            if(n==0)Label(237,250,760,"没有匹配项，请尝试“视野”“轮式”或“操作”。");
            return;
        }
        if(run.State==Phase.Ready){
            Box(48,178,494,372,dark);
            Box(48,178,5,372,mint);
            Label(83,206,415,"01    /    站厅练习",20,mint);
            Label(81,267,440,"巡检机器人操作训练",39,null,62);
            Label(83,345,416,"沿中间通道依次到达三个点位。对照模拟记录，判断哪些信息需要复核。",21,null,81);
            if(Button(84,462,205,"开始训练   Enter"))Begin();
            if(Button(306,462,191,"知识索引   Tab"))library=true;
        }else if(run.State==Phase.Driving){
            Box(28,96,370,144,dark);
            Label(49,106,320,$"已记录   {run.Completed} / 3       {views[view]}视角",18,mint);
            Label(49,148,335,$"0{run.Completed+1}   {locations[run.Completed]}",25);
            Label(49,188,335,Distance<=1.5f?"按 E 查看模拟记录":hint!=""?hint:$"距目标 {Distance:F1} 个单位  ·  "+(Vector3.Dot(Target-hall.robot.position,hall.robot.forward)>=0?"向前":"向后"),18,amber);
            Box(28,237,370*(run.Completed/3f),3,mint);
            if(Distance<=1.5f && Button(510,539,260,"查看记录    E"))Observe();
        }else if(run.State==Phase.Review){
            Box(300,187,680,327,dark);
            Label(335,212,600,locations[run.Completed]+"    /    模拟记录",26,mint);
            Label(335,269,606,reports[run.Completed],22,null,65);
            Label(335,349,610,hint,18,amber);
            if(Button(335,418,278,"1    信息一致"))Choose(false);
            else if(Button(642,418,294,"2    标为待复核"))Choose(true);
        }else{
            Box(310,169,660,370,dark);
            Label(352,200,570,"训练完成    /    3 项已记录",31,mint);
            Label(352,264,570,$"行驶阶段用时 {seconds:F1} 秒      误判 {run.Errors} 次");
            Label(352,315,570,"入口与出口记录一致。换乘指示灯离线，需复核。画面仍然可见，并不能说明状态已更新。",20,null,94);
            if(Button(352,444,220,"重新训练    R"))Begin();
            if(Button(602,444,220,"知识索引    Tab"))library=true;
        }
        Box(28,638,1224,57,dark);
        Label(54,646,1180,"W / S   前进与后退      A / D   转向      V   切换视角      E   查看记录      Tab   知识索引      R   重练      Esc   退出",18);
    }

    void Diagram(float x,float y,int i)
    {
        Box(x,y,105,74,new Color(.12f,.24f,.33f));
        if(i==0){
            Box(x+15,y+30,75,20,Color.white);
            Box(x+47,y+14,9,20,mint);
            Box(x+37,y+10,29,10,mint);
            Box(x+23,y+47,15,15,mint);Box(x+67,y+47,15,15,mint);
        }else if(i==1){
            for(int j=0;j<5;j++)Box(x+20+14*j,y+33-5*j,9,9+j*10,mint);
        }else if(i==2){
            Box(x+31,y+10,44,55,dark);
            Box(x+37,y+16,32,11,amber);
            Label(x+48,y+24,22,"!",22,amber);
        }else{
            Box(x+13,y+35,78,3,mint);
            for(int j=0;j<3;j++)Box(x+12+33*j,y+30,14,14,j==1?amber:mint);
        }
    }
    System.Collections.IEnumerator Smoke()
    {
        yield return new WaitForSecondsRealtime(1);
        yield return Capture("home");
        Begin();
        for(int i=0;i<3;i++){
            view=i;
            for(int k=0;k<40;k++) Move(1,0,1f/26);
            yield return null;
            yield return Capture("view"+i);
            Observe();
            if(run.State!=Phase.Review)throw new Exception("Cannot inspect point "+i);
            if(i==1) {Choose(false); yield return Capture("retry");}
            Choose(i==1);
        }
        yield return Capture("summary");
        library=true;yield return Capture("index");
        if(run.State==Phase.Finished && run.Errors==1)Debug.Log("PATROL_SMOKE_OK");
        Application.Quit();
    }
    System.Collections.IEnumerator Capture(string id)
    {
        yield return null;
        if(!preview)preview=new RenderTexture(Screen.width,Screen.height,24);
        cam.targetTexture=preview;
        cam.Render();
        cam.targetTexture=null;
        frameName=id;
        yield return null;
        if(frameName!=null)Debug.LogError("No render for "+id);
    }
}
