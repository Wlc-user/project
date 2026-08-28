import numpy as np
import matplotlib.pyplot as plt
from matplotlib.patches import Circle
from matplotlib.collections import PatchCollection

# 中文支持
plt.rcParams['font.sans-serif'] = ['SimHei']
plt.rcParams['axes.unicode_minus'] = False

def visualize_coverage_problem():
    """可视化两架无人机覆盖圆形区域问题"""
    fig, axes = plt.subplots(2, 2, figsize=(14, 12))
    
    R = 1000  # 区域半径
    center = (1000, 1000)
    
    # ========== 子图1：r/R = 0.3（覆盖不足） ==========
    ax1 = axes[0, 0]
    r_small = 300
    draw_coverage_scenario(ax1, R, center, r_small, 12, "r/R=0.3: 需12架")
    
    # ========== 子图2：r/R = 0.707（临界条件） ==========
    ax2 = axes[0, 1]
    r_critical = R / np.sqrt(2)
    draw_coverage_scenario(ax2, R, center, r_critical, 2, "r/R=0.707: 恰好2架")
    
    # ========== 子图3：r/R = 0.8（两架充分） ==========
    ax3 = axes[1, 0]
    r_adequate = 800
    draw_coverage_scenario(ax3, R, center, r_adequate, 2, "r/R=0.8: 2架富余")
    
    # ========== 子图4：r/R = 1.0（单机即可） ==========
    ax4 = axes[1, 1]
    r_full = 1000
    draw_coverage_scenario(ax4, R, center, r_full, 1, "r/R=1.0: 1架足够")
    
    plt.tight_layout()
    plt.savefig('coverage_analysis.png', dpi=150)
    plt.show()
    print('[OK] Saved: coverage_analysis.png')

def draw_coverage_scenario(ax, R, center, r, drone_count, title):
    """画单个覆盖场景"""
    # 生成用户
    np.random.seed(42)
    users = []
    for i in range(200):
        rr = R * np.sqrt(np.random.random())
        theta = np.random.random() * 2 * np.pi
        users.append((center[0] + rr * np.cos(theta), center[1] + rr * np.sin(theta)))
    users = np.array(users)
    
    # 画服务区域
    region = Circle(center, R, fill=False, edgecolor='black', linewidth=2, linestyle='--')
    ax.add_patch(region)
    ax.text(center[0], center[1] + R + 30, f'Service Region\nR={R}m', 
            ha='center', fontsize=8)
    
    # 画用户
    ax.scatter(users[:, 0], users[:, 1], c='gray', s=5, alpha=0.5, label='Ground Users')
    
    # 放置无人机
    if drone_count == 1:
        drone_positions = [(center[0], center[1])]
    elif drone_count == 2:
        offset = R / np.sqrt(2)
        drone_positions = [(center[0] - offset, center[1]), (center[0] + offset, center[1])]
    else:
        # 网格部署
        drone_positions = []
        grid = int(np.ceil(np.sqrt(drone_count)))
        for i in range(grid):
            for j in range(grid):
                if len(drone_positions) < drone_count:
                    drone_positions.append(
                        (center[0] - R + (i+0.5)*2*R/grid,
                         center[1] - R + (j+0.5)*2*R/grid))
    
    # 画覆盖圆
    colors = ['red', 'blue', 'green', 'orange', 'purple', 'cyan', 
              'magenta', 'yellow', 'brown', 'pink', 'lime', 'navy']
    for i, pos in enumerate(drone_positions):
        cover = Circle(pos, r, fill=True, alpha=0.2, 
                       facecolor=colors[i % len(colors)], 
                       edgecolor=colors[i % len(colors)], linewidth=2)
        ax.add_patch(cover)
        ax.plot(pos[0], pos[1], '^', color=colors[i % len(colors)], 
                markersize=12, markeredgecolor='black')
        ax.text(pos[0], pos[1] + 40, f'Drone {i+1}', 
                ha='center', fontsize=8, color=colors[i % len(colors)])
    
    # 设置坐标
    ax.set_xlim(center[0] - R - 100, center[0] + R + 100)
    ax.set_ylim(center[1] - R - 100, center[1] + R + 100)
    ax.set_aspect('equal')
    ax.set_xlabel('X (m)')
    ax.set_ylabel('Y (m)')
    ax.set_title(title, fontsize=10, fontweight='bold')
    ax.grid(True, alpha=0.3)
    
    # 图例
    ax.legend(loc='upper right', fontsize=7)

def visualize_drone_count_curve():
    """可视化无人机数量 vs 覆盖半径"""
    fig, ax = plt.subplots(figsize=(10, 6))
    
    R = 1000
    ratios = np.linspace(0.2, 1.0, 50)
    min_drones = []
    
    for ratio in ratios:
        r = ratio * R
        # 理论最少（面积比）
        n_area = (R / r) ** 2
        # 实际考虑圆盘覆盖的修正
        n_actual = np.ceil(n_area * 1.2)  # 20%修正（圆盘铺设效率）
        min_drones.append(n_actual)
    
    ax.plot(ratios, min_drones, 'b-', linewidth=2, marker='o', markersize=4)
    ax.axvline(x=0.707, color='r', linestyle='--', linewidth=2, 
               label='Critical: r = R/√2')
    ax.axhline(y=2, color='g', linestyle='--', linewidth=2, 
               label='Target: 2 drones')
    
    ax.set_xlabel('Coverage Radius / Region Radius (r/R)')
    ax.set_ylabel('Minimum Drones Required')
    ax.set_title('Drone Count vs Coverage Radius')
    ax.grid(True, alpha=0.3)
    ax.legend()
    
    # 标注关键区域
    ax.annotate('2 drones feasible\n(r/R ≥ 0.707)', 
                xy=(0.75, 2), xytext=(0.85, 6),
                arrowprops=dict(arrowstyle='->', color='red'),
                fontsize=10)
    
    plt.tight_layout()
    plt.savefig('drone_count_curve.png', dpi=150)
    plt.show()
    print('[OK] Saved: drone_count_curve.png')

if __name__ == '__main__':
    visualize_coverage_problem()
    print()
    visualize_drone_count_curve()