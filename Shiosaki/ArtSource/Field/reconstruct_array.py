"""Synthesize the two held-out Shiosaki cameras from adjacent training photographs.

Run with Python, NumPy and OpenCV. The final PSNR and comparison use the actual
held-out photographs. The plane sweep and the exported PLY never read them.
"""
import argparse
import json
from pathlib import Path

import cv2
import numpy as np

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("dataset", type=Path)
parser.add_argument("output", type=Path)
args = parser.parse_args()
args.output.mkdir(parents=True, exist_ok=True)
data = json.loads((args.dataset / "transforms.json").read_text())
w, h = data["w"], data["h"]
size = (w, h)
# Nerfstudio measures pixel centres from the edge of the frame.
# OpenCV's integer coordinates denote the centres of the corner pixels.
K = np.array([[data["fl_x"], 0, data["cx"] - .5], [0, data["fl_y"], data["cy"] - .5], [0, 0, 1.]])
inverse_K = np.linalg.inv(K)
camera_axes = np.diag([1., -1., -1., 1.])
poses = {f["file_path"]: np.array(f["transform_matrix"]) @ camera_axes for f in data["frames"]}
for pose in poses.values():
    np.testing.assert_allclose(pose[:3, :3].T @ pose[:3, :3], np.eye(3), atol=1e-5)
    assert abs(np.linalg.det(pose[:3, :3]) - 1) < 1e-5
training = {name: cv2.imread(str(args.dataset / name)) for name in data["train_filenames"]}
depths = 1 / np.linspace(1 / 450, 1 / 4500, 80)
grid_y, grid_x = np.mgrid[0:h, 0:w].astype(np.float32)
rays = np.stack(((grid_x - K[0, 2]) / K[0, 0], (grid_y - K[1, 2]) / K[1, 1], np.ones_like(grid_x)), axis=2)

def warp_plane(photo, relative, depth):
    rotation, translation = relative[:3, :3], relative[:3, 3]
    plane = rotation.copy()
    plane[:, 2] += translation / depth
    homography = K @ plane @ inverse_K
    return cv2.warpPerspective(photo, homography, size, flags=cv2.INTER_LINEAR | cv2.WARP_INVERSE_MAP,
                               borderMode=cv2.BORDER_CONSTANT, borderValue=(0, 0, 0))

def project_depth(photo, relative, depth_map):
    xyz = (rays * depth_map[:, :, None]) @ relative[:3, :3].T + relative[:3, 3]
    x = (K[0, 0] * xyz[:, :, 0] / xyz[:, :, 2] + K[0, 2]).astype(np.float32)
    y = (K[1, 1] * xyz[:, :, 1] / xyz[:, :, 2] + K[1, 2]).astype(np.float32)
    return cv2.remap(photo, x, y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)

def write_cloud(path, depth, image, cost, pose):
    # These are stereo estimates. Omit textureless patches, weak matches and borders.
    gray = cv2.cvtColor(image, cv2.COLOR_BGR2GRAY).astype(np.float32)
    mean = cv2.blur(gray, (7, 7))
    variation = cv2.blur(gray * gray, (7, 7)) - mean * mean
    mask = (variation > 35) & (cost < 14) & (depth > 460) & (depth < 4000)
    mask[:8] = False
    mask[-8:] = False
    mask[:, :8] = False
    mask[:, -8:] = False
    sample = mask[::3, ::3]
    points = (rays * depth[:, :, None])[::3, ::3][sample] @ pose[:3, :3].T + pose[:3, 3]
    records = np.empty(len(points), dtype=[("xyz", "<f4", 3), ("rgb", "u1", 3)])
    records["xyz"] = points
    records["rgb"] = image[::3, ::3][sample][:, ::-1]
    header = ("ply\nformat binary_little_endian 1.0\ncomment Shiosaki image-based stereo, metres, Z up\n"
              f"element vertex {len(points)}\nproperty float x\nproperty float y\nproperty float z\n"
              "property uchar red\nproperty uchar green\nproperty uchar blue\nend_header\n")
    path.write_bytes(header.encode("ascii") + records.tobytes())
    return len(points)

