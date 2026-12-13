using UnityEngine;

public sealed partial class BroadcastGame {
    sealed class Dispatch {
        public readonly string headline, editor, note;
        public readonly int camera, conditions;
        public readonly string[] requests;
        public readonly int[] moments;
        public Dispatch(string title,string editor,string note,int camera,int conditions,int[] moments,string[] requests){
            headline=title;this.editor=editor;this.note=note;this.camera=camera;this.conditions=conditions;this.moments=moments;this.requests=requests;
        }
    }
    static readonly Dispatch[] dispatches={
        new Dispatch("Before the sirens","THE PICTURE EDITOR","The west mole had birds and a working ferry before it had giants. Bring me the sequence in that order.",0,1,
            new[]{0,1,2},new[]{"Catch the flock lifting off the west mole.","Wait for the shell to break the surface.","Find the flag on the ferry's passenger deck."}),
        new Dispatch("One ferry, two calls","THE HARBOR DESK","The harbor launch is close enough to see a signal the tower may miss. Follow the people on the water.",2,0,
            new[]{2,5,6},new[]{"Send the deckhand's red flag to the bridge.","Record the crane as its boom goes over.","Find the ferry again after the captain turns."}),
        new Dispatch("The answering voice","THE SCIENCE DESK","A second voice comes from the east. Bring back enough pictures to establish who answered the adult.",1,2,
            new[]{1,7,8},new[]{"Identify the adult off the west quay.","Catch the smaller caller at the east breakwater.","Hold the two bellbacks in a single frame."})
    };
    int commission,selectedDispatch;
    readonly int[] filedTasks=new int[3],filedScores=new int[3];
    void ReadBook(){
        for(int i=0;i<dispatches.Length;i++){
            filedTasks[i]=Mathf.Clamp(PlayerPrefs.GetInt("shio.dispatch.tasks."+i,0),0,3);
            filedScores[i]=Mathf.Max(0,PlayerPrefs.GetInt("shio.dispatch.score."+i,0));
        }
    }
    static int CountFiled(Dispatch brief,ShotCard[] shots){
        int n=0;foreach(int moment in brief.moments)if(System.Array.Exists(shots,s=>s.moment==moment))n++;
        return n;
    }
    void FileDispatch(TapeRecord take){
        if(take.dispatch<=0||take.dispatch>dispatches.Length)return;
        int i=take.dispatch-1,n=CountFiled(dispatches[i],take.cards);
        if(n<filedTasks[i]||(n==filedTasks[i]&&take.score<=filedScores[i]))return;
        filedTasks[i]=n;filedScores[i]=take.score;
        PlayerPrefs.SetInt("shio.dispatch.tasks."+i,n);PlayerPrefs.SetInt("shio.dispatch.score."+i,take.score);
        PlayerPrefs.Save();
    }
    void SendToDesk(int index){
        var brief=dispatches[index];era=brief.camera;weather=brief.conditions;
        selectedDispatch=index;StartRoll();commission=index+1;
    }
    void DispatchDesk(){
        float w=DeskWidth,h=DeskHeight,l=Left,r=Right;Block(new Rect(0,0,w,h),ink);Station(l,31);
        if(Button(new Rect(r-150,24,150,44),"TO DESK",false,false,14))Desk();Rule(l,80,r-l,rule);
        Label(l,100,r-l,81,"THE ASSIGNMENT BOOK",61,paper);
        Label(l,184,r-l,47,"Three editors want different pictures from the same 76 seconds.",24,mutedText);
        float column=Mathf.Min(376,(r-l)*.35f),tx=l+column+43,tw=r-tx;
        for(int i=0;i<dispatches.Length;i++){
            var d=dispatches[i];float y=260+i*96;bool on=i==selectedDispatch;
            Rect box=new Rect(l,y,column,84);Block(box,on?paper:new Color(.08f,.112f,.116f));
            Label(l+15,y+8,column-30,24,Year(d.camera)+"  /  "+d.editor,13,on?ink:amber,true);
            Label(l+15,y+34,column-30,43,d.headline,29,on?ink:paper);
            if(GUI.Button(box,GUIContent.none,GUIStyle.none))selectedDispatch=i;
        }
        var active=dispatches[selectedDispatch];Label(tx,253,tw,43,active.headline.ToUpperInvariant(),37,paper);
        Label(tx,309,tw,72,active.note,22,mutedText,false,TextAnchor.UpperLeft,true);
        for(int i=0;i<active.requests.Length;i++){float y=394+i*46;Rule(tx,y,tw,rule);Label(tx,y+7,tw,35,active.requests[i],21,paper);}
        Rule(l,h-124,r-l,rule);int n=filedTasks[selectedDispatch];
        Label(l,h-103,r-l-340,29,"BEST DISPATCH    "+n+"/3 PICTURES    "+filedScores[selectedDispatch].ToString("0000")+" PTS",15,amber,true);
        Label(l,h-71,r-l-340,33,Year(active.camera)+"   /   "+weatherNames[active.conditions].ToUpperInvariant(),18,mutedText,true);
        if(Button(new Rect(r-287,h-99,287,61),"TAKE ASSIGNMENT",true,false,19))SendToDesk(selectedDispatch);
    }
    void BriefInFinder(float l,float w){
        if(commission<=0||commission>dispatches.Length||room!=Room.Field)return;
        var brief=dispatches[commission-1];int n=0;
        foreach(int id in brief.moments)if(cards.Exists(c=>c.moment==id))n++;
        if(Button(new Rect(l+160,10,152,43),"BRIEF   "+n+"/3",false,false,14))TogglePause();
        if(!paused&&t<5.4f)Label(w*.5f-260,84,520,30,brief.headline.ToUpperInvariant(),19,amber,true,TextAnchor.MiddleCenter);
    }
    void PausedBrief(float w,float h){
        if(commission<=0||commission>dispatches.Length||room!=Room.Field)return;
        var brief=dispatches[commission-1];float x=w*.5f-290,y=h*.5f+110;
        for(int i=0;i<3;i++){int id=brief.moments[i];bool filed=cards.Exists(c=>c.moment==id);
            Label(x,y+31*i,580,30,(filed?"[X]  ":"[ ]  ")+brief.requests[i],16,filed?amber:paper,true,TextAnchor.MiddleLeft);}
    }
}
