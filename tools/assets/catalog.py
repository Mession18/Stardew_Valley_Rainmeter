"""Data-driven game icon library. All operations stay in this project's asset copy."""
from pathlib import Path
import json, re, hashlib, shutil, colorsys
from collections import Counter
from PIL import Image, ImageChops, ImageColor, ImageDraw, ImageFont
R=Path(__file__).resolve().parents[2]
DATA=R/'assets/game-data'; TEXTURES=R/'assets/game-textures'
LIB=R/'src/StardewUI/@Resources/IconLibrary'
GROUPS=['设备与摆件','工具','武器','鱼类','花卉','农作物与水果','种子与树苗','料理与饮品','动物产品','矿石与宝石','古物与化石','戒指与装备','饰品','材料与制作','书籍与技能','场景与其他']
ISLAND_WORDS=('golden walnut','qi ','qi\'','banana','mango','pineapple','taro','ginger','lionfish','stingray','blue discus','cinder shard','dragon tooth','dragontooth','golden coconut','ostrich','fossil','mummified','radioactive','hopper','heavy tapper','deconstructor','farm computer','magic bait','horse flute','warp totem: island','infinity','galaxy soul','iridium needle','protection ring','soul sapper','hot java','deluxe retaining soil','deluxe fertilizer','hyper speed')
COLOR_NAMES={'FFBAFF':'粉紫','DFBFFF':'淡紫','FFF600':'黄色','FF5000':'橙红','FF9EC1':'粉色','237FFF':'蓝色','6D83FF':'蓝紫','70CFFF':'天蓝','BFE4FF':'浅蓝','5E79FF':'靛蓝','2896FF':'亮蓝','FF0000':'红色','FEFEFE':'白色','FFAA00':'橙色','00D0FF':'青蓝','63FFD2':'薄荷绿','FFD400':'金黄','FF907A':'珊瑚红','FF00EE':'玫红','CE5BFF':'紫色','BB00FF':'紫色','7789FF':'蓝紫','47E3FF':'青色','FF7F90':'粉红','CDB2FF':'浅紫','8C77FF':'紫蓝'}

def load(name):return json.loads((DATA/f'Data-{name}.json').read_text(encoding='utf-8'))
def token(value):
    value=str(value)
    if re.fullmatch(r'[A-Za-z0-9_-]+',value):return value
    return hashlib.sha256(value.encode()).hexdigest()[:16]

