"""Download CC0 Poly Haven furniture at 1K and preserve PBR maps for Unity URP.

Run from the project root. Requires requests, numpy and Pillow. Downloads are
cached and checked against the upstream MD5; provenance includes SHA-256 hashes.
"""
import hashlib
import json
import time
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np
import requests
from PIL import Image
from convert_fly_clothing import transform

ROOT = Path('Assets/_Project/Art/ThirdParty/DetailedFurniture')
IDS = ['modern_arm_chair_01', 'modern_coffee_table_01',
       'modern_wooden_cabinet', 'sofa_02', 'dining_table']
NEW_IDS = ['metal_office_desk', 'SchoolChair_01', 'vintage_day_bed',
           'sofa_03', 'mid_century_lounge_chair', 'modern_coffee_table_02',
           'Sofa_01', 'Rockingchair_01', 'vintage_cabinet_01', 'CoffeeTable_01',
           'drawer_cabinet', 'painted_wooden_bench', 'dining_chair_02',
           'WoodenChair_01', 'painted_wooden_cabinet_02']
IDS += NEW_IDS
ROLE_IDS = ['SchoolDesk_01', 'wooden_table_02', 'small_wooden_table_01',
            'round_wooden_table_01', 'round_wooden_table_02', 'painted_wooden_table',
            'industrial_coffee_table', 'chinese_console_table', 'wooden_picnic_table',
            'outdoor_table_chair_set_01', 'wooden_display_shelves_01', 'steel_frame_shelves_01',
            'ArmChair_01', 'GreenChair_01', 'painted_wooden_chair_01', 'painted_wooden_chair_02',
            'metal_stool_02', 'folding_wooden_stool', 'wooden_stool_01', 'painted_wooden_sofa',
            'CashRegister_01', 'Camera_01', 'bench_vice_01', 'metal_tool_chest', 'tool_cart',
            'standing_chalkboard_01', 'industrial_microscope', 'vintage_microscope',
            'chess_set', 'television_02', 'football', 'book_encyclopedia_set_01',
            'binder_notebook', 'clipboard', 'desk_lamp_arm_01', 'side_table_01']
IDS += ROLE_IDS

def get(url, timeout=60):
    for attempt in range(4):
        try:
            response = requests.get(url, timeout=timeout)
            response.raise_for_status()
            return response
        except requests.RequestException:
            if attempt == 3:
                raise
            time.sleep(attempt + 1)


