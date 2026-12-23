using UnityEngine;
using static HallKit;
using static ConcoursePlan;

public sealed class StationCamera
{
    public readonly Camera cam;
    readonly Camera reflection;
    readonly RenderTexture mirror;
    readonly ConcoursePlan plan;
    const int Cutaway=(1<<Overhead)|(1<<Signs);
    static readonly int Weight=Shader.PropertyToID("_MirrorWeight");

    public StationCamera(ConcoursePlan layout)
    {
        plan=layout;
        cam=new GameObject("主镜头").AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=RGB("142633");
        cam.nearClipPlane=.048f;cam.farClipPlane=108;
        cam.gameObject.AddComponent<AudioListener>();
        mirror=new RenderTexture(640,360,16,RenderTextureFormat.ARGB32);
        mirror.name="抛光石材反射";mirror.filterMode=FilterMode.Bilinear;
        reflection=new GameObject("地面反射相机").AddComponent<Camera>();
        reflection.enabled=false;
        Shader.SetGlobalTexture("_StationMirror",mirror);
        QualitySettings.antiAliasing=4;
    }

    public void Frame(Transform bot,Zone zone,Item target,int view,bool home,bool inspect,bool finish)
    {
        var t=cam.transform;
        bool map=view==2 && !home && !inspect && !finish;
        cam.cullingMask=map?~Cutaway:-1;
        cam.orthographic=map;
        cam.fieldOfView=60;
        if(home || finish){
            var offset=new Vector3(1.75f,1.37f,2.29f);
            Vector3 look=bot.position+Vector3.up*.79f;
            Vector3 pos=home ? bot.position+(zone.side==-1?new Vector3(-1.33f,1.23f,-2.75f):
                zone.side==1?new Vector3(1.03f,1.26f,2.93f):new Vector3(1.38f,1.17f,1.81f)):bot.TransformPoint(offset);
            t.position=home?pos:SafeEye(look,pos);
            t.LookAt(look);
            if(home)t.Rotate(0,-13,0,Space.World);
            cam.fieldOfView=home?47:50;
        }else if(inspect){
            Vector3 focus=Plane(target.look)+Vector3.up*1.43f;
            Vector3 botEye=bot.position+Vector3.up*1.44f;
            t.position=botEye;
            t.LookAt(focus);
            t.Rotate(0,-13,0,Space.World);
            cam.fieldOfView=61;
        }else if(view==0){
            Vector3 look=bot.position+Vector3.up*1.19f;
            t.position=SafeEye(look,bot.TransformPoint(new Vector3(0,2.14f,-3.1f)));
            t.LookAt(bot.position+bot.forward*2.28f+Vector3.up*.91f);
        }else if(view==1){
            t.position=bot.TransformPoint(new Vector3(0,1.161f,.34f));
            t.rotation=bot.rotation*Quaternion.Euler(4,0,0);cam.fieldOfView=73;
        }else{
            cam.orthographicSize=zone.side==0?15.5f:11.7f;
            float z=zone.side==0?Mathf.Clamp(bot.position.z,-10.7f,10.7f):zone.side*28.9f;
            t.SetPositionAndRotation(new Vector3(0,36,z),Quaternion.Euler(90,0,0));
        }
        Shader.SetGlobalFloat(Weight,map?0:1);
        if(!map)Mirror();
    }

    Vector3 SafeEye(Vector3 origin,Vector3 ideal)
    {
        for(int i=1;i<=32;i++){
            Vector3 point=Vector3.Lerp(origin,ideal,i/32f);
            if(plan.Contact(new Vector2(point.x,point.z),.22f)!=null){
                if(i<=10)return origin+Vector3.up*1.24f;
                return Vector3.Lerp(origin,ideal,(i-1)/32f);
            }
        }
        return ideal;
    }
    static Vector3 Plane(Vector2 p)=>new Vector3(p.x,0,p.y);

    void Mirror()
    {
        // A single mirrored pass, clipped to the horizontal floor. Excluding
        // the floor itself avoids read/write feedback and reflection recursion.
        reflection.CopyFrom(cam);
        reflection.enabled=false;
        reflection.cullingMask=~((1<<Floor)|(1<<Contacts));
        reflection.targetTexture=mirror;reflection.allowMSAA=false;
        reflection.useOcclusionCulling=false;
        reflection.worldToCameraMatrix=cam.worldToCameraMatrix*Matrix4x4.Scale(new Vector3(1,-1,1));
        Vector3 n=reflection.worldToCameraMatrix.MultiplyVector(Vector3.up);
        Vector3 v=reflection.worldToCameraMatrix.MultiplyPoint(new Vector3(0,.026f,0));
        reflection.projectionMatrix=cam.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(n,v)));
        bool old=GL.invertCulling;
        try{GL.invertCulling=!old;reflection.Render();}
        finally{GL.invertCulling=old;}
    }
    public void Dispose()
    {
        Shader.SetGlobalFloat(Weight,0);
        if(mirror)mirror.Release();
        if(reflection)Object.Destroy(reflection.gameObject);
        if(cam)Object.Destroy(cam.gameObject);
    }
}
