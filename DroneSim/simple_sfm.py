import numpy as np
import matplotlib.pyplot as plt
from mpl_toolkits.mplot3d import Axes3D

plt.rcParams['font.sans-serif'] = ['SimHei']
plt.rcParams['axes.unicode_minus'] = False

def run_simple_sfm():
    """简化SfM管道（纯CPU）：模拟无人机航拍→重建三维点云"""
    
    print("=" * 60)
    print("  简化SfM三维重建（纯CPU）")
    print("=" * 60)
    print()
    
    # ========== 1. 模拟场景 ==========
    print("[1] 生成模拟地面点云...")
    np.random.seed(42)
    n_points = 200
    # 生成起伏地形
    ground_points = np.zeros((n_points, 3))
    ground_points[:, 0] = np.random.rand(n_points) * 200 - 100  # X
    ground_points[:, 2] = np.random.rand(n_points) * 200 - 100  # Z
    # 地形高度（山丘+噪声）
    ground_points[:, 1] = (
        20 * np.exp(-((ground_points[:, 0])**2 + (ground_points[:, 2])**2) / 5000) +
        np.random.rand(n_points) * 2
    )
    
    print(f"    地面点: {n_points}个")
    print(f"    X范围: [{ground_points[:,0].min():.0f}, {ground_points[:,0].max():.0f}]m")
    print(f"    高度范围: [{ground_points[:,1].min():.1f}, {ground_points[:,1].max():.1f}]m")
    print()
    
    # ========== 2. 模拟无人机航拍 ==========
    print("[2] 模拟无人机环绕拍照...")
    n_views = 8
    radius = 80
    altitude = 40
    camera_poses = []
    
    for i in range(n_views):
        angle = 2 * np.pi * i / n_views
        x = radius * np.cos(angle)
        z = radius * np.sin(angle)
        camera_poses.append(np.array([x, altitude, z]))
    
    print(f"    相机位姿: {n_views}个（环绕飞行）")
    print()
    
    # ========== 3. 投影（3D→2D） ==========
    print("[3] 投影到图像（模拟拍照）...")
    observations = []
    
    for pose in camera_poses:
        # 简化相机模型
        fx = fy = 300
        cx = cy = 320
        
        obs = []
        for point in ground_points:
            # 世界→相机
            relative = point - pose
            # 简化的旋转（朝向中心）
            z_cam = relative[2]
            if z_cam > 1:  # 可见性检查
                u = fx * relative[0] / z_cam + cx
                v = -fy * relative[1] / z_cam + cy
                obs.append((u, v))
            else:
                obs.append(None)
        observations.append(obs)
    
    print(f"    每个相机的观测数: ~{sum(1 for o in observations[0] if o is not None)}")
    print()
    
    # ========== 4. 三角测量重建（2D→3D） ==========
    print("[4] 三角测量重建三维点...")
    reconstructed = []
    
    for i in range(n_points):
        measurements = []
        for j in range(n_views):
            if observations[j][i] is not None:
                measurements.append((j, observations[j][i]))
        
        if len(measurements) >= 2:
            # 用前两个观测做三角测量
            j1, (u1, v1) = measurements[0]
            j2, (u2, v2) = measurements[1]
            pose1, pose2 = camera_poses[j1], camera_poses[j2]
            
            # 简化三角测量（中点法）
            # 重建精度取决于相机基线
            reconstructed_point = triangulate_simple(
                u1, v1, pose1, u2, v2, pose2, fx=300, fy=300, cx=320, cy=320)
            reconstructed.append(reconstructed_point)
    
    reconstructed = np.array(reconstructed)
    print(f"    重建点: {len(reconstructed)}个")
    print()
    
    # ========== 5. 误差分析 ==========
    print("[5] 重建误差分析...")
    errors = []
    for i in range(min(len(reconstructed), len(ground_points))):
        error = np.linalg.norm(reconstructed[i] - ground_points[i])
        errors.append(error)
    
    errors = np.array(errors)
    print(f"    平均误差: {errors.mean():.2f}m")
    print(f"    最大误差: {errors.max():.2f}m")
    print(f"    最小误差: {errors.min():.2f}m")
    print()
    
    # ========== 6. 可视化 ==========
    print("[6] 可视化对比...")
    fig = plt.figure(figsize=(14, 6))
    
    # 原始点云
    ax1 = fig.add_subplot(121, projection='3d')
    ax1.scatter(ground_points[:, 0], ground_points[:, 1], ground_points[:, 2],
                c='green', s=20, label='Ground Truth')
    # 相机位姿
    for i, pose in enumerate(camera_poses):
        ax1.scatter(pose[0], pose[1], pose[2], c='red', s=80, marker='^')
        ax1.text(pose[0], pose[1]+3, pose[2], f'Cam {i}', fontsize=8)
    ax1.set_title('Ground Truth + Camera Poses')
    ax1.set_xlabel('X (m)'); ax1.set_ylabel('Height (m)'); ax1.set_zlabel('Z (m)')
    ax1.legend()
    
    # 重建点云
    ax2 = fig.add_subplot(122, projection='3d')
    ax2.scatter(reconstructed[:, 0], reconstructed[:, 1], reconstructed[:, 2],
                c='blue', s=20, label='Reconstructed')
    ax2.set_title('Reconstructed Point Cloud')
    ax2.set_xlabel('X (m)'); ax2.set_ylabel('Height (m)'); ax2.set_zlabel('Z (m)')
    ax2.legend()
    
    plt.tight_layout()
    plt.savefig('sfm_reconstruction.png', dpi=150)
    plt.show()
    print('[OK] Saved: sfm_reconstruction.png')
    print()

def triangulate_simple(u1, v1, pose1, u2, v2, pose2, fx, fy, cx, cy):
    """简化的线性三角测量"""
    # 反投影射线
    ray1 = np.array([(u1-cx)/fx, -(v1-cy)/fy, 1.0])
    ray2 = np.array([(u2-cx)/fx, -(v2-cy)/fy, 1.0])
    
    ray1 = ray1 / np.linalg.norm(ray1)
    ray2 = ray2 / np.linalg.norm(ray2)
    
    # 两射线中点法
    p1 = pose1
    p2 = pose2
    
    # 求解最近点
    d = p2 - p1
    d = d / np.linalg.norm(d)
    
    # 简化：取两射线最近点的中点
    denom = 1 - np.dot(ray1, ray2)**2
    if abs(denom) < 1e-6:
        return p1
    
    t1 = (np.dot(d, ray1) - np.dot(d, ray2) * np.dot(ray1, ray2)) / denom
    t2 = (np.dot(d, ray1) * np.dot(ray1, ray2) - np.dot(d, ray2)) / denom
    
    point1 = p1 + t1 * ray1
    point2 = p2 + t2 * ray2
    
    return (point1 + point2) / 2

if __name__ == '__main__':
    run_simple_sfm()