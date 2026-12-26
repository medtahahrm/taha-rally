const fs=require('fs'),vm=require('vm'); const [,,src,out,id]=process.argv;
const L=fs.readFileSync(src,'utf8').split('\n'); const at=n=>L.findIndex(l=>l.startsWith('// ==== '+n));
const code=L.slice(at('00_util'),at('50_render.js')).join('\n');
const ctx2d=()=>new Proxy({},{get:(t,k)=>k in t?t[k]:(k==='createImageData'||k==='getImageData')?((a,b,c,d)=>({data:new Uint8ClampedArray(4*(c||a)*(d||b))})):()=>({addColorStop(){}}),set:(t,k,v)=>(t[k]=v,true)});
const el=()=>({width:1,height:1,style:{},getContext:ctx2d,appendChild(){}});
const sb={console,performance,Math,document:{createElement:el,getElementById:el,addEventListener(){}},navigator:{userAgent:''},location:{hash:''},addEventListener(){}}; sb.window=sb; sb.globalThis=sb;
vm.createContext(sb);
vm.runInContext(code+`\n;globalThis.__x={STAGES,STAGE_BY_ID,buildWorld,initHeights,heightAt,SURF,botTime,PARS:typeof PARS!=='undefined'?PARS:null};`,sb);
const x=sb.__x,st=x.STAGE_BY_ID[id],W=x.buildWorld(st); if(!W.gridReady) try{x.initHeights(W);}catch(e){console.log('initHeights',e.message);}
const T=W.track,U=7.5,r=v=>Math.round(v*1000)/1000,surf=Object.fromEntries(Object.entries(x.SURF).map(([k,v])=>[v,k]));
const road=[]; for(let i=0;i<T.n;i++) road.push({x:r(T.x[i]/U),z:r(-T.y[i]/U),y:r(x.heightAt(W,T.x[i],T.y[i])/U),halfWidth:r(T.w[i]/U),surface:surf[T.surf[i]]});
const objects=[]; for(let o=0;o<W.on;o++){ if(W.om[o]<0) continue; objects.push({model:W.models[W.om[o]].name,x:r(W.ox[o]/U),z:r(-W.oy[o]/U),y:r(x.heightAt(W,W.ox[o],W.oy[o])/U)}); }
const d={id,name:st.name,country:st.country.name,weather:st.weather,time:st.time,par:x.PARS&&x.PARS[id],lengthM:r(T.length/U),startIndex:T.startI,finishIndex:T.finishI,marks:T.marks,zones:T.zones,notes:T.notes,road,objects};
fs.writeFileSync(out,JSON.stringify(d));
let gap=0,slope=0; for(let i=1;i<road.length;i++){const a=road[i-1],b=road[i],h=Math.hypot(b.x-a.x,b.z-a.z); gap=Math.max(gap,h); slope=Math.max(slope,Math.abs(b.y-a.y)/h);}
const ys=road.map(p=>p.y),c={}; objects.forEach(o=>c[o.model]=(c[o.model]||0)+1);
console.log({name:d.name,lengthM:d.lengthM,points:road.length,maxGapM:r(gap),maxSlope:r(slope),height:[Math.min(...ys),Math.max(...ys)],width:[Math.min(...road.map(p=>p.halfWidth*2)),Math.max(...road.map(p=>p.halfWidth*2))],surfaces:[...new Set(road.map(p=>p.surface))],notes:d.notes.length,nan:road.some(p=>Object.values(p).some(v=>v!==v||v==null)),par:d.par,objects:objects.length}); console.log(c); console.log(JSON.stringify(d.notes.slice(0,3)));
