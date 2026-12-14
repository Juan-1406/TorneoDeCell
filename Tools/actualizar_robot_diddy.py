"""Prepare the 17 supplied replacement robot sheets; retain all original artwork.

Connected silhouette masks remove stray neighboring pixels. Each extracted frame
is aligned by its mechanical foot, rather than its changing arm/body bounding box.
This prepares authored sprites only; it does not synthesize artwork.
"""
from pathlib import Path
from collections import deque
import hashlib,json,shutil,sys
import numpy as np
from PIL import Image,ImageFilter

ROOT=Path(__file__).resolve().parents[1]
DEST=ROOT/'Assets/_Project/Jefes/Diddy/Fase3'
SOURCES={
 'Idle':('5ff6c184-499e-4de7-85c7-bb0f6e1c1594.png',3,2),
 'Encendido':('cba0be4a-e2b4-44ed-94c5-0ef74a0404a2.png',3,2),
 'PrepararPunio':('5d3bf4ab-87c7-40f7-aadd-966fab7449c8.png',3,2),
 'Punio':('a319e360-af89-4c08-b823-e73026dd7840.png',3,2),
 'Manos':('c1bde71b-9eba-434c-b189-db1865989d26.png',3,2),
 'Misiles':('6c2f4ddc-222d-427b-a3cd-6bdb11a6e5cf.png',3,2),
 'Cargar':('ad706584-67b5-4557-a18d-86d87c9fce36.png',3,2),
 'Disparar':('b6958d34-c715-455c-9e95-aee93a75b684.png',3,2),
 'Recuperar':('20e19189-0bd6-4456-8e0d-51079b3d5413.png',3,2),
 'Tragamonedas':('2877b4ed-d6f3-4ddc-899b-d7343fa7d59d.png',3,2),
 'Fichas':('99ef1276-ce12-475b-8604-323d4e4c6c96.png',3,2),
 'Drones':('9b2e98eb-afe2-41d6-bb2f-44da6841c94e.png',3,2),
 'Danio':('a22487b8-c47e-421d-a219-96047b788aa4.png',3,2),
 'Sobrecarga':('b48e6b81-2cd5-4b28-8931-51892f6a661c.png',3,2),
 'Averiado':('b0dbb42f-150d-4191-b193-91ea5a0ad34a.png',3,2),
 'Critico':('074f4081-c5d5-4cee-9c23-69fb6327ffbb.png',3,2),
 'Destruccion':('bdd44cce-b506-4267-943d-7bbcc89f15d1.png',5,2),
}

