using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using GasNCar.Data;
using GasNCar.Core;
using GasNCar.AI;
using GasNCar.Interactions;
using GasNCar.UI;

namespace GasNCar.Core
{
    /// <summary>
    /// 车辆生成管理器（单站点模式）
    /// 支持：单站点服务、最多1辆车排队、触发器控制停车
    /// </summary>
    public class VehicleSpawner : MonoBehaviour
    {
        #region 序列化字段
        [Header("生成配置")]
        [Tooltip("车辆数据库")]
        [SerializeField] private List<VehicleData> vehicleDatabase;

        [Header("路径点配置")]
        [Tooltip("入口点")]
        [SerializeField] private Transform entryPoint;

        [Tooltip("加油站点")]
        [SerializeField] private Transform pumpStation;

        [Tooltip("排队等待点")]
        [SerializeField] private Transform waitingPoint;

        [Tooltip("出口点")]
        [SerializeField] private Transform exitPoint;

        [Header("生成参数")]
        [Tooltip("生成间隔(秒)")]
        [SerializeField] private float spawnInterval = 5f;

        [Tooltip("车辆移动速度")]
        [SerializeField] private float vehicleMoveSpeed = 3f;

        [Tooltip("是否启用排队")]
        [SerializeField] private bool enableQueue = true;

        [Header("服务配置")]
        [Tooltip("每种服务的出现概率")]
        [SerializeField] private AnimationCurve serviceProbabilityCurve;
        #endregion

        #region 枚举状态
        public enum SpawnerState
        {
            Idle,           // 空闲
            Serving,        // 正在服务
            Waiting,        // 有车辆排队
            Ready           // 准备生成下一辆
        }
        #endregion

        #region 私有变量
        // 当前状态
        private SpawnerState currentState = SpawnerState.Idle;

        // 当前服务的车辆
        private GameObject currentVehicle;
        private CustomerAI currentCustomer;

        // 排队的车辆
        private GameObject queuedVehicle;

        // 下次生成时间
        private float nextSpawnTime;

        // 是否正在生成
        private bool isSpawning;

        // 车辆是否在触发器中等待
        private bool vehicleWaitingAtTrigger;

        // 路上的车辆数量
        private int vehiclesOnRoad = 0;
        #endregion

        #region 属性
        public SpawnerState State => currentState;
        public bool HasQueuedVehicle => queuedVehicle != null;
        public bool IsServing => currentVehicle != null;
        #endregion

        #region Unity生命周期
        private void Start()
        {
            // 设置初始状态
            currentState = SpawnerState.Ready;
            ScheduleNextSpawn();
        }

        private void Update()
        {
            //Debug.Log(currentState);
            // Debug.Log(isSpawning);

            // 在所有状态下都检查生成条件（服务中时也可以生成排队车辆）
            CheckSpawnCondition();

            // 根据状态执行不同逻辑
            switch (currentState)
            {
                case SpawnerState.Ready:
                    break;

                case SpawnerState.Serving:
                    break;

                case SpawnerState.Waiting:
                    // 有排队车辆，等待当前车辆完成服务
                    break;
            }
        }

        private void OnDestroy()
        {

        }
        #endregion

        #region 生成逻辑
        /// <summary>
        /// 检查生成条件
        /// </summary>
        private void CheckSpawnCondition()
        {
            // 检查是否到生成时间
            if (Time.time < nextSpawnTime)
                return;

            // 如果站点空闲，或者站点正在服务但没有排队车辆，都可以生成
            // 限制：最多只有1辆车排队，且路上只能有1辆车
            if (queuedVehicle == null && vehiclesOnRoad == 0)
            {
                SpawnVehicle();
            }
        }

        /// <summary>
        /// 生成车辆
        /// </summary>
        private void SpawnVehicle()
        {
            if (isSpawning)
                return;

            isSpawning = true;

            // 获取随机车辆数据
            VehicleData vehicleData = GetRandomVehicleData();
            if (vehicleData == null)
            {
                isSpawning = false;
                return;
            }

            // 生成车辆到入口点
            GameObject vehicle = Instantiate(
                vehicleData.vehiclePrefab,
                entryPoint.position,
                entryPoint.rotation
            );

            // 初始化车辆
            InitializeVehicle(vehicle, vehicleData);

            // 增加路上车辆计数
            vehiclesOnRoad++;

            // 开始移动车辆
            StartCoroutine(MoveVehicleAlongPath(vehicle));

            // 重新安排下次生成
            ScheduleNextSpawn();
        }

