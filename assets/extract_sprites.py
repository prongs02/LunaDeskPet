from PIL import Image, ImageDraw
import numpy as np
from scipy import ndimage as ndi
from pathlib import Path
import sys
root=Path(__file__).resolve().parent
src=Path(sys.argv[1]) if len(sys.argv)>1 else root/'approved_sheet.png'
im=Image.open(src).convert('RGB')
# Coordinates from the approved concept sheet. Labels are outside the crop.
# Normalized to 1280 x 1170 preview coordinates.
regions={'idle':(88,42,388,348),'happy':(475,37,787,349),'sleep':(868,73,1212,344),'run':(44,413,391,723),'scout':(478,424,797,723),'bow':(862,418,1223,723),'track':(83,796,399,1082),'high':(462,797,843,1080),'low':(870,807,1206,1080)}
for name, coords in regions.items():
    box=tuple(round(v*im.size[i%2]/(1280 if i%2==0 else 1170)) for i,v in enumerate(coords))
    crop=im.crop(box); rgb=np.array(crop).astype(float)
    # Background is pale lavender. Remove exterior connected pale background; preserve enclosed details.
    bg=np.array([233.5,230.5,237.5]); dist=np.linalg.norm(rgb-bg,axis=2)
    pale=dist<24
    seed=np.zeros(pale.shape,bool); seed[[0,-1],:]=pale[[0,-1],:]; seed[:,[0,-1]]=pale[:,[0,-1]]
    exterior=ndi.binary_propagation(seed,mask=pale)
    # Remove pale enclosed voids as well if they are near exact background and large enough.
    holes=pale & ~exterior; labs,n=ndi.label(holes)
    for l in range(1,n+1):
        reg=labs==l
        if reg.sum()>100 and np.median(dist[reg])<7: exterior |= reg
    fg=~exterior
    labs,n=ndi.label(fg)
    for l in range(1,n+1):
        reg=labs==l
        if reg.sum()<15: fg[reg]=False
    # soften only outer edges using color distance and decontaminate matte
    edge=fg & ~ndi.binary_erosion(fg)
    a=np.where(fg,255,0).astype(float); a[edge]=np.clip((dist[edge]-8)/65,0.25,1)*255
    opacity=a[:,:,None]/255
    rgb=np.where(opacity>0,np.clip((rgb-(1-opacity)*bg)/np.maximum(opacity,.01),0,255),0)
    rgba=Image.fromarray(np.dstack((rgb,a)).astype('uint8'),'RGBA')
    bounds=rgba.getbbox(); rgba=rgba.crop(bounds)
    rgba.thumbnail((300,282),Image.Resampling.LANCZOS)
    out=Image.new('RGBA',(320,320)); out.alpha_composite(rgba,((320-rgba.width)//2,310-rgba.height)); out.save(root/(name+'.png'))
    if name=='idle':out.resize((64,64)).save(root/'pet.ico',sizes=[(16,16),(32,32),(48,48),(64,64)])
# actual alpha preview on light and dark surfaces
board=Image.new('RGB',(660,460),'#e8e9ea'); d=ImageDraw.Draw(board)
for i,name in enumerate(regions):
    x=(i%3)*220;y=(i//3)*153
    d.rectangle((x,y,x+219,y+152),fill=('#e8e9ea' if i%2==0 else '#34363c'))
    s=Image.open(root/(name+'.png'));s.thumbnail((125,125));board.paste(s,(x+(220-s.width)//2,y+7),s)
    d.text((x+9,y+137),name,fill=('#333333' if i%2==0 else '#eeeeee'))
board.save(root.parent/'sprites_preview.png')
