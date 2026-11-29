## 运行数字孪生与 DeepSeek 诊断

克隆项目后拉取 Git LFS 资产，并用 Unity `2022.3.62f1c1` 打开项目。在运行场景副本前，用 .NET 10 SDK 启动本机诊断服务。

```powershell
git lfs pull
.\Tools\DeepSeekDiagnosis\Start.ps1
```

打开并运行 `Assets/Scenes/MapScene_DigitalTwin.unity`，第一次在右下角「AI 诊断」输入自己的 DeepSeek API Key 并保存，再选中充电桩并点击「开始诊断」。Windows 会为当前用户保存密钥，需要修改时点击「更换 API Key」。 [诊断服务说明](Tools/DeepSeekDiagnosis/README.md)

## Git 操作说明

建议转换为Code模式观看  

首先下载安装好git后，右键你的unity项目地址，选择git bush here
在出来的窗口中依次输入,输完一行就按回车
git init
git lfs install
git remote add origin https://github.com/zhang5120240703/ChongDianZhuang
然后重启Visual Studio，选择上方导航栏中的git-提交或储存-查看全部提交-传入那一行的拉取


在提交本地更改时，选择要提交的文件，然后点查看全部提交，选择本地分支，提取拉取同步推送的意思分别是：
1. 推送（Push）
含义：将本地已提交的代码，上传到远程仓库（如 GitHub）。
场景：本地完成开发并提交后，把代码同步到远程，让其他人可以获取。
2. 提取（Fetch）
含义：从远程仓库下载最新代码的元数据（仅更新本地的远程分支记录，不修改本地工作代码）。
场景：想查看远程有哪些新提交，但暂时不想合并到本地代码。
3. 拉取（Pull）
含义：等价于 “Fetch + 合并”—— 先下载远程最新代码，再自动合并到本地当前分支。
场景：需要将远程的最新代码同步到本地工作目录，直接用于开发。
4. 同步（Sync）
含义：VS 的快捷操作，通常等价于 “拉取（Pull） + 推送（Push）”（先拉取远程更新，再推送本地提交）。
场景：快速完成本地与远程的双向同步（需确保本地无冲突）。


然后在提交时记得完整详细的写好此次改动的内容，记得加上前缀，比如fix:修复xxxxbug，常用的前缀有：
1. feat:	新增功能（feature）	feat: 新增用户登录模块
2. fix:	修复 bug	fix: 解决订单支付失败问题
3. docs:	文档修改（仅文档）	docs: 更新API接口说明
4. style:	代码格式调整（不影响逻辑）	style: 统一代码缩进
5. refactor:	代码重构（不增功能 / 修 bug）	refactor: 优化订单处理逻辑
6. test:	新增 / 修改测试代码	test: 补充用户模块单元测试
7. chore:	构建 / 工具 / 依赖等配置修改	chore: 升级npm依赖包
8. perf:	性能优化	perf: 优化列表渲染速度
9. revert:	回滚之前的提交	revert: 撤销feat: 新增登录模块

请将预制体等美术资源放在Art子文件夹下！！！  
脚本根据用途存放在Script对应子文件夹下！！  

接下来是文件的详情(在每次提交完成后记得在对应的地方补充，记得在每次换行前加两个空格！！)   
####Script：  
  ###UI：  
    1.UIClick:是ui的点击交互功能的实现  
    2.UILookAt：使充电桩图标一直朝向UI，每个充电桩图标都带有这个东西  
    4.UIManager：管理所有UI资源的控制行为  
    3.MonitoringSceneInitializer：监控UI初始化脚本，与DataManager配合直接实现数据填写  
  ###DynamicEmission：  
    1.DynamicEmission：动态自发光脚本，可以让物体发出高光  
  ###Maps：  
    1.GeoLocationPlacer：将真实世界的地理坐标（经纬度）转换为 Unity 场景中的世界坐标,且可以直接通过现实世界经纬度实例化充电站  
  ###Data：  
    ##UIData：  
      1.AverageHealth：平均健康值的UI显示脚本  
      2.ChargerCount：充电桩总数的UI显示脚本  
      3.DangerousChargers：不健康充电桩数量的UI显示脚本  
      4.FailureRepairRate：故障修复率的UI显示脚本  
      5.OutOjWarrantyCharger：脱保充电桩占比  
      6.StationDataGenerate：每个充电桩的随机模拟数据  
    ##
    1.DataManager：通过api获取的数据，监控ui脚本直接获取该脚本的数据  
    2.SensorDataDisplay：单独的传感器数据库（不确定后续需不需要充电站其他数据，故做两个）  
  ###Camera：  
    1.MapCameraController：相机控制器  
  ###Model:  
    1.ModelManager：管理充电场场景的缩略模型与放大的   
    2.CarParkInteractable：暂定为充电场放大后的模型交互   
    3.ChargerClick：充电场放大后点击充电桩的交互  
  ###Click:  
    
  ###Scene:  
    1.SceneLoaderManager:处理场景切换的异步加载问题  

####Art：  
  ###Prefeb：  
    1.ChargerPrefeb：充电场和充电图标的预制模型，放在地图上简略看的  
    2.ChargerScene：充电场的预制模型，点击图标后放大的  
    3.Charger：充电桩预制模型  
  ###Skybox：各种天空盒  
  ###Spite：各种图标  
  ###Model：网上下载的模型资产，需要另存为预制体再使用！！  
  ###Meterial：  
    1.Floor：地图的地板材质  
    2.FuCheng：绵阳市涪城区的地图  
    3.map：整个地图  
    4.New Material：天空盒材质（以后不要这样命名）  
    5.New Material 1：天空盒材质（以后不要这样命名）  
  ###Maps：地图  
  ###Font：字体资源  
    1.NANODYONGSONG SDF：像素字体  
  ###Animation：各种动画  
  ###UI：各种UI界面  

####Scene:  
    1.ChargerScene:跳转后的场景  
    2.MapScene：大地图场景  