        /// <summary>
        /// 初始化车辆组件
        /// </summary>
        private void InitializeVehicle(GameObject vehicle, VehicleData data)
        {
            // 添加或获取CustomerAI组件
            CustomerAI customerAI = vehicle.GetComponent<CustomerAI>();
            if (customerAI == null)
            {
                customerAI = vehicle.AddComponent<CustomerAI>();
            }

            // 生成随机服务请求
            List<ServiceRequest> services = GenerateServiceRequests();

            // 初始化AI
            customerAI.Initialize(data, services, 0);

            // 设置车辆离开回调
            //customerAI.OnVehicleLeave += OnVehicleLeave;
        }

        /// <summary>
        /// 生成随机服务请求
        /// </summary>
        private List<ServiceRequest> GenerateServiceRequests()
        {
            List<ServiceRequest> requests = new List<ServiceRequest>();

            // 随机选择1-2种服务（单站点模式减少服务种类）
            int serviceCount = Random.Range(1, 3);
            List<ServiceType> availableTypes = new List<ServiceType>
            {
                ServiceType.Refuel,
                ServiceType.Wash,
                ServiceType.Repair
            };

            for (int i = 0; i < serviceCount && availableTypes.Count > 0; i++)
            {
                int randomIndex = Random.Range(0, availableTypes.Count);
                ServiceType selectedType = availableTypes[randomIndex];

                // 如果是修理服务，生成包含具体部位的请求
                if (selectedType == ServiceType.Repair)
                {
                    requests.Add(GenerateRepairRequest());
                }
                else if (selectedType == ServiceType.Refuel)
                {
                    // 如果是加油服务，随机选择汽油类型
                    FuelType randomFuelType = Random.value > 0.5f ? FuelType.Unleaded92 : FuelType.Unleaded98;
                    requests.Add(new ServiceRequest(selectedType, randomFuelType));
                    Debug.Log($"生成加油请求: {randomFuelType}");
                }
                else
                {
                    requests.Add(new ServiceRequest(selectedType));
                }

                availableTypes.RemoveAt(randomIndex);
            }

            return requests;
        }

        /// <summary>
        /// 生成修理服务请求（包含具体部位）
        /// </summary>
        private RepairServiceRequest GenerateRepairRequest()
        {
            List<RepairPartType> targetParts = new List<RepairPartType>();

            // 随机选择需要修理的部位（1-2个部位）
            int partCount = Random.Range(1, 3);

            // 只选择车辆上实际存在的部位类型（Tire 和 Window）
            List<RepairPartType> availableParts = new List<RepairPartType>
            {
                RepairPartType.Tire,
                RepairPartType.Window
            };

            for (int i = 0; i < partCount && availableParts.Count > 0; i++)
            {
                int randomIndex = Random.Range(0, availableParts.Count);
                targetParts.Add(availableParts[randomIndex]);
                availableParts.RemoveAt(randomIndex);
            }

            RepairServiceRequest request = new RepairServiceRequest(targetParts);
            Debug.Log($"生成修理请求：{string.Join(", ", targetParts)}");
            return request;
        }

        /// <summary>
        /// 使用权重随机选择车辆数据
        /// </summary>
        private VehicleData GetRandomVehicleData()
        {
            if (vehicleDatabase == null || vehicleDatabase.Count == 0)
            {
                Debug.LogWarning("车辆数据库为空！");
                return null;
            }

            int totalWeight = 0;
            foreach (var data in vehicleDatabase)
            {
                totalWeight += data.spawnWeight;
            }

            int randomValue = Random.Range(0, totalWeight);
            int currentWeight = 0;

            foreach (var data in vehicleDatabase)
            {
                currentWeight += data.spawnWeight;
                if (randomValue < currentWeight)
                {
                    return data;
                }
            }

            return vehicleDatabase[0];
        }

        /// <summary>
        /// 安排下次生成
        /// </summary>
        private void ScheduleNextSpawn()
        {
            nextSpawnTime = Time.time + spawnInterval;
        }
        #endregion

