mergeInto(LibraryManager.library,{
    ShiosakiCameraPreset: function(){
        var year=new URLSearchParams(window.location.search).get('camera');
        return year==='1946'?0:year==='1986'?1:year==='1976'?2:-1;
    },
    ShiosakiTakePinch: function(){
        var factor=window.shiosakiPinch||1;window.shiosakiPinch=1;
        return Math.max(.15,Math.min(6,factor));
    },
    ShiosakiDownloadMedia: function(ptr,length,name,mime){
        var bytes=HEAPU8.slice(ptr,ptr+length),url=URL.createObjectURL(new Blob([bytes],{type:UTF8ToString(mime)}));
        var link=document.createElement('a');link.href=url;link.download=UTF8ToString(name);document.body.appendChild(link);link.click();link.remove();
        setTimeout(function(){URL.revokeObjectURL(url);},30000);
    },
    ShiosakiStatus: function(room,seconds,score,marks,era,paused,fov,pan,tilt,plate,match,registered){
        var state={room:UTF8ToString(room),time:seconds,score:score,marks:marks,era:era,paused:!!paused,fov:fov,pan:pan,tilt:tilt,plate:plate,alignment:match,registered:!!registered};
        var last=window.shiosakiState;window.shiosakiState=Object.freeze(state);
        if(!last||last.room!==state.room||last.marks!==state.marks||last.paused!==state.paused){
            var label=document.getElementById('broadcast-status');
            if(label)label.textContent=state.room+(state.paused?', paused':'')+', '+state.marks+' marked shots, '+state.score+' points.';
        }
    }
});
