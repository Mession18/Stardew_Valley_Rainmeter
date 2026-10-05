"""Rebuild current game-derived artwork into builds/, never into a live skin."""
from pathlib import Path
import sys, argparse, json, math, calendar, shutil, hashlib
from PIL import Image, ImageDraw, ImageFont, ImageChops
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
import project
R=project.ROOT
IMG=None
RES=None
INK=(86,40,14,255)
DIGITS={'0':['111','101','101','101','111'],'1':['010','110','010','010','111'],'2':['111','001','111','100','111'],'3':['111','001','111','001','111'],'6':['111','100','111','101','111'],'8':['111','101','111','101','111']}


def nine(im,w,h,pixel):
 a,b=im.width//3,im.height//3;out=Image.new('RGBA',(w,h));dx=[0,a*pixel,w-a*pixel,w];dy=[0,b*pixel,h-b*pixel,h];sx=[0,a,im.width-a,im.width];sy=[0,b,im.height-b,im.height]
 for y in range(3):
  for x in range(3):
   out.paste(im.crop((sx[x],sy[y],sx[x+1],sy[y+1])).resize((dx[x+1]-dx[x],dy[y+1]-dy[y]),Image.Resampling.NEAREST),(dx[x],dy[y]))
 return out

def calendar_text(month,day,weekday):return f'{month}月{day}日（'+ '日一二三四五六'[weekday-1]+'）'

def clock_text(hour,minute):return ('上午' if hour<12 else '下午')+f' {hour%12 or 12}:{minute:02d}'

def label(draw,text,x,y,color):
    for char in text:
        for row,line in enumerate(DIGITS[char]):
            for col,bit in enumerate(line):
                if bit=='1':draw.point((x+col,y+row),fill=color)
        x+=4

def blend(a,b,t):return tuple(round(x*(1-t)+y*t) for x,y in zip(a,b))

def sky(hour):
    colors=[(6,(244,198,134)),(9,(160,221,247)),(12,(133,208,243)),(15,(157,205,239)),
            (18,(231,160,125)),(21,(74,92,143)),(24,(51,66,111)),(27,(65,79,126)),(30,(185,164,177))]
    for (h1,a),(h2,b) in zip(colors,colors[1:]):
        if h1<=hour<=h2:return blend(a,b,(hour-h1)/(h2-h1))
    return colors[0][1]

