import zipfile
import pathlib
from xml.etree import ElementTree as ET

ns = '{http://schemas.openxmlformats.org/spreadsheetml/2006/main}'
p = pathlib.Path('PHS_GID_F01_T03_P05.04_MarkaStandartlariKontrolListesi_962026.xlsx')
with zipfile.ZipFile(p,'r') as z:
    shared = []
    if 'xl/sharedStrings.xml' in z.namelist():
        root = ET.fromstring(z.read('xl/sharedStrings.xml'))
        for si in root.findall('.//' + ns + 'si'):
            shared.append(''.join([t.text or '' for t in si.findall('.//' + ns + 't')]))

    def format_row(row):
        cells = []
        for c in row.findall(ns + 'c'):
            ref = c.attrib.get('r')
            t = c.attrib.get('t')
            v = c.find(ns + 'v')
            if v is None:
                cells.append(f'{ref}=')
            else:
                if t == 's':
                    idx = int(v.text)
                    cells.append(f'{ref}={shared[idx]}')
                else:
                    cells.append(f'{ref}={v.text}')
        return ', '.join(cells)

    def dump(sheetfile, rows=30):
        print('---', sheetfile)
        data = ET.fromstring(z.read(sheetfile))
        for r in data.findall('.//' + ns + 'row')[:rows]:
            print(format_row(r))

    sheet_files = [
        'xl/worksheets/sheet4.xml',
        'xl/worksheets/sheet5.xml',
        'xl/worksheets/sheet7.xml',
        'xl/worksheets/sheet8.xml',
        'xl/worksheets/sheet9.xml',
        'xl/worksheets/sheet10.xml'
    ]
    for f in sheet_files:
        dump(f, rows=40)
