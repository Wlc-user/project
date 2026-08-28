import pandas as pd
import numpy as np
import matplotlib.pyplot as plt
from mpl_toolkits.mplot3d import Axes3D

# 中文显示
plt.rcParams['font.sans-serif'] = ['SimHei']
plt.rcParams['axes.unicode_minus'] = False

def visualize_3d_trajectory():
    """三维飞行轨迹可视化"""
    fig = plt.figure(figsize=(14, 10))
    ax = fig.add_subplot(111, projection='3d')
    
    # 生成模拟的3D轨迹
    t = np.linspace(0, 2*np.pi, 100)
    x = 500 + 300 * np.cos(t * 3)
    y = 80 + 40 * np.sin(t * 2)   # 高度变化
    z = 500 + 300 * np.sin(t * 3)
    
    # 绘制轨迹
    ax.plot(x, y, z, 'b-', linewidth=2, label='Flight Trajectory')
    
    # 航点标记
    ax.scatter(x[0], y[0], z[0], c='g', s=100, marker='o', label='Start')
    ax.scatter(x[-1], y[-1], z[-1], c='r', s=100, marker='s', label='End')
    
    # 中间航点
    for i in [25, 50, 75]:
        ax.scatter(x[i], y[i], z[i], c='orange', s=50, marker='^')
    
    # 投影到地面
    ax.plot(x, np.zeros_like(x), z, 'gray', alpha=0.3, linestyle='--', label='Ground Projection')
    
    ax.set_xlabel('X (m)')
    ax.set_ylabel('Altitude (m)')
    ax.set_zlabel('Z (m)')
    ax.set_title('3D Flight Trajectory - Survey Mission')
    ax.legend()
    
    plt.tight_layout()
    plt.savefig('3d_trajectory.png', dpi=150)
    plt.show()
    print('[OK] 3D chart saved to 3d_trajectory.png')

def visualize_3d_with_terrain():
    """带地形的3D可视化"""
    fig = plt.figure(figsize=(14, 10))
    ax = fig.add_subplot(111, projection='3d')
    
    # 生成地形
    terrain_size = 50
    x_terrain = np.linspace(0, 1000, terrain_size)
    z_terrain = np.linspace(0, 1000, terrain_size)
    X, Z = np.meshgrid(x_terrain, z_terrain)
    
    # 山丘地形
    Y = 50 * np.exp(-((X-300)**2 + (Z-300)**2)/20000) + \
        80 * np.exp(-((X-700)**2 + (Z-700)**2)/30000)
    
    # 画地形
    ax.plot_surface(X, Y, Z, alpha=0.5, cmap='terrain', edgecolor='none')
    
    # 飞行轨迹
    t = np.linspace(0, 1, 50)
    flight_x = 100 + 700 * t
    flight_z = 100 + 700 * t
    flight_y = 100 + 30 * np.sin(t * np.pi) + 20 * np.sin(t * 4 * np.pi)
    
    # 确保高于地形
    terrain_at_route = 50 * np.exp(-((flight_x-300)**2 + (flight_z-300)**2)/20000) + \
                       80 * np.exp(-((flight_x-700)**2 + (flight_z-700)**2)/30000)
    flight_y = np.maximum(flight_y, terrain_at_route + 30)
    
    ax.plot(flight_x, flight_y, flight_z, 'r-', linewidth=3, label='Flight Path')
    ax.scatter(flight_x[0], flight_y[0], flight_z[0], c='green', s=200, marker='o', label='Takeoff')
    ax.scatter(flight_x[-1], flight_y[-1], flight_z[-1], c='red', s=200, marker='s', label='Landing')
    
    ax.set_xlabel('X (m)')
    ax.set_ylabel('Altitude (m)')
    ax.set_zlabel('Z (m)')
    ax.set_title('3D Flight with Terrain Following')
    ax.legend()
    
    plt.tight_layout()
    plt.savefig('3d_terrain_flight.png', dpi=150)
    plt.show()
    print('[OK] 3D terrain chart saved to 3d_terrain_flight.png')

if __name__ == '__main__':
    import sys
    if len(sys.argv) > 1 and sys.argv[1] == 'terrain':
        visualize_3d_with_terrain()
    else:
        visualize_3d_trajectory()