        #region 车辆移动
        /// <summary>
        /// 沿路径移动车辆
        /// </summary>
        private IEnumerator MoveVehicleAlongPath(GameObject vehicle)
        {
            CustomerAI customer = vehicle.GetComponent<CustomerAI>();

            // 直接移动到决策点（排队点或站点），不需要在触发器停下
            Vector3 targetPosition;

            if (currentVehicle != null)
            {
                targetPosition = waitingPoint.position;
                // 移动到排队点：不是最终目的地，不触发动画
                yield return StartCoroutine(MoveToPosition(vehicle, targetPosition, false));

                // 排队点到达后，车辆应该等待，不触发任何动画
                queuedVehicle = vehicle;
                currentState = SpawnerState.Waiting;
            }
            else
            {
                targetPosition = pumpStation.position;
                // 移动到站点：是最终目的地，触发动画
                yield return StartCoroutine(MoveToPosition(vehicle, targetPosition, true));
                StartService(vehicle);
            }

            vehiclesOnRoad--;
            isSpawning = false;
        }

        /// <summary>
        /// 移动到指定位置
        /// </summary>
        private IEnumerator MoveToPosition(GameObject vehicle, Vector3 targetPos, bool isFinalDestination = true)
        {
            // 通知车辆开始移动
            CustomerAI customer = vehicle.GetComponent<CustomerAI>();
            if (customer != null)
            {
                customer.SetMoving(true);
                // 告诉CustomerAI这是否是最终目的地
                customer.SetIsFinalDestination(isFinalDestination);
            }

            Vector3 startPos = vehicle.transform.position;
            float journeyLength = Vector3.Distance(startPos, targetPos);
            float totalTime = journeyLength / vehicleMoveSpeed;
            float elapsedTime = 0f;

            while (elapsedTime < totalTime)
            {
                elapsedTime += Time.deltaTime;
                float t = Mathf.Clamp01(elapsedTime / totalTime);

                // 使用线性插值移动
                Vector3 newPos = Vector3.Lerp(startPos, targetPos, t);
                vehicle.transform.position = newPos;

                yield return null;
            }

            vehicle.transform.position = targetPos;

            // 通知车辆停止移动
            if (customer != null)
            {
                customer.SetMoving(false);
            }
        }

        /// <summary>
        /// 移动车辆离开
        /// </summary>
        private IEnumerator MoveVehicleToExit(GameObject vehicle)
        {
            Debug.Log($"移动车辆到出口: {vehicle.name}");
            yield return StartCoroutine(MoveToPosition(vehicle, exitPoint.position, false));
            DestroyVehicle(vehicle);
        }
        #endregion

        #region 服务逻辑
        /// <summary>
        /// 开始服务车辆
        /// </summary>
        private void StartService(GameObject vehicle)
        {
            currentVehicle = vehicle;
            currentCustomer = vehicle.GetComponent<CustomerAI>();
            currentState = SpawnerState.Serving;

            // 注册服务完成事件
            if (currentCustomer != null)
            {
                currentCustomer.OnServiceCompleted += OnServiceCompleted;
                currentCustomer.OnVehicleLeave += OnLeaveSequenceComplete;
            }

            // 更新UI显示当前顾客的耐心值
            GameUIManager.Instance?.SetCurrentCustomer(currentCustomer);
            Debug.Log($"开始服务车辆: {vehicle.name}");
        }

        /// <summary>
        /// 完成服务
        /// </summary>
        public void CompleteService()
        {
            if (currentVehicle == null)
                return;

            // 直接触发离开序列
            if (currentCustomer != null)
            {
                // 取消服务完成事件
                currentCustomer.OnServiceCompleted -= OnServiceCompleted;

                // 订阅离开完成事件
                currentCustomer.OnVehicleLeave += OnLeaveSequenceComplete;

                // 触发离开状态
                currentCustomer.SetCustomerState(CustomerState.Leaving);
            }
            else
            {
                // 没有CustomerAI，直接离开
                StartCoroutine(MoveVehicleToExit(currentVehicle));
                currentVehicle = null;
                currentCustomer = null;
            }
        }

        /// <summary>
        /// 服务完成事件回调
        /// </summary>
        private void OnServiceCompleted(int reward)
        {
            Debug.Log($"服务完成事件触发，奖励: {reward}");
            //CompleteService();
        }

