import numpy as np
import matplotlib.pyplot as plt
from mpl_toolkits.mplot3d import Axes3D
from matplotlib.patches import Circle

plt.rcParams['font.sans-serif'] = ['SimHei']
plt.rcParams['axes.unicode_minus'] = False

def visualize_3d_coverage():
    """三维可视化：无人机高度对覆盖的影响"""
    fig = plt.figure(figsize=(16, 10))
    
    R = 1000  # 区域半径
    center = (1000, 1000)
    
    # ========== 子图1：低空飞行（覆盖小） ==========
    ax1 = fig.add_subplot(221, projection='3d')
    draw_3d_scenario(ax1, R, center, altitude=50, title='低空50m：覆盖半径小')
    
    # ========== 子图2：中空飞行（覆盖适中） ==========
    ax2 = fig.add_subplot(222, projection='3d')
    draw_3d_scenario(ax2, R, center, altitude=200, title='中空200m：覆盖适中')
    
    # ========== 子图3：高空飞行（覆盖大但损耗） ==========
    ax3 = fig.add_subplot(223, projection='3d')
    draw_3d_scenario(ax3, R, center, altitude=500, title='高空500m：覆盖大但路径损耗')
    
    # ========== 子图4：高度-覆盖半径-路径损耗关系 ==========
    ax4 = fig.add_subplot(224)
    draw_height_radius_curve(ax4)
    
    plt.tight_layout()
    plt.savefig('coverage_3d_analysis.png', dpi=150)
    plt.show()
    print('[OK] Saved: coverage_3d_analysis.png')

def draw_3d_scenario(ax, R, center, altitude, title):
    """画3D覆盖场景"""
    # 生成地面用户
    np.random.seed(42)
    users = []
    for i in range(100):
        rr = R * np.sqrt(np.random.random())
        theta = np.random.random() * 2 * np.pi
        users.append((center[0] + rr * np.cos(theta), center[1] + rr * np.sin(theta), 0))
    users = np.array(users)
    
    # 画地面用户
    ax.scatter(users[:, 0], users[:, 1], users[:, 2], 
               c='gray', s=10, alpha=0.6, label='Ground Users')
    
    # 计算覆盖半径（自由空间模型）
    r_coverage = calculate_coverage_radius(altitude)
    
    # 两架无人机对称放置
    offset = R / np.sqrt(2)
    drone_positions = [
        (center[0] - offset, center[1], altitude),
        (center[0] + offset, center[1], altitude)
    ]
    
    colors = ['red', 'blue']
    for i, (x, y, z) in enumerate(drone_positions):
        # 画无人机
        ax.scatter(x, y, z, c=colors[i], s=150, marker='^', 
                   edgecolor='black', linewidth=2, label=f'Drone {i+1} ({altitude}m)')
        
        # 画覆盖锥（无人机到地面覆盖圆）
        theta_circle = np.linspace(0, 2*np.pi, 50)
        cover_x = x + r_coverage * np.cos(theta_circle)
        cover_y = y + r_coverage * np.sin(theta_circle)
        cover_z = np.zeros_like(theta_circle)
        
        # 覆盖圆（地面上）
        ax.plot(cover_x, cover_y, cover_z, c=colors[i], linewidth=2, alpha=0.7)
        
        # 连线：无人机到覆盖圆边缘（形成锥体）
        for j in range(0, 50, 10):
            ax.plot([x, cover_x[j]], [y, cover_y[j]], [z, 0], 
                    c=colors[i], alpha=0.3, linewidth=0.5)
    
    # 服务区域
    theta_region = np.linspace(0, 2*np.pi, 100)
    region_x = center[0] + R * np.cos(theta_region)
    region_y = center[1] + R * np.sin(theta_region)
    ax.plot(region_x, region_y, np.zeros_like(theta_region), 
            c='black', linestyle='--', linewidth=2, label='Service Region')
    
    ax.set_xlabel('X (m)')
    ax.set_ylabel('Y (m)')
    ax.set_zlabel('Height (m)')
    ax.set_title(title, fontsize=10, fontweight='bold')
    ax.legend(loc='upper right', fontsize=7)
    ax.set_zlim(0, 600)

def draw_height_radius_curve(ax):
    """高度-覆盖半径-路径损耗关系曲线"""
    altitudes = np.linspace(10, 1000, 100)
    radii = [calculate_coverage_radius(h) for h in altitudes]
    path_losses = [calculate_path_loss(h) for h in altitudes]
    
    ax2 = ax.twinx()
    
    line1, = ax.plot(altitudes, radii, 'b-', linewidth=2, label='Coverage Radius')
    line2, = ax2.plot(altitudes, path_losses, 'r-', linewidth=2, label='Path Loss')
    
    ax.set_xlabel('Drone Altitude (m)')
    ax.set_ylabel('Coverage Radius (m)', color='blue')
    ax2.set_ylabel('Path Loss (dB)', color='red')
    ax.set_title('Height → Coverage Radius & Path Loss')
    ax.grid(True, alpha=0.3)
    
    # 标注最优点
    optimal_h = 200
    ax.axvline(x=optimal_h, color='g', linestyle='--', 
               label=f'Optimal: {optimal_h}m')
    
    lines = [line1, line2]
    ax.legend(lines, [l.get_label() for l in lines], loc='upper left')
    
    ax.annotate(f'Best balance:\nRadius={calculate_coverage_radius(optimal_h):.0f}m\nLoss={calculate_path_loss(optimal_h):.1f}dB',
                xy=(optimal_h, calculate_coverage_radius(optimal_h)),
                xytext=(400, 6000),
                arrowprops=dict(arrowstyle='->'),
                fontsize=9)

def calculate_coverage_radius(altitude):
    """计算覆盖半径（自由空间模型反推）"""
    tx_power = 26  # dBm
    sensitivity = -95  # dBm
    freq_mhz = 2400
    
    max_path_loss = tx_power - sensitivity
    # 最大斜距
    log_term = (max_path_loss - 20*np.log10(freq_mhz) - 32.44) / 20
    d_max = 10 ** log_term * 1000  # 米
    
    # 地面覆盖半径
    r = np.sqrt(max(d_max**2 - altitude**2, 0))
    return r

def calculate_path_loss(altitude):
    """计算到覆盖边缘的路径损耗"""
    r = calculate_coverage_radius(altitude)
    d = np.sqrt(r**2 + altitude**2)
    freq_mhz = 2400
    path_loss = 20*np.log10(d/1000) + 20*np.log10(freq_mhz) + 32.44
    return path_loss

if __name__ == '__main__':
    visualize_3d_coverage()