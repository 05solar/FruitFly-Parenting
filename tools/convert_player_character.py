"""Extract Quaternius' CC0 skinned GLB into a Unity editor import description.

Requires numpy. Preserves material groups, normals, four skin weights and the
actual inverse-bind pose (the GLB's displayed node pose is an animation frame).
Coordinates are reflected across X for Unity; no runtime glTF package is needed.
"""
import json
import struct
from pathlib import Path
import numpy as np

ROOT = Path('Assets/_Project/Art/ThirdParty/PlayerCharacter')


def convert():
    raw = (ROOT / 'CasualCharacter.glb').read_bytes()
    size = struct.unpack_from('<I', raw, 12)[0]
    doc = json.loads(raw[20:20 + size])
    binary = raw[28 + size:]

    def read(index):
        a = doc['accessors'][index]
        v = doc['bufferViews'][a['bufferView']]
        dtype = np.dtype({5121: 'u1', 5123: '<u2', 5125: '<u4', 5126: '<f4'}[a['componentType']])
        width = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a['type']]
        return np.ndarray((a['count'], width), dtype=dtype, buffer=binary,
                          offset=v.get('byteOffset', 0) + a.get('byteOffset', 0),
                          strides=(v.get('byteStride', width * dtype.itemsize), dtype.itemsize)).copy()

    def matrix(node):
        x, y, z, w = node.get('rotation', [0, 0, 0, 1])
        m = np.eye(4)
        m[:3, :3] = np.array([
            [1-2*y*y-2*z*z, 2*x*y-2*z*w, 2*x*z+2*y*w],
            [2*x*y+2*z*w, 1-2*x*x-2*z*z, 2*y*z-2*x*w],
            [2*x*z-2*y*w, 2*y*z+2*x*w, 1-2*x*x-2*y*y]
        ]) @ np.diag(node.get('scale', [1, 1, 1]))
        m[:3, 3] = node.get('translation', [0, 0, 0])
        return m

    parents = {c: i for i, n in enumerate(doc['nodes']) for c in n.get('children', [])}
    def world(i):
        return (world(parents[i]) if i in parents else np.eye(4)) @ matrix(doc['nodes'][i])

    def vec(v):
        return dict(zip(('x', 'y', 'z'), [round(float(x), 8) for x in v]))

    reflection = np.diag([-1, 1, 1, 1])
    bones, meshes = [], []
    reference_joints = doc['skins'][0]['joints']
    for node_index, node in enumerate(doc['nodes']):
        if 'mesh' not in node:
            continue
        skin = doc['skins'][node['skin']]
        assert skin['joints'] == reference_joints
        transform = reflection @ world(node_index)
        bind_world = [transform @ np.linalg.inv(a.reshape(4, 4).T) @ reflection
                      for a in read(skin['inverseBindMatrices'])]
        if not bones:
            for i, (joint, m) in enumerate(zip(reference_joints, bind_world)):
                parent = parents.get(joint, -1)
                while parent != -1 and parent not in reference_joints:
                    parent = parents.get(parent, -1)
                bones.append({'name': doc['nodes'][joint]['name'],
                              'parent': reference_joints.index(parent) if parent != -1 else -1,
                              'position': vec(m[:3, 3]), 'up': vec(m[:3, 1]), 'forward': vec(m[:3, 2])})
        for part, primitive in enumerate(doc['meshes'][node['mesh']]['primitives']):
            a = primitive['attributes']
            p = read(a['POSITION'])
            p = (transform @ np.column_stack([p, np.ones(len(p))]).T).T[:, :3]
            n = read(a['NORMAL']) @ np.linalg.inv(transform[:3, :3])
            n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
            weights = read(a['WEIGHTS_0']).astype(float)
            weights /= np.maximum(weights.sum(axis=1, keepdims=True), 1e-9)
            meshes.append({'name': node['name'] + '_' + str(part), 'material': primitive['material'],
                           'vertices': [vec(v) for v in p], 'normals': [vec(v) for v in n],
                           'triangles': read(primitive['indices']).reshape(-1, 3)[:, ::-1].flatten().tolist(),
                           'joints': read(a['JOINTS_0']).flatten().tolist(),
                           'weights': weights.flatten().tolist()})
    output = {'bones': bones, 'meshes': meshes,
              'materials': [{'name': m['name'], 'color': m['pbrMetallicRoughness']['baseColorFactor']}
                            for m in doc['materials']]}
    (ROOT / 'character-import.json').write_text(json.dumps(output, separators=(',', ':')) + '\n')
    print('Player character:', sum(len(m['triangles']) // 3 for m in meshes), 'triangles;', len(bones), 'bones')
    for b in bones:
        if b['name'] in ('Body', 'Head', 'UpperLeg.L', 'LowerLeg.L', 'Foot.L', 'UpperArm.L', 'LowerArm.L', 'Wrist.L'):
            print(b['name'], b['position'])


if __name__ == '__main__':
    convert()
