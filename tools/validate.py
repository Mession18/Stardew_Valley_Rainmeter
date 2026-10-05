"""Validate the current skin/source contract without rebuilding accepted artwork."""
import json, re, ast, operator
import project as p


def number(ini,section,key,scale=1):
    text=ini.get(section,key).replace('#ModuleScale#',str(scale))
    tree=ast.parse(text,mode='eval')
    def calc(n):
        if isinstance(n,ast.Expression): return calc(n.body)
        if isinstance(n,ast.Constant) and isinstance(n.value,(int,float)): return n.value
        if isinstance(n,ast.BinOp) and type(n.op) in {ast.Mult,ast.Add,ast.Sub,ast.Div}:
            return {ast.Mult:operator.mul,ast.Add:operator.add,ast.Sub:operator.sub,ast.Div:operator.truediv}[type(n.op)](calc(n.left),calc(n.right))
        raise ValueError('Unexpected layout expression: '+text)
    return calc(tree)

def validate_source():
    manifest = p.resource_manifest()
    resources = p.SOURCE / '@Resources'
    missing = [name for name in manifest['resources'] if not (resources / name).is_file()]
    if missing:
        raise RuntimeError('Missing runtime assets: ' + ', '.join(missing[:12]))
    catalog = json.loads((resources / 'IconLibrary/catalog.json').read_text(encoding='utf-8'))
    ids = [item['id'] for item in catalog]
    assert len(ids) == len(set(ids)) and len(ids) >= manifest['catalog_count']
    assert all((resources / 'IconLibrary' / item['file']).is_file() for item in catalog)
    assert {'weapon-65', 'object-898', 'tool-Axe'}.issubset(ids)
    for module in p.MODULES:
        ini = p.read_ini(p.SOURCE / module / (module + '.ini'))
        for section in ini.sections():
            image = ini.get(section, 'ImageName', fallback='')
            if image.startswith('#@#'):
                relative = image[3:].replace('\\', '/')
                assert (resources / relative).is_file(), (module, section, relative)
        text = (p.SOURCE / module / (module + '.ini')).read_text(encoding='utf-16')
        assert not re.search(r'(?im)^\s*(HotKey|KeyDown|KeyUp)\s*=', text)
    clock = p.read_ini(p.SOURCE / 'Clock/Clock.ini')
    assert '--desktop-toggle' in clock.get('Date', 'LeftMouseUpAction') and 'Calendar' in clock.get('Date', 'LeftMouseUpAction')
    assert '--desktop-toggle' in clock.get('QuestHit', 'LeftMouseUpAction') and 'Agenda' in clock.get('QuestHit', 'LeftMouseUpAction')
    assert number(clock,'Quest','Y') == number(clock,'UptimeFrame','Y') + number(clock,'UptimeFrame','H')
    assert number(clock,'QuestPing','Y') >= number(clock,'Quest','Y') + number(clock,'Quest','H')
    hotbar = p.read_ini(p.SOURCE / 'Hotbar/Hotbar.ini')
    assert sum(bool(re.fullmatch(r'Slot\d{2}', section)) for section in hotbar.sections()) == 12
    assert hotbar.get('Rainmeter', 'DefaultDraggable') == '1'
    assert all(hotbar.has_section('PageTab' + str(n)) for n in [1, 2, 3])
    for path in p.CONFIG['production_sources']:
        text = (p.ROOT / path).read_text(encoding='utf-8')
        assert not re.search(r'\bclass\s+(LegacyTaskClock|LegacyJournal|LegacyWoodDate|WoodCalendar)\b', text), path
    print('VALIDATED: current source manifest, 1124+ icons, clock/calendar connection, three rows and no added hotkeys.')


if __name__ == '__main__':
    validate_source()
