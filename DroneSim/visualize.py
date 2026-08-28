import pandas as pd
import matplotlib.pyplot as plt
import matplotlib
matplotlib.use('TkAgg')

# 设置中文显示
plt.rcParams['font.sans-serif'] = ['SimHei']
plt.rcParams['axes.unicode_minus'] = False

def visualize_flight_data(csv_file='flight_data.csv'):
    """可视化飞行数据"""
    df = pd.read_csv(csv_file)
    
    fig, axes = plt.subplots(3, 1, figsize=(12, 10))
    
    # 高度曲线
    axes[0].plot(df['time'], df['altitude'], 'b-', linewidth=2)
    axes[0].set_xlabel('Time (s)')
    axes[0].set_ylabel('Altitude (m)')
    axes[0].set_title('Altitude Profile')
    axes[0].grid(True)
    
    # 速度曲线
    axes[1].plot(df['time'], df['velocity'], 'r-', linewidth=2)
    axes[1].set_xlabel('Time (s)')
    axes[1].set_ylabel('Velocity (m/s)')
    axes[1].set_title('Velocity Profile')
    axes[1].grid(True)
    
    # 油门曲线
    axes[2].plot(df['time'], df['throttle'] * 100, 'g-', linewidth=2)
    axes[2].set_xlabel('Time (s)')
    axes[2].set_ylabel('Throttle (%)')
    axes[2].set_title('Throttle Input')
    axes[2].grid(True)
    
    plt.tight_layout()
    plt.savefig('flight_analysis.png', dpi=150)
    plt.show()
    print('[OK] Chart saved to flight_analysis.png')

def visualize_datalake(csv_file='datalake_export.csv'):
    """可视化数据湖统计"""
    df = pd.read_csv(csv_file)
    
    fig, axes = plt.subplots(1, 2, figsize=(12, 5))
    
    # 按类型柱状图
    type_counts = df['mission_type'].value_counts()
    axes[0].bar(type_counts.index, type_counts.values, color='skyblue')
    axes[0].set_xlabel('Mission Type')
    axes[0].set_ylabel('Count')
    axes[0].set_title('Simulations by Type')
    
    # 最大高度对比
    axes[1].bar(df['mission_type'], df['max_altitude'], color='lightgreen')
    axes[1].set_xlabel('Mission Type')
    axes[1].set_ylabel('Max Altitude (m)')
    axes[1].set_title('Max Altitude by Mission')
    
    plt.tight_layout()
    plt.savefig('datalake_stats.png', dpi=150)
    plt.show()
    print('[OK] Chart saved to datalake_stats.png')

if __name__ == '__main__':
    import sys
    if len(sys.argv) > 1 and sys.argv[1] == 'datalake':
        visualize_datalake()
    else:
        visualize_flight_data()