        /// <summary>
        /// 车辆离开事件（由服务完成触发）
        /// </summary>
        /*private void OnVehicleLeave(int stationIndex)
        {
            // 清除UI显示
            GameUIManager.Instance?.ClearCurrentCustomer();

            if (currentVehicle != null && currentCustomer != null)
            {
                // 取消订阅此方法，避免重复触发
                currentCustomer.OnVehicleLeave -= OnVehicleLeave;

                // 订阅离开完成事件，在CustomerAI完成所有离开动作后再移动车辆
                currentCustomer.OnVehicleLeave += OnLeaveSequenceComplete;

                // 触发离开状态（会播放回头动画、升起窗户等）
                currentCustomer.SetCustomerState(GasNCar.AI.CustomerState.Leaving);
            }
            else if (currentVehicle != null)
            {
                // 如果没有CustomerAI组件，直接离开
                StartCoroutine(MoveVehicleToExit(currentVehicle));
                currentVehicle = null;
                currentCustomer = null;
            }
        }*/

        /// <summary>
        /// 离开序列完成后的回调
        /// </summary>
        private void OnLeaveSequenceComplete(int stationIndex)
        {
            Debug.Log($"离开序列完成，开始移动车辆到出口");

            // 取消订阅
            if (currentCustomer != null)
            {
                currentCustomer.OnServiceCompleted -= OnServiceCompleted;
                currentCustomer.OnVehicleLeave -= OnLeaveSequenceComplete;
            }

            if (currentVehicle != null)
            {
                // 开始移动车辆离开
                StartCoroutine(MoveVehicleToExit(currentVehicle));
                currentVehicle = null;
                currentCustomer = null;
            }

            // 如果有排队车辆，开始服务排队车辆
            if (queuedVehicle != null)
            {
                StartCoroutine(MoveQueuedVehicleToStation());
            }
            else
            {
                // 没有排队车辆，进入准备状态
                currentState = SpawnerState.Ready;
                Debug.Log("没有排队车辆，进入 Ready 状态");
            }
        }

        /// <summary>
        /// 移动排队车辆到站点
        /// </summary>
        private IEnumerator MoveQueuedVehicleToStation()
        {
            Debug.Log("移动排队车辆到站点");
            yield return StartCoroutine(MoveToPosition(queuedVehicle, pumpStation.position, true));
            StartService(queuedVehicle);
            queuedVehicle = null;
        }

        /// <summary>
        /// 销毁车辆
        /// </summary>
        private void DestroyVehicle(GameObject vehicle)
        {
            // 如果销毁的是排队车辆，清空排队
            if (vehicle == queuedVehicle)
            {
                queuedVehicle = null;
            }

            Destroy(vehicle);

            // 检查是否需要进入准备状态
            if (currentVehicle == null && queuedVehicle == null)
            {
                currentState = SpawnerState.Ready;
            }
        }
        #endregion


        #region 公共方法
        /// <summary>
        /// 强制生成车辆
        /// </summary>
        public void ForceSpawnVehicle()
        {
            if (currentState == SpawnerState.Ready && queuedVehicle == null)
            {
                SpawnVehicle();
            }
        }

        /// <summary>
        /// 清除所有车辆
        /// </summary>
        public void ClearAllVehicles()
        {
            if (currentVehicle != null)
            {
                Destroy(currentVehicle);
                currentVehicle = null;
            }

            if (queuedVehicle != null)
            {
                Destroy(queuedVehicle);
                queuedVehicle = null;
            }

            currentState = SpawnerState.Ready;
        }

        /// <summary>
        /// 获取当前服务的车辆
        /// </summary>
        public GameObject GetCurrentVehicle()
        {
            return currentVehicle;
        }

        /// <summary>
        /// 获取排队的车辆
        /// </summary>
        public GameObject GetQueuedVehicle()
        {
            return queuedVehicle;
        }
        #endregion

        #region 编辑器可视化
#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            // 绘制入口点
            if (entryPoint != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(entryPoint.position, 0.5f);
                UnityEditor.Handles.Label(entryPoint.position + Vector3.up, "入口");
            }


            // 绘制等待点
            if (waitingPoint != null)
            {
                Gizmos.color = Color.blue;
                Gizmos.DrawWireCube(waitingPoint.position, Vector3.one);
                UnityEditor.Handles.Label(waitingPoint.position + Vector3.up, "等待点");
            }

            // 绘制加油站点
            if (pumpStation != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(pumpStation.position, Vector3.one);
                UnityEditor.Handles.Label(pumpStation.position + Vector3.up, "站点");
            }

            // 绘制出口点
            if (exitPoint != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(exitPoint.position, 0.5f);
                UnityEditor.Handles.Label(exitPoint.position + Vector3.up, "出口");
            }
        }
#endif
        #endregion
    }
}