def silhouette(cell):
    a=np.array(cell);a[a[:,:,3]<32]=0
    w,h=cell.size;size=(max(1,w//4),max(1,h//4))
    m=np.array(Image.fromarray(a[:,:,3]).resize(size,Image.Resampling.NEAREST))>160
    labels=np.zeros(m.shape,np.int32);groups=[];n=0
    for y,x in zip(*np.where(m)):
        if labels[y,x]:continue
        n+=1;q=deque([(int(y),int(x))]);labels[y,x]=n;points=[]
        while q:
            yy,xx=q.popleft();points.append((yy,xx))
            for dy,dx in ((0,1),(0,-1),(1,0),(-1,0)):
                ny,nx=yy+dy,xx+dx
                if 0<=ny<m.shape[0] and 0<=nx<m.shape[1] and m[ny,nx] and not labels[ny,nx]:
                    labels[ny,nx]=n;q.append((ny,nx))
        groups.append(points)
    largest=max(range(n),key=lambda i:len(groups[i]));pts=np.array(groups[largest])
    lo=pts.min(axis=0)-3;hi=pts.max(axis=0)+3
    keep=[i+1 for i,p in enumerate(groups) if len(p)>10 and np.all(np.array(p).min(axis=0)>=lo) and np.all(np.array(p).max(axis=0)<=hi)]
    mask=Image.fromarray((np.isin(labels,keep)*255).astype('uint8')).resize((w,h),Image.Resampling.NEAREST).filter(ImageFilter.MaxFilter(7))
    a[np.array(mask)==0]=0
    # The destruction sheet contains isolated red matte residue outside its contour.
    solid=a[:,:,3]>200;yy,xx=np.where(solid);foot=int(yy.max())+1
    base=solid&(a[:,:,0].astype(float)>a[:,:,1]*1.45)&(a[:,:,2].astype(float)>a[:,:,1]*1.1)&(a[:,:,1]>20)
    base[:max(0,foot-22)]=False;base[max(0,foot-5):]=False
    by,bx=np.where(base)
    left,right=np.quantile(bx,[.01,.99]);cx=(left+right)*.5
    box=Image.fromarray(a).getbbox()
    return Image.fromarray(a),cx,foot,float(right-left),box

def anchors(a,cx,foot):
    yy,xx=np.indices(a.shape[:2]);alpha=a[:,:,3]>150
    # Locate the circular gold lens rim, not the glow (which changes shape and can
    # illuminate the waist below the actual aperture).
    gold=alpha&(a[:,:,0]>a[:,:,1]*1.12)&(a[:,:,1]>a[:,:,2]*1.25)
    candidates=np.array([(x,y) for y in range(max(36,foot-205),foot-120) for x in range(round(cx-8),round(cx+70))])
    theta=np.arange(64)*np.pi/32
    scores=np.zeros(len(candidates))
    for radius in (29,32,35):
        sx=np.clip(np.rint(candidates[:,0,None]+np.cos(theta)*radius).astype(int),0,a.shape[1]-1)
        sy=np.clip(np.rint(candidates[:,1,None]+np.sin(theta)*radius).astype(int),0,a.shape[0]-1)
        scores+=gold[sy,sx].sum(axis=1)
    center=a[candidates[:,1],candidates[:,0]]
    scores-=np.maximum(0,center[:,1]-center[:,2])*1.5
    lens=tuple(map(float,candidates[int(scores.argmax())]))
    glow=alpha&(xx>cx-12)&(xx<cx+65)&(yy>foot-205)&(yy<foot-120)&(a[:,:,2]>170)&(a[:,:,0]>110)&(a[:,:,2]>a[:,:,1]*.95)&(a[:,:,2]>a[:,:,0]*.85)
    gy,gx=np.where(glow)
    if len(gx)>20:
        weights=(a[gy,gx,:3].sum(axis=1)/765)**6
        lens=(float(np.average(gx,weights=weights)),float(np.average(gy,weights=weights)))
    hand=alpha&(xx>cx+110)&(yy>foot-270)&(yy<foot-70)
    hy,hx=np.where(hand)
    right=float(np.quantile(hx,.98));tip=hand&(xx>right-20)
    ty,tx=np.where(tip)
    return {'lenses':lens,'hands':(right,float(np.median(ty))),
            'launchers':(cx+130,foot-295),'slots':(lens[0],lens[1]-62),
            'cabins':(cx-3,float(np.where(alpha)[0].min())+90)}

def prepare(source):
    doc=json.loads((DEST/'Recursos.json').read_text(encoding='utf-8'))
    folder=DEST/'RobotNuevo';original=folder/'Originales';sprites=folder/'Sprites'
    original.mkdir(parents=True,exist_ok=True);sprites.mkdir(exist_ok=True)
    prepared={};records=[];frames_by_name={};cw,ch=640,544;bottom=ch-20
    for name,(filename,cols,rows) in SOURCES.items():
        path=source/filename;shutil.copyfile(path,original/filename)
        im=Image.open(path).convert('RGBA');frames=[];cuts=[];anchor_sets={k:[] for k in ('lenses','hands','launchers','slots','cabins')}
        atlas=Image.new('RGBA',(cw*cols,ch*rows))
        for i in range(cols*rows):
            grid=(round(i%cols*im.width/cols),round(i//cols*im.height/rows),round((i%cols+1)*im.width/cols),round((i//cols+1)*im.height/rows))
            # Search beyond nominal cells for extended fingers/arms. Actual cuts
            # follow connected silhouettes, not a blind fixed-grid sprite slice.
            pad=24 if name!='Destruccion' else 0
            rect=(max(0,grid[0]-pad),max(0,grid[1]-pad),min(im.width,grid[2]+pad),min(im.height,grid[3]+pad))
            cell,cx,foot,width,box=silhouette(im.crop(rect));a=np.array(cell).astype(float);points=anchors(a,cx,foot)
            if name=='Misiles':
                px,py=[(398,160),(402,148),(397,100),(395,95),(400,151),(400,165)][i]
                points['launchers']=(px+grid[0]-rect[0],py+grid[1]-rect[1])
            # Normalize the stable foot only. Avoid the gold-color quantiles used by
            # the old importer, which changed scale whenever the legs/arms moved.
            factor=320/width
            if not .7<factor<1.6:raise ValueError((name,i,'unexpected base',width))
            crop=cell.crop(box);crop=crop.resize((round(crop.width*factor),round(crop.height*factor)),Image.Resampling.LANCZOS)
            x=round(cw*.5-(cx-box[0])*factor);y=round(bottom-(foot-box[1])*factor)
            if min(x,y)<0 or x+crop.width>cw or y+crop.height>ch:raise ValueError((name,i,'overflow',x,y,crop.size))
            frame=Image.new('RGBA',(cw,ch));frame.paste(crop,(x,y));frames.append(frame);atlas.paste(frame,(i%cols*cw,i//cols*ch))
            for key,(px,py) in points.items():anchor_sets[key].append({'x':(px-cx)*factor/120,'y':(foot-py)*factor/120})
            cuts.append({'rect':rect,'silhouette':box,'baseCenter':cx,'baseFoot':foot,'baseWidth':width,'scale':factor,'offset':[x,y]})
        path=sprites/(name+'.png');atlas.save(path)
        h=dict(name=name,path=path.relative_to(DEST).as_posix(),columns=cols,rows=rows,count=cols*rows,fps=8 if name in ('Idle','Averiado','Critico') else 12,
               actor=True,cellWidth=cw,cellHeight=ch,pivotX=.5,pivotY=20/ch,source=filename,**anchor_sets)
        prepared[name]=h;frames_by_name[name]=frames
        records.append({'name':name,'source':filename,'sha256':hashlib.sha256((original/filename).read_bytes()).hexdigest(),'frames':cuts})
    # Split launch preparation/execution/closing without inventing extra poses.
    for name,indices in [('AbrirLanzador',[0,1,2]),('CerrarLanzador',[4,5])]:
        frames=[frames_by_name['Misiles'][i] for i in indices];atlas=Image.new('RGBA',(cw*len(frames),ch))
        for i,f in enumerate(frames):atlas.paste(f,(i*cw,0))
        path=sprites/(name+'.png');atlas.save(path);h=dict(prepared['Misiles'])
        h.update(name=name,path=path.relative_to(DEST).as_posix(),columns=len(frames),rows=1,count=len(frames))
        for key in ('lenses','hands','launchers','slots','cabins'):h[key]=[prepared['Misiles'][key][i] for i in indices]
        prepared[name]=h
    # Damaged part patches come from the new design too. Their opaque interior
    # covers intact animated art and follows the corresponding per-frame anchor.
    patches=[('NucleoRoto','Destruccion',3,'lenses',(112,100)),('RodillosRotos','Destruccion',4,'slots',(128,78)),
             ('LanzadorIntegradoRoto','Idle',0,'launchers',(74,100))]
    for name,src,i,key,(w,h) in patches:
        p=prepared[src][key][i];cx=cw*.5+p['x']*120;cy=bottom-p['y']*120
        cut=frames_by_name[src][i].crop((round(cx-w*.5),round(cy-h*.5),round(cx+w*.5),round(cy+h*.5)))
        a=np.array(cut);yy,xx=np.indices(a.shape[:2]);edge=np.minimum.reduce([xx,yy,w-1-xx,h-1-yy])/4
        a[:,:,3]=(a[:,:,3]*np.clip(edge,0,1)).astype('uint8');path=sprites/(name+'.png');Image.fromarray(a).save(path)
        prepared[name]=dict(name=name,path=path.relative_to(DEST).as_posix(),columns=1,rows=1,count=1,fps=1,actor=False,cellWidth=w,cellHeight=h,
                            pivotX=.5,pivotY=.5,lenses=[{'x':0,'y':0}],hands=[{'x':0,'y':0}],source=prepared[src]['source'])
    old=[h for h in doc['sheets'] if h['name'] not in prepared]
    doc['sheets']=old+list(prepared.values());doc['robotReplacement']={'version':2,'originals':records,'notes':
        '17 supplied sheets. No distinct Jackpot sheet: Sobrecarga and existing symbols provide that state. All previous originals and atlases retained.'}
    (DEST/'Recursos.json').write_text(json.dumps(doc,indent=2),encoding='utf-8')
    print('Prepared',len(records),'new originals;',sum(h['count'] for h in prepared.values() if h['actor']),'robot frames.')

if __name__=='__main__':prepare(Path(sys.argv[1]))