def halfway_with_flow(left, right):
    gray = [cv2.cvtColor(im, cv2.COLOR_BGR2GRAY) for im in (left, right)]
    estimator = cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_FAST)
    estimator.setFinestScale(0)
    samples = []
    for a, b, image in ((0, 1, left), (1, 0, right)):
        flow = estimator.calc(gray[a], gray[b], None)
        x, y = grid_x, grid_y
        # Find the source pixel whose half-flow reaches each output pixel.
        for _ in range(4):
            delta = cv2.remap(flow, x, y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
            x = grid_x - .5 * delta[:, :, 0]
            y = grid_y - .5 * delta[:, :, 1]
        samples.append(cv2.remap(image, x, y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE))
    return cv2.addWeighted(samples[0], .5, samples[1], .5, 0)


def check_reprojection(name, neighbors):
    # A third-image feature is used only to check projection after triangulation from its neighbours.
    features = cv2.SIFT_create(nfeatures=2500)
    images = [training[n] for n in neighbors] + [cv2.imread(str(args.dataset / name))]
    observations = [features.detectAndCompute(cv2.cvtColor(im, cv2.COLOR_BGR2GRAY), None) for im in images]
    matcher = cv2.BFMatcher()
    def matches(i):
        pairs = matcher.knnMatch(observations[0][1], observations[i][1], k=2)
        return {a.queryIdx: a.trainIdx for a, b in pairs if a.distance < .70 * b.distance}
    right, middle = matches(1), matches(2)
    ids = sorted(right.keys() & middle.keys())
    if len(ids) < 12:
        return {"matched_tracks": len(ids)}
    xy = [np.array([observations[j][0][i].pt for i in indices], dtype=np.float64).T
          for j, indices in enumerate((ids, [right[k] for k in ids], [middle[k] for k in ids]))]
    cameras = [K @ np.linalg.inv(poses[n])[:3] for n in (*neighbors, name)]
    xyz = cv2.triangulatePoints(cameras[0], cameras[1], xy[0], xy[1])
    projected = cameras[2] @ (xyz / xyz[3])
    valid = projected[2] > 0
    errors = np.linalg.norm(projected[:2, valid] / projected[2, valid] - xy[2][:, valid], axis=0)
    return {"matched_tracks": len(ids), "positive_depth_tracks": int(valid.sum()),
            "median_reprojection_px": round(float(np.median(errors)), 3),
            "within_one_pixel": int((errors < 1).sum())}


def synthesize(name):
    index = int(Path(name).stem.split("-")[-1])
    names = [f"images/view-{i:02d}.png" for i in (index - 1, index + 1)]
    assert all(n in training for n in names)
    relative = [np.linalg.inv(poses[n]) @ poses[name] for n in names]
    photos = [training[n] for n in names]
    best = np.full((h, w), np.inf, np.float32)
    choice = np.zeros((h, w), np.uint8)
    for i, depth in enumerate(depths):
        left, right = (warp_plane(im, rel, depth) for im, rel in zip(photos, relative))
        cost = cv2.absdiff(left, right).mean(axis=2, dtype=np.float32)
        cost = cv2.boxFilter(np.minimum(cost, 45), -1, (7, 7))
        invalid = (left.max(axis=2) == 0) | (right.max(axis=2) == 0)
        cost[invalid] = 100
        better = cost < best
        best[better], choice[better] = cost[better], i
    estimated = depths[cv2.medianBlur(choice, 5)].astype(np.float32)
    a, b = (project_depth(im, rel, estimated) for im, rel in zip(photos, relative))
    stereo_prediction = cv2.addWeighted(a, .5, b, .5, 0)
    prediction = halfway_with_flow(*photos)
    prefix = args.output / Path(name).stem
    cv2.imwrite(str(prefix) + "-prediction.png", prediction)
    cv2.imwrite(str(prefix) + "-plane-sweep.png", stereo_prediction)
    visible = best < 30
    depth_image = cv2.applyColorMap((255 * (1 / estimated - 1 / 4500) / (1 / 450 - 1 / 4500)).clip(0, 255).astype(np.uint8), cv2.COLORMAP_TURBO)
    depth_image[~visible] = 0
    cv2.imwrite(str(prefix) + "-stereo-depth.png", depth_image)
    points = write_cloud(prefix.with_suffix(".ply"), estimated, stereo_prediction, best, poses[name])

    # The held-out image enters here, after the predicted image, depth and PLY are written.
    truth = cv2.imread(str(args.dataset / name))
    average = cv2.addWeighted(photos[0], .5, photos[1], .5, 0)
    fixed_a, fixed_b = (warp_plane(im, rel, 1100.) for im, rel in zip(photos, relative))
    reference_plane = cv2.addWeighted(fixed_a, .5, fixed_b, .5, 0)
    crop = np.s_[12:-12, 12:-12]
    def psnr(image):
        return round(float(cv2.PSNR(image[crop], truth[crop])), 2)
    return {"target": name, "input_photographs": names, "reprojection_test": check_reprojection(name, names), "stereo_points": points, "evaluation_border_px": 12,
            "unregistered_blend_psnr_db": psnr(average), "fixed_1100m_plane_psnr_db": psnr(reference_plane),
            "plane_sweep_psnr_db": psnr(stereo_prediction), "optical_flow_psnr_db": psnr(prediction)}

measurements = [synthesize(name) for name in data["test_filenames"]]
(args.output / "measurements.json").write_text(json.dumps(measurements, indent=2) + "\n")
print(json.dumps(measurements, indent=2))
