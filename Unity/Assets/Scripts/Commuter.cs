using UnityEngine;
using System.Collections.Generic;
using static HallKit;

// Each moving segment is a single vertex-coloured mesh. Dimensions are illustrative.
public sealed partial class PassengerFlow
{
    sealed class Tailor
    {
        readonly List<Vector3> vertices=new();
        readonly List<Color32> colors=new();
        readonly List<int> indices=new();
        readonly HallKit kit;
        public Tailor(HallKit kit){this.kit=kit;}

        // Horizontal elliptical sections, bottom to top. A small end radius
        // closes each end without sharing normals across the seam.
        public void Form(string color,float x,float z,params (float y,float rx,float rz)[] rings)
        {
            const int count=12;
            Color32 ink=RGB(color);
            int start=vertices.Count;
            foreach(var r in rings){
                for(int i=0;i<count;i++){
                    float a=i*2*Mathf.PI/count;
                    int k=vertices.Count, next=i==count-1?k-count+1:k+1;
                    vertices.Add(new Vector3(x+r.rx*Mathf.Sin(a),r.y,z+r.rz*Mathf.Cos(a)));
                    colors.Add(ink);
                    if(k<start+count)continue;
                    indices.Add(k-count);indices.Add(next-count);indices.Add(k);
                    indices.Add(k);indices.Add(next-count);indices.Add(next);
                }
            }
            int top=vertices.Count-count;
            for(int i=1;i<count-1;i++){
                indices.Add(start);indices.Add(start+i+1);indices.Add(start+i);
                indices.Add(top);indices.Add(top+i);indices.Add(top+i+1);
            }
        }
        public void Oval(string c,float x,float y,float z,float w,float h,float d){
            Form(c,x,z,(y-h,.08f*w,.08f*d),(y-.68f*h,.74f*w,.74f*d),
                (y,w,d),(y+.68f*h,.74f*w,.74f*d),(y+h,.08f*w,.08f*d));
        }
        public void Fit(Transform root){
            var mesh=new Mesh{name=root.name};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();mesh.UploadMeshData(true);
            kit.Dress(root,mesh);
            vertices.Clear();indices.Clear();colors.Clear();
        }
    }

