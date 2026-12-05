// The springs' reference (GM3-P2; Docs/Animation.md, "Spring bones", "The reference"): pixiv's three-vrm
// (@pixiv/three-vrm-springbone 3.6.1, MIT, github.com/pixiv/three-vrm) on three.js 0.187.0 (MIT), run in Node on the
// test scenes the engine's tests write (Tests/Statventure.Tests/Reference/spring-scenes.json), one update per fixed
// step, every joint's tail after each step written to Reference/spring-reference.json, which the engine is held to.
// three-vrm's bone length is replaced by the specification's (GM3-P39: length.mjs). Run by
// Tools/Scripts/make-spring-references.sh:
//   node harness.mjs <packages folder (its node_modules)> <spring-scenes.json> <spring-reference.json>
//
// A scene: slots (objects whose world matrices the file gives for the rest, frame 0, and after each step: the figure's
// node and the bones the chains hang from and the colliders ride on), chains of joints (each a bone under its slot or
// the joint before, at its rest place, turn and size, its tail a bone at the tail's rest place, and its limit when it has
// one: VRMC_springBone_limit's cone or hinge, its angle and turn, GM3-P47), and colliders (a sphere, a capsule or a plane
// on a slot, VRMSpringBoneCollider children of the slot's object). The slots' objects take their
// world matrices as given (matrixAutoUpdate off: three's own update multiplies them by the identity, which changes no
// number), the joints' settings and colliders as given; the manager's initial state is taken at frame 0, then each
// step sets the slots to the next frame and calls update(step).
import { readFileSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { pathToFileURL } from 'node:url';
import { patchLength, VERSIONS } from './length.mjs';

const [packages, scenesFile, outFile] = process.argv.slice(2);
if (!outFile)
  throw new Error('usage: node harness.mjs <packages folder> <spring-scenes.json> <spring-reference.json>');
const modules = path.join(packages, 'node_modules');
const THREE = await import(pathToFileURL(path.join(modules, 'three', 'build', 'three.module.js')));
const VRM = await import(pathToFileURL(path.join(modules, '@pixiv', 'three-vrm-springbone', 'lib', 'three-vrm-springbone.module.js')));
patchLength(VRM, packages);

const vector = (v) => new THREE.Vector3(v[0], v[1], v[2]);

/** Sets an object's world matrix from the file's 12 numbers (the X, Y, Z columns, then the place). */
function place(object, m) {
  object.matrix.set(m[0], m[3], m[6], m[9], m[1], m[4], m[7], m[10], m[2], m[5], m[8], m[11], 0, 0, 0, 1);
  object.matrixWorld.copy(object.matrix);
}

const input = JSON.parse(readFileSync(scenesFile, 'utf8'));
const output = { three: VERSIONS['three'], threeVrmSpringBone: VERSIONS['@pixiv/three-vrm-springbone'], lengthPatch: 'GM3-P39', scenes: {} };
for (const scene of input.scenes) {
  const root = new THREE.Object3D();
  const slots = scene.frames[0].map((m) => {
    const slot = new THREE.Object3D();
    slot.matrixAutoUpdate = false;
    root.add(slot);
    place(slot, m);
    return slot;
  });
  const colliders = scene.colliders.map((c) => {
    const shape = c.shape === 'sphere' ? new VRM.VRMSpringBoneColliderShapeSphere({ offset: vector(c.offset), radius: c.radius })
      : c.shape === 'capsule' ? new VRM.VRMSpringBoneColliderShapeCapsule({ offset: vector(c.offset), tail: vector(c.tail), radius: c.radius })
        : new VRM.VRMSpringBoneColliderShapePlane({ offset: vector(c.offset), normal: vector(c.tail) });
    const collider = new VRM.VRMSpringBoneCollider(shape);
    slots[c.slot].add(collider);
    return collider;
  });
  const manager = new VRM.VRMSpringBoneManager();
  const joints = [];
  for (const chain of scene.chains) {
    const bones = [];
    for (const j of chain) {
      const bone = new THREE.Bone();
      bone.position.set(j.translation[0], j.translation[1], j.translation[2]);
      bone.quaternion.set(j.rotation[0], j.rotation[1], j.rotation[2], j.rotation[3]);
      bone.scale.set(j.scale[0], j.scale[1], j.scale[2]);
      (j.parent >= 0 ? bones[j.parent] : slots[j.slot]).add(bone);
      bones.push(bone);
    }
    chain.forEach((j, i) => {
      // The child: the next joint whose parent this one is, or a tail bone at the tail's rest place.
      let child = bones.find((_, k) => chain[k].parent === i);
      if (!child) {
        child = new THREE.Bone();
        child.position.set(j.tail[0], j.tail[1], j.tail[2]);
        bones[i].add(child);
      }
      const joint = new VRM.VRMSpringBoneJoint(bones[i], child, {
        hitRadius: j.hitRadius, stiffness: j.stiffness, gravityPower: j.gravityPower, gravityDir: vector(j.gravity), dragForce: j.drag,
      }, [{ colliders: j.colliders.map((k) => colliders[k]) }]);
      if (j.limit) {
        const params = { angle: j.limit.angle, rotation: new THREE.Quaternion(j.limit.rotation[0], j.limit.rotation[1], j.limit.rotation[2], j.limit.rotation[3]) };
        joint.limit = j.limit.shape === 'cone' ? new VRM.VRMSpringBoneLimitCone(params)
          : j.limit.shape === 'hinge' ? new VRM.VRMSpringBoneLimitHinge(params) : null;
        if (!joint.limit)
          throw new Error(`${scene.name}: a limit of no kind three-vrm has: ${j.limit.shape}`);
      }
      manager.addJoint(joint);
      joints.push(joint);
    });
  }
  root.updateMatrixWorld(true);
  slots.forEach((slot, s) => place(slot, scene.frames[0][s]));
  manager.setInitState();
  const steps = [];
  for (let f = 1; f < scene.frames.length; f++) {
    slots.forEach((slot, s) => place(slot, scene.frames[f][s]));
    manager.update(input.step);
    steps.push(joints.map((joint) => [joint._currentTail.x, joint._currentTail.y, joint._currentTail.z]));
  }
  output.scenes[scene.name] = steps;
  console.log(`${scene.name}: ${joints.length} joints, ${steps.length} steps`);
}
// One step per line: the file is large, and a change shows where it is.
const lines = Object.entries(output.scenes).map(([name, steps]) =>
  `${JSON.stringify(name)}: [\n${steps.map((s) => JSON.stringify(s)).join(',\n')}\n]`);
const header = JSON.stringify({ three: output.three, threeVrmSpringBone: output.threeVrmSpringBone, lengthPatch: output.lengthPatch }).slice(0, -1);
writeFileSync(outFile, `${header},\n"scenes": {\n${lines.join(',\n')}\n}}\n`);
console.log(`wrote ${outFile}`);
