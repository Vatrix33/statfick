// GM3-P39 (Docs/Animation.md, "Spring bones", "The reference"): the specification's fixed bone length in three-vrm.
//
// VRMC_springBone 1.0 keeps a joint's tail at the bone's length in world coordinates. three-vrm 3.6.1 takes that length
// again at every update (VRMSpringBoneJoint._calcWorldSpaceBoneLength) from the child's world place as the last update
// left it, before the child itself has moved: in a still chain it is the bone's length, in a moving one it follows the
// frame's movement, and so the frame rate. The engine takes the length once, at rest, in the world (the
// specification's); this patch makes three-vrm do the same, so the trajectories can be held tight (the measurement that
// decided it: settled states match, fast moves don't, by millimetres).
//
// The patched function is checked by its source text and the packages by their versions: a changed three-vrm or three
// fails here loudly instead of giving another reference.
//
// ORIGINAL below quotes three-vrm 3.6.1's function (GM3-P53); three-vrm's licence, as its LICENSE at v3.6.1 gives it:
//
// Copyright (c) 2019-2026 pixiv Inc.
//
// MIT License
//
// Permission is hereby granted, free of charge, to any person obtaining
// a copy of this software and associated documentation files (the
// "Software"), to deal in the Software without restriction, including
// without limitation the rights to use, copy, modify, merge, publish,
// distribute, sublicense, and/or sell copies of the Software, and to
// permit persons to whom the Software is furnished to do so, subject to
// the following conditions:
//
// The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
// MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
// NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE
// LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION
// OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION
// WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
import { readFileSync } from 'node:fs';
import path from 'node:path';

export const VERSIONS = { 'three': '0.187.0', '@pixiv/three-vrm-springbone': '3.6.1' };

// The function replaced, as three-vrm 3.6.1's ES module has it (whitespace aside).
const ORIGINAL = `_calcWorldSpaceBoneLength() {
    _v3A7.setFromMatrixPosition(this.bone.matrixWorld);
    if (this.child) {
      _v3B2.setFromMatrixPosition(this.child.matrixWorld);
    } else {
      _v3B2.copy(this._initialLocalChildPosition);
      _v3B2.applyMatrix4(this.bone.matrixWorld);
    }
    this._worldSpaceBoneLength = _v3A7.sub(_v3B2).length();
  }`;

const squeeze = (text) => text.replace(/\s+/g, ' ').trim();

/**
 * Patches three-vrm's joint (the module `VRM`) installed under `packages` (the folder holding node_modules): checks the
 * versions and the replaced function, then has each joint take its length once, when its initial state is set (its
 * tail's world place less its own, the tail placed as setInitState places it), and keep it.
 */
export function patchLength(VRM, packages) {
  for (const [name, version] of Object.entries(VERSIONS)) {
    const found = JSON.parse(readFileSync(path.join(packages, 'node_modules', name, 'package.json'), 'utf8')).version;
    if (found !== version)
      throw new Error(`the reference is held to ${name} ${version}, not ${found}: GM3-P39's patch must be checked again`);
  }
  const joint = VRM.VRMSpringBoneJoint.prototype;
  if (squeeze(joint._calcWorldSpaceBoneLength.toString()) !== squeeze(ORIGINAL))
    throw new Error('three-vrm\'s _calcWorldSpaceBoneLength isn\'t the one GM3-P39 replaces:\n' + joint._calcWorldSpaceBoneLength.toString());
  if (!joint.update.toString().includes('this._calcWorldSpaceBoneLength();'))
    throw new Error('three-vrm\'s update no longer takes the length through _calcWorldSpaceBoneLength');
  const setInitState = joint.setInitState;
  joint.setInitState = function () {
    setInitState.call(this);
    const head = this.bone.matrixWorld.elements;
    const dx = this._currentTail.x - head[12], dy = this._currentTail.y - head[13], dz = this._currentTail.z - head[14];
    this._restWorldSpaceBoneLength = Math.sqrt(dx * dx + dy * dy + dz * dz);
  };
  joint._calcWorldSpaceBoneLength = function () {
    this._worldSpaceBoneLength = this._restWorldSpaceBoneLength;
  };
}
