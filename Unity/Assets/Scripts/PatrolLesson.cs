using System.Collections;
using System.IO;
using UnityEngine;
using Phase=PatrolSession.Phase;

// Guided practice uses the same movement, range and answer checks as manual practice.
// No assessment record is created by the guided example.
public partial class MetroDemo
{
    enum LessonStep { Off, Introduction, Equipment, Approach, Review, Recap }
    LessonStep step;
    bool guiding=>step!=LessonStep.Off;
    float elapsed;
    bool hold;
    int priorArea,priorDensity;
    void StartLesson()
    {
        priorArea=area;priorDensity=hall.crowd.Density;
        Home(0);
        hold=false;elapsed=0;step=LessonStep.Introduction;Speak(3);
        hall.crowd.Set(2);
        TourPose(0,0,0);
    }
    void EndLesson()
    {
        if(inStudio)CloseStudio();
        step=LessonStep.Off;hold=false;
        hall.crowd.Set(priorDensity);
        Home(priorArea);
    }
    void NextStop()
    {
        step=LessonStep.Approach;
        elapsed=0;view=run.Completed;
        hall.TogglePilot();
    }
    void TickLesson(float dt)
    {
        elapsed+=dt;
        switch(step){
            case LessonStep.Introduction:
                TourPose(0,Mathf.Clamp01(elapsed/4),dt);
                if(elapsed>=4){
                    OpenStudio();
                    lab.Select(0);lab.split=false;lab.spread=0;
                    lab.yaw=-42;lab.desiredYaw=-42;lab.animate=true;
                    lab.clock=0;
                    step=LessonStep.Equipment;elapsed=0;
                    lab.Pose(hall.rig.cam,0);
                }
                break;
            case LessonStep.Equipment:
                int part=Mathf.Min(3,(int)(elapsed/3));
                if(part!=lab.part)lab.Select(part);
                lab.split=elapsed>=1.1f && elapsed<10.7f;
                lab.desiredYaw=part==0?Mathf.Lerp(-42,35,elapsed/3):
                    part==1?22-12*(elapsed-3):part==2?-14+17*(elapsed-6):37+11*(elapsed-9);
                lab.Pose(hall.rig.cam,dt);
                if(elapsed>=12){
                    CloseStudio();Begin();hall.crowd.Set(2);
                    NextStop();
                }
                break;
            case LessonStep.Approach:
                hall.crowd.Tick(dt,hall.rover.body.position);
                hall.rover.Scan(dt);
                hall.Move(0,0,dt);seconds+=dt;
                if(!hall.assisted && hall.Remaining<=.32f){
                    Observe();
                    if(run.State==Phase.Review){step=LessonStep.Review;elapsed=0;}
                }else if(elapsed>45){
                    Debug.LogError("Guided approach interrupted at "+Current.title);
                    EndLesson();
                }
                break;
            case LessonStep.Review:
                if(elapsed>=4){
                    Choose(Current.flag);
                    if(run.State==Phase.Finished){step=LessonStep.Recap;elapsed=0;}
                    else NextStop();
                }
                break;
            case LessonStep.Recap:
                if(elapsed>=5){
                    Debug.Log("LESSON_OK "+run.Completed);
                    EndLesson();
                }
                break;
        }
    }
    void LessonHUD()
    {
        if(step==LessonStep.Introduction){
            Plate(51,519,624,221);
            Label(89,541,566,"杭州地铁    /    龙翔桥站    ·    模拟站厅",20,Accent);
            Label(86,588,574,"机器人巡检示范",44,Paper,64,true);
            Label(89,670,530,"认识四个部件，跟随机器人完成北厅三项检查。",20,Soft);
        }
        if(step==LessonStep.Review){
            float y=Current.flag?526:462;
            if(elapsed>1.8f){
                Box(82,y,6,53,Accent);
                Plate(644,573,728,113);
                Label(672,587,658,Current.flag?"示范判断    /    标为待复核":"示范判断    /    信息一致",20,Accent);
                Label(672,632,662,Current.reason,20,Paper);
            }
        }
        if(step==LessonStep.Recap){
            Plate(785,531,570,153);
            Label(816,552,514,"北厅练习结束",24,Accent,46,true);
            Label(816,604,511,"回到首页后，按 F 可独立完成全站九点考核。",20,Paper);
        }
        float x=step==LessonStep.Equipment?1013:step==LessonStep.Recap?850:561;
        float yBar=step==LessonStep.Equipment?44:31;
        Plate(x,yBar,380,46);
        Center(x,yBar,380,46,hold?"演示暂停    /    空格继续    ·    Esc 退出":
            "自动示范    /    空格暂停    ·    Esc 退出",17,Accent);
    }

    // Capture only the Unity framebuffer in its own cache when explicitly requested.
    IEnumerator RecordLesson()
    {
        const int fps=24;
        var dir=Path.Combine(Application.temporaryCachePath,"PatrolLesson");
        Directory.CreateDirectory(dir);
        var pixels=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        var end=new WaitForEndOfFrame();
        int n=0;
        StartLesson();
        while(guiding && n<fps*100){
            yield return end;
            pixels.ReadPixels(new Rect(0,0,pixels.width,pixels.height),0,0,false);
            File.WriteAllBytes(Path.Combine(dir,$"demo{n:D4}.jpg"),pixels.EncodeToJPG(93));
            n++;
            TickLesson(1f/fps);
        }
        Destroy(pixels);
        Debug.Log("LESSON_FRAMES "+n);
        Application.Quit();
    }
}
