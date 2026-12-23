using System.Collections;
using System.IO;
using UnityEngine;
using static ConcoursePlan;

// In-engine public-area fly-through. Reuses the actual patrol model, camera
// and passenger streams. The same shots can be recorded without the editor.
public partial class MetroDemo
{
    static readonly string[] Shots={
        "北厅  /  机器人与进站闸机","A 口  /  明装售票终端","北厅  /  分向通行与宽闸机",
        "付费区  /  站台楼扶梯","中央廊道  /  立柱屏与两侧长屏","南厅  /  出站与客服中心"
    };
    const float SecondsPerShot=4;
    int shot;
    float shotTime;
    bool touring;
    void StartTour()
    {
        touring=true;shotTime=0;shot=0;
    }
    void EndTour()
    {
        touring=false;
        Home(area);
    }
    void TourTick(float dt)
    {
        if(Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Escape)){EndTour();return;}
        if(Input.GetKeyDown(KeyCode.P))hall.crowd.Set((hall.crowd.Density+1)%3);
        if(Input.GetKeyDown(KeyCode.RightArrow)){shot++;shotTime=0;}
        if(Input.GetKeyDown(KeyCode.LeftArrow)){shot=Mathf.Max(0,shot-1);shotTime=0;}
        shotTime+=dt;
        if(shotTime>=SecondsPerShot){shotTime-=SecondsPerShot;shot++;}
        if(shot>=Shots.Length){EndTour();return;}
        TourPose(shot,shotTime/SecondsPerShot,dt);
    }
    void TourPose(int index,float t,float dt)
    {
        float ease=Mathf.SmoothStep(0,1,t);
        Vector3 eye,at;
        Vector3 rover=new Vector3(3.75f,0,29.65f);
        float yaw=180,drive=0;
        switch(index){
            case 0:
                yaw=151; drive=1.0f;
                rover+=Quaternion.Euler(0,yaw,0)*Vector3.forward*(4*t);
                eye=rover+new Vector3(-1.8f+ease*1.6f,1.12f+ease*.56f,-3.35f);
                at=rover+new Vector3(.14f,1,0);break;
            case 1:
                rover=new Vector3(9.1f,0,28);yaw=84;
                eye=new Vector3(6.17f,1.46f,32.48f-2.43f*t);
                at=new Vector3(10.68f,1.38f,28);break;
            case 2:
                rover=new Vector3(3.47f,0,24.2f);yaw=193;
                eye=new Vector3(6.3f-3*t,2.02f,28f-1.19f*t);
                at=new Vector3(3.84f,1.53f,20.6f);break;
            case 3:
                rover=new Vector3(-4.65f,0,15.5f-3*t);drive=.75f;
                eye=new Vector3(-5.36f+1.1f*t,2.19f,19.52f-1.23f*t);
                at=new Vector3(-1.98f,1,13.5f);break;
            case 4:
                rover=new Vector3(-5.48f,0,4.9f-5.6f*t);drive=1.4f;
                eye=rover+new Vector3(-1.8f+ease,1.84f,3.83f);
                at=rover+new Vector3(1.88f,1.32f,-2.43f);break;
            default:
                rover=new Vector3(-4.9f,0,-24.3f);yaw=352;
                eye=new Vector3(-6.62f+4.56f*t,1.77f,-28.66f);
                at=new Vector3(-2.31f,1.48f,-21.41f);break;
        }
        hall.rover.body.SetPositionAndRotation(rover,Quaternion.Euler(0,yaw,0));
        hall.rover.Roll(drive*dt,0);
        hall.rover.Scan(dt);
        hall.crowd.Tick(dt,rover);
        hall.rig.Showcase(eye,at);
    }
    void TourHUD()
    {
        Plate(35,38,374,78);Brand(54,54);
        Plate(1009,38,391,53);
        Label(1034,46,365,"公开资料重构    /    客流与尺寸为模拟值",17,Soft);
        Plate(35,669,638,101);
        Label(59,683,578,$"0{shot+1}     {Shots[shot]}",24,Paper,38,true);
        Label(60,725,575,"← / →   切换镜头      P   调节客流      Esc   返回",16,Soft);
        Box(35,766,638*(shot+shotTime/SecondsPerShot)/Shots.Length,4,Accent);
    }
    IEnumerator RecordPreview()
    {
        // No arbitrary file destination: capture only inside Unity's cache.
        string path=Path.Combine(Application.temporaryCachePath,"LongxiangqiaoPreview");
        Directory.CreateDirectory(path);
        const int fps=24;
        var cam=hall.rig.cam;
        var target=new RenderTexture(1280,720,24){antiAliasing=4};
        var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
        cam.targetTexture=target;
        yield return null;
        hall.crowd.Set(2);
        for(int n=0;n<Shots.Length*fps*SecondsPerShot;n++){
            int index=n/(int)(fps*SecondsPerShot);
            float fraction=(n%(int)(fps*SecondsPerShot))/(fps*SecondsPerShot);
            TourPose(index,fraction,1f/fps);
            cam.Render();
            var old=RenderTexture.active;
            RenderTexture.active=target;
            tex.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            RenderTexture.active=old;
            File.WriteAllBytes(Path.Combine(path,"shot"+n.ToString("D4")+".jpg"),tex.EncodeToJPG(94));
            if(n%6==0)yield return null;
        }
        cam.targetTexture=null;target.Release();Destroy(tex);
        Debug.Log("PREVIEW_RENDERED "+path);
        Application.Quit();
    }
}
