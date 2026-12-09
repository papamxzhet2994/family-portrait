// Original CHILDHOOD II model. Run from repository root with Node.js.
const fs=require('node:fs');const path=require('node:path');
const dir='Assets/_Game/Floors/ChildhoodII/InteriorKit';fs.mkdirSync(dir,{recursive:true});
const PI=Math.PI, name='EnamelBath', materials={enamel:[.43,.57,.57],well:[.25,.39,.39],lip:[.54,.66,.65],chip:[.115,.137,.111],iron:[.133,.118,.098],brass:[.30,.22,.11],drain:[.09,.108,.103]};
const vs=[],uv=[],faces=[],g=[];const norm=x=>Math.abs(x)<.000001?0:x;
function face(p,mat){const id=vs.length+1;for(const [x,y,z] of p){vs.push([x,y,z]);uv.push([(x+.95)/1.9,(z+.5)/.98+y*.25]);}for(let j=1;j<p.length-1;j++)faces.push([mat,id,id+j,id+j+1]);}
const N=24;
function ring(x,z,y,cx=0,cz=0,e=.66,n=N){return Array.from({length:n},(_,i)=>{const a=2*PI*i/n,C=Math.cos(a),S=Math.sin(a);return [cx+x*Math.sign(C)*Math.abs(C)**e,y,cz+z*Math.sign(S)*Math.abs(S)**e]})}
function band(a,b,mat){for(let i=0;i<a.length;i++){const j=(i+1)%a.length;face([a[i],b[i],b[j],a[j]],mat);}}
function cap(a,mat,up){const c=[0,a[0][1],0];for(const k of a){c[0]+=k[0]/a.length;c[2]+=k[2]/a.length;}for(let i=0;i<a.length;i++){const j=(i+1)%a.length;face(up?[c,a[j],a[i]]:[c,a[i],a[j]],mat);}}
const tub=[
ring(.69,.273,.126,.04,0),ring(.81,.359,.245,.02,0),ring(.865,.409,.483),ring(.884,.428,.552),
ring(.878,.422,.574),ring(.807,.360,.573),ring(.791,.342,.535),ring(.684,.281,.274,.018),
ring(.595,.235,.215,.041),ring(.568,.214,.213,.041)
];
cap(tub[0],'iron',false);for(let i=1;i<tub.length;i++)band(tub[i-1],tub[i],i>=6?'well':i>=4?'lip':'enamel');cap(tub.at(-1),'well',true);
for(const x of [-.61,.61])for(const z of [-.24,.24]){
 const q=ring(.075,.052,0,x*1.04,z*1.09,.82,8),r=ring(.038,.041,.046,x*1.04,z*1.05,.82,8),s=ring(.063,.047,.142,x*.95,z*.89,.82,8);
 cap(q,'iron',false);band(q,r,'iron');band(r,s,'iron');cap(s,'iron',true);
}
const drainBase=ring(.047,.046,.216,.485,0,1,12),drainTop=ring(.042,.041,.222,.485,0,1,12);
band(drainBase,drainTop,'brass');cap(drainTop,'iron',true);
for(let i=0;i<5;i++){const a=i*2*PI/5;cap(ring(.0048,.0048,.2225,.485+.021*Math.cos(a),.021*Math.sin(a),1,6),'drain',true)}
const pipe=ring(.022,.022,.576,.828,0,1,10),pipe2=ring(.019,.019,.655,.828,0,1,10),pipe3=ring(.018,.018,.692,.795,0,1,10),pipe4=ring(.016,.016,.686,.747,0,1,10),pipe5=ring(.016,.016,.674,.73,0,1,10);band(pipe,pipe2,'brass');band(pipe2,pipe3,'brass');band(pipe3,pipe4,'brass');band(pipe4,pipe5,'brass');cap(pipe5,'iron',false);
for(const z of [-.075,.075]){const k=ring(.019,.019,.577,.828,z,1,10),l=ring(.02,.020,.613,.828,z,1,10),m=ring(.041,.032,.625,.828,z,.86,8);band(k,l,'brass');cap(m,'brass',true);}
for(let i=0;i<10;i++){let ix=(i*7+1)%N,j=(ix+1)%N;const a=tub[4][ix],b=tub[4][j],c=tub[5][ix];const p=(u,v)=>[a[0]+u*(b[0]-a[0])+v*(c[0]-a[0]),.575,a[2]+u*(b[2]-a[2])+v*(c[2]-a[2])];const w=.14+(i%3)*.07;face([p(.19,.035),p(.21,.41),p(.19+w,.13)],'chip')}
const vfmt=v=>v.map(t=>norm(t).toFixed(6)).join(' ');
let obj='# FAMILY PORTRAIT: original hand-authored procedural surface; metres, Y up.\nmtllib EnamelBath.mtl\no EnamelBath\ns off\n'+vs.map(v=>'v '+vfmt(v)).join('\n')+'\n'+uv.map(v=>'vt '+vfmt(v)).join('\n')+'\n';let last='';for(const [m,...f] of faces){if(last!==m){obj+='usemtl '+m+'\n';last=m;}obj+='f '+f.map(x=>x+'/'+x).join(' ')+'\n';}
let mtl='';for(const [m,kd] of Object.entries(materials))mtl+='newmtl '+m+'\nKd '+kd.join(' ')+'\nKa 0.1 0.1 0.1\nKs 0.03 0.03 0.03\nNs 18\nd 1\nillum 2\n\n';
const meta=(guid,str)=>'fileFormatVersion: 2\nguid: '+guid+'\n'+str;
const files={ [name+'.obj']:obj,[name+'.mtl']:mtl,[name+'.obj.meta']:meta('d3ff6ff3ebe34ddb9dff0b88cd41c8f2','ModelImporter:\n  serializedVersion: 22200\n  materials:\n    materialImportMode: 1\n    materialName: 0\n    materialSearch: 1\n    materialLocation: 1\n  meshes:\n    globalScale: 1\n    isReadable: 0\n  tangentSpace:\n    normalImportMode: 1\n  animationType: 0\n  importAnimation: 0\n'),[name+'.mtl.meta']:meta('d3ff6ff3ebe34ddb9dff0b88cd41c8f3','DefaultImporter:\n  externalObjects: {}\n')};for(const [f,v] of Object.entries(files))fs.writeFileSync(path.join(dir,f),v);fs.writeFileSync(dir+'.meta',meta('d3ff6ff3ebe34ddb9dff0b88cd41c8f4','folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n'));
const bad=faces.filter(([,a,b,c])=>{a=vs[a-1];b=vs[b-1].map((x,i)=>x-a[i]);c=vs[c-1].map((x,i)=>x-a[i]);return Math.hypot(b[1]*c[2]-b[2]*c[1],b[2]*c[0]-b[0]*c[2],b[0]*c[1]-b[1]*c[0])<1e-10;});if(bad.length)throw Error('Degenerate faces: '+bad.length);console.log(vs.length+' vertex corners, '+faces.length+' triangles; '+Object.keys(materials).length+' slots');