def fetch(entry, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    if not path.exists() or hashlib.md5(path.read_bytes()).hexdigest() != entry['md5']:
        response = get(entry['url'], timeout=120)
        response.raise_for_status()
        if hashlib.md5(response.content).hexdigest() != entry['md5']:
            raise ValueError('Download checksum mismatch: ' + str(path))
        path.write_bytes(response.content)
    return {'file': path.relative_to(ROOT).as_posix(), 'url': entry['url'],
            'sha256': hashlib.sha256(path.read_bytes()).hexdigest()}


def prepare(asset):
    folder = ROOT / asset
    files = get('https://api.polyhaven.com/files/' + asset).json()
    info = get('https://api.polyhaven.com/info/' + asset).json()
    entry = files['gltf']['2k' if asset in NEW_IDS else '1k']['gltf']
    provenance = [fetch(entry, folder / (asset + '.gltf'))]
    for name, dependency in entry['include'].items():
        provenance.append(fetch(dependency, folder / name))
    doc = json.loads((folder / (asset + '.gltf')).read_text())
    buffers = [(folder / b['uri']).read_bytes() for b in doc['buffers']]

    def accessor(index):
        a = doc['accessors'][index]
        view = doc['bufferViews'][a['bufferView']]
        dtype = np.dtype({5121: 'u1', 5123: '<u2', 5125: '<u4', 5126: '<f4'}[a['componentType']])
        width = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
        return np.ndarray((a['count'], width), dtype=dtype, buffer=buffers[view['buffer']],
                          offset=view.get('byteOffset', 0) + a.get('byteOffset', 0),
                          strides=(view.get('byteStride', width * dtype.itemsize), dtype.itemsize)).copy()

    parts = []

    def walk(index, parent):
        node = doc['nodes'][index]
        world = parent @ transform(node)
        if 'mesh' in node:
            for primitive in doc['meshes'][node['mesh']]['primitives']:
                attrs = primitive['attributes']
                p, normal, uv = [accessor(attrs[k]) for k in ['POSITION', 'NORMAL', 'TEXCOORD_0']]
                faces = accessor(primitive['indices']).astype(int).reshape(-1, 3)
                uv[:, 1] = 1 - uv[:, 1]
                p = (world @ np.column_stack([p, np.ones(len(p))]).T).T[:, :3]
                normal = normal @ np.linalg.inv(world[:3, :3])
                normal /= np.maximum(np.linalg.norm(normal, axis=1, keepdims=True), 1e-9)
                if np.linalg.det(world[:3, :3]) < 0:
                    faces = faces[:, ::-1]
                mesh_name=doc['meshes'][node['mesh']].get('name','body')
                parts.append((p, normal, uv, faces, primitive['material'], 'DetailedCloth' if 'cloth' in mesh_name.lower() else 'DetailedBody'))
        for child in node.get('children', []):
            walk(child, world)

    for index in doc['scenes'][doc.get('scene', 0)]['nodes']:
        walk(index, np.eye(4))
    points = np.concatenate([part[0] for part in parts])
    centre = (points.min(0) + points.max(0)) * .5
    centre[1] = points.min(0)[1]
    out, offset = ['mtllib ' + asset + '.mtl', 'o ' + asset], 1
    for p, normal, uv, faces, material, group in parts:
        out.append('g '+group)
        out.append(f'usemtl {asset}_{material}')
        out.extend('v ' + ' '.join(f'{v:.7f}' for v in row) for row in p - centre)
        out.extend('vt ' + ' '.join(f'{v:.7f}' for v in row) for row in uv)
        out.extend('vn ' + ' '.join(f'{v:.7f}' for v in row) for row in normal)
        out.extend('f ' + ' '.join(f'{i+offset}/{i+offset}/{i+offset}' for i in face) for face in faces)
        offset += len(p)
    (folder / (asset + '.obj')).write_text('\n'.join(out) + '\n')

    def texture(reference):
        return doc['images'][doc['textures'][reference['index']]['source']]['uri']

    materials, mtl = [], []
    for i, mat in enumerate(doc['materials']):
        pbr = mat['pbrMetallicRoughness']
        name = f'{asset}_{i}'
        if 'baseColorTexture' in pbr:
            albedo = texture(pbr['baseColorTexture'])
        else:
            albedo = f'{name}_base.png'
            color = np.rint(np.power(np.array(pbr.get('baseColorFactor', [1, 1, 1, 1])[:3]), 1 / 2.2) * 255).astype(np.uint8)
            Image.fromarray(np.tile(color, (4, 4, 1))).save(folder / albedo)
        if 'normalTexture' in mat:
            normal = texture(mat['normalTexture'])
        else:
            normal = f'{name}_normal.png'
            Image.new('RGB', (4, 4), (128, 128, 255)).save(folder / normal)
        if 'metallicRoughnessTexture' in pbr:
            arm = np.array(Image.open(folder / texture(pbr['metallicRoughnessTexture'])).convert('RGB'))
        else:
            arm = np.full((4, 4, 3), 255, dtype=np.uint8)
        packed = np.zeros((*arm.shape[:2], 4), dtype=np.uint8)
        packed[:, :, 0] = np.rint(arm[:, :, 2] * pbr.get('metallicFactor', 1)).astype(np.uint8)
        packed[:, :, 3] = np.rint(255 - arm[:, :, 1] * pbr.get('roughnessFactor', 1)).astype(np.uint8)
        metal_smooth = f'{name}_metal_smooth.png'
        occlusion = f'{name}_occlusion.png'
        Image.fromarray(packed).save(folder / metal_smooth)
        Image.fromarray(arm[:, :, 0]).save(folder / occlusion)
        materials.append({'name': name, 'albedo': albedo, 'normal': normal,
                          'metalSmooth': metal_smooth, 'occlusion': occlusion})
        mtl.extend([f'newmtl {name}', 'Kd 1 1 1', f'map_Kd {albedo}'])
    (folder / (asset + '.mtl')).write_text('\n'.join(mtl) + '\n')
    return {'id': asset, 'name': info['name'], 'author': ', '.join(info.get('authors', {})),
            'source': 'https://polyhaven.com/a/' + asset, 'license': 'CC0-1.0',
            'triangles': sum(len(p[3]) for p in parts), 'materials': materials, 'downloads': provenance}


def fabric():
    asset = 'fabric_pattern_05'
    folder = ROOT / asset
    files = get('https://api.polyhaven.com/files/' + asset).json()
    downloads = []
    for kind, remote in [('diff', 'col_01'), ('nor_gl', 'nor_gl'), ('rough', 'rough')]:
        remote=next(key for key in files if key.lower()==remote.lower())
        downloads.append(fetch(files[remote]['1k']['jpg'], folder / (kind + '.jpg')))
    rough = np.array(Image.open(folder / 'rough.jpg').convert('L'))
    packed = np.zeros((*rough.shape, 4), dtype=np.uint8)
    packed[:, :, 3] = 255 - rough
    Image.fromarray(packed).save(folder / 'metal_smooth.png')
    return {'id': asset, 'source': 'https://polyhaven.com/a/' + asset,
            'license': 'CC0-1.0', 'downloads': downloads}


def surface(asset):
    folder = ROOT / asset
    files = get('https://api.polyhaven.com/files/' + asset).json()
    downloads = []
    for kind in ['diff', 'nor_gl', 'rough']:
        remote = next(k for k in files if k.lower() == kind or (kind == 'diff' and k.lower() == 'diffuse'))
        downloads.append(fetch(files[remote]['2k']['jpg'], folder / (kind + '.jpg')))
    rough = np.array(Image.open(folder / 'rough.jpg').convert('L'))
    packed = np.zeros((*rough.shape, 4), dtype=np.uint8)
    packed[:, :, 3] = 255 - rough
    Image.fromarray(packed).save(folder / 'metal_smooth.png')
    return {'id': asset, 'source': 'https://polyhaven.com/a/' + asset,
            'license': 'CC0-1.0', 'downloads': downloads}


if __name__ == '__main__':
    ROOT.mkdir(parents=True, exist_ok=True)
    existing = json.loads((ROOT / 'catalog.json').read_text()) if '--roles-only' in sys.argv else None
    with ThreadPoolExecutor(max_workers=3) as pool:
        downloaded = list(pool.map(prepare, ROLE_IDS if existing else IDS))
    models = ([m for m in existing['models'] if m['id'] not in ROLE_IDS] + downloaded) if existing else downloaded
    textile = existing['textile'] if existing else fabric()
    surfaces = existing['surfaces'] if existing else [surface(s) for s in ['plastered_wall_02', 'concrete_floor_02', 'wood_floor_deck', 'herringbone_parquet', 'laminate_floor_02', 'marble_01', 'marble_tiles', 'quatrefoil_jacquard_fabric']]
    (ROOT / 'catalog.json').write_text(json.dumps({'models': models, 'textile': textile, 'surfaces': surfaces}, indent=2) + '\n')
    attribution = 'Detailed furniture and textile: Poly Haven, CC0 1.0.\nhttps://polyhaven.com/license\nhttps://creativecommons.org/publicdomain/zero/1.0/\n\n'
    attribution += '\n'.join(f"{m['name']} by {m['author']} — {m['source']}" for m in models)
    attribution += '\nTextile: ' + textile['source'] + '\n' + '\n'.join(s['source'] for s in surfaces)
    attribution += '\n\nDerived OBJ meshes preserve UVs and normals; 1K/2K PBR maps repacked for Unity URP.\n'
    (ROOT / 'License.txt').write_text(attribution, encoding='utf-8')
    Path('Assets/StreamingAssets/Detailed-Furniture-Attribution.txt').write_text(attribution, encoding='utf-8')
    print(json.dumps([(m['id'], m['triangles']) for m in models]))
