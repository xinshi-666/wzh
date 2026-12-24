using UnityEngine;

public partial class MetroDemo
{
    // Audio is local to the demonstration build. A source-only clone still has
    // on-screen instructions and the confirmation tone.
    readonly AudioClip[] speech=new AudioClip[4];
    AudioSource narrator;
    bool voiceOn=true;
    int cue=-1;
    void LoadVoice(){
        narrator=gameObject.AddComponent<AudioSource>();
        narrator.playOnAwake=false;
        narrator.volume=.86f;
        int loaded=0;
        for(int i=0;i<speech.Length;i++){
            speech[i]=Resources.Load<AudioClip>("Narration/Cue"+i);
            if(speech[i])loaded++;
        }
        Debug.Log("LOCAL_VOICE_CLIPS "+loaded);
    }
    void Speak(int index){
        cue=index;
        narrator.Stop();
        if(voiceOn && speech[index]){
            narrator.clip=speech[index];
            narrator.Play();
        }
    }
    void VoiceButton(){
        if(!speech[0]){Label(535,535,366,"当前构建未包含本机配音",17,Soft);return;}
        if(Button(535,535,366,voiceOn?"教学配音    /    开":"教学配音    /    关")){
            voiceOn=!voiceOn;
            if(!voiceOn)narrator.Stop();
        }
    }
}
