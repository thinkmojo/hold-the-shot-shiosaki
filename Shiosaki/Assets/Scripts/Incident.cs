using System;
using UnityEngine;

internal enum Subject { Bellback, Birds, Ferry, Ray, Crane, Calf, Pair }
internal enum Story { Nature, Human, Disaster }
internal readonly struct Moment {
    public readonly Subject subject;
    public readonly Story story;
    public readonly float start, peak, end;
    public readonly string slug, description;
    public Moment(Subject subject,Story story,float start,float peak,float end,string slug,string description) {
        this.subject=subject;this.story=story;this.start=start;this.peak=peak;this.end=end;this.slug=slug;this.description=description;
    }
}
internal static class Incident {
    public const float Duration=76f, Strike=45.2f;
    public static readonly Moment[] Moments={
        new Moment(Subject.Birds,Story.Nature,1.5f,5f,10f,"Birds break west","A flock lifts before the first animal surfaces."),
        new Moment(Subject.Bellback,Story.Nature,5.5f,12.5f,22f,"The bellback surfaces","The shell clears the water along the west mole."),
        new Moment(Subject.Ferry,Story.Human,14f,20f,29f,"The deckhand signals","A red flag goes up on the passenger deck."),
        new Moment(Subject.Ray,Story.Nature,23f,30.5f,38.5f,"A shadow crosses","A ribbon ray banks above the east basin."),
        new Moment(Subject.Pair,Story.Nature,33f,39.5f,44f,"Two in one frame","The ray and bellback cross the same line of sight."),
        new Moment(Subject.Crane,Story.Disaster,42.2f,46.5f,53.8f,"The crane comes down","The boom twists toward the water. Its sound arrives late."),
        new Moment(Subject.Ferry,Story.Human,42f,48.5f,57f,"The ferry cuts power","The captain drifts through the shock wave with the engines quiet."),
        new Moment(Subject.Calf,Story.Nature,54f,61.8f,69f,"The third call","A smaller bellback answers from the east breakwater."),
        new Moment(Subject.Pair,Story.Nature,65f,70.5f,76f,"The family turns","The adult and calf turn seaward together.")
    };
    public static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    public static float Pulse(float t,float at,float len)=>Mathf.Exp(-Mathf.Abs(t-at)/len);
    public static float Noise(float t,float seed)=>Mathf.PerlinNoise(t,seed)-.5f;
}
[Serializable] internal struct LensSample {
    public float time,x,y,fov,blur,shut;public Quaternion rotation;
    public LensSample(float t,float x,float y,float fov){time=t;this.x=x;this.y=y;this.fov=fov;blur=0;shut=0;rotation=Quaternion.identity;}
}
[Serializable] internal class ShotCard {
    public int moment, score;
    public float time,quality;
    public string file,ranges;public Vector3 anchor;public float span;
    [NonSerialized] public Texture2D picture;
}
[Serializable] internal class TapeRecord {
    public int schema=2, era,weather,seed, coverage,score;
    public float duration,start,end,relayTime;public int dispatch;public bool relayed; public int bonus,plate;public bool excerpt,registered;
    public string headline,byline;
    public LensSample[] track;
    public ShotCard[] cards;
}