def weighted_text(text,font,canvas_size,max_width,stroke,out):
    box=font.getbbox(text,stroke_width=stroke)
    glyph=Image.new('RGBA',(box[2]-box[0]+4,box[3]-box[1]+4))
    ImageDraw.Draw(glyph).text((2-box[0],2-box[1]),text,font=font,fill=INK,stroke_width=stroke,stroke_fill=INK)
    glyph=glyph.crop(glyph.getbbox());natural_width=glyph.width
    if glyph.width>max_width:
        glyph=glyph.resize((max_width,glyph.height),Image.Resampling.LANCZOS)
    assert glyph.height<=canvas_size[1]-4,(text,glyph.size,canvas_size)
    image=Image.new('RGBA',canvas_size)
    image.alpha_composite(glyph,((image.width-glyph.width)//2,(image.height-glyph.height)//2))
    image.save(out);box=image.getbbox()
    assert box[0]>=2 and box[1]>=2 and box[2]<=image.width-2 and box[3]<=image.height-2,(text,box)
    return {'natural_width':natural_width,'ink_width':box[2]-box[0],'ink_height':box[3]-box[1]}

def typography(p):
    folder=IMG/'Type';path=R/'assets/fonts/KNMaiyuan-Regular.ttf'
    date_size=round(7*p);time_size=round(7*p);stroke=max(1,round(p/4))
    date_font=ImageFont.truetype(str(path),date_size);time_font=ImageFont.truetype(str(path),time_size)
    report={'font':'KN Maiyuan','date_pixels':date_size,'time_pixels':time_size,'stroke_pixels':stroke,
            'date_count':0,'time_count':0,'samples':{},'paper_x_range':[27*p,66*p],
            'text_center_x':46.5*p,'max_ink_width':37*p}
    for month in range(1,13):
        for day in range(1,calendar.monthrange(2024,month)[1]+1):
            for weekday in range(1,8):
                text=calendar_text(month,day,weekday)
                info=weighted_text(text,date_font,(42*p,11*p),37*p,stroke,folder/f'calendar8-{month:02d}-{day:02d}-{weekday}.png')
                report['date_count']+=1
                if (month,day,weekday) in ((10,3,7),(12,31,5)):report['samples'][text]=info
    for hour in range(24):
        for minute in range(60):
            text=clock_text(hour,minute)
            info=weighted_text(text,time_font,(42*p,10*p),37*p,stroke,folder/f'clock8-{hour:02d}-{minute:02d}.png')
            report['time_count']+=1
            if (hour,minute) in ((11,11),(23,11),(12,58),(0,0)):report['samples'][text]=info
    (RES.parent/'typography.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')

def body_only(original,p):
    body=original.copy()
    # Clear the whole old left assembly, including its rim and connector.
    ImageDraw.Draw(body).rectangle((0,0,25,42),fill=(0,0,0,0))
    body=body.resize((71*p,43*p),Image.Resampling.NEAREST)
    assert body.getchannel('A').crop((0,0,26*p,43*p)).getbbox() is None
    return body

def dial_plate(p):
    # This image has no pixels copied from the old dial. Pivot: (22,21).
    plate=Image.new('RGBA',(26,43));d=ImageDraw.Draw(plate)
    for y in range(43):
        for x in range(23):
            radius=math.hypot(x-22,y-21)
            if radius>21.35:continue
            if radius>20.6:color=(83,41,26,255)
            elif radius>19.65:color=(155,79,25,255)
            elif radius>18.65:color=(244,166,48,255)
            elif radius>17.65:color=(184,94,20,255)
            elif radius>17.0:color=(104,59,39,255)
            else:color=sky(6+math.atan2(22-x,y-21)/math.pi*24)+(255,)
            d.point((x,y),fill=color)
    for x,col in [(22,(102,49,24,255)),(23,(230,145,30,255)),(24,(188,96,17,255)),(25,(247,172,52,255))]:
        d.line((x,2,x,40),fill=col)
    d.line((22,0,25,0),fill=(103,53,29,255));d.line((22,1,25,1),fill=(228,150,51,255))
    d.line((22,41,25,41),fill=(192,105,30,255));d.line((22,42,25,42),fill=(92,43,27,255))
    plate=plate.resize((52,86),Image.Resampling.NEAREST);d=ImageDraw.Draw(plate)
    for n in range(9):
        a=math.pi*n/8;r1=32;r2=28 if n%2==0 else 30
        start=(min(42,round(44-r1*math.sin(a))),round(42+r1*math.cos(a)))
        end=(min(42,round(44-r2*math.sin(a))),round(42+r2*math.cos(a)))
        d.line((start,end),fill=(250,223,162,255),width=1)
    for text,x,y,night in [('06',34,68,False),('12',18,61,False),('18',10,40,False),('00',18,19,True),('06',34,12,True)]:
        label(d,text,x,y,(250,231,186,255) if night else (88,61,36,255))
    d.ellipse((29,60,38,69),fill=(255,232,123,255))
    for line in ((33,58,33,59),(33,70,33,71),(27,64,28,64),(39,64,40,64)):d.line(line,fill=(255,232,123,255))
    for point in ((27,15),(13,31),(29,34)):d.point(point,fill=(222,230,244,255))
    return plate.resize((26*p,43*p),Image.Resampling.NEAREST)

def hand_images(p):
    hand=Image.new('RGBA',(86,86));d=ImageDraw.Draw(hand)
    d.polygon([(42,10),(37,17),(40,17),(40,42),(44,42),(44,17),(47,17)],fill=(103,49,24,255))
    d.polygon([(42,12),(39,16),(41,16),(41,41),(43,41),(43,16),(45,16)],fill=(247,179,49,255))
    d.line((41,17,41,39),fill=(255,222,111,255),width=1)
    d.ellipse((39,39,45,45),fill=(105,52,26,255));d.ellipse((40,40,44,44),fill=(239,165,38,255));d.point((41,40),fill=(255,225,131,255))
    hand=hand.resize((43*p,43*p),Image.Resampling.NEAREST)
    for index in range(721):
        hand.rotate(-(180+index/4),resample=Image.Resampling.NEAREST,center=(21*p,21*p)).save(IMG/f'dial8-pointer-{index:03d}.png')

def moon_assets(p):
    # 64 ordered phases; right-lit waxing / left-lit waning for the north-up diagram.
    for direction in ('n','s'):
        for index in range(64):
            phase=index/64*2*math.pi;moon=Image.new('RGBA',(14,14));d=ImageDraw.Draw(moon)
            lightx=math.sin(phase);lightz=-math.cos(phase)
            if direction=='s':lightx=-lightx
            for y in range(14):
                for x in range(14):
                    nx=(x-6.5)/6.6;ny=(y-6.5)/6.6;r2=nx*nx+ny*ny
                    if r2<=1:
                        nz=math.sqrt(1-r2);lit=nx*lightx+nz*lightz>0
                        col=(252,234,188,255) if lit else (67,77,113,255)
                        if lit and (x,y) in [(4,4),(5,4),(9,8),(9,9)]:col=(224,212,182,255)
                        d.point((x,y),fill=col)
            moon.resize((7*p,7*p),Image.Resampling.NEAREST).save(IMG/f'moon7-{direction}-{index:02d}.png')

def money_assets(p):
    out=IMG/'Type';font=ImageFont.truetype(str(R/'assets/fonts/KNMaiyuan-Regular.ttf'),7*p)
    atlas=Image.open(R/'assets/original/Cursors.png').convert('RGBA')
    for digit in range(10):
        # Read-only decompilation of the installed game's MoneyDial.draw:
        # source Rectangle(286, 502 - digit * 8, 5, 8), Color.Maroon, scale 4.
        y=502-digit*8
        source=atlas.crop((286,y,291,y+8))
        glyph=ImageChops.multiply(source,Image.new('RGBA',source.size,(128,0,0,255)))
        glyph=glyph.resize((5*p,8*p),Image.Resampling.NEAREST)
        canvas=Image.new('RGBA',(6*p,9*p));canvas.alpha_composite(glyph,(p//2,p//2))
        canvas.save(out/f'up-{digit}.png')
    # MoneyDial only contains digits. Add matching small separators for a duration.
    for name in ('colon','d'):
        base=Image.new('RGBA',(5,8));d=ImageDraw.Draw(base)
        if name=='colon':d.rectangle((2,2,2,3),fill=(128,0,0,255));d.rectangle((2,5,2,6),fill=(128,0,0,255))
        else:d.line([(4,0),(4,6),(1,6),(0,5),(0,3),(1,2),(4,2)],fill=(128,0,0,255))
        canvas=Image.new('RGBA',(6*p,9*p));canvas.alpha_composite(base.resize((5*p,8*p),Image.Resampling.NEAREST),(p//2,p//2));canvas.save(out/f'up-{name}.png')


def weather_assets(p):
 atlas=Image.open(R/'assets/original/Cursors.png').convert('RGBA')
 for name,i in {'sunny':2,'rain':1,'storm':4,'snow':5}.items():
  atlas.crop((317+12*i,421,329+12*i,429)).resize((12*p,8*p),Image.Resampling.NEAREST).save(IMG/('weather-'+name+'.png'))
 for name in ('cloudy','fog','unknown'):
  im=Image.new('RGBA',(12,8),(133,210,237,255));d=ImageDraw.Draw(im)
  if name=='unknown':
   d.rectangle((0,0,11,7),fill='#557A8E');d.line([(4,1),(7,1),(7,3),(5,3),(5,4)],fill='#FFE0A2');d.point((5,6),fill='#FFE0A2')
  else:
   d.rectangle((2,3,10,5),fill='#B3BECD');d.rectangle((4,1,8,5),fill='#E4E4EA');d.rectangle((2,3,9,4),fill='#E4E4EA')
   if name=='fog':d.line((0,6,11,6),fill='#D7DEE4');d.line((2,7,9,7),fill='#D7DEE4')
  im.resize((12*p,8*p),Image.Resampling.NEAREST).save(IMG/('weather-'+name+'.png'))

def base_assets(p):
    atlas=Image.open(R/'assets/original/Cursors.png').convert('RGBA')
    menu=Image.open(R/'assets/original/MenuTiles.png').convert('RGBA')
    for name,(x,y,w,h) in {'quest':(383,493,11,14),'close':(337,494,12,12),'panel':(384,373,18,18),'row':(384,396,15,15)}.items():
        atlas.crop((x,y,x+w,y+h)).save(IMG/(name+'.png'))
    for n in range(4):atlas.crop((406,441+n*8,418,449+n*8)).resize((12*p,8*p),Image.Resampling.NEAREST).save(IMG/f'season-{n}.png')
    for n in range(2):atlas.crop((128+16*n,208,144+16*n,224)).resize((12*p,12*p),Image.Resampling.NEAREST).save(IMG/f'quest-ping-{n}.png')
    for name,(x,y) in {'slot':(128,128),'slot-selected':(0,896)}.items():menu.crop((x,y,x+64,y+64)).save(IMG/(name+'.png'))
    bar=nine(menu.crop((0,256,60,316)),800,96,1);slot=Image.open(IMG/'slot.png')
    for n in range(12):bar.alpha_composite(slot,(16+n*64,16))
    bar.resize((600,72),Image.Resampling.NEAREST).save(IMG/'hotbar.png')
    for checked in (False,True):
        im=Image.new('RGBA',(14,14),(0,0,0,0));d=ImageDraw.Draw(im);d.rectangle((1,1,12,12),fill='#793D1C');d.rectangle((2,2,11,11),fill='#D49A55');d.rectangle((3,3,10,10),fill='#FFE0A2')
        if checked:d.line([(3,7),(6,10),(11,4)],fill='#36792F',width=2)
        im.save(IMG/('checked.png' if checked else 'unchecked.png'))
    money=atlas.crop((340,472,405,489));d=ImageDraw.Draw(money)
    d.rectangle((2,5,6,13),fill='#D18005');d.line((2,5,6,5),fill='#713A1E');d.line((2,13,6,13),fill='#713A1E');d.line([(2,6),(4,9),(6,6)],fill='#FFF0BA');d.line([(2,12),(4,9),(6,12)],fill='#FFE373')
    money.resize((65*p,17*p),Image.Resampling.NEAREST).save(IMG/'uptime-frame.png')
    tile=Image.open(IMG/'quest.png').convert('RGBA');glyph=tile.crop((4,4,7,12));holder=tile.copy();ImageDraw.Draw(holder).rectangle((4,4,6,11),fill=(220,123,5,255))
    holder.resize((11*p,14*p),Image.Resampling.NEAREST).save(IMG/'quest-holder14.png');glyph.resize((3*p,8*p),Image.Resampling.NEAREST).save(IMG/'quest-mark14.png')


def tab_assets(p):
 font=ImageFont.truetype(str(RES/'Fonts/KNMaiyuan-Regular.ttf'),18)
 for i in range(3):
  for selected in (0,1):
   im=nine(Image.open(IMG/'row.png'),64,28,1)
   d=ImageDraw.Draw(im);text=str(i+1);box=d.textbbox((0,0),text,font=font)
   if selected:d.rectangle((5,5,58,22),fill=(246,177,66,255))
   d.text(((64-(box[2]-box[0]))//2-box[0],(28-(box[3]-box[1]))//2-box[1]),text,font=font,fill=(80,37,14,255))
   im.save(IMG/f'hotbar-tab-{i}-{selected}.png')


def main():
    global IMG,RES
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--output',type=Path,default=R/'builds/artwork-check/Resources');args=parser.parse_args()
    RES=args.output.resolve()
    if not RES.is_relative_to((R/'builds').resolve()):raise ValueError('Artwork output must be inside this project builds/ directory.')
    IMG=RES/'Images';(IMG/'Type').mkdir(parents=True,exist_ok=True);(RES/'Fonts').mkdir(exist_ok=True)
    shutil.copy2(R/'assets/fonts/KNMaiyuan-Regular.ttf',RES/'Fonts/KNMaiyuan-Regular.ttf')
    p=project.CONFIG['approved_pixel_scale']
    base_assets(p);weather_assets(p);tab_assets(p);typography(p);money_assets(p);moon_assets(p)
    original=Image.open(R/'assets/original/Cursors.png').convert('RGBA').crop((333,431,404,474))
    body_only(original,p).save(IMG/'clock-body8.png');dial_plate(p).save(IMG/'dial-plate8.png');hand_images(p)
    import catalog
    catalog.LIB=RES/'IconLibrary';catalog.build()
    changed=[];checked=0
    for file in IMG.rglob('*.png'):
        existing=project.SOURCE/'@Resources/Images'/file.relative_to(IMG)
        if not existing.exists() or project.sha(file)!=project.sha(existing):changed.append(file.relative_to(IMG).as_posix())
        checked+=1
    project.write_json(RES.parent/'rebuild-report.json',{'images_checked':checked,'differences_from_approved':changed,'output':str(RES),'live_files_changed':False})
    if changed:raise RuntimeError('Rebuilt artwork differs from approved images: '+str(changed[:15]))
    print('PASS: rebuilt '+str(checked)+' current images match approved artwork; no historical generators called.')
if __name__=='__main__':main()