    Person Make(int i)
    {
        var p=new Person{root=Node(parent,"乘客 "+i),scale=.93f+(i*23%13)*.01f};
        string coat=Coat[(i*5+i/9)%Coat.Length],pants=Pant[i%5],skin=Skin[i%4];
        string hair=i%4==2?"492F27":i%7==5?"65605F":"211E24";
        bool pack=i%3==0, longCoat=i%4==1;
        string bag=i%2==0?"263342":"755338";
        float w=.183f+.008f*(i%5);
        var t=new Tailor(kit);
        p.root.localScale=Vector3.one*p.scale;
        kit.Shadow(p.root,1.06f,.84f);
        p.torso=Node(p.root,"Pelvis",0,.85f,0);
        var jacket=p.chest=Node(p.torso,"Jacket");
        t.Form(coat,0,0,(longCoat?-.167f:-.058f,w+.014f,.15f),(.075f,w,.132f),
            (.226f,w-.024f,.118f),(.43f,w,.135f),(.523f,w+.019f,.112f),(.579f,.085f,.077f));
        t.Form(skin,0,0,(.55f,.058f,.056f),(.681f,.051f,.049f));
        t.Form(i%2==0?"293342":"DBD4CB",0,0,(.536f,.106f,.089f),(.58f,.095f,.087f),(.604f,.075f,.069f));
        for(int b=0;b<4;b++)t.Oval(Edge,0,.11f+b*.114f,b==1?.12f:.132f,.009f,.009f,.009f);
        if(pack){
            t.Form(bag,0,-.157f,(.076f,.122f,.064f),(.117f,.165f,.092f),
                (.404f,.156f,.086f),(.493f,.097f,.048f));
            t.Form("3C4852",0,-.236f,(.135f,.121f,.026f),(.27f,.124f,.033f),(.28f,.112f,.024f));
            t.Oval(Steel,.077f,.257f,-.265f,.006f,.019f,.005f);
        }
        for(int m=-1;m<=1;m+=2){
            if(pack)t.Oval(bag,m*.128f,.412f,.084f,.025f,.164f,.032f);
            else t.Oval(coat,m*.118f,.123f,.103f,.049f,.015f,.017f);
        }
        t.Fit(jacket);
        var head=p.head=Node(jacket,"Head",0,.62f,.018f);
        t.Form(skin,0,.008f,(0,.043f,.071f),(.048f,.082f,.097f),(.132f,.098f,.105f),
            (.213f,.088f,.09f),(.247f,.045f,.052f));
        t.Oval(skin,0,.088f,.112f,.014f,.023f,.016f);
        t.Oval("965950",0,.049f,.105f,.023f,.004f,.004f);
        for(int m=-1;m<=1;m+=2){
            t.Oval(skin,m*.094f,.101f,0,.013f,.027f,.016f);
            t.Oval("352827",m*.036f,.116f,.106f,.012f,.006f,.005f);
            t.Oval(hair,m*.036f,.137f,.107f,.019f,.004f,.004f);
        }
        t.Form(hair,0,-.005f,(.157f,.105f,.122f),(.213f,.104f,.119f),(.257f,.073f,.084f),(.272f,.022f,.03f));
        t.Oval(hair,0,.136f,-.062f,.104f,.111f,.068f);
        if(i%4==1)t.Oval(hair,0,.048f,-.099f,.111f,.17f,.054f);
        if(i%4==2)t.Oval(hair,0,.211f,-.113f,.064f,.065f,.057f);
        if(i%5==3){
            t.Oval("273C53",0,.207f,0,.112f,.078f,.13f);
            t.Oval("273C53",0,.169f,.117f,.099f,.011f,.07f);
        }
        t.Fit(head);
        for(int m=0;m<2;m++){
            float side=m==0?-1:1;
            var upper=p.arms[m]=Node(jacket,"Shoulder",side*(w+.014f),.493f,0);
            t.Form(coat,0,0,(-.327f,.052f,.06f),(-.21f,.064f,.069f),(-.035f,.072f,.076f),(.04f,.053f,.06f),(.055f,.02f,.022f));
            t.Fit(upper);
            var elbow=p.elbows[m]=Node(upper,"Elbow",0,-.292f,0);
            t.Form(coat,0,0,(-.254f,.046f,.049f),(-.122f,.055f,.057f),(0,.057f,.061f),(.025f,.038f,.043f));
            t.Oval(skin,0,-.3f,0,.033f,.076f,.046f);
            t.Oval(skin,-side*.024f,-.29f,.032f,.016f,.032f,.017f);
            t.Fit(elbow);
            var hip=p.thighs[m]=Node(p.torso,"Hip",side*.091f,0,0);
            t.Form(pants,0,0,(-.438f,.068f,.076f),(-.251f,.082f,.093f),(-.084f,.093f,.119f),(.04f,.091f,.105f));
            t.Fit(hip);
            var knee=p.legs[m]=Node(hip,"Knee",0,-.406f,0);
            t.Form(pants,0,-.005f,(-.382f,.062f,.068f),(-.319f,.058f,.066f),(-.149f,.073f,.081f),(.025f,.069f,.078f));
            t.Fit(knee);
            var foot=p.feet[m]=Node(knee,"Ankle",0,-.406f,0);
            t.Form(i%3==1?"534236":"202936",0,.047f,(-.047f,.072f,.14f),(-.009f,.068f,.137f),(.038f,.058f,.066f));
            t.Form(i%3==1?"29242A":"D9D9D4",0,.047f,(-.07f,.071f,.139f),(-.045f,.074f,.142f));
            t.Fit(foot);
        }
        return p;
    }
}
