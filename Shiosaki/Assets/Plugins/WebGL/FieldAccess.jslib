mergeInto(LibraryManager.library,{
    ShiosakiStatus: function(room,seconds,score,marks,era,paused,fov,pan,tilt,plate,match,registered){
        var state={room:UTF8ToString(room),time:seconds,score:score,marks:marks,era:era,paused:!!paused,fov:fov,pan:pan,tilt:tilt,plate:plate,alignment:match,registered:!!registered};
        var last=window.shiosakiState;window.shiosakiState=Object.freeze(state);
        if(!last||last.room!==state.room||last.marks!==state.marks||last.paused!==state.paused){
            var label=document.getElementById('broadcast-status');
            if(label)label.textContent=state.room+(state.paused?', paused':'')+', '+state.marks+' marked shots, '+state.score+' points.';
        }
    }
});