def build():
    LIB.mkdir(parents=True,exist_ok=True)
    old=R/'assets/icon-compatibility.json'
    if not old.exists():shutil.copy2(LIB/'catalog.json',old)
    legacy=json.loads(old.read_text(encoding='utf-8'))
    localized={}
    for f in DATA.glob('Strings-*.zh-CN.json'):
        localized['Strings/'+f.name[len('Strings-'):-len('.zh-CN.json')]]=json.loads(f.read_text(encoding='utf-8'))
    def translate(text,fallback=''):
        if not text:return fallback
        def replace(m):
            key=m[1].replace('\\','/');asset,entry=key.split(':',1)
            return localized.get(asset,{}).get(entry,fallback or entry)
        return re.sub(r'\[LocalizedText ([^\]]+)\]',replace,text)
    textures={}
    def sheet(name):
        key=name.replace('\\','/')
        if key not in textures:textures[key]=Image.open(TEXTURES/(key.replace('/','-')+'.png')).convert('RGBA')
        return textures[key]
    def sprite(texture,index,w=16,h=16):
        atlas=sheet(texture);columns=atlas.width//w;x=index%columns*w;y=index//columns*h
        if index<0 or x+w>atlas.width or y+h>atlas.height:raise ValueError(f'Sprite outside atlas: {texture} {index}')
        return atlas.crop((x,y,x+w,y+h))
    catalog=[];seen=set();skipped=[];coverage={};palettes={}
    for crop in load('Crops').values():
        if crop.get('TintColors'):palettes[crop['HarvestItemId']]=crop['TintColors']
    def tags_for(item):
        english=(item.get('Name') or '').lower();tags=[];context=item.get('ContextTags') or []
        if any(word in english for word in ISLAND_WORDS):tags.append('姜岛与齐先生')
        if 'fish_legendary_family' in context:tags.append('传说鱼二代')
        elif 'fish_legendary' in context:tags.append('传说鱼一代')
        if item.get('Category')==-80:tags.append('花卉与花色')
        return tags
    def add(id,name,category,image,record,kind,tags=(),extra=''):
        if id in seen:raise ValueError('Duplicate catalog ID '+id)
        if image.getchannel('A').getbbox() is None:
            skipped.append({'id':id,'reason':'empty texture','kind':kind});return
        seen.add(id);filename=id+'.png';image.save(LIB/filename)
        alias=' 彩虹猫剑 猫剑 喵刀 泰拉瑞亚 Meowmere' if record.get('Name')=='Meowmere' else ''
        keywords=' '.join([record.get('Name',''),translate(record.get('Description','')),str(record.get('SpriteIndex','')),extra,alias])
        catalog.append(dict(id=id,name=name,category=category,file=filename,tags=list(tags),keywords=keywords,sourceKind=kind))
    def object_category(item):
        n=item.get('Category',0);t=item.get('Type','');name=item.get('Name','')
        if n==-80:return '花卉'
        if n==-4 or t=='Fish':return '鱼类'
        if n in (-74,-19) or 'Sapling' in name:return '种子与树苗'
        if n in (-75,-79):return '农作物与水果'
        if n==-7 or t=='Cooking':return '料理与饮品'
        if n in (-5,-6,-18):return '动物产品'
        if n in (-2,-12) or t=='Minerals':return '矿石与宝石'
        if t=='Arch' or 'Fossil' in name:return '古物与化石'
        if n in (-96,-97) or t in ('Ring','Boots'):return '戒指与装备'
        if 'book' in name.lower() or any('book' in x for x in item.get('ContextTags') or []):return '书籍与技能'
        if n in (-8,-9,-14,-15,-16,-20,-21,-22,-23,-24,-25,-26,-27,-28) or t in ('Crafting','Seeds'):return '材料与制作'
        if n==-81:return '农作物与水果'
        if t=='Basic' and n!=-999:return '材料与制作'
        return '场景与其他'
    def colored(base,texture,index,color,overlay):
        rgb=ImageColor.getrgb(color);layer=sprite(texture,index+1) if overlay else base
        tint=Image.new('RGBA',layer.size,tuple(rgb[:3])+(255,))
        painted=ImageChops.multiply(layer,tint)
        if overlay:
            result=base.copy();result.alpha_composite(painted);return result
        return painted
    for kind,prefix,default,category,size in [
        ('Objects','object','Maps/springobjects',None,(16,16)),
        ('BigCraftables','craftable','TileSheets/Craftables','设备与摆件',(16,32)),
        ('Tools','tool','TileSheets/tools','工具',(16,16)),
        ('Weapons','weapon','TileSheets/weapons','武器',(16,16)),
        ('Trinkets','trinket','TileSheets/Objects_2','饰品',(16,16))]:
        items=load(kind);start=len(catalog);variant_count=0
        for key,item in items.items():
            texture=item.get('Texture') or default
            index=item.get('SheetIndex',item.get('SpriteIndex',-1))
            if kind=='Tools' and item.get('MenuSpriteIndex',-1)>=0:index=item['MenuSpriteIndex']
            image=sprite(texture,index,*size);name=translate(item.get('DisplayName'),item.get('Name',key));tags=tags_for(item)
            cat=category or object_category(item);id=prefix+'-'+token(key)
            colors=palettes.get(key,[]) if kind=='Objects' else []
            main=colored(image,texture,index,colors[0],item.get('ColorOverlayFromNextIndex',False)) if colors else image
            add(id,name,cat,main,item,kind,tags,extra=key)
            for color in colors:
                rgb=ImageColor.getrgb(color);code=''.join(f'{v:02X}' for v in rgb[:3]);variant=colored(image,texture,index,color,item.get('ColorOverlayFromNextIndex',False))
                add(id+'-color-'+code,name+' · '+COLOR_NAMES.get(code,code),'花卉',variant,item,'FlowerColors',['花卉与花色','花色变体'],extra=code+' '+color)
                variant_count+=1
        coverage[kind]={'records':len(items),'rendered':len(catalog)-start-variant_count}
    # Existing user choices must remain valid, including unused legacy weapon pictures.
    retained=[]
    for item in legacy:
        if item['id'] not in seen:
            file=LIB/item['file']
            if not file.is_file():raise ValueError('Legacy selected icon missing: '+item['id'])
            catalog.append(dict(item,tags=['兼容旧图标'],keywords=item['name'],sourceKind='Legacy'));seen.add(item['id']);retained.append(item['id'])
    order={name:i for i,name in enumerate(GROUPS)}
    catalog.sort(key=lambda item:(order.get(item['category'],99),item.get('sourceKind')=='Legacy',item['name'],item['id']))
    (LIB/'catalog.json').write_text(json.dumps(catalog,ensure_ascii=False,indent=2),encoding='utf-8')
    mandatory=['weapon-65','object-898','object-899','object-900','object-901','object-902','tool-Axe','tool-IridiumPickaxe']
    assert all(i in seen for i in mandatory),[i for i in mandatory if i not in seen]
    assert {x['id'] for x in skipped}=={'object-925','object-927','object-929'},skipped
    for k in coverage:assert coverage[k]['records']==coverage[k]['rendered']+sum(x['kind']==k for x in skipped)
    counts=Counter(x['category'] for x in catalog);tagcounts=Counter(t for x in catalog for t in x.get('tags',[]))
    report={'gameDataVersion':'1.6.15.24356','count':len(catalog),'coverage':coverage,'categories':dict(counts),'tags':dict(tagcounts),'flower_colors':sum(len(x) for x in palettes.values()),'legacy_ids_retained':retained,'skipped':skipped,'mandatory_ids':mandatory}
    (LIB.parent/'catalog-report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    selected=[x for x in catalog if x['id'] in mandatory or x['category']=='设备与摆件' or '花色变体' in x.get('tags',[]) or x['category']=='工具']
    contact=Image.new('RGB',(1000,((len(selected)+15)//16)*66),(255,225,172));draw=ImageDraw.Draw(contact)
    font=ImageFont.truetype(str(R/'src/StardewUI/@Resources/Fonts/KNMaiyuan-Regular.ttf'),10)
    for n,item in enumerate(selected):
        im=Image.open(LIB/item['file']).convert('RGBA');scale=min(2,48/im.width,46/im.height);im=im.resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.NEAREST)
        x=n%16*62;y=n//16*66;contact.paste(im,(x+(62-im.width)//2,y+(48-im.height)//2),im)
        draw.text((x+2,y+49),item['name'][:6],font=font,fill=(80,37,14))
    contact.save(LIB.parent/'icon-library-preview.png')
    print(json.dumps(report,ensure_ascii=True));return len(catalog)
if __name__=='__main__':build()
