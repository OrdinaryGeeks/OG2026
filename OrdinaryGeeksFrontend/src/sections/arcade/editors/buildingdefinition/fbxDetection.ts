import * as THREE from 'three';

/**
 * Lazily-loaded FBX bounding-box detection.
 *
 * <p>three.js + FBXLoader together weigh ~750KB minified. Dynamic imports
 * keep them out of the main bundle until the author actually clicks "Detect
 * from FBX." Vite produces a code-split chunk; the cost is paid once per
 * session, then cached.</p>
 *
 * <p><strong>Up-axis caveat.</strong> FBX files vary: Maya/3DS Max default
 * to Z-up, Blender and Unity expect Y-up. FBXLoader applies the FBX file's
 * <code>GlobalSettings.UpAxis</code> rotation when constructing the scene
 * graph, so the resulting <code>Object3D</code> is always Y-up regardless
 * of the source. That means the detected width / depth / height correspond
 * to the loaded scene's X / Z / Y respectively — which matches the project's
 * convention (BuildingDefinition.footprint width=X, depth=Z, height=Y).</p>
 *
 * <p>If the source FBX is Z-up but the FBX file's <code>GlobalSettings</code>
 * is wrong (e.g. an exporter bug), the loaded scene will be 90° tilted and
 * the detected width/depth/height will be transposed. We can't detect this
 * automatically — surface it in the UI as a warning the author can verify
 * by re-exporting Y-up from their DCC tool.</p>
 */

export interface DetectedFootprint {
  /** Detected world-space width (X axis after FBXLoader normalization), in source file units. */
  width: number;
  /** Detected world-space depth (Z axis), in source file units. */
  depth: number;
  /** Detected world-space height (Y axis), in source file units. */
  height: number;
  /** Pivot offset from the model's centre — useful for placement calibration. */
  pivotOffset: { x: number; y: number; z: number };
  /**
   * Total triangle count. Surfaced for sanity-checking — a building with
   * 5M triangles probably has its model exported wrong.
   */
  triangleCount: number;
}

/**
 * Loads an FBX file from a Browser File or Blob, returns detected dimensions.
 *
 * <p>Throws if the file isn't valid FBX or three.js fails to load. Caller
 * is responsible for catching and surfacing the error in the UI.</p>
 *
 * <p>Caller can optionally provide an <code>onProgress</code> callback for
 * a progress bar; FBXLoader's progress events fire during parsing of large
 * binary files.</p>
 */
export async function detectFbxFootprint(
  file: File | Blob,
  onProgress?: (loaded: number, total: number) => void,
): Promise<DetectedFootprint> {
  // Lazy import. Vite resolves these to a separate chunk.
  const THREE = await import('three');
  // FBXLoader lives in addons; the path is the canonical one for three@>=0.150.
  const { FBXLoader } = await import('three/examples/jsm/loaders/FBXLoader.js');

  const arrayBuf = await file.arrayBuffer();

  const loader = new FBXLoader();
  // FBXLoader's `parse` is synchronous and takes ArrayBuffer or string. We
  // also wrap in a try so we can give a clean error message — the loader's
  // own messages are sometimes cryptic (e.g. "FBX_BinaryParser: Cannot…").
  let object;
  try {
    if (onProgress) onProgress(0, arrayBuf.byteLength);
    object = loader.parse(arrayBuf, '');
    if (onProgress) onProgress(arrayBuf.byteLength, arrayBuf.byteLength);
  } catch (err) {
    throw new Error(
      `Failed to parse FBX. ${err instanceof Error ? err.message : 'Unknown error'}. ` +
      `If this is an FBX 6.x ASCII file, FBXLoader supports only FBX 7.x — re-export from your DCC tool.`,
    );
  }

  // World matrix isn't yet up-to-date until traversal/forced update.
  object.updateMatrixWorld(true);

  const box = new THREE.Box3().setFromObject(object);
  if (box.isEmpty()) {
    throw new Error('FBX has no geometry — the file may contain only animations or empty groups.');
  }

  const size = new THREE.Vector3();
  box.getSize(size);
  const center = new THREE.Vector3();
  box.getCenter(center);

  // Triangle count for sanity check.
  let triangleCount = 0;
  object.traverse((child) => {
    if ((child as THREE.Mesh).isMesh) {
      const mesh = child as THREE.Mesh;
      const geometry = mesh.geometry;
      if (geometry?.index) triangleCount += geometry.index.count / 3;
      else if (geometry?.attributes.position) triangleCount += geometry.attributes.position.count / 3;
    }
  });

  return {
    width: size.x,
    depth: size.z,
    height: size.y,
    pivotOffset: { x: center.x, y: center.y, z: center.z },
    triangleCount: Math.round(triangleCount),
  };
}
