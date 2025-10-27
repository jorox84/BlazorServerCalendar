window.CalendarDnD = (function(){
  const state = new Map();

  function init(containerId, options){
    const el = document.getElementById(containerId);
    if(!el) return;
    const info = {
      el,
      dotnetRef: options.dotnetRef,
      dayStartTicks: options.dayStartTicks,
      isWeek: !!options.isWeek,
      snap: options.snap || 15
    };
    state.set(containerId, info);

    el.addEventListener('pointerdown', onPointerDown);
    el.addEventListener('wheel', (e)=>{
      if(e.ctrlKey || e.metaKey){
        e.preventDefault();
        const delta = e.deltaY > 0 ? -1 : 1;
        info.dotnetRef.invokeMethodAsync('JsZoomDelta', delta);
      }
    }, {passive:false});

    let touches = [];
    el.addEventListener('touchstart', (e)=>{ touches = e.touches; }, {passive:true});
    el.addEventListener('touchmove', (e)=>{
      if(e.touches.length===2 && touches.length===2){
        const d1 = dist(touches[0], touches[1]);
        const d2 = dist(e.touches[0], e.touches[1]);
        if(Math.abs(d2-d1) > 8){
          const delta = d2>d1 ? 1 : -1;
          info.dotnetRef.invokeMethodAsync('JsZoomDelta', delta);
          touches = e.touches;
        }
      }
    }, {passive:true});
  }

  function dist(a,b){ const dx=a.clientX-b.clientX, dy=a.clientY-b.clientY; return Math.sqrt(dx*dx+dy*dy); }

  let dragCtx = null;

  function onPointerDown(e){
    const target = e.target.closest('.event-block');
    if(!target) return;
    const container = e.currentTarget;
    const isResize = e.target.closest('.resize-handle') != null;

    const totalHeightPx = container.querySelector('.slots').offsetHeight;

    dragCtx = {
      container,
      target,
      isResize,
      originY: e.clientY,
      originX: e.clientX,
      startTop: target.offsetTop,
      startHeight: target.offsetHeight,
      totalHeightPx
    };

    target.setPointerCapture(e.pointerId);
    container.addEventListener('pointermove', onPointerMove);
    container.addEventListener('pointerup', onPointerUp, {once:true});
  }

  function clamp(v, min, max){ return Math.max(min, Math.min(max, v)); }

  function onPointerMove(e){
    if(!dragCtx) return;
    const dy = e.clientY - dragCtx.originY;
    if(dragCtx.isResize){
      const newHeight = clamp(dragCtx.startHeight + dy, 8, dragCtx.totalHeightPx - dragCtx.startTop);
      dragCtx.target.style.height = newHeight + 'px';
    } else {
      const newTop = clamp(dragCtx.startTop + dy, 0, dragCtx.totalHeightPx - dragCtx.startHeight);
      dragCtx.target.style.top = newTop + 'px';
    }
  }

  function onPointerUp(e){
    const container = dragCtx.container;
    const info = [...state.values()].find(v=>v.el===container);
    if(!info){ dragCtx=null; return; }

    const totalH = dragCtx.totalHeightPx;
    const top = dragCtx.target.offsetTop;
    const height = dragCtx.target.offsetHeight;

    const startRatio = top / totalH;
    const durRatio = height / totalH;

    const dayMs = 24*60*60*1000;
    let newStartMs = Math.round(startRatio * dayMs);
    let newEndMs = Math.round((startRatio + durRatio) * dayMs);

    // Snap
    const snapMs = (info.snap || 15) * 60 * 1000;
    const snap = (ms)=> Math.round(ms / snapMs) * snapMs;
    newStartMs = snap(newStartMs);
    newEndMs = snap(newEndMs);
    if(newEndMs <= newStartMs) newEndMs = newStartMs + snapMs;

    // day column for week
    let dayIndex = 0;
    if(info.isWeek){
      const cols = Array.from(container.querySelectorAll('.day-col'));
      const x = e.clientX;
      for(let i=0;i<cols.length;i++){
        const r = cols[i].getBoundingClientRect();
        if(x >= r.left && x <= r.right){ dayIndex = i; break; }
      }
      info.dotnetRef.invokeMethodAsync('JsApplyMoveResize', parseInt(dragCtx.target.getAttribute('data-event-id')), newStartMs, newEndMs, dayIndex);
    } else {
      info.dotnetRef.invokeMethodAsync('JsApplyMoveResize', parseInt(dragCtx.target.getAttribute('data-event-id')), newStartMs, newEndMs);
    }

    dragCtx = null;
  }

  return { init };
})();
