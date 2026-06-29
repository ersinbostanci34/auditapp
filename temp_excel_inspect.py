import zipfile
import pathlib
import xml.etree.ElementTree as ET

p = pathlib.Path('PHS_GID_F01_T03_P05.04_MarkaStandartlariKontrolListesi_962026.xlsx')
ns = '{http://schemas.openxmlformats.org/spreadsheetml/2006/main}'
rels_ns = '{http://schemas.openxmlformats.org/package/2006/relationships}'

with zipfile.ZipFile(p, 'r') as z:
    shared = []
    if 'xl/sharedStrings.xml' in z.namelist():
        ss_root = ET.fromstring(z.read('xl/sharedStrings.xml'))
        for si in ss_root.findall('.//' + ns + 'si'):
            texts = [t.text or '' for t in si.findall('.//' + ns + 't')]
            shared.append(''.join(texts))

    workbook_xml = ET.fromstring(z.read('xl/workbook.xml'))
    sheet_files = []
    workbook_rels = ET.fromstring(z.read('xl/_rels/workbook.xml.rels'))
    rels = {r.attrib['Id']: r.attrib['Target'] for r in workbook_rels.findall('.//' + rels_ns + 'Relationship')}

    for sheet in workbook_xml.findall('.//' + ns + 'sheet'):
        rid = sheet.attrib.get(ns + 'id') or sheet.attrib.get('{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id')
        target = rels.get(rid)
        sheet_files.append((sheet.attrib['name'], target))

    print('Sheets and worksheet files:')
    for name, target in sheet_files[:10]:
        print(f'- {name}: {target}')

    def show_sheet(name, target, rows=15):
        path = target.lstrip('/')
        if path.startswith('..'):
            path = '/'.join(path.split('/')[1:])
        if not path.startswith('xl/'):
            path = 'xl/' + path
        print(f'\n=== {name} ({path})')
        data = ET.fromstring(z.read(path))
        for r_i, row in enumerate(data.findall('.//' + ns + 'row')):
            if r_i >= rows:
                break
            cells = []
            for c in row.findall(ns + 'c'):
                ref = c.attrib.get('r')
                t = c.attrib.get('t')
                v = c.find(ns + 'v')
                if v is None:
                    value = None
                else:
                    if t == 's':
                        idx = int(v.text)
                        value = shared[idx] if idx < len(shared) else f'#{idx}'
                    else:
                        value = v.text
                cells.append(f'{ref}={value}')
            print(cells)

    for name, target in sheet_files[:5]:
        show_sheet(name, target, rows=10)
